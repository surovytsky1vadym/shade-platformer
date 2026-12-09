using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>Level name card shown at the start of a level: fades in, holds, fades out.</summary>
    public class TitleCard : MonoBehaviour
    {
        private CanvasGroup _group;

        public static TitleCard Create(Transform canvas, string title)
        {
            RectTransform root = UiFactory.Stretch("TitleCard", canvas);
            var card = root.gameObject.AddComponent<TitleCard>();
            card._group = root.gameObject.AddComponent<CanvasGroup>();
            card._group.alpha = 0f;
            card._group.blocksRaycasts = false;

            UiFactory.CreateText("Name", root, title, 64, TextAnchor.MiddleCenter, UiFactory.Bone,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -40f), new Vector2(0f, 60f));
            Image line = UiFactory.CreateImage("Line", root, UiFactory.Scarf, false);
            RectTransform lr = line.rectTransform;
            lr.sizeDelta = new Vector2(360f, 4f);
            lr.anchoredPosition = new Vector2(0f, -30f);
            return card;
        }

        public IEnumerator Play(float fadeIn = 0.35f, float hold = 1.4f, float fadeOut = 0.6f)
        {
            for (float t = 0f; t < fadeIn; t += Time.unscaledDeltaTime) { _group.alpha = t / fadeIn; yield return null; }
            _group.alpha = 1f;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; t < fadeOut; t += Time.unscaledDeltaTime) { _group.alpha = 1f - t / fadeOut; yield return null; }
            _group.alpha = 0f;
        }
    }
}
