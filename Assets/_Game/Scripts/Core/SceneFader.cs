using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HunterVsDino.Core
{
    /// <summary>
    /// Every scene change crosses a short fade (no hard cuts). Builds its own overlay canvas on first use
    /// and lives across scene loads. Runs on unscaled time, so it works from a paused game.
    /// </summary>
    public class SceneFader : MonoBehaviour
    {
        public const string MenuScene = "Menu";
        public const string GameScene = "Game";

        private const float FadeTime = 0.3f;
        private static SceneFader instance;
        private UnityEngine.UI.Image overlay;
        private bool busy;

        private static SceneFader Instance
        {
            get
            {
                if (instance != null) return instance;
                var go = new GameObject("SceneFader");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SceneFader>();
                var canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 1000;
                var img = new GameObject("Overlay", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>();
                img.transform.SetParent(go.transform, false);
                var rt = img.rectTransform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                img.color = Palette.Shadow.WithAlpha(0f);
                img.raycastTarget = false;
                instance.overlay = img;
                return instance;
            }
        }

        public static void Load(string scene)
        {
            var f = Instance;
            if (!f.busy) f.StartCoroutine(f.FadeAndLoad(scene));
        }

        /// <summary>Fade in from black when a scene starts (call from the scene's first script).</summary>
        public static void FadeIn()
        {
            var f = Instance;
            if (!f.busy) f.StartCoroutine(f.Fade(1f, 0f));
        }

        private IEnumerator FadeAndLoad(string scene)
        {
            busy = true;
            overlay.raycastTarget = true; // swallow clicks during the transition
            yield return Fade(overlay.color.a, 1f);
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            yield return Fade(1f, 0f);
            overlay.raycastTarget = false;
            busy = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / FadeTime)
            {
                overlay.color = Palette.Shadow.WithAlpha(Mathf.Lerp(from, to, Ease.OutCubic(t)));
                yield return null;
            }
            overlay.color = Palette.Shadow.WithAlpha(to);
        }
    }
}
