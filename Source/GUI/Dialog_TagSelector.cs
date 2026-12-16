using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    public class Dialog_TagSelector : Window {
        public const int WIDTH = 440;
        public const int HEIGHT = 460;
        public static int x = -1;
        public static int y = -1;

        public override Vector2 InitialSize => new Vector2(WIDTH, HEIGHT);

        private List<Tag> tags;
        private List<Tag> selectedTags;
        private Action<Tag> onSelect = null;
        private Vector2 scrollPos = Vector2.zero;
        private string searchString = string.Empty;
        private bool multiSelect;
        private string customTitleSuffix;

        public Dialog_TagSelector(List<Tag> tags, Action<Tag> onSelect, bool multiSelect = true, string customTitleSuffix = null) {
            this.tags = tags.OrderBy(t => t.name).ToList();
            this.onSelect = onSelect;
            this.multiSelect = multiSelect;
            this.customTitleSuffix = customTitleSuffix;
            this.doCloseX = true;
            this.selectedTags = new List<Tag>();

            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            resizeable = false;
            draggable = true;
        }

        private void CloseAndSelect(Tag tag = null) {
            foreach (var t in selectedTags) {
                onSelect(t);
            }
            if ( tag != null ) {
                onSelect(tag);
            }
            
            Find.WindowStack.RemoveWindowsOfType(typeof(Dialog_TagSelector));
        }
        
        public override void DoWindowContents(Rect inRect) {
            var title = multiSelect ? Strings.SelectTags : Strings.SelectTag;
            if (customTitleSuffix != null) {
                title += " " + customTitleSuffix;
            }
            
            LoadoutStyle.Heading(ref inRect, title, true);

            DrawSearchBar(inRect.PopTopPartPixels(UIC.SPACED_HEIGHT));
            inRect.AdjVertBy(UIC.SMALL_GAP);
            LoadoutStyle.Heading(ref inRect, "LL_AvailableTags".TranslateSimple());
            var buttons = inRect.PopBottomPartPixels(34);
            if (multiSelect)
                LoadoutStyle.Label(inRect.PopBottomPartPixels(32), "LL_ShiftSelect".TranslateSimple(), LoadoutStyle.Detail);
            DrawTagList(inRect);
            DrawCreateNewTag(buttons);
        }

        public void DrawSearchBar(Rect rect) {
            GUIUtility.InputField(rect, "SearchForTags", ref searchString);
        }

        public void DrawTagList(Rect rect) {
            if (tags.NullOrEmpty()) return;

            var visible = tags.Where(t => t.name.Contains(searchString, StringComparison.OrdinalIgnoreCase)).ToList();
            var viewRect = new Rect(rect.x, rect.y, rect.width - UIC.SCROLL_WIDTH, visible.Count * 36);
            Widgets.DrawBoxSolid(rect, LoadoutStyle.Panel);
            Widgets.BeginScrollView(rect, ref scrollPos, viewRect);
            foreach (var tag in visible) {
                var tagRect = viewRect.PopTopPartPixels(36).ContractedBy(0, 1);
                var selected = selectedTags.Contains(tag);
                if (selected) Widgets.DrawBoxSolid(tagRect, LoadoutStyle.Selected);
                else Widgets.DrawLightHighlight(tagRect);
                Widgets.DrawHighlightIfMouseover(tagRect);
                var editRect = tagRect.PopRightPartPixels(UIC.SMALL_ICON);
                
                if (Widgets.ButtonImageFitted(editRect, Textures.EditTex)) {
                    Find.WindowStack.Add(new Dialog_TagEditor(tag));
                }

                // Onclick functionality
                if (Widgets.ButtonInvisible(tagRect)) {
                    if (multiSelect && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))) {
                        if (selectedTags.Contains(tag)) {
                            selectedTags.Remove(tag);
                        } else {
                            selectedTags.Add(tag);
                        }
                    } else {
                        CloseAndSelect(tag);
                        Widgets.EndScrollView();
                        return;
                    }
                }

                if (multiSelect) {
                    var marker = tagRect.PopLeftPartPixels(18);
                    if (selected) LoadoutStyle.Label(marker, "✱", LoadoutStyle.Alert, TextAnchor.MiddleCenter);
                }
                LoadoutStyle.Label(tagRect.PopLeftPartPixels(tagRect.width * .55f).ContractedBy(4, 0), tag.name);
                tagRect = tagRect.MiddlePartPixels(UIC.SMALL_ICON);
                var iconsCanDraw = Mathf.FloorToInt(tagRect.width / UIC.SMALL_ICON);
                var numIcons = Mathf.Min(tag.requiredItems.Count, iconsCanDraw);
                
                for (var i = 0; i < numIcons; i++) {
                    var item = tag.requiredItems[i];
                    GUIUtility.DrawItemIcon(tagRect.PopLeftPartPixels(UIC.SMALL_ICON), item, false, item.HasAlternatives ? null : string.Empty);
                }
            }

            Widgets.EndScrollView();
        }

        public override void OnAcceptKeyPressed() {
            Event.current.Use();
            if (selectedTags.Any()) {
                CloseAndSelect();
                return;
            }
            
            // in the case `searchString` is empty, it will default generate a name like `Placeholder-XXX`
            var newTag = new Tag(searchString);
            LoadoutManager.AddTag(newTag);
            CloseAndSelect(newTag);
            Find.WindowStack.Add(new Dialog_TagEditor(newTag));
        }
        
        public void DrawCreateNewTag(Rect rect) {
            if (selectedTags.Any()) {
                var edgeLength = Mathf.CeilToInt(rect.width / 24.0f);
                rect.PopLeftPartPixels(edgeLength);
                rect.PopRightPartPixels(edgeLength);

                var lPart = rect.LeftPart(0.55f);
                if (LoadoutStyle.Button(lPart, Strings.CreateNewTag, false)) {
                    var newTag = new Tag(string.Empty);
                    LoadoutManager.AddTag(newTag);
                    CloseAndSelect(newTag);
                    Find.WindowStack.Add(new Dialog_TagEditor(newTag));
                }
                
                var rPart = rect.RightPart(0.40f);
                if (LoadoutStyle.Button(rPart, "LL_SelectCount".Translate(selectedTags.Count))) {
                    CloseAndSelect();
                }
            }
            else {
               var edgeLength = Mathf.CeilToInt(rect.width / 6.0f);
               rect.PopLeftPartPixels(edgeLength);
               rect.PopRightPartPixels(edgeLength);

               if (LoadoutStyle.Button(rect, Strings.CreateNewTag)) {
                   // in the case `searchString` is empty, it will default generate a name like `Placeholder-XXX`
                   var newTag = new Tag(searchString);
                   LoadoutManager.AddTag(newTag);
                   CloseAndSelect(newTag);
                   Find.WindowStack.Add(new Dialog_TagEditor(newTag));
               }
            }
        }

    }

}