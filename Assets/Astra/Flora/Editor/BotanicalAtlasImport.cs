using UnityEditor;
using UnityEngine;

namespace Astra
{
    // Preserve fine tips and holes in the canopy when Unity generates smaller mips.
    sealed class BotanicalAtlasImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath != "Assets/Astra/Flora/Resources/AstraLeaves.png" &&
                assetPath != "Assets/Astra/Reef/Resources/AstraFronds.png" &&
                assetPath != "Assets/Astra/Flora/Resources/AstraWoodline.png")
                return;

            var texture = (TextureImporter)assetImporter;
            texture.alphaIsTransparency = true;
            texture.mipmapEnabled = true;
            texture.mipMapsPreserveCoverage = true;
            texture.alphaTestReferenceValue = 0.46f;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 2;
        }
    }
}
