using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CyberSiege.Tests
{
    /// <summary>
    /// The settings sliders and toggles must answer the mouse (raycast through the real EventSystem) as well as the
    /// keyboard. Regression for sliders/toggles whose graphics were not raycast targets.
    /// </summary>
    public class SettingsInputTests
    {
        string dir;
        SettingsPanel panel;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "CyberSiegeSettingsTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            SaveSystem.DirectoryOverride = dir;
            GameSession.Reload();
            Loc.SetLanguage(Loc.English, true);
            GameSession.Settings.musicVolume = 0.7f;
            GameSession.Settings.fullscreen = false;
            GameSession.Settings.reduceFlashing = false;
            SceneManager.LoadScene(SceneNames.Settings);
            yield return null;
            yield return null;
            panel = Object.FindFirstObjectByType<SettingsPanel>();
            Assert.IsNotNull(panel);
            Canvas.ForceUpdateCanvases();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveSystem.DirectoryOverride = null;
            GameSession.Reload();
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            yield return null;
        }

        static PointerEventData PointerAt(Vector2 screen) =>
            new PointerEventData(EventSystem.current) { position = screen, button = PointerEventData.InputButton.Left, pressPosition = screen };

        /// <summary>The object the mouse would hit at this point, exactly as the input module sees it.</summary>
        static GameObject HitAt(Vector2 screen)
        {
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(PointerAt(screen), results);
            return results.Count > 0 ? results[0].gameObject : null;
        }

        static Vector2 ScreenPoint(RectTransform rt, float u, float v)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners); // overlay canvas: world = screen pixels
            return new Vector2(Mathf.Lerp(corners[0].x, corners[2].x, u), Mathf.Lerp(corners[0].y, corners[2].y, v));
        }

        [Test]
        public void Mouse_ReachesEverySliderAndToggle()
        {
            foreach (var s in new Selectable[] { panel.musicSlider, panel.sfxSlider, panel.fullscreenToggle, panel.reduceFlashToggle })
            {
                var hit = HitAt(ScreenPoint((RectTransform)s.transform, 0.5f, 0.5f));
                Assert.IsNotNull(hit, s.name + ": the mouse hits nothing");
                Assert.AreSame(s, hit.GetComponentInParent<Selectable>(), s.name + " is covered by " + hit.name);
            }
        }

        [Test]
        public void MouseClick_FlipsBothToggles_AndSavesThem()
        {
            foreach (var t in new[] { panel.fullscreenToggle, panel.reduceFlashToggle })
            {
                var p = ScreenPoint((RectTransform)t.transform, 0.5f, 0.5f);
                var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(HitAt(p));
                Assert.AreSame(t.gameObject, target, t.name + " does not receive the click");
                ExecuteEvents.Execute(target, PointerAt(p), ExecuteEvents.pointerClickHandler);
            }
            Assert.IsTrue(GameSession.Settings.fullscreen, "fullscreen toggled by the mouse");
            Assert.IsTrue(GameSession.Settings.reduceFlashing, "reduce flashing toggled by the mouse");
            var saved = SaveSystem.LoadSettings();
            Assert.IsTrue(saved.fullscreen && saved.reduceFlashing, "toggles are saved");
        }

        [Test]
        public void MousePress_OnSliderTrack_SetsTheVolume()
        {
            var rt = (RectTransform)panel.musicSlider.transform;
            var p = ScreenPoint(rt, 0.25f, 0.5f);
            var target = ExecuteEvents.GetEventHandler<IPointerDownHandler>(HitAt(p));
            Assert.AreSame(panel.musicSlider.gameObject, target, "the slider does not receive the press");
            ExecuteEvents.Execute(target, PointerAt(p), ExecuteEvents.pointerDownHandler);
            Assert.AreEqual(0.25f, GameSession.Settings.musicVolume, 0.08f, "pressing a quarter along the track sets ~25%");
        }

        [Test]
        public void KeyboardSubmit_FlipsAToggle()
        {
            EventSystem.current.SetSelectedGameObject(panel.reduceFlashToggle.gameObject);
            ExecuteEvents.Execute(panel.reduceFlashToggle.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            Assert.IsTrue(GameSession.Settings.reduceFlashing);
            ExecuteEvents.Execute(panel.reduceFlashToggle.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            Assert.IsFalse(GameSession.Settings.reduceFlashing);
        }
    }
}
