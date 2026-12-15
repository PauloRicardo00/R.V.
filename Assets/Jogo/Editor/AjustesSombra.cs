using UnityEditor;

// Liga as sombras das luzes extras (a lanterna) no URP do celular.
[InitializeOnLoad]
public static class AjustesSombra
{
    static AjustesSombra()
    {
        EditorApplication.delayCall += () =>
        {
            foreach (string guid in AssetDatabase.FindAssets("Mobile_RPAsset"))
            {
                string caminho = AssetDatabase.GUIDToAssetPath(guid);
                UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(caminho);
                if (asset == null) continue;
                SerializedObject config = new SerializedObject(asset);
                SerializedProperty ligado = config.FindProperty("m_AdditionalLightShadowsSupported");
                SerializedProperty tamanho = config.FindProperty("m_AdditionalLightsShadowmapResolution");
                if (ligado == null || tamanho == null) continue;
                if (ligado.boolValue && tamanho.intValue == 1024) continue;
                ligado.boolValue = true;
                tamanho.intValue = 1024;
                config.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }
        };
    }
}
