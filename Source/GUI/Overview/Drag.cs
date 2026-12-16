using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace LayeredLoadouts {

    public partial class MainTabWindow_LoadoutOverview : MainTabWindow {
        // how far the mouse moves before a press on a tag starts dragging it
        private const float DRAG_THRESHOLD = 5f;
        // how close to the top or bottom of the table a dragged tag scrolls it, and how fast
        private const float SCROLL_MARGIN = 30f;
        private const float SCROLL_SPEED = 600f;
        // a tag being dragged from a pawn's tags
        private class TagDrag {
            public Pawn fromPawn;
            public LoadoutElement element;
            public Vector2 start;
            public bool started;
        }

        private TagDrag drag = null;
        // where the dragged tag would be dropped, found while drawing the rows
        private Pawn dropPawn = null;
        private int dropIndex = -1;
        private Vector2 mousePosition;

        private bool Dragging => drag is { started: true };

        public override void OnCancelKeyPressed() {
            if (drag != null) {
                Event.current.Use();
                EndDrag();
                return;
            }

            base.OnCancelKeyPressed();
        }

        public override void PostClose() {
            base.PostClose();
            EndDrag();
        }

        private void StartDrag(Pawn fromPawn, LoadoutElement element) {
            drag = new TagDrag { fromPawn = fromPawn, element = element, start = mousePosition };
            Event.current.Use();
        }

        private void UpdateDrag() {
            dropPawn = null;
            dropIndex = -1;
            if (drag == null || drag.started || (mousePosition - drag.start).magnitude < DRAG_THRESHOLD) return;

            drag.started = true;
            GUIUtility.SetDragCursor();
            SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        }

        // drops the tag once the mouse is let go, even outside of the window
        private void FinishDrag() {
            if (drag == null) return;
            if (Event.current.rawType != EventType.MouseUp && Input.GetMouseButton(0)) return;

            if (Dragging) {
                Drop();
            }
            EndDrag();
        }

        private void EndDrag() {
            if (Dragging) {
                GUIUtility.ResetCursor();
            }
            drag = null;
        }

        private void Drop() {
            if (dropPawn == null) return;

            var copy = Event.current.control;
            // moving a tag within a pawn's tags, to change its priority
            if (drag.fromPawn == dropPawn) {
                if (copy) return;

                var elements = dropPawn.GetComp<LoadoutComponent>().Loadout.elements;
                var from = elements.IndexOf(drag.element);
                var to = dropIndex > from ? dropIndex - 1 : dropIndex;
                if (from == to) return;

                elements.RemoveAt(from);
                elements.Insert(to, drag.element);
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                return;
            }

            var added = false;
            foreach (var pawn in ActedOn(dropPawn).Where(p => p != drag.fromPawn)) {
                if (!CanDropOn(pawn)) continue;

                var element = new LoadoutElement(drag.element.Tag, drag.element.State, drag.element.ActiveCondition);
                pawn.GetComp<LoadoutComponent>().InsertElement(element, dropIndex);
                added = true;
            }

            if (!added) {
                Messages.Message(Strings.OverviewAlreadyHas(dropPawn, drag.element.Tag.name), MessageTypeDefOf.RejectInput, false);
                return;
            }

            // dragging moves a tag, unless it's copied with ctrl held
            if (!copy) {
                drag.fromPawn.GetComp<LoadoutComponent>().RemoveTag(drag.element);
            }
            SoundDefOf.Tick_High.PlayOneShotOnCamera();
        }

        private bool CanDropOn(Pawn pawn) {
            return pawn == drag.fromPawn || !pawn.GetComp<LoadoutComponent>().Loadout.AllTags.Contains(drag.element.Tag);
        }

        // where the dragged tag would go in the row's tags, and the line showing it
        private void FindDropTarget(Rect rowRect, Rect chipsRect, Pawn pawn, List<Rect> chips) {
            dropPawn = pawn;
            var mouse = Event.current.mousePosition;
            var mouseLine = Mathf.FloorToInt((mouse.y - rowRect.y) / UIC.SPACED_HEIGHT);

            // the last rect is the button to add a tag, dropping by it puts the tag last
            dropIndex = chips.Count - 1;
            for (int i = 0; i < chips.Count - 1; i++) {
                var chipLine = Mathf.FloorToInt(chips[i].y / UIC.SPACED_HEIGHT);
                if (chipLine > mouseLine || (chipLine == mouseLine && mouse.x < chipsRect.x + chips[i].center.x)) {
                    dropIndex = i;
                    break;
                }
            }

            if (!CanDropOn(pawn)) {
                Widgets.DrawBoxSolid(rowRect, new Color(0.6f, 0.1f, 0.1f, 0.15f));
                return;
            }

            Widgets.DrawHighlight(rowRect);
            var at = chips[dropIndex];
            var x = chipsRect.x + at.x - CHIP_GAP / 2f;
            var y = chipsRect.y + at.y;
            Widgets.DrawLine(new Vector2(x, y), new Vector2(x, y + at.height), LoadoutStyle.Alert, 2f);
            Widgets.DrawBoxSolid(new Rect(rowRect.x, rowRect.yMax - 2, rowRect.width, 2), LoadoutStyle.Alert);
        }

        // the dragged tag, following the mouse
        private void DrawDragged() {
            var rect = new Rect(mousePosition.x + 8f, mousePosition.y - CHIP_HEIGHT / 2f, ChipWidth(drag.element, 300f), CHIP_HEIGHT);

            var copy = Event.current.control;
            var targets = dropPawn == null || dropPawn == drag.fromPawn ? 0 :
                ActedOn(dropPawn).Count(p => p != drag.fromPawn && CanDropOn(p));
            var hint = targets > 0 ? (copy ? "LL_DragCopy" : "LL_DragMove").Translate(targets).ToString()
                : "LL_DragHint".TranslateSimple();
            var panel = new Rect(rect.x, rect.y - 4, Mathf.Max(rect.width, hint.GetWidthCached() + 12), 56);
            panel.x = Mathf.Clamp(panel.x, 0, Mathf.Max(0, windowRect.width - panel.width - 2 * Margin));
            panel.y = Mathf.Clamp(panel.y, 0, Mathf.Max(0, windowRect.height - panel.height - 2 * Margin));
            Widgets.DrawBoxSolidWithOutline(panel, LoadoutStyle.Panel, LoadoutStyle.Edge);
            panel = panel.ContractedBy(4);
            var chip = panel.PopTopPartPixels(CHIP_HEIGHT);
            DrawChipBody(chip, drag.element.Tag, ChipLabel(drag.element), 1f);
            DrawGrabHandle(chip.LeftPartPixels(STRIP_WIDTH));
            if (copy) Widgets.DrawTextureFitted(chip.RightPartPixels(REMOVE_WIDTH).ContractedBy(2f), TexButton.Plus, 1f);
            LoadoutStyle.Label(panel, hint, LoadoutStyle.Detail);
        }

    }
}
