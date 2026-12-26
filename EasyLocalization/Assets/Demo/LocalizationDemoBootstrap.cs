using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LimbicEmo.Localization;
#if LIMBICEMO_LOCALIZATION_TMP
using TMPro;
using UnityEngine.TextCore.LowLevel;
#endif

namespace LimbicEmo.Localization.Samples
{
    /// <summary>
    /// Drop this component on any GameObject in an empty scene and press Play
    /// to launch an interactive side-by-side TMP_Text & Legacy Text localization demo.
    /// </summary>
    public class LocalizationDemoBootstrap : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private TextAsset csvTable;

        [Header("Optional Fonts (Dynamic TMP fonts are auto-created from Legacy Fonts if TMP fields are empty)")]
#if LIMBICEMO_LOCALIZATION_TMP
        [SerializeField] private TMP_FontAsset englishTmpFont;
        [SerializeField] private TMP_FontAsset japaneseTmpFont;
        [SerializeField] private TMP_FontAsset chineseTmpFont;
#endif
        [SerializeField] private Font englishLegacyFont;
        [SerializeField] private Font japaneseLegacyFont;
        [SerializeField] private Font chineseLegacyFont;

        private int _gold = 100;
        private readonly List<EasyLocalizationUIText> _goldLabels = new List<EasyLocalizationUIText>();
        private readonly List<Image> _languageButtonImages = new List<Image>();

        private static readonly Color ActiveLangColor = new Color(0.22f, 0.56f, 0.96f, 1f);
        private static readonly Color InactiveLangColor = new Color(0.24f, 0.28f, 0.36f, 1f);

        private const string FallbackCsv =
            "key,en,ja,zh-CN\n" +
            "title,Limbic-Emo Localization Demo,Limbic-Emo ローカライズデモ,Limbic-Emo 本地化演示\n" +
            "subtitle,\"Unified TMP & Legacy Text, CSV-driven\",\"TMP・旧Text両対応、CSVベース\",\"同时支持 TMP 与旧版 Text，CSV 驱动\"\n" +
            "col_tmp,TextMeshPro (TMP_Text),TextMeshPro (TMP_Text),TextMeshPro (TMP_Text)\n" +
            "col_legacy,Legacy UI Text (UnityEngine.UI.Text),旧 UI Text (UnityEngine.UI.Text),旧版 UI Text (UnityEngine.UI.Text)\n" +
            "name,Name: Fish,名前：お魚,名称：小鱼\n" +
            "age,Age: 12,年齢：十二,年龄：12\n" +
            "weapon,Weapon: Knife,武器：カタナ,武器：太刀\n" +
            "gender,Gender: Male,性別：男,性别：男\n" +
            "money,Gold: {0} G,所持金：{0} 円,金币：{0} 金币\n" +
            "font_only_hint,Font-only component below:,フォントのみ切替の例：,仅切换字体组件示例：\n";

        private void Awake()
        {
            EasyLocalizationConfig config = CreateRuntimeConfig();
            EasyLocalizationManager manager = EasyLocalizationManager.Instance;
            if (manager == null)
            {
                GameObject mgrGo = new GameObject("EasyLocalizationManager");
                manager = mgrGo.AddComponent<EasyLocalizationManager>();
            }
            manager.Initialize(config);

            EnsureEventSystem();
            BuildDemoUI(manager, config);

            manager.OnLanguageChanged += UpdateLanguageButtonHighlight;
            UpdateLanguageButtonHighlight();
            Canvas.ForceUpdateCanvases();
        }

        private void OnDestroy()
        {
            if (EasyLocalizationManager.Instance != null)
            {
                EasyLocalizationManager.Instance.OnLanguageChanged -= UpdateLanguageButtonHighlight;
            }
        }

        private EasyLocalizationConfig CreateRuntimeConfig()
        {
            EasyLocalizationConfig config = ScriptableObject.CreateInstance<EasyLocalizationConfig>();
            TextAsset table = csvTable != null ? csvTable : new TextAsset(FallbackCsv);

            Font fallbackFont = GetBuiltinFont();
            Font enLegacy = englishLegacyFont != null ? englishLegacyFont : fallbackFont;
            Font jaLegacy = japaneseLegacyFont != null ? japaneseLegacyFont : fallbackFont;
            Font zhLegacy = chineseLegacyFont != null ? chineseLegacyFont : jaLegacy;

#if LIMBICEMO_LOCALIZATION_TMP
            TMP_FontAsset enTmp = englishTmpFont != null
                ? englishTmpFont
                : CreateDynamicTmpFont(englishLegacyFont);
            TMP_FontAsset jaTmp = japaneseTmpFont != null
                ? japaneseTmpFont
                : CreateDynamicTmpFont(japaneseLegacyFont)
                  ?? CreateOsDynamicTmpFont("Yu Gothic", "Meiryo", "Hiragino Sans", "Noto Sans CJK JP")
                  ?? enTmp;
            TMP_FontAsset zhTmp = chineseTmpFont != null
                ? chineseTmpFont
                : CreateDynamicTmpFont(chineseLegacyFont)
                  ?? CreateOsDynamicTmpFont("Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC")
                  ?? jaTmp;
#endif

            config.csvTables = new List<TextAsset> { table };
            config.spriteTables = new List<EasyLocalizationSpriteTable> { CreateRuntimeSpriteTable() };
            config.saveLanguagePreference = false;
            config.defaultLanguageIndex = 0;
            config.languages = new List<LanguageEntry>
            {
                new LanguageEntry
                {
                    code = "en",
                    displayName = "English",
                    systemLanguage = SystemLanguage.English,
#if LIMBICEMO_LOCALIZATION_TMP
                    tmpFont = enTmp,
#endif
                    legacyFont = enLegacy
                },
                new LanguageEntry
                {
                    code = "ja",
                    displayName = "日本語",
                    systemLanguage = SystemLanguage.Japanese,
#if LIMBICEMO_LOCALIZATION_TMP
                    tmpFont = jaTmp,
#endif
                    legacyFont = jaLegacy
                },
                new LanguageEntry
                {
                    code = "zh-CN",
                    displayName = "简体中文",
                    systemLanguage = SystemLanguage.ChineseSimplified,
#if LIMBICEMO_LOCALIZATION_TMP
                    tmpFont = zhTmp,
#endif
                    legacyFont = zhLegacy
                }
            };

            return config;
        }

        private void BuildDemoUI(EasyLocalizationManager manager, EasyLocalizationConfig config)
        {
            Font fallbackFont = GetBuiltinFont();

            GameObject canvasGo = new GameObject("DemoCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Full-screen dark background
            GameObject bg = CreatePanel("Background", canvasGo.transform, new Color(0.09f, 0.11f, 0.15f, 1f));
            StretchFull(bg.GetComponent<RectTransform>());

            // Root vertical layout
            GameObject container = new GameObject("Container", typeof(RectTransform), typeof(VerticalLayoutGroup));
            container.transform.SetParent(bg.transform, false);
            StretchFull(container.GetComponent<RectTransform>(), 72f, 48f, 72f, 48f);
            VerticalLayoutGroup rootLayout = container.GetComponent<VerticalLayoutGroup>();
            rootLayout.spacing = 24f;
            rootLayout.childAlignment = TextAnchor.UpperCenter;
            rootLayout.childControlWidth = true;
            rootLayout.childControlHeight = true;
            rootLayout.childForceExpandWidth = true;
            rootLayout.childForceExpandHeight = false;

            // === 1. Header Card ===
            GameObject header = CreatePanel("Header", container.transform, new Color(0.14f, 0.17f, 0.23f, 1f));
            LayoutElement headerLe = header.AddComponent<LayoutElement>();
            headerLe.minHeight = 200f;
            headerLe.preferredHeight = 210f;
            headerLe.flexibleHeight = 0f;

            VerticalLayoutGroup headerLayout = header.AddComponent<VerticalLayoutGroup>();
            headerLayout.padding = new RectOffset(32, 32, 22, 22);
            headerLayout.spacing = 12f;
            headerLayout.childAlignment = TextAnchor.MiddleCenter;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = true;
            headerLayout.childForceExpandHeight = false;

            CreateLegacyLocalizedRow(header.transform, "Title", "title", 40, FontStyle.Bold, Color.white, fallbackFont, TextAnchor.MiddleCenter, 52f);
            CreateLegacyLocalizedRow(header.transform, "Subtitle", "subtitle", 22, FontStyle.Normal, new Color(0.72f, 0.80f, 0.90f, 1f), fallbackFont, TextAnchor.MiddleCenter, 34f);

            // Language switch buttons
            GameObject btnBar = new GameObject("LanguageButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            btnBar.transform.SetParent(header.transform, false);
            LayoutElement btnBarLe = btnBar.GetComponent<LayoutElement>();
            btnBarLe.minHeight = 54f;
            btnBarLe.preferredHeight = 54f;
            btnBarLe.flexibleHeight = 0f;

            HorizontalLayoutGroup btnLayout = btnBar.GetComponent<HorizontalLayoutGroup>();
            btnLayout.spacing = 18f;
            btnLayout.childAlignment = TextAnchor.MiddleCenter;
            btnLayout.childControlWidth = true;
            btnLayout.childControlHeight = true;
            btnLayout.childForceExpandWidth = false;
            btnLayout.childForceExpandHeight = true;

            _languageButtonImages.Clear();
            for (int i = 0; i < config.languages.Count; i++)
            {
                int langIndex = i;
                Image btnImg = CreateActionButton(
                    btnBar.transform,
                    config.languages[i].displayName,
                    InactiveLangColor,
                    200f,
                    54f,
                    fallbackFont,
                    () => manager.SetLanguage(langIndex));
                _languageButtonImages.Add(btnImg);
            }

            // Localized Image badge (switches sprite automatically with language)
            GameObject badgeGo = new GameObject("LocalizedBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            badgeGo.transform.SetParent(btnBar.transform, false);
            LayoutElement badgeLe = badgeGo.GetComponent<LayoutElement>();
            badgeLe.minWidth = 84f;
            badgeLe.preferredWidth = 84f;
            badgeLe.minHeight = 54f;
            badgeLe.preferredHeight = 54f;
            Image badgeImg = badgeGo.GetComponent<Image>();
            badgeImg.preserveAspect = true;
            badgeImg.raycastTarget = false;
            EasyLocalizationImage locImg = badgeGo.AddComponent<EasyLocalizationImage>();
            locImg.SetKey("demo.flag");

            // === 2. Side-by-Side Comparison Columns (fills remaining height) ===
            GameObject columns = new GameObject("Columns", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            columns.transform.SetParent(container.transform, false);
            LayoutElement columnsLe = columns.GetComponent<LayoutElement>();
            columnsLe.minHeight = 460f;
            columnsLe.flexibleHeight = 1f;

            HorizontalLayoutGroup colLayout = columns.GetComponent<HorizontalLayoutGroup>();
            colLayout.spacing = 32f;
            colLayout.childAlignment = TextAnchor.UpperCenter;
            colLayout.childControlWidth = true;
            colLayout.childControlHeight = true;
            colLayout.childForceExpandWidth = true;
            colLayout.childForceExpandHeight = true;

            // Left Column: TMP_Text
            GameObject tmpCard = CreateColumnCard("TMP_Column", columns.transform, new Color(0.13f, 0.19f, 0.27f, 1f));
#if LIMBICEMO_LOCALIZATION_TMP
            CreateTmpLocalizedRow(tmpCard.transform, "ColumnTitle", "col_tmp", 30, FontStyles.Bold, new Color(0.45f, 0.82f, 1f, 1f), 46f);
            CreateDivider(tmpCard.transform, new Color(0.45f, 0.82f, 1f, 0.25f));
            CreateTmpLocalizedRow(tmpCard.transform, "Name", "name", 26, FontStyles.Normal, Color.white, 42f);
            CreateTmpLocalizedRow(tmpCard.transform, "Age", "age", 26, FontStyles.Normal, Color.white, 42f);
            CreateTmpLocalizedRow(tmpCard.transform, "Weapon", "weapon", 26, FontStyles.Normal, Color.white, 42f);
            CreateTmpLocalizedRow(tmpCard.transform, "Gender", "gender", 26, FontStyles.Normal, Color.white, 42f);
            _goldLabels.Add(CreateTmpLocalizedRow(tmpCard.transform, "Money", "money", 28, FontStyles.Bold, new Color(1f, 0.86f, 0.42f, 1f), 46f, _gold));
            CreateDivider(tmpCard.transform, new Color(1f, 1f, 1f, 0.12f));
            CreateTmpLocalizedRow(tmpCard.transform, "FontOnlyHint", "font_only_hint", 20, FontStyles.Italic, new Color(0.70f, 0.77f, 0.86f, 1f), 32f);
            CreateTmpFontOnlyRow(tmpCard.transform, "FontOnlySample", "TMP Dynamic Score: 9999 (Font Only)", 24, new Color(0.58f, 0.94f, 0.68f, 1f), 40f);
#endif

            // Right Column: Legacy Text
            GameObject legacyCard = CreateColumnCard("LegacyText_Column", columns.transform, new Color(0.19f, 0.15f, 0.25f, 1f));
            CreateLegacyLocalizedRow(legacyCard.transform, "ColumnTitle", "col_legacy", 28, FontStyle.Bold, new Color(0.84f, 0.64f, 1f, 1f), fallbackFont, TextAnchor.MiddleLeft, 46f);
            CreateDivider(legacyCard.transform, new Color(0.84f, 0.64f, 1f, 0.25f));
            CreateLegacyLocalizedRow(legacyCard.transform, "Name", "name", 26, FontStyle.Normal, Color.white, fallbackFont, TextAnchor.MiddleLeft, 42f);
            CreateLegacyLocalizedRow(legacyCard.transform, "Age", "age", 26, FontStyle.Normal, Color.white, fallbackFont, TextAnchor.MiddleLeft, 42f);
            CreateLegacyLocalizedRow(legacyCard.transform, "Weapon", "weapon", 26, FontStyle.Normal, Color.white, fallbackFont, TextAnchor.MiddleLeft, 42f);
            CreateLegacyLocalizedRow(legacyCard.transform, "Gender", "gender", 26, FontStyle.Normal, Color.white, fallbackFont, TextAnchor.MiddleLeft, 42f);
            _goldLabels.Add(CreateLegacyLocalizedRow(legacyCard.transform, "Money", "money", 28, FontStyle.Bold, new Color(1f, 0.86f, 0.42f, 1f), fallbackFont, TextAnchor.MiddleLeft, 46f, _gold));
            CreateDivider(legacyCard.transform, new Color(1f, 1f, 1f, 0.12f));
            CreateLegacyLocalizedRow(legacyCard.transform, "FontOnlyHint", "font_only_hint", 20, FontStyle.Italic, new Color(0.76f, 0.72f, 0.84f, 1f), fallbackFont, TextAnchor.MiddleLeft, 32f);
            CreateLegacyFontOnlyRow(legacyCard.transform, "FontOnlySample", "Legacy Dynamic Score: 9999 (Font Only)", 24, new Color(0.58f, 0.94f, 0.68f, 1f), fallbackFont, 40f);

            // === 3. Footer Action Bar ===
            GameObject footer = CreatePanel("Footer", container.transform, new Color(0.14f, 0.17f, 0.23f, 1f));
            LayoutElement footerLe = footer.AddComponent<LayoutElement>();
            footerLe.minHeight = 92f;
            footerLe.preferredHeight = 92f;
            footerLe.flexibleHeight = 0f;

            HorizontalLayoutGroup footerLayout = footer.AddComponent<HorizontalLayoutGroup>();
            footerLayout.padding = new RectOffset(32, 32, 18, 18);
            footerLayout.spacing = 24f;
            footerLayout.childAlignment = TextAnchor.MiddleCenter;
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = false;
            footerLayout.childForceExpandHeight = true;

            CreateActionButton(footer.transform, "-10 Gold (SetArgs)", new Color(0.76f, 0.29f, 0.34f, 1f), 270f, 56f, fallbackFont, () => UpdateGold(-10));
            CreateActionButton(footer.transform, "+10 Gold (SetArgs)", new Color(0.20f, 0.64f, 0.44f, 1f), 270f, 56f, fallbackFont, () => UpdateGold(10));
            CreateActionButton(footer.transform, "Next Language", new Color(0.35f, 0.40f, 0.50f, 1f), 230f, 56f, fallbackFont, () => manager.NextLanguage());
        }

        private void UpdateLanguageButtonHighlight()
        {
            if (EasyLocalizationManager.Instance == null)
            {
                return;
            }

            int current = EasyLocalizationManager.Instance.CurrentLanguageIndex;
            for (int i = 0; i < _languageButtonImages.Count; i++)
            {
                if (_languageButtonImages[i] != null)
                {
                    _languageButtonImages[i].color = i == current ? ActiveLangColor : InactiveLangColor;
                }
            }
        }

        private void UpdateGold(int delta)
        {
            _gold = Mathf.Max(0, _gold + delta);
            for (int i = 0; i < _goldLabels.Count; i++)
            {
                if (_goldLabels[i] != null)
                {
                    _goldLabels[i].SetArgs(_gold);
                }
            }
        }

        private static GameObject CreateColumnCard(string name, Transform parent, Color bgColor)
        {
            GameObject card = CreatePanel(name, parent, bgColor);
            VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 28, 28);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return card;
        }

        private static void CreateDivider(Transform parent, Color color)
        {
            GameObject line = CreatePanel("Divider", parent, color);
            LayoutElement le = line.AddComponent<LayoutElement>();
            le.minHeight = 2f;
            le.preferredHeight = 2f;
            le.flexibleHeight = 0f;
            line.GetComponent<Image>().raycastTarget = false;
        }

        private static Image CreateActionButton(Transform parent, string label, Color color, float width, float height, Font font, Action onClick)
        {
            GameObject btnGo = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, false);

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.minHeight = height;
            le.preferredHeight = height;

            Image img = btnGo.GetComponent<Image>();
            img.color = color;

            Button btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(btnGo.transform, false);
            StretchFull(txtGo.GetComponent<RectTransform>(), 12f, 4f, 12f, 4f);
            Text txt = txtGo.GetComponent<Text>();
            txt.text = label;
            txt.font = font;
            txt.fontSize = 22;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            txtGo.AddComponent<EasyLocalizationFont>();

            return img;
        }

        private static EasyLocalizationUIText CreateLegacyLocalizedRow(
            Transform parent, string name, string key, int fontSize, FontStyle style,
            Color color, Font font, TextAnchor align, float height, params object[] args)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;

            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;

            EasyLocalizationUIText loc = go.AddComponent<EasyLocalizationUIText>();
            if (args != null && args.Length > 0)
            {
                loc.SetKey(key);
                loc.SetArgs(args);
            }
            else
            {
                loc.SetKey(key);
            }
            return loc;
        }

        private static void CreateLegacyFontOnlyRow(Transform parent, string name, string text, int fontSize, Color color, Font font, float height)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;

            Text txt = go.GetComponent<Text>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.raycastTarget = false;
            go.AddComponent<EasyLocalizationFont>();
        }

#if LIMBICEMO_LOCALIZATION_TMP
        private static EasyLocalizationUIText CreateTmpLocalizedRow(
            Transform parent, string name, string key, float fontSize, FontStyles style,
            Color color, float height, params object[] args)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;

            EasyLocalizationUIText loc = go.AddComponent<EasyLocalizationUIText>();
            if (args != null && args.Length > 0)
            {
                loc.SetKey(key);
                loc.SetArgs(args);
            }
            else
            {
                loc.SetKey(key);
            }
            return loc;
        }

        private static void CreateTmpFontOnlyRow(Transform parent, string name, string text, float fontSize, Color color, float height)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
            go.AddComponent<EasyLocalizationFont>();
        }
#endif

        private static EasyLocalizationSpriteTable CreateRuntimeSpriteTable()
        {
            EasyLocalizationSpriteTable table = ScriptableObject.CreateInstance<EasyLocalizationSpriteTable>();
            LocalizedSpriteEntry entry = table.GetOrCreateEntry("demo.flag");
            Sprite enSprite = CreateFlagSprite("en");
            entry.fallbackSprite = enSprite;
            entry.SetSprite("en", enSprite);
            entry.SetSprite("ja", CreateFlagSprite("ja"));
            entry.SetSprite("zh-CN", CreateFlagSprite("zh-CN"));
            return table;
        }

        private static Sprite CreateFlagSprite(string langCode)
        {
            const int w = 96;
            const int h = 60;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[w * h];
            if (langCode == "ja")
            {
                Color bg = new Color(0.96f, 0.96f, 0.97f, 1f);
                Color sun = new Color(0.78f, 0.14f, 0.21f, 1f);
                float cx = w * 0.5f;
                float cy = h * 0.5f;
                float r2 = 16f * 16f;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float dx = x - cx;
                        float dy = y - cy;
                        pixels[y * w + x] = (dx * dx + dy * dy <= r2) ? sun : bg;
                    }
                }
            }
            else if (langCode == "zh-CN")
            {
                Color red = new Color(0.84f, 0.16f, 0.16f, 1f);
                Color gold = new Color(0.99f, 0.84f, 0.20f, 1f);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        bool inEmblem = (x >= 12 && x <= 28 && y >= h - 28 && y <= h - 12);
                        pixels[y * w + x] = inEmblem ? gold : red;
                    }
                }
            }
            else
            {
                Color navy = new Color(0.11f, 0.24f, 0.55f, 1f);
                Color white = new Color(0.96f, 0.96f, 0.97f, 1f);
                Color crimson = new Color(0.80f, 0.16f, 0.22f, 1f);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        bool inRedCross = Mathf.Abs(x - w * 0.5f) < 6f || Mathf.Abs(y - h * 0.5f) < 6f;
                        bool inWhiteCross = Mathf.Abs(x - w * 0.5f) < 10f || Mathf.Abs(y - h * 0.5f) < 10f;
                        pixels[y * w + x] = inRedCross ? crimson : (inWhiteCross ? white : navy);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static void StretchFull(RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static Font GetBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }

#if LIMBICEMO_LOCALIZATION_TMP
        private static TMP_FontAsset CreateDynamicTmpFont(Font sourceFont)
        {
            if (sourceFont == null)
            {
                return null;
            }

            try
            {
                return TMP_FontAsset.CreateFontAsset(
                    sourceFont, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, true);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static TMP_FontAsset CreateOsDynamicTmpFont(params string[] fontNames)
        {
#if UNITY_2023_1_OR_NEWER
            // 1. Official TMP DynamicOS lookup by system font family name
            for (int i = 0; i < fontNames.Length; i++)
            {
                TMP_FontAsset osAsset = TMP_FontAsset.CreateFontAsset(fontNames[i], "Regular", 64);
                if (osAsset != null)
                {
                    return osAsset;
                }
            }

            // 2. Fallback: match OS font file paths directly (e.g. msyh.ttc, simhei.ttf, yugothm.ttc)
            string[] osPaths = Font.GetPathsToOSFonts();
            if (osPaths != null)
            {
                string[] fileHints = { "msyh", "simhei", "simsun", "pingfang", "notosanscjk", "yugoth", "meiryo" };
                for (int h = 0; h < fileHints.Length; h++)
                {
                    for (int p = 0; p < osPaths.Length; p++)
                    {
                        if (osPaths[p] != null &&
                            osPaths[p].IndexOf(fileHints[h], StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            TMP_FontAsset fileAsset = TMP_FontAsset.CreateFontAsset(
                                osPaths[p], 0, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024);
                            if (fileAsset != null)
                            {
                                return fileAsset;
                            }
                        }
                    }
                }
            }
#else
            try
            {
                Font osFont = Font.CreateDynamicFontFromOSFont(fontNames, 48);
                if (osFont != null)
                {
                    return TMP_FontAsset.CreateFontAsset(osFont);
                }
            }
            catch (Exception)
            {
            }
#endif
            return null;
        }
#endif

        private static void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            if (FindFirstObjectByType<EventSystem>() != null) return;
#else
            if (FindObjectOfType<EventSystem>() != null) return;
#endif
            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem));
            Type inputSystemModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModule != null)
            {
                esGo.AddComponent(inputSystemModule);
            }
            else
            {
                esGo.AddComponent<StandaloneInputModule>();
            }
        }
    }
}
