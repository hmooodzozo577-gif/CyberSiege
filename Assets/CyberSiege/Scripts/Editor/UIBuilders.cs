using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege.EditorTools
{
    /// <summary>Composite UI blocks shared by the scene builder and the prefab builder.</summary>
    public static class UIBuilders
    {
        static UISkin Skin => UIFactory.Skin;
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public static ConfirmDialog ConfirmDialog(Transform parent)
        {
            var container = UIFactory.Rect("ConfirmDialog", parent);
            UIFactory.Fill(container);
            var dialog = container.gameObject.AddComponent<ConfirmDialog>();
            var root = UIFactory.Rect("Root", container);
            UIFactory.Fill(root);
            UIFactory.Dim(root, 0.7f);
            var panel = UIFactory.Panel(root, "Panel", Skin.panel);
            UIFactory.Place(panel.rectTransform, Center, Center, Vector2.zero, new Vector2(600, 290));
            UIFactory.VLayout(panel.gameObject, 12, UIFactory.Pad(30, 26), TextAnchor.MiddleCenter);
            var title = UIFactory.Label(panel.transform, "Title", "confirm.quit_title", 26, UIFactory.TextColor, FontKind.Bold, TextAlign.Center, TextVAlign.Middle, true);
            UIFactory.LE(title, -1, 60);
            var body = UIFactory.Label(panel.transform, "Body", "confirm.quit_body", 18, UIFactory.TextDim, FontKind.Regular, TextAlign.Center, TextVAlign.Top, true);
            UIFactory.LE(body, -1, 72, -1, 1);
            var row = UIFactory.Rect("Buttons", panel.transform);
            UIFactory.HLayout(row.gameObject, 16, null, TextAnchor.MiddleCenter);
            UIFactory.LE(row, -1, 54);
            var cancel = UIFactory.Button(row, "Cancel", "common.cancel", Skin.iconBack, 20, 52, true);
            UIFactory.LE(cancel, 230, 52);
            var confirm = UIFactory.Button(row, "Confirm", "common.confirm", Skin.iconCheck, 20, 52);
            UIFactory.LE(confirm, 230, 52);
            var scope = UIFactory.Modal(root.gameObject, cancel, false);
            dialog.root = root.gameObject;
            dialog.scope = scope;
            dialog.titleLabel = title;
            dialog.bodyLabel = body;
            dialog.confirmButton = confirm;
            dialog.cancelButton = cancel;
            root.gameObject.SetActive(false);
            return dialog;
        }

        /// <summary>Full-screen modal with a title, a long wrapped body and a close button (How to Play, Credits).</summary>
        public static GameObject InfoModal(Transform parent, string name, string titleKey, string bodyKey, Sprite icon, out Button close)
        {
            var root = UIFactory.Rect(name, parent);
            UIFactory.Fill(root);
            UIFactory.Dim(root, 0.82f);
            var panel = UIFactory.Panel(root, "Panel", Skin.panel);
            UIFactory.Place(panel.rectTransform, Center, Center, Vector2.zero, new Vector2(900, 580));
            UIFactory.VLayout(panel.gameObject, 14, UIFactory.Pad(36, 28), TextAnchor.UpperCenter);
            var header = UIFactory.Rect("Header", panel.transform);
            UIFactory.HLayout(header.gameObject, 12, null, TextAnchor.MiddleCenter);
            UIFactory.LE(header, -1, 44);
            var ic = UIFactory.Image(header, "Icon", icon, UIFactory.Cyan);
            UIFactory.LE(ic, 32, 32);
            var title = UIFactory.Label(header, "Title", titleKey, 30, UIFactory.TextColor, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(title, -1, 44);
            var body = UIFactory.Label(panel.transform, "Body", bodyKey, 18, UIFactory.TextColor, FontKind.Regular, TextAlign.Start, TextVAlign.Top, true);
            UIFactory.LE(body, -1, 380, -1, 1);
            var row = UIFactory.Rect("Buttons", panel.transform);
            UIFactory.HLayout(row.gameObject, 0, null, TextAnchor.MiddleCenter);
            UIFactory.LE(row, -1, 54);
            close = UIFactory.Button(row, "Close", "common.close", Skin.iconClose, 20, 52, true);
            UIFactory.LE(close, 240, 52);
            UIFactory.Modal(root.gameObject, close);
            return root.gameObject;
        }

        /// <summary>Icon + label row used by settings; controls are appended by the caller.</summary>
        public static RectTransform SettingRow(Transform parent, Sprite icon, string labelKey)
        {
            var row = UIFactory.Rect("Row_" + labelKey, parent);
            UIFactory.HLayout(row.gameObject, 12, null, TextAnchor.MiddleLeft);
            UIFactory.LE(row, -1, 46);
            var ic = UIFactory.Image(row, "Icon", icon, UIFactory.Cyan);
            UIFactory.LE(ic, 32, 32);
            var label = UIFactory.Label(row, "Label", labelKey, 19, UIFactory.TextColor);
            UIFactory.LE(label, -1, 40, 1);
            return row;
        }

        public static SettingsPanel SettingsPanel(Transform parent)
        {
            var container = UIFactory.Rect("SettingsPanel", parent);
            UIFactory.Fill(container);
            var sp = container.gameObject.AddComponent<SettingsPanel>();
            var root = UIFactory.Rect("Root", container);
            UIFactory.Fill(root);
            UIFactory.Dim(root, 0.55f);
            var panel = UIFactory.Panel(root, "Panel", Skin.panel);
            UIFactory.Place(panel.rectTransform, Center, Center, Vector2.zero, new Vector2(700, 590));
            UIFactory.VLayout(panel.gameObject, 10, new RectOffset(34, 34, 24, 24), TextAnchor.UpperCenter);

            var header = UIFactory.Rect("Header", panel.transform);
            UIFactory.HLayout(header.gameObject, 12, null, TextAnchor.MiddleCenter);
            UIFactory.LE(header, -1, 48);
            var hic = UIFactory.Image(header, "Icon", Skin.iconGear, UIFactory.Cyan);
            UIFactory.LE(hic, 32, 32);
            var title = UIFactory.Label(header, "Title", "settings.title", 30, UIFactory.TextColor, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(title, -1, 46);

            var langRow = SettingRow(panel.transform, Skin.iconLanguage, "settings.language");
            var ar = UIFactory.Button(langRow, "Arabic", "settings.lang_ar", Skin.iconCheck, 18, 44);
            UIFactory.LE(ar, 160, 44);
            var en = UIFactory.Button(langRow, "English", "settings.lang_en", Skin.iconCheck, 18, 44);
            UIFactory.LE(en, 160, 44);

            var musicRow = SettingRow(panel.transform, Skin.iconMusic, "settings.music");
            var music = UIFactory.Slider(musicRow, "MusicSlider", 230);
            var musicValue = UIFactory.Label(musicRow, "Value", null, 17, UIFactory.TextDim, FontKind.Mono, TextAlign.End);
            UIFactory.LE(musicValue, 70, 32);

            var sfxRow = SettingRow(panel.transform, Skin.iconSfx, "settings.sfx");
            var sfx = UIFactory.Slider(sfxRow, "SfxSlider", 230);
            var sfxValue = UIFactory.Label(sfxRow, "Value", null, 17, UIFactory.TextDim, FontKind.Mono, TextAlign.End);
            UIFactory.LE(sfxValue, 70, 32);

            var fsRow = SettingRow(panel.transform, Skin.iconFullscreen, "settings.fullscreen");
            var fs = UIFactory.Toggle(fsRow, "FullscreenToggle");

            var rfRow = SettingRow(panel.transform, Skin.iconFlash, "settings.reduce_flash");
            var rf = UIFactory.Toggle(rfRow, "ReduceFlashingToggle");

            var resetRow = SettingRow(panel.transform, Skin.iconRetry, "settings.progress");
            var reset = UIFactory.Button(resetRow, "ResetButton", "settings.reset", null, 18, 44);
            UIFactory.LE(reset, 250, 44);

            var status = UIFactory.Label(panel.transform, "Status", null, 15, UIFactory.Amber, FontKind.Regular, TextAlign.Center);
            UIFactory.LE(status, -1, 24);

            var backRow = UIFactory.Rect("BackRow", panel.transform);
            UIFactory.HLayout(backRow.gameObject, 0, null, TextAnchor.MiddleCenter);
            UIFactory.LE(backRow, -1, 54);
            var back = UIFactory.Button(backRow, "Back", "common.back", Skin.iconBack, 20, 52, true);
            UIFactory.LE(back, 250, 52);

            var confirm = ConfirmDialog(container);
            var scope = UIFactory.Modal(root.gameObject, music, false);

            sp.root = root.gameObject;
            sp.scope = scope;
            sp.arabicButton = ar;
            sp.englishButton = en;
            sp.arabicMark = ar.transform.Find("Icon").gameObject;
            sp.englishMark = en.transform.Find("Icon").gameObject;
            sp.musicSlider = music;
            sp.sfxSlider = sfx;
            sp.musicValue = musicValue;
            sp.sfxValue = sfxValue;
            sp.fullscreenToggle = fs;
            sp.reduceFlashToggle = rf;
            sp.resetRow = resetRow.gameObject;
            sp.resetButton = reset;
            sp.statusLabel = status;
            sp.backButton = back;
            sp.confirm = confirm;
            root.gameObject.SetActive(false);
            return sp;
        }

        public static StarRow Stars(Transform parent, float size, float spacing)
        {
            var row = UIFactory.Rect("Stars", parent);
            UIFactory.HLayout(row.gameObject, spacing, null, TextAnchor.MiddleCenter);
            UIFactory.LE(row, -1, size);
            var sr = row.gameObject.AddComponent<StarRow>();
            sr.full = Skin.starFull;
            sr.empty = Skin.starEmpty;
            sr.stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var img = UIFactory.Image(row, "Star" + (i + 1), Skin.starEmpty, Color.white);
                UIFactory.LE(img, size, size);
                sr.stars[i] = img;
            }
            return sr;
        }

        public static Image Background(Transform canvas, float dim)
        {
            var bg = UIFactory.Image(canvas, "Background", Skin.menuBackground, Color.white);
            bg.preserveAspect = false;
            UIFactory.Fill(bg.rectTransform);
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var r = Skin.menuBackground != null ? Skin.menuBackground.rect : new Rect(0, 0, 16, 9);
            fitter.aspectRatio = r.width / r.height;
            var shade = UIFactory.Image(canvas, "Shade", Skin.white, new Color(0.043f, 0.071f, 0.133f, dim));
            shade.preserveAspect = false;
            UIFactory.Fill(shade.rectTransform);
            return bg;
        }
    }
}
