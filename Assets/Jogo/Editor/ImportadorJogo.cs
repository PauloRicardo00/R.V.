using UnityEditor;
using UnityEngine;

// Deixa as texturas do hospital e das armas com o visual "pixelado".
public class ImportadorJogo : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (assetPath.Contains("Jogo/Resources/Hospital") || assetPath.Contains("Jogo/Resources/Armas"))
            ((TextureImporter)assetImporter).filterMode = FilterMode.Point;
    }
}
