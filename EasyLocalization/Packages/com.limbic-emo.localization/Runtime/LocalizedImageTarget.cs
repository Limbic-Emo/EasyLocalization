using System;
using UnityEngine;
using UnityEngine.UI;

namespace LimbicEmo.Localization
{
    /// <summary>
    /// Wraps a UnityEngine.UI.Image, UnityEngine.UI.RawImage, or UnityEngine.SpriteRenderer
    /// so LocalizationImage can swap visuals uniformly.
    /// </summary>
    [Serializable]
    public class LocalizedImageTarget
    {
        [SerializeField] private Image uiImage;
        [SerializeField] private RawImage uiRawImage;
        [SerializeField] private SpriteRenderer spriteRenderer;

        public bool IsBound => uiImage != null || uiRawImage != null || spriteRenderer != null;

        public void Bind(Component owner)
        {
            if (owner == null)
            {
                return;
            }

            if (uiImage == null)
            {
                uiImage = owner.GetComponent<Image>();
            }

            if (uiRawImage == null)
            {
                uiRawImage = owner.GetComponent<RawImage>();
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = owner.GetComponent<SpriteRenderer>();
            }
        }

        public void SetSprite(Sprite sprite, bool setNativeSize = false)
        {
            if (uiImage != null)
            {
                uiImage.sprite = sprite;
                if (setNativeSize && sprite != null)
                {
                    uiImage.SetNativeSize();
                }
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = sprite;
            }

            if (uiRawImage != null)
            {
                uiRawImage.texture = sprite != null ? sprite.texture : null;
                if (setNativeSize && sprite != null)
                {
                    uiRawImage.SetNativeSize();
                }
            }
        }
    }
}