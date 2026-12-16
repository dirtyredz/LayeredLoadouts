using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace LayeredLoadouts {

    public partial class Dialog_TagEditor {

        private Vector2 curItemScroll;
        private bool draggingItems;
        private int draggingItemIdx = -1;
        private Item addingAlternativesTo;
        private Item draggingMembersOf;
        private int draggingMemberIdx = -1;

        private void DrawItems(Rect r) {
            var viewRect = new Rect(r.x, r.y, r.width - UIC.SCROLL_WIDTH,
                curTag.requiredItems.Sum(ItemRowHeight));
            Widgets.BeginScrollView(r, ref curItemScroll, viewRect);

            var visibilityRect = r;
            visibilityRect.y += curItemScroll.y;
            var baseRect = viewRect;

            var prostheticSlots = new ProstheticSlots(BodyDefOf.Human, curTag.ItemsWithTagMatching(item => item.IsProsthetic));

            var i = 0;
            // List each item in the currently required items
            // [ Info ] [ Icon ] [ Name ] [ Edit Filter ] [ Edit Quantity ] [ Remove ]
            foreach (var item in curTag.requiredItems.ToList()) {
                var def = item.RepresentativeDef;
                var blockRect = baseRect.PopTopPartPixels(ItemRowHeight(item));

                if (!blockRect.Overlaps(visibilityRect)) {
                    continue;
                }

                if (item == addingAlternativesTo) {
                    Widgets.DrawBoxSolid(blockRect, LoadoutStyle.Selected);
                } else if (i % 2 == 0) {
                    Widgets.DrawLightHighlight(blockRect);
                }
                i++;

                var itemRect = blockRect.PopTopPartPixels(UIC.SPACED_HEIGHT * 2);
                if (ShowsMemberRows(item)) {
                    DrawMemberRows(blockRect, item);
                }

                Widgets.DrawBoxSolid(itemRect.TopPartPixels(1), LoadoutStyle.Edge);

                // Info
                Rect infoRect = itemRect.PopLeftPartPixels(UIC.SMALL_ICON);
                if (Widgets.ButtonImageFitted(infoRect.ContractedBy(1f), TexButton.Info)) {
                    Find.WindowStack.Add(new Dialog_InfoCard(def, item.RepresentativeStuff));
                }

                // Icon
                var iconRect = itemRect.PopLeftPartPixels(UIC.SPACED_HEIGHT * 2);
                // a group's tooltip defaults to listing its alternatives
                var iconTooltip = item.HasAlternatives ? null : def.DescriptionDetailed;
                if (item.IsProsthetic) {
                    iconTooltip += "\n\n" + Strings.InstalledOn(ProstheticUtility.TargetPartsLabel(BodyDefOf.Human, def));
                }
                GUIUtility.DrawItemIcon(iconRect, item, tooltip: iconTooltip);

                // Remove
                var removeButton = itemRect.PopRightPartPixels(32f);
                if (Widgets.ButtonImageFitted(removeButton.ContractedBy(4f, 15f), TexButton.Delete)) {
                    curTag.requiredItems.Remove(item);
                    if (item == addingAlternativesTo) addingAlternativesTo = null;
                }

                TooltipHandler.TipRegion(removeButton, Strings.RemoveItemFromTag);

                // Copy, Paste
                var copyPasteButton = itemRect.PopRightPartPixels(64f);
                var pasteTarget = item;
                GUIUtility.DraggableCopyPaste(copyPasteButton.ContractedBy(0, 14), ref pasteTarget, Item.PasteFilter);
                TooltipHandler.TipRegion(copyPasteButton, Strings.CopyPasteExplain);

                // Add alternative, prosthetics can't have any. The space is kept so quantities line up
                var alternativeButton = itemRect.PopRightPartPixels(32f);
                if (!item.IsProsthetic) {
                    if (Widgets.ButtonImageFitted(alternativeButton.ContractedBy(5f, 16f), TexButton.Plus)) {
                        addingAlternativesTo = item;
                        curScroll = Vector2.zero;
                        if (item.IsApparel) SelectCategory(State.Apparel);
                        else if (curState is State.Apparel or State.Prosthetics) SelectCategory(State.Items);
                    }
                    TooltipHandler.TipRegion(alternativeButton, Strings.AddAlternativeDesc);
                }

                // Edit, for a group only if one of its alternatives has a quality or stuff to pick. The space is kept
                // so quantities line up
                var constrainButton = itemRect.PopRightPartPixels(32f);
                var editMember = SpecifiableMember(item);
                if (editMember != null) {
                    if (Widgets.ButtonImageFitted(constrainButton.ContractedBy(3f, 14f), Textures.EditTex))
                        Find.WindowStack.Add(new Dialog_ItemSpecifier(item, editMember));
                    TooltipHandler.TipRegion(constrainButton, Strings.SpecifyElementsToolTip);
                }

                var quantityFieldRect = itemRect.PopRightPartPixels(UIC.SPACED_HEIGHT * 2f);
                item.quantityStr ??= item.Quantity.ToString();
                // no more prosthetics than a body has parts for
                var maxQuantity = item.IsProsthetic ? ProstheticUtility.MaxInstallable(BodyDefOf.Human, def) : 1E+09f;
                Widgets.TextFieldNumeric(quantityFieldRect.ContractedBy(0, quantityFieldRect.height / 4.0f), ref item.quantity, ref item.quantityStr, 1, maxQuantity);

                TooltipHandler.TipRegion(quantityFieldRect, Strings.EditQuantity);

                var title = item.HasAlternatives ? Strings.OneOfHeading : item.RepresentativeMember.Label;
                var detail = item.HasAlternatives ? "LL_Ranked".TranslateSimple() :
                    item.IsProsthetic ? Strings.StatusInstalled :
                    def.HasComp(typeof(CompQuality)) ? item.Filter.QualityRange.ToString() : "";
                if (prostheticSlots.Conflicting(item)) {
                    LoadoutStyle.Label(itemRect.PopTopPartPixels(26), title);
                    var blocker = prostheticSlots.Conflicts[item];
                    LoadoutStyle.Conflict(itemRect, blocker == null ? Strings.ProstheticNoRoom : Strings.ProstheticConflict(blocker.name));
                } else {
                    if (detail.Length > 0) {
                        var sub = itemRect.PopBottomPartPixels(25);
                        GUIUtility.WithModifiers(() => LoadoutStyle.Label(sub, detail, LoadoutStyle.Detail,
                            TextAnchor.UpperCenter), GameFont.Tiny);
                    }
                    LoadoutStyle.Label(itemRect, title, anchor: TextAnchor.MiddleCenter);
                }
            }

            DraggableItems(viewRect, curTag.requiredItems);

            Widgets.EndScrollView();
        }

        private static bool ShowsMemberRows(Item item) => item.HasAlternatives;

        // the member the item's edit dialog opens on, preferring one made from stuff (stuff is set per member, the
        // dialog can switch between them); null if a group has nothing but hit points to pick
        private static ItemMember SpecifiableMember(Item item) {
            // nothing about a prosthetic changes once it is installed
            if (item.IsProsthetic) return null;
            if (item.Members.Count == 1) return item.Members[0];

            return item.Members.FirstOrDefault(m => m.Def.MadeFromStuff)
                   ?? item.Members.FirstOrDefault(m => m.Def.HasComp(typeof(CompQuality)));
        }

        private static float ItemRowHeight(Item item) {
            return UIC.SPACED_HEIGHT * 2 + (ShowsMemberRows(item) ? item.Members.Count * UIC.SPACED_HEIGHT : 0);
        }

        // one row per alternative, in order of preference, dragged to reorder
        // [ Priority ] [ Icon ] [ Name ] [ Remove ]
        private void DrawMemberRows(Rect rect, Item item) {
            var members = item.members;
            var rowRects = new List<Rect>();
            for (var idx = 0; idx < members.Count; idx++) {
                var member = members[idx];
                var rowRect = rect.PopTopPartPixels(UIC.SPACED_HEIGHT);
                rowRect.xMin += UIC.SMALL_ICON;
                rowRects.Add(rowRect);

                // priority, coloured as the loadout editor colours tags by priority
                var priorityRect = rowRect.PopLeftPartPixels(UIC.SMALL_GAP).ContractedBy(0, 1f);
                Widgets.DrawBoxSolid(priorityRect, Panel_ShowCoverage.GetColorForTagAtIndex(idx));
                if (Mouse.IsOver(rowRect)) {
                    var alpha = Mathf.Sin((Time.time % 2) / 2.0f * Mathf.PI) * 0.3f;
                    GUI.color = new Color(0, 0, 0, 0.7f + alpha);
                    Widgets.DrawTexturePart(priorityRect, new Rect(1 / 4f, 0, 1 / 2f, 1), Textures.DraggableTex);
                    GUI.color = Color.white;
                }
                rowRect.PopLeftPartPixels(GenUI.GapTiny);

                var iconRect = rowRect.PopLeftPartPixels(UIC.SPACED_HEIGHT);
                GUIUtility.DrawItemIcon(iconRect.ContractedBy(2f), item, false, member.Def.DescriptionDetailed, member, badge: false);

                // removing the last-but-one alternative leaves a plain item
                var removeRect = rowRect.PopRightPartPixels(32f);
                TooltipHandler.TipRegion(removeRect, Strings.RemoveAlternative);
                if (Widgets.ButtonImageFitted(removeRect.ContractedBy(5f), TexButton.Delete)) {
                    members.RemoveAt(idx);
                    return;
                }

                var rank = rowRect.PopRightPartPixels(100);
                string caption = idx == 0 ? "LL_First".TranslateSimple() : "LL_Fallback".Translate(idx).ToString();
                GUIUtility.WithModifiers(() => LoadoutStyle.Label(rank, caption, LoadoutStyle.Detail,
                    TextAnchor.MiddleRight), GameFont.Tiny);
                LoadoutStyle.Label(rowRect, member.ListLabel);
                TooltipHandler.TipRegion(rowRect, Strings.ReorderAlternativeDesc);
            }

            DraggableMembers(item, rowRects);
        }

        // as `DraggableItems`, swapping a dragged alternative with its neighbour as the mouse passes them
        private void DraggableMembers(Item item, List<Rect> rowRects) {
            var members = item.members;
            var cEvent = Event.current;

            // also stop if the group shrank under the drag
            if (cEvent.rawType == EventType.MouseUp || (draggingMembersOf == item && draggingMemberIdx >= rowRects.Count)) {
                draggingMembersOf = null;
                draggingMemberIdx = -1;
            }

            if (draggingMembersOf == item) {
                var area = new Rect(rowRects[0].x, rowRects[0].y, rowRects[0].width, rowRects[rowRects.Count - 1].yMax - rowRects[0].y);
                if (Mouse.IsOver(area.ExpandedBy(25f))) {
                    var tRect = rowRects[draggingMemberIdx];
                    var mPos = cEvent.mousePosition;

                    if (!tRect.ExpandedBy(5f).Contains(mPos)) {
                        if (draggingMemberIdx > 0 && mPos.y < tRect.y) {
                            (members[draggingMemberIdx], members[draggingMemberIdx - 1]) = (members[draggingMemberIdx - 1], members[draggingMemberIdx]);
                            draggingMemberIdx -= 1;
                        } else if (draggingMemberIdx < members.Count - 1 && mPos.y > tRect.y) {
                            (members[draggingMemberIdx], members[draggingMemberIdx + 1]) = (members[draggingMemberIdx + 1], members[draggingMemberIdx]);
                            draggingMemberIdx += 1;
                        }

                        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
                    }

                    Widgets.DrawLine(new Vector2(tRect.x, tRect.yMax), new Vector2(tRect.xMax, tRect.yMax), ReorderableWidget.LineColor, 2f);
                    Widgets.DrawHighlight(tRect);
                } else {
                    draggingMembersOf = null;
                    draggingMemberIdx = -1;
                }
            }

            if (cEvent.rawType != EventType.MouseDown) return;

            for (var idx = 0; idx < rowRects.Count; idx++) {
                // the remove button stays clickable
                var grabRect = rowRects[idx];
                grabRect.xMax -= 32f;
                if (!grabRect.Contains(cEvent.mousePosition)) continue;

                draggingMembersOf = item;
                draggingMemberIdx = idx;
                break;
            }
        }

        private void DraggableItems(Rect rect, List<Item> items) {
            if (items.Count < 2 || draggingItemIdx >= items.Count) {
                draggingItems = false;
                draggingItemIdx = -1;
                return;
            }

            // only the item's own row (not its alternatives) starts a drag, the full block is highlighted
            Rect RectForTag(int tIdx, bool full = false)
                => new Rect(rect.x, rect.y + items.Take(tIdx).Sum(ItemRowHeight), rect.width - (full ? 0 : 216f),
                    full ? ItemRowHeight(items[tIdx]) : UIC.SPACED_HEIGHT * 2);

            var cEvent = Event.current;

            if (cEvent.rawType == EventType.MouseUp) {
                draggingItems = false;
                draggingItemIdx = -1;
            }

            if (draggingItems) {
                if (Mouse.IsOver(rect.ExpandedBy(25f))) {
                    var tRect = RectForTag(draggingItemIdx, true);
                    var mPos = cEvent.mousePosition;

                    if (!tRect.ExpandedBy(5f).Contains(mPos)) {
                        if (draggingItemIdx > 0 && mPos.y < tRect.y) {
                            (curTag.requiredItems[draggingItemIdx], curTag.requiredItems[draggingItemIdx - 1]) = (curTag.requiredItems[draggingItemIdx - 1], curTag.requiredItems[draggingItemIdx]);
                            draggingItemIdx -= 1;
                        }
                        else if (draggingItemIdx < items.Count - 1 && mPos.y > tRect.y) {
                            (curTag.requiredItems[draggingItemIdx], curTag.requiredItems[draggingItemIdx + 1]) = (curTag.requiredItems[draggingItemIdx + 1], curTag.requiredItems[draggingItemIdx]);
                            draggingItemIdx += 1;
                        }

                        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
                    }

                    GUI.color = ReorderableWidget.LineColor;
                    Widgets.DrawLine(new Vector2(tRect.x, tRect.yMax), new Vector2(tRect.xMax, tRect.yMax), ReorderableWidget.LineColor, 2f);
                    Widgets.DrawHighlight(tRect);
                    GUI.color = Color.white;
                } else {
                    draggingItems = false;
                    draggingItemIdx = -1;
                }
            }

            if (cEvent.rawType != EventType.MouseDown || !Mouse.IsOver(rect)) {
                return;
            }

            for (var i = 0; i < items.Count; i++) {
                var tRect = RectForTag(i);

                if (!tRect.Contains(cEvent.mousePosition)) continue;

                draggingItemIdx = i;
                draggingItems = true;

                Event.current.Use();

                return;
            }
        }
    }
}
