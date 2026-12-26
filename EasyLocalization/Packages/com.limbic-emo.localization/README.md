# EasyLocalization (`com.limbic-emo.localization`)

A lightweight CSV-based localization package for Unity by **Limbic-Emo** that supports **TextMeshPro (`TMP_Text`)**, **Legacy uGUI `Text`**, and **localized Images / Sprites** with a single unified workflow.

## Features

- **Unified TMP + Legacy Text Support**: Attach `EasyLocalizationUIText` or `EasyLocalizationFont` to either `TMP_Text` or `UnityEngine.UI.Text` — automatically detected.
- **Data-Driven Languages**: Configure languages, display names, `TMP_FontAsset`, and legacy `Font` in an `EasyLocalizationConfig` ScriptableObject without modifying package code.
- **Key-Based Lookup & RFC 4180 CSV**: Supports quoted commas, multiline cells, and multiple CSV tables.
- **Formatted Arguments**: Supports `string.Format` placeholders (e.g., `{0}`, `{1}`) via Inspector defaults or `SetArgs(...)` at runtime.
- **Localized Images & Sprites**: Attach `EasyLocalizationImage` to any `Image`, `RawImage`, or `SpriteRenderer`. Supports both centralized `EasyLocalizationSpriteTable` keys (`TableKey` mode) and per-component `Inline` overrides.
- **Editor Tooling (`Tools > EasyLocalization`)**:
  - **Text Table Editor**: Edit CSV tables in a matrix view directly inside Unity, highlight missing translations, sync language columns, and save back to `.csv`.
  - **Sprite Table Editor**: Matrix view with thumbnail previews, missing-sprite highlights, and `<key>_<lang>` batch folder import.
  - **Inspector Productivity**: Key dropdowns, live multi-language previews, inline quick-register for new text keys, Dynamic TMP font generator, and a one-click Demo Scene generator.

## Installation in a New Project

In Unity, open **Window > Package Manager**, click **`+`**:

- **From Disk**: Choose **Add package from disk...** and select `package.json`.
- **From Git URL**: Choose **Add package from git URL...** and enter your repository URL (e.g. `https://github.com/Limbic-Emo/EasyLocalization.git?path=/Packages/com.limbic-emo.localization`).

## Quick Start

1. Create a CSV file (`TextAsset`) with language codes in the header row (or create one from **Tools > EasyLocalization > Text Table Editor**):
   ```csv
   key,en,ja,zh-CN
   title,EasyLocalization Demo,EasyLocalization ローカライズデモ,EasyLocalization 本地化演示
   money,{0} Gold,{0} 円,{0} 金币
   ```
2. Create a config asset: **Right-click in Project > Create > Limbic-Emo > EasyLocalization > Config**.
3. Assign your CSV `TextAsset`(s) / `EasyLocalizationSpriteTable`(s) and configure `Languages` (`code`, `displayName`, `tmpFont`, `legacyFont`).
4. Add an `EasyLocalizationManager` to your scene and assign the `EasyLocalizationConfig`.
5. Add `EasyLocalizationUIText` (text + font), `EasyLocalizationFont` (font only), or `EasyLocalizationImage` (sprite/texture) to your UI or 2D objects.
6. Switch languages via `EasyLocalizationManager.Instance.SetLanguage(index)` (compatible with `Dropdown.onValueChanged`) or `SetLanguage("ja")`.

## Demo Scene

- Open **Tools > EasyLocalization > Create Demo Scene** in Unity to generate an editable Demo scene with both TMP and Legacy Text panels side by side.
- Or import the **Basic Demo** sample from Package Manager.
