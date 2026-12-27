# EasyLocalization (`com.limbic-emo.localization`)

A lightweight CSV-based localization UPM package for Unity supporting **TextMeshPro (`TMP_Text`)**, **Legacy uGUI `Text`**, **localized Images / Sprites**, and **localized Audio (`AudioClip`)** with built-in Editor tools.

> 轻量级 Unity CSV 本地化 UPM 插件，统一支持 TextMeshPro、Legacy uGUI Text、本地化图片/Sprite 与音频/语音（AudioClip），内置表格编辑器与一键 Demo 场景生成工具。

## Features

- **Unified TMP + Legacy Text Support**: Attach `EasyLocalizationUIText` or `EasyLocalizationFont` to either `TMP_Text` or `UnityEngine.UI.Text` — automatically detected (compatible with Unity 2021.3+ and Unity 6+). Automatically enables **Best Fit** on Legacy `Text` by default so taller CJK/Japanese fonts are never truncated.
- **Data-Driven Languages**: Configure languages, display names, `SystemLanguage` fallback, `TMP_FontAsset`, and legacy `Font` in an `EasyLocalizationConfig` ScriptableObject without modifying package code.
- **Key-Based Lookup & RFC 4180 CSV**: Supports quoted commas, escaped quotes, multiline cells, UTF-8 BOM, and multiple CSV tables.
- **Formatted Arguments**: Supports `string.Format` placeholders (e.g., `{0}`, `{1}`) via Inspector defaults or `SetArgs(...)` at runtime.
- **Localized Images & Sprites**: Attach `EasyLocalizationImage` to any `Image`, `RawImage`, or `SpriteRenderer`. Supports both centralized `EasyLocalizationSpriteTable` keys (`TableKey` mode) and per-component `Inline` overrides.
- **Localized Audio**: Attach `EasyLocalizationAudio` to any `AudioSource` to swap voice-overs, BGM, or SFX per language via an `EasyLocalizationAudioTable` (`TableKey` mode) or per-component `Inline` variants, with optional continue-playing and playback-position preservation on language switch.
- **Built-in Editor Tooling (`Tools > EasyLocalization`)**:
  - **Text Table Editor**: Edit CSV tables in a matrix view directly inside Unity, highlight missing translations, sync language columns, and save back to `.csv`.
  - **Sprite Table Editor**: Matrix view with thumbnail previews, missing-sprite highlights, and `<key>_<lang>` batch folder import.
  - **Audio Table Editor**: Matrix view of `AudioClip`s per language with missing-clip highlights, in-editor Play/Stop preview, and `<key>_<lang>` batch folder import.
  - **Custom Inspectors**: Key dropdowns, live multi-language previews (including audio playback), and inline quick-register for new CSV keys.
  - **Dynamic TMP Font Generator**: One-click creation of lightweight Dynamic `TMP_FontAsset` assets from `.ttf` / `.otf` fonts.
  - **Demo Scene Builder**: One-click generation of an editable Demo scene with TMP and Legacy Text panels side by side, localized flag sprites, and a localized voice-over demo.

## Installation (Unity Package Manager)

Open **Window > Package Manager**, click **`+`**, and choose one of the following:

### 1. Add package from git URL (Recommended)

- **GitHub (pinned to `v1.1.0`)**:
  ```text
  https://github.com/Limbic-Emo/EasyLocalization.git?path=/EasyLocalization/Packages/com.limbic-emo.localization#v1.1.0
  ```
- **GitHub (latest `main`)**:
  ```text
  https://github.com/Limbic-Emo/EasyLocalization.git?path=/EasyLocalization/Packages/com.limbic-emo.localization
  ```

### 2. Add package from tarball (`.tgz`)

Download `com.limbic-emo.localization-1.1.0.tgz` from [Releases](https://github.com/Limbic-Emo/EasyLocalization/releases), then select **Add package from tarball...** in Unity Package Manager.

### 3. Add package from disk

Clone this repository and select `EasyLocalization/Packages/com.limbic-emo.localization/package.json`.

## Quick Start

1. Create a CSV file (`TextAsset`) with language codes in the header row (or create one from **Tools > EasyLocalization > Text Table Editor**):
   ```csv
   key,en,ja,zh-CN
   title,EasyLocalization Demo,EasyLocalization ローカライズデモ,EasyLocalization 本地化演示
   money,{0} Gold,{0} 円,{0} 金币
   ```
2. Create a config asset: **Right-click in Project > Create > Limbic-Emo > EasyLocalization > Config**.
3. Assign your CSV `TextAsset`(s), `EasyLocalizationSpriteTable`(s), and/or `EasyLocalizationAudioTable`(s), and configure `Languages` (`code`, `displayName`, `tmpFont`, `legacyFont`).
4. Add an `EasyLocalizationManager` to your scene and assign the `EasyLocalizationConfig`.
5. Add `EasyLocalizationUIText` (text + font), `EasyLocalizationFont` (font only), `EasyLocalizationImage` (sprite/texture), or `EasyLocalizationAudio` (`AudioSource` clip) to your UI, 2D, or audio objects.
6. Switch languages via `EasyLocalizationManager.Instance.SetLanguage(index)` (compatible with `Dropdown.onValueChanged`) or `SetLanguage("ja")`.

## Demo Scene

- In Unity, run **Tools > EasyLocalization > Create Demo Scene** to generate a ready-to-play Demo scene.
- Or import the **Basic Demo** sample from the Package Manager window.

## Repository Structure

```text
EasyLocalization/
├── Assets/                                   # Development & demo scenes
└── Packages/
    └── com.limbic-emo.localization/          # UPM package root
        ├── Runtime/                          # Core runtime scripts & asmdef
        ├── Editor/                           # Custom inspectors & editor windows
        ├── Samples~/BasicDemo/               # Importable UPM sample
        ├── package.json
        ├── CHANGELOG.md
        └── README.md
```

## License

See [LICENSE](LICENSE).
