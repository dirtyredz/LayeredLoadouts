using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    public partial class MainTabWindow_LoadoutOverview : MainTabWindow {
        private const float CHIP_HEIGHT = 24f;
        private const float CHIP_GAP = 4f;
        private const float CHIP_PADDING = 6f;
        private const float STRIP_WIDTH = 5f;
        private const float REMOVE_WIDTH = 16f;
        // the colour of the overlay on conflicting prosthetics, see `GUIUtility.ProstheticConflictOverlay`
        private static readonly Color WarningColour = new Color(.75f, 0.2f, 0.0f, .35f);

        private static string ChipLabel(LoadoutElement element) {
            if (element.State == null) return element.Tag.name;
            return $"{element.Tag.name} {$"({element.StateName})".Colorize(Color.gray)}";
        }

        private static float ChipWidth(LoadoutElement element, float maxWidth) {
            var labelWidth = element.Tag.name.GetWidthCached();
            if (element.State != null) {
                labelWidth += $" ({element.StateName})".GetWidthCached();
            }

            return Mathf.Min(maxWidth, STRIP_WIDTH + CHIP_PADDING * 2 + labelWidth + REMOVE_WIDTH);
        }

        // positions of a row's tags, wrapping onto more lines once they run out of room, and lastly of the button to
        // add another tag, relative to the top left of the row's tags
        private static List<Rect> LayoutChips(List<LoadoutElement> elements, float width, out float height) {
            var rects = new List<Rect>(elements.Count + 1);
            var x = 0f;
            var line = 0;

            void Place(float chipWidth) {
                if (x > 0 && x + chipWidth > width) {
                    x = 0;
                    line++;
                }

                var y = line * UIC.SPACED_HEIGHT + (UIC.SPACED_HEIGHT - CHIP_HEIGHT) / 2f;
                rects.Add(new Rect(x, y, chipWidth, CHIP_HEIGHT));
                x += chipWidth + CHIP_GAP;
            }

            foreach (var element in elements) {
                Place(ChipWidth(element, width));
            }
            Place(CHIP_HEIGHT);

            height = (line + 1) * UIC.SPACED_HEIGHT;
            return rects;
        }

        private static void DrawChipBody(Rect rect, Tag tag, string label, float alpha) {
            LoadoutStyle.TagChip(rect, tag, label, alpha, REMOVE_WIDTH);
        }

        private void DrawChip(Rect rect, Pawn pawn, LoadoutElement element, bool active, string warning) {
            var tag = element.Tag;
            var hovered = Mouse.IsOver(rect);

            // inactive tags, given the state shown, are faded, as is a tag being moved
            var beingMoved = Dragging && drag.element == element && !Event.current.control;
            DrawChipBody(rect, tag, ChipLabel(element), beingMoved ? 0.25f : active ? 1f : 0.5f);

            if (warning != null) {
                Widgets.DrawBoxSolid(rect, WarningColour);
                if (!hovered) LoadoutStyle.Label(rect.RightPartPixels(REMOVE_WIDTH), "▲", LoadoutStyle.Alert);
            }

            if (Dragging) return;

            if (hovered) {
                Widgets.DrawHighlight(rect);
                DrawGrabHandle(rect.LeftPartPixels(STRIP_WIDTH));

                var removeRect = rect.RightPartPixels(REMOVE_WIDTH).MiddlePartPixels(REMOVE_WIDTH);
                if (Widgets.ButtonImage(removeRect.ContractedBy(2f), TexButton.CloseXSmall)) {
                    RemoveTag(pawn, element);
                    return;
                }
                TooltipHandler.TipRegion(removeRect, Strings.OverviewRemoveTag(pawn));
                if (Mouse.IsOver(removeRect)) return;

                if (Event.current.type == EventType.MouseDown && Event.current.button == 1) {
                    Event.current.Use();
                    Find.WindowStack.Add(new FloatMenu(ChipOptions(pawn, element, warning).ToList()));
                } else if (Event.current.type == EventType.MouseDown && Event.current.button == 0) {
                    StartDrag(pawn, element);
                }
            }

            TooltipHandler.TipRegion(rect, () => ChipTooltip(element, active, warning), tag.GetHashCode());
        }

        // the pulsing handle the loadout editor shows on its tags, hinting they can be dragged
        private static void DrawGrabHandle(Rect rect) {
            var center = rect.center;
            var handleRect = new Rect(center.x - UIC.SMALL_GAP / 2f, center.y - CHIP_HEIGHT / 2f, UIC.SMALL_GAP, CHIP_HEIGHT);
            var colour = Color.black;
            colour.a = 0.7f + Mathf.Sin((Time.time % 2) / 2.0f * Mathf.PI) * 0.3f;
            GUI.color = colour;
            Widgets.DrawTexturePart(handleRect, new Rect(1 / 4f, 0, 1 / 2f, 1), Textures.DraggableTex);
            GUI.color = Color.white;
        }

        private IEnumerable<FloatMenuOption> ChipOptions(Pawn pawn, LoadoutElement element, string warning) {
            if (warning != null) yield return new FloatMenuOption(("▲ " + warning).Colorize(LoadoutStyle.Alert), null);
            yield return new FloatMenuOption(Strings.OverviewChangeState, () => Find.WindowStack.Add(new Dialog_SetTagLoadoutState(element)));
            yield return new FloatMenuOption(Strings.OverviewEditTag(element.Tag.name), () => Find.WindowStack.Add(new Dialog_TagEditor(element.Tag)));
            yield return new FloatMenuOption(Strings.OverviewRemoveTag(pawn), () => RemoveTag(pawn, element));

            var others = ActedOn(pawn).Count(p => p.GetComp<LoadoutComponent>().Loadout.AllTags.Contains(element.Tag));
            if (others > 1) {
                yield return new FloatMenuOption(Strings.OverviewRemoveFromSelected(others), () => RemoveTag(pawn, element, true));
            }
        }

        // removes the tag from `pawn`, and also from the other selected pawns if `fromSelected`
        private void RemoveTag(Pawn pawn, LoadoutElement element, bool fromSelected = false) {
            foreach (var other in fromSelected ? ActedOn(pawn) : new[] { pawn }) {
                var component = other.GetComp<LoadoutComponent>();
                var elem = other == pawn ? element : component.Loadout.elements.FirstOrDefault(e => e.Tag == element.Tag);
                if (elem != null) {
                    component.RemoveTag(elem);
                }
            }
        }

        private static string ChipTooltip(LoadoutElement element, bool active, string warning) {
            var tip = element.Tag.name.Colorize(ColoredText.TipSectionTitleColor);
            if (element.State != null) {
                tip += $"\n{Strings.OverviewActiveWhen(element.StateName)}";
            }
            if (!active) {
                tip += $"\n{Strings.OverviewInactive.Colorize(ColorLibrary.RedReadable)}";
            }
            if (warning != null) {
                tip += $"\n\n{warning.Colorize(ColorLibrary.RedReadable)}";
            }

            var items = element.Tag.requiredItems.Select(item => $"  - {item.Label} x{item.Quantity}");
            return tip + "\n\n" + string.Join("\n", items) + "\n\n" + Strings.OverviewChipHint.Colorize(Color.gray);
        }

    }
}
