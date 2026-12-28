#if UNITY_EDITOR
using UnityEditor;

namespace Swordigo.EditorTools
{
    /// <summary>
    /// Automatically imports all extracted Swordigo UI atlas slices as 2D Sprites
    /// so Resources.Load&lt;Sprite&gt;("SwordigoUI/...") loads them cleanly on first import!
    /// </summary>
    [InitializeOnLoad]
    public class SwordigoTextureImporter : AssetPostprocessor
    {
        static SwordigoTextureImporter()
        {
            EditorApplication.delayCall += EnsureAllUiSprites;
        }

        [MenuItem("Swordigo/Reimport UI Sprites")]
        public static void EnsureAllUiSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/SwordigoUI" });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.Sprite)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.alphaIsTransparency = true;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
            }
        }

        private void OnPreprocessTexture()
        {
            if (assetPath.Contains("Resources/SwordigoUI/"))
            {
                var importer = (TextureImporter)assetImporter;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
            }
        }
    }
}
#endif
