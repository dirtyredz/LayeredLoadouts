using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    public class Settings : ModSettings {

        public bool immediatelyResolveLoadout = false;
        public bool biasLoadBearingItems = false;
        public bool hideGizmo = false;
        public bool noPanicAlert = false;
        public bool disableCustomScroll = false;
        public bool showOverviewButton = false;
        public AutoSurgery autoSurgery = AutoSurgery.Suspended;
        public FloatRange defaultHitpoints = FloatRange.ZeroToOne;
        public QualityRange defaultQualityRange = QualityRange.All;
        
        public List<Tag> genericTags = new List<Tag>();
        internal TemperatureThresholds Thresholds { get; set; } = TemperatureThresholds.Default;
        private readonly TemperatureSettingsPanel temperature = new();
        private readonly Panel_InterGameSettingsPanel interGamePanel = new();
        private Vector2 scroll;
        private bool seenOpenKeybindingDialog;

        public void DoSettingsWindow(Rect rect) {
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, Mathf.Max(rect.height, 568));
            Widgets.BeginScrollView(rect, ref scroll, view);
            var leftColumn = view.LeftHalf().ContractedBy(4);
            var rightColumn = view.RightHalf().ContractedBy(4);
            Widgets.DrawBoxSolidWithOutline(leftColumn, LoadoutStyle.Panel, LoadoutStyle.Edge);
            Widgets.DrawBoxSolidWithOutline(rightColumn, LoadoutStyle.Panel, LoadoutStyle.Edge);
            leftColumn = leftColumn.ContractedBy(8);
            rightColumn = rightColumn.ContractedBy(8);

            LoadoutStyle.Heading(ref leftColumn, Strings.Options);
            DrawOptions(ref leftColumn);
            leftColumn.AdjVertBy(UIC.SMALL_GAP);
            LoadoutStyle.Heading(ref leftColumn, Strings.InterGameTagSaving);
            CrossGameTags(ref leftColumn);

            LoadoutStyle.Heading(ref rightColumn, Strings.Keybinds);
            DrawKeybinds(ref rightColumn);
            GUIUtility.WithModifiers(rightColumn.PopTopPartPixels(24), "LL_KeyHint".TranslateSimple(),
                font: GameFont.Tiny, color: LoadoutStyle.Detail);
            LoadoutStyle.Heading(ref rightColumn, Strings.ItemFilterDefaults);
            DrawDefaults(ref rightColumn);
            temperature.Draw(rightColumn, this);
            Widgets.EndScrollView();

            if ( seenOpenKeybindingDialog ) {
                seenOpenKeybindingDialog = Find.WindowStack.IsOpen<Dialog_DefineBinding>();
                if ( !seenOpenKeybindingDialog ) {
                    KeyPrefs.Save();
                }
            }

        }

        private void DrawOptions(ref Rect rect) {
            void DrawOption(ref Rect rect, string label, ref bool option, string tooltip = null) {
                var optionRect = rect.PopTopPartPixels(Mathf.Max(28, Text.CalcHeight(label, rect.width - 30)));
                Widgets.DrawLightHighlight(optionRect.ContractedBy(0, 1));
                Widgets.CheckboxLabeled(optionRect, label, ref option);
                if (tooltip != null) {
                    TooltipHandler.TipRegion(optionRect, tooltip);
                }
            }

            DrawOption(ref rect, Strings.ImmediatelyResolveLoadout, ref immediatelyResolveLoadout, Strings.ImmediatelyResolveLoadoutDesc);
            DrawOption(ref rect, Strings.BiasLoadBearingItems, ref biasLoadBearingItems, Strings.BiasLoadBearingItemsDesc);
            DrawOption(ref rect, Strings.HideGizmo, ref hideGizmo, Strings.HideGizmoDesc);
            DrawOption(ref rect, Strings.DisableCustomScroll, ref disableCustomScroll, Strings.DisableCustomScrollDesc);
            DrawOption(ref rect, Strings.NoPanicAlert, ref noPanicAlert, Strings.NoPanicAlertDesc);
            DrawOption(ref rect, Strings.ShowOverviewButton, ref showOverviewButton, Strings.ShowOverviewButtonDesc);

            // [ Auto surgery          ] [ Suspended ]
            var autoSurgeryRect = rect.PopTopPartPixels(UIC.SPACED_HEIGHT);
            TooltipHandler.TipRegion(autoSurgeryRect, Strings.AutoSurgeryDesc);
            var modeRect = autoSurgeryRect.PopRightPartPixels(UIC.SPACED_HEIGHT * 5);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(autoSurgeryRect, Strings.AutoSurgery);
            Text.Anchor = TextAnchor.UpperLeft;
            if (LoadoutStyle.Button(modeRect, Strings.AutoSurgeryMode(autoSurgery))) {
                var options = new[] { AutoSurgery.Off, AutoSurgery.Suspended, AutoSurgery.Active }
                    .Select(mode => new FloatMenuOption(Strings.AutoSurgeryMode(mode), () => autoSurgery = mode))
                    .ToList();
                Find.WindowStack.Add(new FloatMenu(options));
            }
        }

        private void DrawDefaults(ref Rect rect) {
            var defaultHpRect = rect.PopTopPartPixels(30f);
            defaultHpRect.CenterWithWidth(2 * rect.width / 3.0f);
            Widgets.FloatRange(defaultHpRect, Rand.Int, ref defaultHitpoints, 0f, 1f, Strings.HitPointsAmount, ToStringStyle.PercentZero);
            
            rect.AdjVertBy(UIC.SMALL_GAP);
            
            var qualRangeRect = rect.PopTopPartPixels(30f);
            qualRangeRect.CenterWithWidth( 2 * rect.width / 3.0f);
            Widgets.QualityRange(qualRangeRect, Rand.Int, ref defaultQualityRange);
        }

        private void DrawKeybinds(ref Rect rect) {
            
            foreach (var keyBind in new List<KeyBindingDef> { InvKeyBindingDefOf.CL_OpenLoadoutEditor, InvKeyBindingDefOf.CL_OpenTagEditor, InvKeyBindingDefOf.CL_OpenOverview, InvKeyBindingDefOf.CL_PanicButton }) {
                var keyCode = KeyPrefs.KeyPrefsData.GetBoundKeyCode(keyBind, KeyPrefs.BindingSlot.A);
                void SetBinding(KeyCode code) {
                    KeyPrefs.KeyPrefsData.SetBinding(keyBind, KeyPrefs.BindingSlot.A, code);
                    KeyPrefs.Save();
                }
                
                var keyBindRect = rect.PopTopPartPixels(32);
                Widgets.DrawLightHighlight(keyBindRect.ContractedBy(0, 1));
                var keyRect = keyBindRect.PopRightPartPixels(Mathf.Min(keyBindRect.width / 2,
                    Mathf.Max(90, keyCode.ToStringReadable().GetWidthCached() + 10))).ContractedBy(2);
                LoadoutStyle.Label(keyBindRect.ContractedBy(4, 0), keyBind.LabelCap);
                TooltipHandler.TipRegionByKey(keyRect, "BindingButtonToolTip");
                
                var ev = Event.current;
                if (ev.type == EventType.MouseDown && ev.button == 1 && Mouse.IsOver(keyRect)) {
                    ev.Use();
                    var list = new List<FloatMenuOption> {
                        new ("ResetBinding".Translate(), () => SetBinding(keyBind.defaultKeyCodeA)),
                        new ("ClearBinding".Translate(), () => SetBinding(KeyCode.None))
                    };
                        
                    Find.WindowStack.Add(new FloatMenu(list));
                } else if (LoadoutStyle.Button(keyRect, keyCode.ToStringReadable(), false) && ev.button == 0) {
                    Find.WindowStack.Add(new Dialog_DefineBinding(KeyPrefs.KeyPrefsData, keyBind, KeyPrefs.BindingSlot.A));
                    seenOpenKeybindingDialog = true;
                }
            }
        }

        private void CrossGameTags(ref Rect rect) {
            var loadoutManagerComponent = Current.Game?.GetComponent<LoadoutManager>();
            if (loadoutManagerComponent == null) {
                GUIUtility.WithModifiers(rect, Strings.InterGameTagSavingSubheading, color: LoadoutStyle.Detail);
                return;
            }

            interGamePanel.Draw(ref rect, LoadoutManager.Tags, genericTags);
        }

        public override void ExposeData() {
            Scribe_Values.Look(ref hideGizmo, nameof(hideGizmo), false);
            Scribe_Values.Look(ref immediatelyResolveLoadout, nameof(immediatelyResolveLoadout), false);
            Scribe_Values.Look(ref biasLoadBearingItems, nameof(biasLoadBearingItems), false);
            Scribe_Values.Look(ref disableCustomScroll, nameof(disableCustomScroll), Application.platform == RuntimePlatform.LinuxPlayer);
            Scribe_Values.Look(ref noPanicAlert, nameof(noPanicAlert), false);
            Scribe_Values.Look(ref showOverviewButton, nameof(showOverviewButton), false);
            Scribe_Values.Look(ref autoSurgery, nameof(autoSurgery), AutoSurgery.Suspended);
            Scribe_Values.Look(ref defaultHitpoints, nameof(defaultHitpoints), FloatRange.ZeroToOne);
            Scribe_Values.Look(ref defaultQualityRange, nameof(defaultQualityRange), QualityRange.All);

            var defaults = TemperatureThresholds.Default;
            var coldEnter = Thresholds.ColdEnter;
            var coldExit = Thresholds.ColdExit;
            var hotExit = Thresholds.HotExit;
            var hotEnter = Thresholds.HotEnter;
            Scribe_Values.Look(ref coldEnter, "coldEnterC", defaults.ColdEnter);
            Scribe_Values.Look(ref coldExit, "coldExitC", defaults.ColdExit);
            Scribe_Values.Look(ref hotExit, "hotExitC", defaults.HotExit);
            Scribe_Values.Look(ref hotEnter, "hotEnterC", defaults.HotEnter);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
                Thresholds = TemperatureThresholds.Valid(coldEnter, coldExit, hotExit, hotEnter)
                    ? new TemperatureThresholds(coldEnter, coldExit, hotExit, hotEnter) : defaults;

            Tag.GenericLoad = true;
            Scribe_Collections.Look(ref genericTags, nameof(genericTags), LookMode.Deep);
            Tag.GenericLoad = false;

            genericTags ??= new List<Tag>();
        }

    }

}
