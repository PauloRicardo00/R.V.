using UnityEditor;

// A nevoa do jogo e ligada pelo codigo, entao e preciso mandar a Unity
// guardar os shaders de nevoa no APK (senao ela some no celular).
[InitializeOnLoad]
public static class AjustesNevoa
{
    static AjustesNevoa()
    {
        EditorApplication.delayCall += () =>
        {
            UnityEngine.Object[] arquivos = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (arquivos.Length == 0) return;
            SerializedObject config = new SerializedObject(arquivos[0]);
            SerializedProperty modo = config.FindProperty("m_FogStripping");
            SerializedProperty exp2 = config.FindProperty("m_FogKeepExp2");
            if (modo == null || exp2 == null) return;
            if (modo.intValue == 1 && exp2.boolValue) return;
            modo.intValue = 1;
            exp2.boolValue = true;
            config.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        };
    }
}
