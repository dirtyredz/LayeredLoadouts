using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Xml.Linq;
using Xunit;

namespace LayeredLoadouts.Tests {

    // V4: Compositable Loadouts data read from a trimmed copy of a local Autosave-3.rws, mapped into an import plan.
    public class ClImportTests {

        private static readonly string FixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "ClAutosave3.xml");

        private static ClSnapshot Fixture() => ClTagReader.ReadFile(FixturePath);

        private static ClImportPlan Plan(ClDestination destination = null) => ClTagMapper.Map(Fixture(), destination ?? new ClDestination());

        private static ClSnapshot Parse(string xml) => ClTagReader.Read(XDocument.Parse(xml));

        private static string[] DefNames(ClItemPlan item) => item.Members.Select(m => m.DefName).ToArray();

        [Fact]
        public void ReadsEveryTagAndStateOfTheRealSave() {
            var source = Fixture();

            Assert.False(source.FromSettings);
            Assert.Equal(new[] { "Medicine", "Acolyte", "Standard", "Winter", "High Archist", "Slave", "Soldier" }, source.Tags.Select(t => t.Name));
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, source.Tags.Select(t => t.Id));
            Assert.Equal(new[] { "Acolyte", "Soldier", "High Archist", "Standard", "Slave" }, source.States.Select(s => s.Name));
            // Scribe left out the first state's default id
            Assert.Equal(new[] { 0, 1, 2, 3, 4 }, source.States.Select(s => s.Id));
            Assert.Empty(source.Excluded);
        }

        [Fact]
        public void WinterAndStandardKeepTheirRealItemsInOrder() {
            var plan = Plan();

            var winter = plan.Tags.Single(t => t.Name == "Winter");
            Assert.Equal(new[] { "Apparel_Parka", "VAE_Apparel_FleeceShirt", "VAE_Handwear_Gloves" }, winter.Items.Select(i => DefNames(i).Single()));
            Assert.All(winter.Items, i => {
                Assert.Equal(0.511090219f, i.HpMin);
                Assert.Equal(1f, i.HpMax);
                Assert.Equal(1, i.Quantity);
            });

            var standard = plan.Tags.Single(t => t.Name == "Standard");
            Assert.Contains(standard.Items, i => DefNames(i).SequenceEqual(new[] { "Apparel_Duster" }));
            // the shirt row's alternatives, best ranked first
            Assert.Equal(new[] { "Apparel_CollarShirt", "Apparel_BasicShirt", "VAE_Apparel_ShirtandTie", "VAE_Apparel_FleeceShirt",
                "Apparel_ShirtRuffle", "Apparel_PsyfocusShirt", "VAE_Apparel_CasualTShirt" }, DefNames(standard.Items[0]));
        }

        [Fact]
        public void MedicineKeepsQuantityAndFullFilters() {
            var medicine = Plan().Tags.Single(t => t.Name == "Medicine").Items.Single();

            Assert.Equal(new[] { "MedicineUltratech", "MedicineIndustrial", "MedicineHerbal" }, DefNames(medicine));
            Assert.Equal(2, medicine.Quantity);
            Assert.Equal((0f, 1f), (medicine.HpMin, medicine.HpMax));
            Assert.Equal((0, 6), (medicine.QualityMin, medicine.QualityMax));
        }

        [Fact]
        public void NomiKeepsHerActiveWhenAcolyteRowAndGetsExactlyAcolyte() {
            var plan = Plan();
            var nomi = plan.Pawns.Single(p => p.Ref == "Thing_Human378");

            Assert.Equal("Nomi", nomi.Label);
            Assert.Equal(new[] { "Acolyte", "Winter", "Standard", "Medicine" }, nomi.Elements.Select(e => plan.Tag(e.Tag).Name));
            // "Active when [Acolyte]" through LoadoutState-0, the rest in any state
            Assert.Equal(0, nomi.Elements[0].State);
            Assert.True(nomi.Elements[0].Active);
            Assert.All(nomi.Elements.Skip(1), e => Assert.Null(e.State));
            Assert.Equal("Acolyte", plan.State(nomi.ManualStates.Single()).Name);
            Assert.Empty(plan.Problems);
            Assert.True(plan.CanCommit);
        }

        [Fact]
        public void NullCurrentStateGivesNoManualState() {
            var plan = Plan();

            Assert.Empty(plan.Pawns.Single(p => p.Ref == "Thing_Human398526").ManualStates);
            var baby = plan.Pawns.Single(p => p.Ref == "Thing_Human306710");
            Assert.Empty(baby.ManualStates);
            Assert.Equal("Standard", plan.Tag(baby.Elements.Single().Tag).Name);
        }

        [Fact]
        public void DanKeepsBothSoldierRowsConditionedOnHighArchist() {
            var plan = Plan();
            var dan = plan.Pawns.Single(p => p.Ref == "Thing_Human384");

            Assert.Equal(new[] { "Soldier", "High Archist", "Winter", "Standard", "Medicine" }, dan.Elements.Select(e => plan.Tag(e.Tag).Name));
            Assert.Equal("High Archist", plan.State(dan.Elements[0].State.Value).Name);
            Assert.Equal("High Archist", plan.State(dan.ManualStates.Single()).Name);
        }

        [Fact]
        public void MissingDefsAreReportedAndDropped() {
            var plan = Plan(new ClDestination { DefExists = def => !def.StartsWith("VAE_") });
            var winter = plan.Tags.Single(t => t.Name == "Winter");

            Assert.Equal(new[] { "Apparel_Parka" }, winter.Items.Select(i => DefNames(i).Single()));
            Assert.Contains("Winter: missing def VAE_Handwear_Gloves, alternative dropped", plan.Problems);
            Assert.Contains("Winter: an item with no remaining defs was dropped", plan.Problems);
            // the shirt row loses its VAE alternatives, the others keep their order
            Assert.Equal(new[] { "Apparel_CollarShirt", "Apparel_BasicShirt", "Apparel_ShirtRuffle", "Apparel_PsyfocusShirt" },
                DefNames(plan.Tags.Single(t => t.Name == "Standard").Items[0]));
        }

        [Fact]
        public void NamesTakenInTheGameMustBeRenamed() {
            var destination = new ClDestination { StateNames = new[] { "Cold", "Hot", "soldier" }, TagNames = new[] { "Winter" } };
            var plan = Plan(destination);

            Assert.True(plan.State(1).Conflict);
            Assert.True(plan.Tag(4).Conflict);
            Assert.False(plan.CanCommit);

            destination.StateRenames[1] = "Soldier (CL)";
            destination.TagRenames[4] = "Winter (CL)";
            plan = Plan(destination);
            Assert.True(plan.CanCommit);
            Assert.Equal("Soldier (CL)", plan.State(1).Name);
        }

        private const string Synthetic = @"<savegame><game>
<li Class=""Inventory.LoadoutManager"">
  <tags>
    <li><requiredItems><li><def>Apparel_Parka</def><filter><stuffs><li>Cloth</li></stuffs><allowedQualities>Good~Legendary</allowedQualities></filter><quantity>1</quantity></li></requiredItems><name>Old</name><uniqueId>1</uniqueId></li>
    <li><requiredItems /><name>Gone</name><uniqueId>2</uniqueId></li>
  </tags>
  <states><li><name>Cold</name></li><li><id>1000001</id><name>Night</name></li><li><id>5</id><name>Hot</name></li></states>
  <billToTag><keys><li>Bill_ProductionWithUft1</li></keys><values><li>Tag_1</li></values></billToTag>
  <panicState>LoadoutState-1000001</panicState>
</li>
<things><thing><id>Human1</id><name Class=""NameTriple""><first>Ann</first></name>
  <loadout>
    <elements>
      <li><tag>Tag_1</tag><state>LoadoutState-1000001</state><switchValue>False</switchValue></li>
      <li><tag>Tag_2</tag><state>LoadoutState-0</state><activeCondition>StateInactive</activeCondition></li>
      <li><tag>Tag_9</tag><state>null</state></li>
      <li><tag>Tag_1</tag><state>LoadoutState-42</state><activeCondition>StateActive</activeCondition></li>
    </elements>
    <itemsToRemove><li /></itemsToRemove>
    <currentState>LoadoutState-1000001</currentState><priorState>LoadoutState-0</priorState><panicMode>True</panicMode>
  </loadout>
</thing></things>
</game></savegame>";

        [Fact]
        public void LegacyItemsSwitchValuesPanicAndPolarityAreTranslated() {
            var plan = ClTagMapper.Map(Parse(Synthetic), new ClDestination());
            var ann = plan.Pawns.Single();

            var old = plan.Tag(1).Items.Single();
            Assert.Equal("Cloth", old.Members.Single().Stuffs.Single());
            Assert.Equal((3, 6), (old.QualityMin, old.QualityMax));

            // switchValue False: inactive while Night; StateInactive kept on the id-zero state
            Assert.Equal((1, 1000001, false), (ann.Elements[0].Tag, ann.Elements[0].State.Value, ann.Elements[0].Active));
            Assert.Equal((2, 0, false), (ann.Elements[1].Tag, ann.Elements[1].State.Value, ann.Elements[1].Active));
            // the unresolved tag row is dropped, the unresolved state falls back to any
            Assert.Equal(3, ann.Elements.Count);
            Assert.Null(ann.Elements[2].State);
            Assert.Contains("Ann: unresolved tag Tag_9, row dropped", plan.Problems);
            Assert.Contains("Ann: unresolved state LoadoutState-42 on Old, applies in any state", plan.Problems);

            // panicking into Night, Ann's own state was id 0
            Assert.Equal(new[] { 0 }, ann.ManualStates);
        }

        [Fact]
        public void ColdAndHotNeedRenamingAndReservedIdsStaySourceKeys() {
            var plan = ClTagMapper.Map(Parse(Synthetic), new ClDestination());

            Assert.True(plan.State(0).Conflict);
            Assert.True(plan.State(5).Conflict);
            // a CL state numbered like an automatic one is an ordinary manual state, keyed only by its source id
            Assert.False(plan.State(1000001).Conflict);
            Assert.Equal("Night", plan.State(1000001).Name);
            Assert.False(plan.CanCommit);
        }

        [Fact]
        public void BillsPanicSetupAndPendingRemovalsAreExcluded() {
            var plan = ClTagMapper.Map(Parse(Synthetic), new ClDestination());

            Assert.Equal(new[] { "billToTag: 1 per-tag bill(s)", "panicState: LoadoutState-1000001", "Ann: 1 pending removal(s)" }, plan.Excluded);
        }

        [Fact]
        public void ReadsInterGameTagsFromCompositableSettings() {
            var source = Parse(@"<SettingsBlock><ModSettings Class=""Inventory.Settings""><genericTags>
                <li><requiredItems><li><members><li><def>MealSimple</def><stuffs /></li></members><quantity>3</quantity></li></requiredItems><name>Food</name><uniqueId>4</uniqueId></li>
                </genericTags></ModSettings></SettingsBlock>");

            Assert.True(source.FromSettings);
            var food = ClTagMapper.Map(source, new ClDestination()).Tags.Single();
            Assert.Equal(("Food", 3), (food.Name, food.Items.Single().Quantity));
            Assert.Empty(source.Pawns);
        }

        [Fact]
        public void EmptySettingsAndOtherFilesAreRecognised() {
            Assert.Empty(Parse(@"<SettingsBlock><ModSettings Class=""Inventory.Settings""><genericTags /></ModSettings></SettingsBlock>").Tags);
            Assert.Null(Parse("<savegame><game /></savegame>"));
        }

        // V4 on a whole save: set LL_CL_SAVE_COPY to a copy of a CL .rws (never the Saves folder itself)
        [SkippableFact]
        public void AWholeSaveCopyReadsLikeItsTrimmedFixture() {
            var copy = Environment.GetEnvironmentVariable("LL_CL_SAVE_COPY");
            Skip.If(string.IsNullOrEmpty(copy) || !File.Exists(copy), "LL_CL_SAVE_COPY not set");
            var before = SHA256.HashData(File.ReadAllBytes(copy));

            var whole = ClTagMapper.Map(ClTagReader.ReadFile(copy), new ClDestination());
            var trimmed = Plan();

            Assert.Equal(trimmed.Tags.Select(t => (t.Name, t.Items.Count)), whole.Tags.Select(t => (t.Name, t.Items.Count)));
            Assert.Equal(trimmed.States.Select(s => (s.SourceId, s.Name)), whole.States.Select(s => (s.SourceId, s.Name)));
            foreach (var pawn in trimmed.Pawns) {
                var same = whole.Pawns.Single(p => p.Ref == pawn.Ref);
                Assert.Equal(pawn.Elements.Select(e => (e.Tag, e.State, e.Active)), same.Elements.Select(e => (e.Tag, e.State, e.Active)));
                Assert.Equal(pawn.ManualStates, same.ManualStates);
            }
            Assert.Empty(whole.Problems);
            Assert.Equal(before, SHA256.HashData(File.ReadAllBytes(copy)));
        }

        [Fact]
        public void ReadingLeavesTheFileUnchanged() {
            var before = SHA256.HashData(File.ReadAllBytes(FixturePath));
            using (File.Open(FixturePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) {
                // a game holding the save open doesn't stop the read
                Fixture();
            }
            Assert.Equal(before, SHA256.HashData(File.ReadAllBytes(FixturePath)));
        }
    }

}
