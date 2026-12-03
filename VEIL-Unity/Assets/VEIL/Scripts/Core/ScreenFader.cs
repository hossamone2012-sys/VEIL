using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VEIL.Core
{
    /// <summary>Full-screen fade overlay used by SceneFlow and cinematics.</summary>
    public class ScreenFader : MonoBehaviour
    {
        private Image _image;
        private float _duration = 0.6f;

        public static ScreenFader CreateOverlay(Transform parent, float duration)
        {
            var go = new GameObject("ScreenFader", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 3000;
            go.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            go.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);

            var faderGo = new GameObject("Fader", typeof(Image));
            faderGo.transform.SetParent(go.transform, false);
            var image = faderGo.GetComponent<Image>();
            image.color = new Color(0.01f, 0.02f, 0.05f, 0f);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;

            var fader = faderGo.AddComponent<ScreenFader>();
            fader._image = image;
            fader._duration = duration;
            return fader;
        }

        public IEnumerator FadeTo(float alpha)
        {
            float start = _image.color.a;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.01f, _duration);
                var c = _image.color;
                c.a = Mathf.Lerp(start, alpha, t);
                _image.color = c;
                yield return null;
            }
            var final = _image.color;
            final.a = alpha;
            _image.color = final;
        }
    }
}
