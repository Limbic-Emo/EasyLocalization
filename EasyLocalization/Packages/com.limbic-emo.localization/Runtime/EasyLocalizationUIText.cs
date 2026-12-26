using UnityEngine;

namespace LimbicEmo.Localization
{
    /// <summary>
    /// Localizes both the text content and font of either a TMP_Text or legacy UnityEngine.UI.Text component.
    /// </summary>
    [AddComponentMenu("Limbic-Emo/EasyLocalization/EasyLocalization UI Text")]
    public class EasyLocalizationUIText : MonoBehaviour
    {
        [SerializeField] private LocalizedTextTarget textTarget = new LocalizedTextTarget();
        [Tooltip("Key in the first column of the localization CSV table.")]
        [SerializeField] private string key = string.Empty;

        [Header("Format Arguments (Optional)")]
        [SerializeField] private bool useFormatArgs = false;
        [Tooltip("Default arguments for string.Format placeholders like {0}, {1}.")]
        [SerializeField] private string[] defaultArgs;

        private object[] _runtimeArgs;

        public string Key => key;

        private void Reset()
        {
            textTarget.Bind(this);
        }

        private void Awake()
        {
            textTarget.Bind(this);
            if (!textTarget.IsBound)
            {
                Debug.LogWarning($"[{nameof(EasyLocalizationUIText)}] No TMP_Text or UnityEngine.UI.Text found on '{gameObject.name}'.", this);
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

        /// <summary>
        /// Changes the localization key at runtime and immediately updates the UI text.
        /// </summary>
        public void SetKey(string newKey)
        {
            key = newKey;
            Refresh();
        }

        /// <summary>
        /// Sets runtime format arguments (e.g. SetArgs(100) for "{0} Gold") and immediately refreshes.
        /// </summary>
        public void SetArgs(params object[] args)
        {
            useFormatArgs = args != null && args.Length > 0;
            _runtimeArgs = args;
            Refresh();
        }

        /// <summary>
        /// Updates the target's font and localized text from the active EasyLocalizationManager.
        /// </summary>
        public void Refresh()
        {
            EasyLocalizationManager manager = EasyLocalizationManager.Instance;
            if (manager == null)
            {
                return;
            }

            if (!textTarget.IsBound)
            {
                textTarget.Bind(this);
            }

            textTarget.ApplyFont(manager);

            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            if (useFormatArgs)
            {
                object[] args = _runtimeArgs ?? (object[])defaultArgs;
                textTarget.SetText(manager.GetText(key, args));
            }
            else
            {
                textTarget.SetText(manager.GetText(key));
            }
        }
    }
}

