#if LIMBICEMO_LOCALIZATION_TMP
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace LimbicEmo.Localization.Editor
{
    /// <summary>
    /// Creates lightweight Dynamic TMP_FontAsset files (only a few KB on disk) from any selected .ttf/.otf Font asset.
    /// </summary>
    public static class DynamicTmpFontGenerator
    {
        [MenuItem("Tools/EasyLocalization/Create Dynamic TMP Font from Selected Font", false, 20)]
        public static void CreateFromSelection()
        {
            Object[] selection = Selection.objects;
            int createdCount = 0;

            for (int i = 0; i < selection.Length; i++)
            {
                if (selection[i] is Font sourceFont)
                {
                    if (CreateDynamicTmpFontAsset(sourceFont) != null)
                    {
                        createdCount++;
                    }
                }
            }

            if (createdCount == 0)
            {
                EditorUtility.DisplayDialog(
                    "Limbic-Emo Localization",
                    "Please select one or more .ttf / .otf Font assets in the Project window first.",
                    "OK");
            }
        }

        [MenuItem("Tools/EasyLocalization/Create Dynamic TMP Font from Selected Font", true)]
        private static bool ValidateCreateFromSelection()
        {
            Object[] selection = Selection.objects;
            for (int i = 0; i < selection.Length; i++)
            {
                if (selection[i] is Font)
                {
                    return true;
                }
            }
            return false;
        }

        public static TMP_FontAsset CreateDynamicTmpFontAsset(Font sourceFont)
        {
            if (sourceFont == null)
            {
                return null;
            }

            string sourcePath = AssetDatabase.GetAssetPath(sourceFont);
            if (string.IsNullOrEmpty(sourcePath))
            {
                return null;
            }

            string dir = Path.GetDirectoryName(sourcePath)?.Replace("\\", "/") ?? "Assets";
            string baseName = Path.GetFileNameWithoutExtension(sourcePath);
            string targetPath = AssetDatabase.GenerateUniqueAssetPath($"{dir}/{baseName} Dynamic SDF.asset");

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 64,
                atlasPadding: 6,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 1024,
                atlasHeight: 1024,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);

            if (fontAsset == null)
            {
                Debug.LogError($"[Limbic-Emo Localization] Failed to create Dynamic TMP_FontAsset from '{sourcePath}'.");
                return null;
            }

            fontAsset.name = $"{baseName} Dynamic SDF";
            AssetDatabase.CreateAsset(fontAsset, targetPath);

            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = $"{fontAsset.name} Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = $"{fontAsset.name} Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(targetPath);

            Debug.Log($"[Limbic-Emo Localization] Created lightweight Dynamic TMP font: '{targetPath}'.", fontAsset);
            return fontAsset;
        }
    }
}
#endif

