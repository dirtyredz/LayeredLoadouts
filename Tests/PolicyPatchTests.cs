using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;
using Xunit;

namespace LayeredLoadouts.Tests {

    // Reads the installed game's Assembly-CSharp as metadata (never loads it) and asserts the shape the apparel
    // policy patch relies on is still there, so a game update can't silently give the policy its authority back.
    // Skipped when the game is not installed; set RIMWORLD_DIR for another install.
    public class PolicyPatchTests {

        private static readonly string GameDir = Environment.GetEnvironmentVariable("RIMWORLD_DIR")
                                                 ?? @"C:\Program Files (x86)\Steam\steamapps\common\RimWorld";

        private static string AssemblyPath => Path.Combine(GameDir, "Assembly-CSharp.dll");
        private static string AssignTablePath => Path.Combine(GameDir, "Data", "Core", "Defs", "Misc", "PawnTableDefs", "PawnTables.xml");

        private static void SkipWithoutGame() {
            Skip.IfNot(File.Exists(AssemblyPath), $"RimWorld is not installed at {GameDir} (set RIMWORLD_DIR); the patch anchors were not checked");
        }

        [SkippableFact]
        public void OptimizerAsksThePolicyExactlyTwice() {
            SkipWithoutGame();
            using var game = new GameAssembly(AssemblyPath);

            var method = game.Method(PolicyPatchAnchors.OptimizerType, PolicyPatchAnchors.OptimizerMethod, PolicyPatchAnchors.OptimizerParameterType);
            var calls = game.CallsIn(method);
            var checks = calls.Count(c => c == $"{PolicyPatchAnchors.FilterType}::{PolicyPatchAnchors.FilterMethod}({PolicyPatchAnchors.FilterParameterType})");

            Assert.Equal(PolicyPatchAnchors.PolicyChecks, checks);
        }

        [SkippableFact]
        public void OptimizerChecksWornApparelBeforeCandidates() {
            SkipWithoutGame();
            using var game = new GameAssembly(AssemblyPath);

            var method = game.Method(PolicyPatchAnchors.OptimizerType, PolicyPatchAnchors.OptimizerMethod, PolicyPatchAnchors.OptimizerParameterType);
            var calls = game.CallsIn(method);
            var allows = $"{PolicyPatchAnchors.FilterType}::{PolicyPatchAnchors.FilterMethod}({PolicyPatchAnchors.FilterParameterType})";
            var checks = calls.Select((call, i) => (call, i)).Where(c => c.call == allows).Select(c => c.i).ToList();
            // worn apparel is scored once the removal loop is done, candidates after their policy check
            var wornScore = calls.IndexOf("RimWorld.JobGiver_OptimizeApparel::ApparelScoreRaw(Verse.Pawn,RimWorld.Apparel)");
            var candidateScore = calls.IndexOf("RimWorld.JobGiver_OptimizeApparel::ApparelScoreGain(Verse.Pawn,RimWorld.Apparel,System.Collections.Generic.List`1<System.Single>)");

            Assert.True(wornScore > checks[PolicyPatchAnchors.WornCheck], "the worn apparel check comes before scoring");
            Assert.True(wornScore < checks[PolicyPatchAnchors.CandidateCheck], "the candidate check comes after worn apparel is scored");
            Assert.True(candidateScore > checks[PolicyPatchAnchors.CandidateCheck], "candidates are scored after the policy check");
        }

        [SkippableTheory]
        [InlineData("Verse.ThingFilter", "Allows", "Verse.Thing")]
        [InlineData("Verse.ThingFilter", "Allows", "Verse.ThingDef")]
        [InlineData("RimWorld.JobGiver_OptimizeApparel", "ApparelScoreRaw", "Verse.Pawn,RimWorld.Apparel")]
        [InlineData("RimWorld.JobGiver_OptimizeApparel", "ApparelScoreGain", "Verse.Pawn,RimWorld.Apparel,System.Collections.Generic.List`1<System.Single>")]
        [InlineData("RimWorld.OutfitForcedHandler", "AllowedToAutomaticallyDrop", "RimWorld.Apparel")]
        [InlineData("RimWorld.OutfitForcedHandler", "Reset", "")]
        [InlineData("RimWorld.Pawn_OutfitTracker", "get_CurrentApparelPolicy", "")]
        public void MethodsThePatchesUseExist(string type, string name, string parameters) {
            SkipWithoutGame();
            using var game = new GameAssembly(AssemblyPath);

            Assert.NotNull(game.Method(type, name, parameters));
        }

        [SkippableFact]
        public void AssignTableHasThePolicyColumnFollowedByAGap() {
            Skip.IfNot(File.Exists(AssignTablePath), $"RimWorld's Core defs are not at {AssignTablePath}");

            var assign = XDocument.Load(AssignTablePath).Descendants("PawnTableDef")
                .Single(def => (string)def.Element("defName") == PolicyPatchAnchors.AssignTable);
            var columns = assign.Element("columns").Elements("li").Select(li => li.Value.Trim()).ToList();
            var index = columns.IndexOf(PolicyPatchAnchors.PolicyColumn);

            Assert.True(index >= 0, "the Assign table has the apparel policy column");
            Assert.Equal(PolicyPatchAnchors.PolicyColumnGap, columns[index + 1]);
            Assert.Contains("MedicalCare", columns);
            Assert.Contains("FoodRestriction", columns);
            Assert.Contains("DrugPolicy", columns);
        }

        // Assembly-CSharp's metadata, read without loading it
        private sealed class GameAssembly : IDisposable {

            private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => (OpCode)f.GetValue(null))
                .ToDictionary(op => op.Value);

            private readonly PEReader pe;
            private readonly MetadataReader md;

            public GameAssembly(string path) {
                pe = new PEReader(File.OpenRead(path));
                md = pe.GetMetadataReader();
            }

            public void Dispose() => pe.Dispose();

            // the method `type::name(parameters)`, parameters as comma separated full type names; null if missing
            public MethodDefinition? Method(string type, string name, string parameters) {
                foreach (var handle in md.MethodDefinitions) {
                    var method = md.GetMethodDefinition(handle);
                    if (md.GetString(method.Name) != name) continue;
                    if (TypeName(method.GetDeclaringType()) != type) continue;
                    if (string.Join(",", method.DecodeSignature(Names, null).ParameterTypes) != parameters) continue;
                    return method;
                }

                return null;
            }

            // every method `method` calls, in IL order, as "Type::Name(Param,Param)"
            public List<string> CallsIn(MethodDefinition? method) {
                Assert.True(method.HasValue, "the method exists");
                var il = pe.GetMethodBody(method.Value.RelativeVirtualAddress).GetILReader();
                var calls = new List<string>();

                while (il.RemainingBytes > 0) {
                    short value = il.ReadByte();
                    if (value == 0xFE) value = unchecked((short)(0xFE00 | il.ReadByte()));
                    var op = OpCodesByValue[value];

                    if (op.OperandType == OperandType.InlineMethod) {
                        var token = il.ReadInt32();
                        if (op == OpCodes.Call || op == OpCodes.Callvirt) calls.Add(Describe(MetadataTokens.EntityHandle(token)));
                        continue;
                    }

                    SkipOperand(ref il, op.OperandType);
                }

                return calls;
            }

            private string Describe(EntityHandle handle) {
                switch (handle.Kind) {
                    case HandleKind.MethodDefinition: {
                        var method = md.GetMethodDefinition((MethodDefinitionHandle)handle);
                        var parameters = method.DecodeSignature(Names, null).ParameterTypes;
                        return $"{TypeName(method.GetDeclaringType())}::{md.GetString(method.Name)}({string.Join(",", parameters)})";
                    }
                    case HandleKind.MemberReference: {
                        var member = md.GetMemberReference((MemberReferenceHandle)handle);
                        var parameters = member.DecodeMethodSignature(Names, null).ParameterTypes;
                        return $"{Names.NameOf(md, member.Parent)}::{md.GetString(member.Name)}({string.Join(",", parameters)})";
                    }
                    default:
                        return handle.Kind.ToString(); // generic method instantiations, not anchors
                }
            }

            private string TypeName(TypeDefinitionHandle handle) => Names.GetTypeFromDefinition(md, handle, 0);

            private static void SkipOperand(ref BlobReader il, OperandType operand) {
                switch (operand) {
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar: il.ReadByte(); break;
                    case OperandType.InlineVar: il.ReadInt16(); break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR: il.ReadInt64(); break;
                    case OperandType.InlineSwitch:
                        var targets = il.ReadInt32();
                        for (var i = 0; i < targets; i++) il.ReadInt32();
                        break;
                    default: il.ReadInt32(); break; // tokens, 32-bit branches and constants
                }
            }

            private static readonly TypeNames Names = new TypeNames();
        }

        // full type names, generic arguments in angle brackets
        private sealed class TypeNames : ISignatureTypeProvider<string, object> {

            public string NameOf(MetadataReader md, EntityHandle handle) => handle.Kind switch {
                HandleKind.TypeDefinition => GetTypeFromDefinition(md, (TypeDefinitionHandle)handle, 0),
                HandleKind.TypeReference => GetTypeFromReference(md, (TypeReferenceHandle)handle, 0),
                HandleKind.TypeSpecification => GetTypeFromSpecification(md, null, (TypeSpecificationHandle)handle, 0),
                _ => handle.Kind.ToString()
            };

            public string GetTypeFromDefinition(MetadataReader md, TypeDefinitionHandle handle, byte rawTypeKind) {
                var type = md.GetTypeDefinition(handle);
                var name = md.GetString(type.Name);
                var declaring = type.GetDeclaringType();
                if (!declaring.IsNil) return GetTypeFromDefinition(md, declaring, 0) + "/" + name;
                var ns = md.GetString(type.Namespace);
                return ns.Length == 0 ? name : ns + "." + name;
            }

            public string GetTypeFromReference(MetadataReader md, TypeReferenceHandle handle, byte rawTypeKind) {
                var type = md.GetTypeReference(handle);
                var ns = md.GetString(type.Namespace);
                var name = md.GetString(type.Name);
                return ns.Length == 0 ? name : ns + "." + name;
            }

            public string GetTypeFromSpecification(MetadataReader md, object context, TypeSpecificationHandle handle, byte rawTypeKind) {
                return md.GetTypeSpecification(handle).DecodeSignature(this, context);
            }

            public string GetPrimitiveType(PrimitiveTypeCode code) => code switch {
                PrimitiveTypeCode.Boolean => "System.Boolean",
                PrimitiveTypeCode.Int32 => "System.Int32",
                PrimitiveTypeCode.Single => "System.Single",
                PrimitiveTypeCode.String => "System.String",
                PrimitiveTypeCode.Object => "System.Object",
                PrimitiveTypeCode.Void => "System.Void",
                _ => "System." + code
            };

            public string GetGenericInstantiation(string generic, ImmutableArray<string> args) => $"{generic}<{string.Join(",", args)}>";
            public string GetSZArrayType(string element) => element + "[]";
            public string GetArrayType(string element, ArrayShape shape) => element + "[" + new string(',', shape.Rank - 1) + "]";
            public string GetByReferenceType(string element) => element + "&";
            public string GetPointerType(string element) => element + "*";
            public string GetGenericTypeParameter(object context, int index) => "!" + index;
            public string GetGenericMethodParameter(object context, int index) => "!!" + index;
            public string GetPinnedType(string element) => element;
            public string GetFunctionPointerType(MethodSignature<string> signature) => "fnptr";
            public string GetModifiedType(string modifier, string unmodified, bool isRequired) => unmodified;
        }

    }

}
