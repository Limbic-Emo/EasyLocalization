using System;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if LIMBICEMO_LOCALIZATION_TMP
using TMPro;
#endif

namespace LimbicEmo.Localization.Editor
{
    /// <summary>
    /// Generates a ready-to-play, fully editable Demo Scene showcasing TMP_Text and Legacy Text
    /// side by side with language switching, font switching, and formatted arguments.
    /// </summary>
    public static class EasyLocalizationDemoSceneBuilder
    {
        private const string DemoFolder = "Assets/LocalizationDemo";
        private const string SpritesFolder = DemoFolder + "/Sprites";
        private const string FontsFolder = DemoFolder + "/Fonts";
        private const string CsvAssetPath = DemoFolder + "/localizationTable.csv";
        private const string SpriteTableAssetPath = DemoFolder + "/EasyLocalizationSpriteTable.asset";
        private const string ConfigAssetPath = DemoFolder + "/EasyLocalizationConfig.asset";
        private const string SceneAssetPath = DemoFolder + "/EasyLocalizationDemo.unity";

        private const string DefaultCsvContent =
            "key,en,ja,zh-CN\n" +
            "title,EasyLocalization Demo,EasyLocalization ローカライズデモ,EasyLocalization 本地化演示\n" +
            "subtitle,\"Unified TMP & Legacy Text, CSV-driven\",\"TMP・旧Text両対応、CSVベース\",\"同时支持 TMP 与旧版 Text，CSV 驱动\"\n" +
            "col_tmp,TextMeshPro (TMP_Text),TextMeshPro (TMP_Text),TextMeshPro (TMP_Text)\n" +
            "col_legacy,Legacy UI Text (UnityEngine.UI.Text),旧 UI Text (UnityEngine.UI.Text),旧版 UI Text (UnityEngine.UI.Text)\n" +
            "name,Name: Fish,名前：お魚,名称：小鱼\n" +
            "age,Age: 12,年齢：十二,年龄：12\n" +
            "weapon,Weapon: Knife,武器：カタナ,武器：太刀\n" +
            "gender,Gender: Male,性別：男,性别：男\n" +
            "money,Gold: {0} G,所持金：{0} 円,金币：{0} 金币\n" +
            "font_only_hint,Font-only component below:,フォントのみ切替の例：,仅切换字体组件示例：\n";

        [MenuItem("Tools/EasyLocalization/Create Demo Scene", false, 30)]
        public static void CreateDemoScene()
        {
            EnsureFolder(DemoFolder);
            EnsureFolder(SpritesFolder);
            EnsureFolder(FontsFolder);

            // 1. Create or reuse CSV TextAsset
            if (!File.Exists(CsvAssetPath))
            {
                File.WriteAllText(CsvAssetPath, DefaultCsvContent, new System.Text.UTF8Encoding(false));
                AssetDatabase.ImportAsset(CsvAssetPath);
            }
            TextAsset csvAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(CsvAssetPath);

            // 2. Create or reuse demo Sprites & EasyLocalizationSpriteTable
            EnsureFlagSpriteFile("en");
            EnsureFlagSpriteFile("ja");
            EnsureFlagSpriteFile("zh-CN");
            AssetDatabase.Refresh();

            Sprite enFlag = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/flag_en.png");
            Sprite jaFlag = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/flag_ja.png");
            Sprite zhFlag = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/flag_zh-CN.png");

            EasyLocalizationSpriteTable spriteTable = AssetDatabase.LoadAssetAtPath<EasyLocalizationSpriteTable>(SpriteTableAssetPath);
            if (spriteTable == null)
            {
                spriteTable = ScriptableObject.CreateInstance<EasyLocalizationSpriteTable>();
                AssetDatabase.CreateAsset(spriteTable, SpriteTableAssetPath);
            }
            LocalizedSpriteEntry flagEntry = spriteTable.GetOrCreateEntry("demo.flag");
            flagEntry.fallbackSprite = enFlag;
            flagEntry.SetSprite("en", enFlag);
            flagEntry.SetSprite("ja", jaFlag);
            flagEntry.SetSprite("zh-CN", zhFlag);
            EditorUtility.SetDirty(spriteTable);

            // 3. Create or update EasyLocalizationConfig asset
            EasyLocalizationConfig config = AssetDatabase.LoadAssetAtPath<EasyLocalizationConfig>(ConfigAssetPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<EasyLocalizationConfig>();
                AssetDatabase.CreateAsset(config, ConfigAssetPath);
            }

            Font builtinFont = GetBuiltinFont();
            Font jpLegacyFont = FindFontByName("NotoSerifJP") ?? builtinFont;
            Font zhLegacyFont = FindFontByName("ZCOOLXiaoWei") ?? jpLegacyFont;
            Font enLegacyFont = FindFontByName("LiberationSans") ?? builtinFont;

#if LIMBICEMO_LOCALIZATION_TMP
            TMP_FontAsset enTmpFont = FindTmpFontByName("LiberationSans SDF");
            TMP_FontAsset jpTmpFont = FindTmpFontByName("NotoSerifJP")
                ?? (jpLegacyFont != builtinFont ? DynamicTmpFontGenerator.CreateDynamicTmpFontAsset(jpLegacyFont) : null)
                ?? CreateOrLoadDynamicOsTmpFont("Demo_JP_DynamicOS", "Yu Gothic", "Meiryo", "Hiragino Sans", "Microsoft YaHei")
                ?? enTmpFont;
            TMP_FontAsset zhTmpFont = FindTmpFontByName("ZCOOLXiaoWei")
                ?? (zhLegacyFont != builtinFont && zhLegacyFont != jpLegacyFont ? DynamicTmpFontGenerator.CreateDynamicTmpFontAsset(zhLegacyFont) : null)
                ?? CreateOrLoadDynamicOsTmpFont("Demo_ZH_DynamicOS", "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC")
                ?? jpTmpFont;
#endif

            config.csvTables.Clear();
            config.csvTables.Add(csvAsset);
            config.spriteTables.Clear();
            config.spriteTables.Add(spriteTable);
            config.saveLanguagePreference = false;
            config.defaultLanguageIndex = 0;
            config.languages.Clear();
            config.languages.Add(new LanguageEntry
            {
                code = "en",
                displayName = "English",
                systemLanguage = SystemLanguage.English,
#if LIMBICEMO_LOCALIZATION_TMP
                tmpFont = enTmpFont,
#endif
                legacyFont = enLegacyFont
            });
            config.languages.Add(new LanguageEntry
            {
                code = "ja",
                displayName = "日本語",
                systemLanguage = SystemLanguage.Japanese,
#if LIMBICEMO_LOCALIZATION_TMP
                tmpFont = jpTmpFont,
#endif
                legacyFont = jpLegacyFont
            });
            config.languages.Add(new LanguageEntry
            {
                code = "zh-CN",
                displayName = "简体中文",
                systemLanguage = SystemLanguage.ChineseSimplified,
#if LIMBICEMO_LOCALIZATION_TMP
                tmpFont = zhTmpFont,
#endif
                legacyFont = zhLegacyFont
            });

            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            // 4. Create new Scene, then reload created assets so NewScene(Single) cannot unload them
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            AssetDatabase.Refresh();
            config = AssetDatabase.LoadAssetAtPath<EasyLocalizationConfig>(ConfigAssetPath);
            enFlag = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/flag_en.png");
            builtinFont = GetBuiltinFont();

            // EasyLocalizationManager
            GameObject managerGo = new GameObject("EasyLocalizationManager");
            EasyLocalizationManager manager = managerGo.AddComponent<EasyLocalizationManager>();
            SerializedObject managerSo = new SerializedObject(manager);
            managerSo.FindProperty("config").objectReferenceValue = config;
            managerSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);

            // EventSystem
            CreateEventSystem();

            // Canvas
            GameObject canvasGo = new GameObject("DemoCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Background panel
            GameObject bg = CreatePanel("Background", canvasGo.transform, new Color(0.11f, 0.13f, 0.17f, 1f));
            StretchFull(bg.GetComponent<RectTransform>());

            // Main container
            GameObject container = new GameObject("Container", typeof(RectTransform), typeof(VerticalLayoutGroup));
            container.transform.SetParent(bg.transform, false);
            RectTransform containerRt = container.GetComponent<RectTransform>();
            StretchFull(containerRt, 80f, 60f, 80f, 60f);
            VerticalLayoutGroup rootLayout = container.GetComponent<VerticalLayoutGroup>();
            rootLayout.spacing = 24f;
            rootLayout.childAlignment = TextAnchor.UpperCenter;
            rootLayout.childControlWidth = true;
            rootLayout.childControlHeight = true;
            rootLayout.childForceExpandWidth = true;
            rootLayout.childForceExpandHeight = false;

            // Header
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

            CreateLegacyLocalizedRow(header.transform, "Title", "title", 40, FontStyle.Bold, Color.white, builtinFont, TextAnchor.MiddleCenter, 52f);
            CreateLegacyLocalizedRow(header.transform, "Subtitle", "subtitle", 22, FontStyle.Normal, new Color(0.72f, 0.80f, 0.90f, 1f), builtinFont, TextAnchor.MiddleCenter, 34f);

            // Language buttons row
            GameObject buttonBar = new GameObject("LanguageButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            buttonBar.transform.SetParent(header.transform, false);
            LayoutElement btnBarLe = buttonBar.GetComponent<LayoutElement>();
            btnBarLe.minHeight = 54f;
            btnBarLe.preferredHeight = 54f;
            btnBarLe.flexibleHeight = 0f;
            HorizontalLayoutGroup btnLayout = buttonBar.GetComponent<HorizontalLayoutGroup>();
            btnLayout.spacing = 18f;
            btnLayout.childAlignment = TextAnchor.MiddleCenter;
            btnLayout.childControlWidth = true;
            btnLayout.childControlHeight = true;
            btnLayout.childForceExpandWidth = false;
            btnLayout.childForceExpandHeight = true;

            for (int i = 0; i < config.languages.Count; i++)
            {
                CreateLanguageButton(buttonBar.transform, config.languages[i].displayName, i, manager, builtinFont);
            }

            // Localized Image badge bound to "demo.flag"
            GameObject badgeGo = new GameObject("LocalizedBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            badgeGo.transform.SetParent(buttonBar.transform, false);
            LayoutElement badgeLe = badgeGo.GetComponent<LayoutElement>();
            badgeLe.minWidth = 84f;
            badgeLe.preferredWidth = 84f;
            badgeLe.minHeight = 54f;
            badgeLe.preferredHeight = 54f;
            Image badgeImg = badgeGo.GetComponent<Image>();
            badgeImg.sprite = enFlag;
            badgeImg.preserveAspect = true;
            badgeImg.raycastTarget = false;
            EasyLocalizationImage locImg = badgeGo.AddComponent<EasyLocalizationImage>();
            SerializedObject locImgSo = new SerializedObject(locImg);
            locImgSo.FindProperty("key").stringValue = "demo.flag";
            locImgSo.ApplyModifiedPropertiesWithoutUndo();

            // Two columns: Left = TMP, Right = Legacy Text
            GameObject columns = new GameObject("Columns", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            columns.transform.SetParent(container.transform, false);
            LayoutElement columnsLe = columns.GetComponent<LayoutElement>();
            columnsLe.minHeight = 480f;
            columnsLe.flexibleHeight = 1f;
            HorizontalLayoutGroup colLayout = columns.GetComponent<HorizontalLayoutGroup>();
            colLayout.spacing = 36f;
            colLayout.childControlWidth = true;
            colLayout.childControlHeight = true;
            colLayout.childForceExpandWidth = true;
            colLayout.childForceExpandHeight = true;

            // Left Column (TMP)
            GameObject tmpCard = CreateColumnCard("TMP_Column", columns.transform, new Color(0.15f, 0.21f, 0.29f, 1f));
#if LIMBICEMO_LOCALIZATION_TMP
            CreateTmpLocalizedRow(tmpCard.transform, "ColumnTitle", "col_tmp", 30, FontStyles.Bold, new Color(0.45f, 0.82f, 1f, 1f), 46f);
            CreateTmpLocalizedRow(tmpCard.transform, "NameText", "name", 26, FontStyles.Normal, Color.white, 42f);
            CreateTmpLocalizedRow(tmpCard.transform, "AgeText", "age", 26, FontStyles.Normal, Color.white, 42f);
            CreateTmpLocalizedRow(tmpCard.transform, "WeaponText", "weapon", 26, FontStyles.Normal, Color.white, 42f);
            CreateTmpLocalizedRow(tmpCard.transform, "GenderText", "gender", 26, FontStyles.Normal, Color.white, 42f);
            CreateTmpLocalizedRow(tmpCard.transform, "MoneyText", "money", 26, FontStyles.Bold, new Color(1f, 0.86f, 0.42f, 1f), 44f, new[] { "100" });
            CreateTmpLocalizedRow(tmpCard.transform, "FontOnlyHint", "font_only_hint", 20, FontStyles.Italic, new Color(0.7f, 0.76f, 0.84f, 1f), 34f);
            CreateTmpFontOnlyRow(tmpCard.transform, "FontOnlySample", "TMP Dynamic Score: 9999 (Font Only)", 24, new Color(0.65f, 0.95f, 0.72f, 1f), 40f);
#else
            CreateLegacyStaticRow(tmpCard.transform, "NoTmpNote", "TMP not installed in this project.", 24, Color.yellow, builtinFont, 40f);
#endif

            // Right Column (Legacy Text)
            GameObject legacyCard = CreateColumnCard("LegacyText_Column", columns.transform, new Color(0.20f, 0.17f, 0.26f, 1f));
            CreateLegacyLocalizedRow(legacyCard.transform, "ColumnTitle", "col_legacy", 28, FontStyle.Bold, new Color(0.84f, 0.64f, 1f, 1f), builtinFont, TextAnchor.MiddleLeft, 46f);
            CreateLegacyLocalizedRow(legacyCard.transform, "NameText", "name", 26, FontStyle.Normal, Color.white, builtinFont, TextAnchor.MiddleLeft, 42f);
            CreateLegacyLocalizedRow(legacyCard.transform, "AgeText", "age", 26, FontStyle.Normal, Color.white, builtinFont, TextAnchor.MiddleLeft, 42f);
            CreateLegacyLocalizedRow(legacyCard.transform, "WeaponText", "weapon", 26, FontStyle.Normal, Color.white, builtinFont, TextAnchor.MiddleLeft, 42f);
            CreateLegacyLocalizedRow(legacyCard.transform, "GenderText", "gender", 26, FontStyle.Normal, Color.white, builtinFont, TextAnchor.MiddleLeft, 42f);
            CreateLegacyLocalizedRow(legacyCard.transform, "MoneyText", "money", 26, FontStyle.Bold, new Color(1f, 0.86f, 0.42f, 1f), builtinFont, TextAnchor.MiddleLeft, 44f, new[] { "100" });
            CreateLegacyLocalizedRow(legacyCard.transform, "FontOnlyHint", "font_only_hint", 20, FontStyle.Italic, new Color(0.76f, 0.72f, 0.84f, 1f), builtinFont, TextAnchor.MiddleLeft, 34f);
            CreateLegacyFontOnlyRow(legacyCard.transform, "FontOnlySample", "Legacy Dynamic Score: 9999 (Font Only)", 24, new Color(0.65f, 0.95f, 0.72f, 1f), builtinFont, 40f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SceneAssetPath);
            AssetDatabase.Refresh();
            EditorGUIUtility.PingObject(config);
            Debug.Log(
                $"[EasyLocalization] Demo assets generated under '{DemoFolder}':\n" +
                $"- Scene: {SceneAssetPath}\n" +
                $"- Config: {ConfigAssetPath}\n" +
                $"- CSV Table: {CsvAssetPath}\n" +
                $"- Sprite Table: {SpriteTableAssetPath}",
                config);
        }

        private static GameObject CreateColumnCard(string name, Transform parent, Color bgColor)
        {
            GameObject card = CreatePanel(name, parent, bgColor);
            VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 28, 28);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return card;
        }

        private static void CreateLanguageButton(Transform parent, string label, int langIndex, EasyLocalizationManager manager, Font font)
        {
            GameObject btnGo = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, false);
            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.minWidth = 200f;
            le.preferredWidth = 200f;
            le.minHeight = 54f;
            le.preferredHeight = 54f;
            btnGo.GetComponent<Image>().color = new Color(0.22f, 0.56f, 0.96f, 1f);

            Button btn = btnGo.GetComponent<Button>();
            UnityEventTools.AddIntPersistentListener(btn.onClick, manager.SetLanguage, langIndex);

            GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(btnGo.transform, false);
            StretchFull(txtGo.GetComponent<RectTransform>());
            Text txt = txtGo.GetComponent<Text>();
            txt.text = label;
            txt.font = font;
            txt.fontSize = 22;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txtGo.AddComponent<EasyLocalizationFont>();
        }

        private static void CreateLegacyLocalizedRow(
            Transform parent, string name, string key, int fontSize, FontStyle style,
            Color color, Font font, TextAnchor align, float height, string[] defaultArgs = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;

            Text txt = go.GetComponent<Text>();
            txt.text = $"[{key}]";
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;

            AttachLocalizationUIText(go, key, defaultArgs);
        }

        private static void CreateLegacyFontOnlyRow(
            Transform parent, string name, string text, int fontSize, Color color, Font font, float height)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;

            Text txt = go.GetComponent<Text>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleLeft;
            go.AddComponent<EasyLocalizationFont>();
        }

#if LIMBICEMO_LOCALIZATION_TMP
        private static void CreateTmpLocalizedRow(
            Transform parent, string name, string key, float fontSize, FontStyles style,
            Color color, float height, string[] defaultArgs = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = $"[{key}]";
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;

            AttachLocalizationUIText(go, key, defaultArgs);
        }

        private static void CreateTmpFontOnlyRow(
            Transform parent, string name, string text, float fontSize, Color color, float height)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            go.AddComponent<EasyLocalizationFont>();
        }
#else
        private static void CreateLegacyStaticRow(Transform parent, string name, string text, int fontSize, Color color, Font font, float height)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
            Text txt = go.GetComponent<Text>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.color = color;
        }
#endif

        private static void AttachLocalizationUIText(GameObject go, string key, string[] defaultArgs)
        {
            EasyLocalizationUIText loc = go.AddComponent<EasyLocalizationUIText>();
            SerializedObject so = new SerializedObject(loc);
            so.FindProperty("key").stringValue = key;
            if (defaultArgs != null && defaultArgs.Length > 0)
            {
                so.FindProperty("useFormatArgs").boolValue = true;
                SerializedProperty argsProp = so.FindProperty("defaultArgs");
                argsProp.arraySize = defaultArgs.Length;
                for (int i = 0; i < defaultArgs.Length; i++)
                {
                    argsProp.GetArrayElementAtIndex(i).stringValue = defaultArgs[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static void StretchFull(RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void CreateEventSystem()
        {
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

        private static Font GetBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }

        private static Font FindFontByName(string keyword)
        {
            string[] guids = AssetDatabase.FindAssets($"{keyword} t:Font");
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return null;
        }

#if LIMBICEMO_LOCALIZATION_TMP
        private static TMP_FontAsset FindTmpFontByName(string keyword)
        {
            string[] guids = AssetDatabase.FindAssets($"{keyword} t:TMP_FontAsset");
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return null;
        }

        private static TMP_FontAsset CreateOrLoadDynamicOsTmpFont(string assetName, params string[] familyNames)
        {
            string targetPath = $"{FontsFolder}/{assetName}.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(targetPath);
            if (existing != null)
            {
                return existing;
            }

#if UNITY_2023_1_OR_NEWER
            TMP_FontAsset created = null;
            for (int i = 0; i < familyNames.Length; i++)
            {
                created = TMP_FontAsset.CreateFontAsset(familyNames[i], "Regular", 64);
                if (created != null)
                {
                    break;
                }
            }

            if (created == null)
            {
                return null;
            }

            created.name = assetName;
            AssetDatabase.CreateAsset(created, targetPath);

            if (created.atlasTexture != null)
            {
                created.atlasTexture.name = $"{assetName} Atlas";
                AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
            }

            if (created.material != null)
            {
                created.material.name = $"{assetName} Material";
                AssetDatabase.AddObjectToAsset(created.material, created);
            }

            EditorUtility.SetDirty(created);
            AssetDatabase.SaveAssets();
            return created;
#else
            return null;
#endif
        }
#endif

        private static void EnsureFlagSpriteFile(string langCode)
        {
            string assetPath = $"{SpritesFolder}/flag_{langCode}.png";
            if (!File.Exists(assetPath))
            {
                const int w = 96;
                const int h = 60;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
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
                byte[] png = tex.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(tex);
                File.WriteAllBytes(assetPath, png);
                AssetDatabase.ImportAsset(assetPath);
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}

