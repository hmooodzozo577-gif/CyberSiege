using System;
using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>
    /// Shared settings UI (prefab) used by the Settings scene and by the pause menu.
    /// Language switches apply instantly to every label without touching round state.
    /// The pause copy hides "Reset progress".
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        public GameObject root;
        public ModalScope scope;
        public Button arabicButton;
        public Button englishButton;
        public GameObject arabicMark;
        public GameObject englishMark;
        public Slider musicSlider;
        public Slider sfxSlider;
        public LocalizedLabel musicValue;
        public LocalizedLabel sfxValue;
        public Toggle fullscreenToggle;
        public Toggle reduceFlashToggle;
        public GameObject resetRow;
        public Button resetButton;
        public LocalizedLabel statusLabel;
        public Button backButton;
        public ConfirmDialog confirm;

        /// <summary>Called by Back / Esc. The owner decides where to go.</summary>
        public Action onBack;

        bool syncing;
        bool dirty;
        bool wired;

        public bool IsOpen => root != null && root.activeSelf;

        void Awake() => Wire();

        void Wire()
        {
            if (wired) return;
            wired = true;
            arabicButton.onClick.AddListener(() => ChangeLanguage(Loc.Arabic));
            englishButton.onClick.AddListener(() => ChangeLanguage(Loc.English));
            musicSlider.onValueChanged.AddListener(OnMusic);
            sfxSlider.onValueChanged.AddListener(OnSfx);
            fullscreenToggle.onValueChanged.AddListener(OnFullscreen);
            reduceFlashToggle.onValueChanged.AddListener(OnReduceFlash);
            resetButton.onClick.AddListener(AskReset);
            backButton.onClick.AddListener(Back);
            scope.onCancel = Back;
        }

        void OnEnable() => Loc.LanguageChanged += OnLanguageChanged;

        void OnDisable()
        {
            Loc.LanguageChanged -= OnLanguageChanged;
            SaveIfDirty();
        }

        public void Open(bool allowResetProgress)
        {
            Wire();
            if (resetRow != null) resetRow.SetActive(allowResetProgress);
            statusLabel.SetRaw(string.Empty);
            Sync();
            root.SetActive(true);
            scope.FocusDefault();
        }

        public void Close()
        {
            SaveIfDirty();
            if (confirm != null) confirm.Hide();
            root.SetActive(false);
        }

        void Back()
        {
            SaveIfDirty();
            if (onBack != null) onBack();
            else Close();
        }

        void Sync()
        {
            syncing = true;
            var s = GameSession.Settings;
            musicSlider.value = s.musicVolume;
            sfxSlider.value = s.sfxVolume;
            fullscreenToggle.isOn = s.fullscreen;
            reduceFlashToggle.isOn = s.reduceFlashing;
            syncing = false;
            OnLanguageChanged();
        }

        void OnLanguageChanged()
        {
            bool rtl = Loc.IsRtl;
            arabicMark.SetActive(Loc.Language == Loc.Arabic);
            englishMark.SetActive(Loc.Language == Loc.English);
            var dir = rtl ? Slider.Direction.RightToLeft : Slider.Direction.LeftToRight;
            musicSlider.direction = dir;
            sfxSlider.direction = dir;
            UpdateValues();
        }

        void UpdateValues()
        {
            musicValue.SetRaw(Mathf.RoundToInt(musicSlider.value * 100f) + "%");
            sfxValue.SetRaw(Mathf.RoundToInt(sfxSlider.value * 100f) + "%");
        }

        public void ChangeLanguage(string lang)
        {
            if (Loc.Language == lang) return;
            GameSession.SetLanguage(lang);
        }

        void OnMusic(float v)
        {
            UpdateValues();
            if (syncing) return;
            GameSession.Settings.musicVolume = v;
            dirty = true;
            GameSession.NotifySettingsChanged();
        }

        void OnSfx(float v)
        {
            UpdateValues();
            if (syncing) return;
            GameSession.Settings.sfxVolume = v;
            dirty = true;
            GameSession.NotifySettingsChanged();
            var clips = AudioManager.Clips;
            if (clips != null) AudioManager.PlaySfx(clips.uiMove);
        }

        void OnFullscreen(bool on)
        {
            if (syncing) return;
            GameSession.Settings.fullscreen = on;
            GameSession.SaveSettings();
            GameSession.ApplyDisplay();
        }

        void OnReduceFlash(bool on)
        {
            if (syncing) return;
            GameSession.Settings.reduceFlashing = on;
            GameSession.SaveSettings();
        }

        void AskReset()
        {
            confirm.Show("confirm.reset_title", "confirm.reset_body", () =>
            {
                GameSession.ResetProgress();
                statusLabel.SetKey("settings.reset_done");
            });
        }

        void SaveIfDirty()
        {
            if (!dirty) return;
            dirty = false;
            GameSession.SaveSettings();
        }

        void OnApplicationQuit() => SaveIfDirty();
    }
}
