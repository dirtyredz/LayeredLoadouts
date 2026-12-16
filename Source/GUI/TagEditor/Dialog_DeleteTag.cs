using System;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {
    internal sealed class Dialog_DeleteTag : Window {
        private readonly Tag tag;
        private readonly Action deleted;
        public override Vector2 InitialSize => new(510, 268);

        public Dialog_DeleteTag(Tag tag, Action deleted) {
            this.tag = tag;
            this.deleted = deleted;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
        }

        public override void DoWindowContents(Rect rect) {
            LoadoutStyle.Heading(ref rect, Strings.DeleteTag, true);
            var preview = rect.PopTopPartPixels(44);
            Widgets.DrawLightHighlight(preview);
            var label = preview.PopLeftPartPixels(150).ContractedBy(4);
            Widgets.DrawBoxSolid(label.PopLeftPartPixels(4), Panel_ShowCoverage.GetColorForTag(tag));
            LoadoutStyle.Label(label.ContractedBy(6, 0), tag.name);
            foreach (var item in tag.requiredItems) {
                if (preview.width < 40) break;
                GUIUtility.DrawItemIcon(preview.PopLeftPartPixels(40).ContractedBy(3), item);
            }
            LoadoutStyle.Heading(ref rect, Strings.DeleteTag + " " + tag.name + "?");
            LoadoutStyle.Label(rect.PopTopPartPixels(40), "LL_DeleteShared".TranslateSimple(), LoadoutStyle.Detail);
            var buttons = rect.PopBottomPartPixels(34);
            if (LoadoutStyle.Button(buttons.PopLeftPartPixels(110), "LL_Cancel".TranslateSimple(), false)) Close();
            if (LoadoutStyle.Button(buttons.PopRightPartPixels(130), Strings.DeleteTag)) {
                LoadoutManager.RemoveTag(tag);
                deleted();
                Close();
            }
        }
    }
}
