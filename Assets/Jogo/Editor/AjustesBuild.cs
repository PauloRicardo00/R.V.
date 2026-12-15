using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Faz o APK ser gerado gastando menos memoria (PC com 8 GB de RAM).
public static class AjustesBuild
{
    [InitializeOnLoadMethod]
    static void Aplicar()
    {
        NamedBuildTarget android = NamedBuildTarget.Android;
        PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Debug);
        PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetAdditionalIl2CppArgs("--jobs=2");
        Debug.Log("Ajustes de build para pouca memoria aplicados.");
    }
}
