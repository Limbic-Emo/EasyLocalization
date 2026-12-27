# Changelog

All notable changes to `com.limbic-emo.localization` will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.1.0] - 2026-12-27

### Added
- `EasyLocalizationAudio`: swaps the `AudioClip` on an `AudioSource` when the language changes (`TableKey` / `Inline` modes), with optional continue-playing and keep-playback-position, plus `Play()` / `PlayOneShot()` helpers.
- `EasyLocalizationAudioTable`: ScriptableObject mapping keys to per-language `AudioClip`s (`Create > Limbic-Emo > EasyLocalization > Audio Table`).
- `EasyLocalizationConfig.audioTables` and `EasyLocalizationManager.GetAudioClip` / `TryGetAudioClip` / `AllAudioKeys`.
- **Audio Table Editor** (`Tools > EasyLocalization > Audio Table Editor`): matrix view with missing-clip highlights, in-editor Play/Stop preview, and `<key>_<lang>` batch folder import.
- Custom Inspector for `EasyLocalizationAudio` with key dropdown, per-language clip preview/playback, and inline language sync.
- Demo Scene Builder now adds a localized voice-over panel: a "Play Voice" button driven by `EasyLocalizationAudio` and an `EasyLocalizationAudioTable` (`demo.voice`), with short en / ja / zh-CN clips bundled in `Editor/DemoAssets~`. Existing demo CSVs get the new `voice_*` rows appended automatically.

### Changed
- Legacy `UnityEngine.UI.Text` now gets **Best Fit** enabled automatically by `EasyLocalizationUIText` / `EasyLocalizationFont` (new `Auto Best Fit` + `Best Fit Min Size` options, on by default; the Text's font size becomes the max size, and Text that already has Best Fit enabled is left untouched). This fixes taller-line-height fonts (e.g. Japanese) being truncated and disappearing when Vertical Overflow is `Truncate`. Demo Scene Builder also enables Best Fit on the legacy Text it generates.

## [1.0.0] - 2026-12-27

### Added
- **Core Localization Runtime (`LimbicEmo.Localization`)**:
  - `EasyLocalizationConfig`: ScriptableObject for configuring languages, display names, `SystemLanguage` mapping, `TMP_FontAsset`, legacy `Font`, CSV tables, sprite tables, and `PlayerPrefs` persistence.
  - `EasyLocalizationManager`: Key-based text lookup (`GetText`, `TryGetText`, formatted args), sprite lookup (`GetSprite`, `TryGetSprite`), language switching (`SetLanguage`, `NextLanguage`), and `OnLanguageChanged` event.
  - `CsvParser`: Lightweight RFC 4180 CSV parser supporting quoted commas, escaped quotes, UTF-8 BOM, and CRLF/LF line endings.
  - `EasyLocalizationUIText` & `EasyLocalizationFont`: Unified support for both TextMeshPro (`TMP_Text`) and legacy `UnityEngine.UI.Text` via `LocalizedTextTarget`, with automatic `versionDefines` compatibility for Unity 2021.3+ and Unity 6+.
  - `EasyLocalizationImage` & `EasyLocalizationSpriteTable`: Unified sprite/texture localization for `UI.Image`, `UI.RawImage`, and `SpriteRenderer` supporting both centralized `TableKey` lookup and per-component `Inline` overrides.
- **Editor Tooling (`Tools > EasyLocalization`)**:
  - **Text Table Editor**: Matrix view to edit CSV tables directly inside Unity, highlight missing translations, sync language columns, and save back to `.csv`.
  - **Sprite Table Editor**: Matrix view with thumbnail previews, missing-sprite highlights, and `<key>_<lang>` batch folder import.
  - **Custom Inspectors**: Key dropdowns, live multi-language text/sprite previews, inline quick-register for new CSV keys, and language syncing.
  - **Dynamic TMP Font Generator**: One-click creation of lightweight Dynamic `TMP_FontAsset` files from `.ttf`/`.otf` fonts.
  - **Demo Scene Builder**: One-click generation of an editable Demo scene with Config, CSV table, Sprite table, and automatic DynamicOS CJK font fallback.
- **Samples**:
  - `Basic Demo` sample under `Samples~/BasicDemo` showcasing side-by-side TMP and Legacy Text localization, font switching, dynamic `SetArgs`, and localized image switching.

