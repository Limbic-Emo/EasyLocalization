using UnityEngine;

namespace LimbicEmo.Localization
{
    /// <summary>
    /// Updates only the font of either a TMP_Text or legacy UnityEngine.UI.Text component
    /// when the active language changes. Useful for dynamic text or Dropdown labels.
    /// </summary>
    [AddComponentMenu("Limbic-Emo/EasyLocalization/EasyLocalization Font")]
    public class EasyLocalizationFont : MonoBehaviour
    {
        [SerializeField] private LocalizedTextTarget textTarget = new LocalizedTextTarget();

        private void Reset()
        {
            textTarget.Bind(this);
        }

        private void Awake()
        {
            textTarget.Bind(this);
            if (!textTarget.IsBound)
            {
                Debug.LogWarning($"[{nameof(EasyLocalizationFont)}] No TMP_Text or UnityEngine.UI.Text found on '{gameObject.name}'.", this);
            }
        }

        private void OnEnable()
        {
            if (EasyLocalizationManager.Instance != null)
            {
                EasyLocalizationManager.Instance.OnLanguageChanged += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (EasyLocalizationManager.Instance != null)
            {
                EasyLocalizationManager.Instance.OnLanguageChanged -= Refresh;
            }
        }

        public void Refresh()
        {
            if (!textTarget.IsBound)
            {
                textTarget.Bind(this);
            }

            textTarget.ApplyFont(EasyLocalizationManager.Instance);
        }
    }
}

