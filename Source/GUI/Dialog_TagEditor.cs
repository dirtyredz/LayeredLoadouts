using System.Linq;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {
    public partial class Dialog_TagEditor : Window {
        public Tag curTag;
        private LoadoutElement defaultAssignment;

        public override Vector2 InitialSize => new(Mathf.Min(UI.screenWidth, 1120), Mathf.Min(UI.screenHeight, 750));

        public Dialog_TagEditor() : this(null) { }

        public Dialog_TagEditor(Tag tag) {
            closeOnClickedOutside = true;
            doCloseX = true;
            resizeable = true;
            SelectTag(tag);
        }

        private void SelectTag(Tag tag) {
            SetResizeCursor(false);
            curTag = tag;
            assignment = defaultAssignment = null;
            addingAlternativesTo = draggingMembersOf = null;
            draggingItems = draggingDivider = false;
            curItemScroll = pawnListScroll = Vector2.zero;
        }

        public override void DoWindowContents(Rect rect) {
            if (Event.current.type == EventType.Layout) return;
            Text.Font = GameFont.Small;
            rect.xMax -= 12;
            rect.yMax -= 8;
            var left = rect.PopLeftPartPixels(rect.width * .58f);
            rect.PopLeftPartPixels(16);
            var toolbar = left.PopTopPartPixels(34);
            float third = toolbar.width / 3;
            if (LoadoutStyle.Button(toolbar.PopLeftPartPixels(third), Strings.SelectTag))
                Find.WindowStack.Add(new Dialog_TagSelector(LoadoutManager.Tags.Except(curTag).ToList(), SelectTag, false));
            if (LoadoutStyle.Button(toolbar.PopLeftPartPixels(third), Strings.CreateNewTag)) {
                var tag = new Tag(string.Empty);
                LoadoutManager.AddTag(tag);
                SelectTag(tag);
            }
            if (curTag == null) return;
            if (LoadoutStyle.Button(toolbar, Strings.DeleteTag))
                Find.WindowStack.Add(new Dialog_DeleteTag(curTag, () => SelectTag(null)));

            var heading = left.PopTopPartPixels(35);
            var enable = heading.PopRightPartPixels(Strings.EnableTagByDefault.GetWidthCached() + 32);
            GUIUtility.DraggableCheckbox(enable, enable.RightPartPixels(24).ContractedBy(2, 7.5f), ref curTag.defaultEnabled);
            TooltipHandler.TipRegion(enable, Strings.EnableTagByDefaultDesc);
            enable.PopRightPartPixels(26);
            LoadoutStyle.Label(enable, Strings.EnableTagByDefault, LoadoutStyle.Detail, TextAnchor.MiddleRight);
            LoadoutStyle.Label(heading, Strings.Modify + " " + curTag.name);
            GUIUtility.InputField(left.PopTopPartPixels(32), Strings.ChangeTagName, ref curTag.name);
            if (curTag.defaultEnabled) {
                defaultAssignment ??= new LoadoutElement(curTag,
                    LoadoutManager.States.FirstOrDefault(s => s.name == curTag.defaultState), curTag.defaultCondition);
                Dialog_SetTagLoadoutState.Draw(left.PopTopPartPixels(40).ContractedBy(0, 4), defaultAssignment);
                curTag.defaultState = defaultAssignment.State?.name;
                curTag.defaultCondition = defaultAssignment.ActiveCondition;
            }
            left.PopTopPartPixels(5);
            if ((expanded || addingAlternativesTo != null) && left.height > 270) {
                LoadoutStyle.Heading(ref left, "LL_RequiredItems".TranslateSimple());
                var legend = left.PopBottomPartPixels(28);
                GUIUtility.WithModifiers(() => LoadoutStyle.Label(legend, "LL_ItemLegend".TranslateSimple(),
                    LoadoutStyle.Detail), GameFont.Tiny);
            }
            DrawItems(left);
            DrawRightColumn(rect);
        }
    }
}
