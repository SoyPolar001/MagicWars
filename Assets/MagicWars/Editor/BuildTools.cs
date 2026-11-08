using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MagicWars.Editor
{
    /// <summary>Genera el ejecutable de Windows en <c>Builds/Windows/MagicWars.exe</c>.</summary>
    public static class BuildTools
    {
        public const string Output = "Builds/Windows/MagicWars.exe";

        [MenuItem("Magic Wars/Exportar ejecutable de Windows")]
        public static void BuildWindows()
        {
            try
            {
                // Materiales como archivos: sin esto, el ejecutable podría quedarse sin shaders.
                var assets = ArenaAssetBuilder.Generate();
                if (!assets.Complete) throw new Exception("Faltan recursos del prototipo.");
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/MagicArena.unity", true) };
                // Ventana redimensionable de 1280x720 (más cómoda para probar distintos tamaños).
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth = 1280;
                PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.resizableWindow = true;
                PlayerSettings.runInBackground = true;
                PlayerSettings.productName = "Magic Wars";
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/MagicArena.unity" },
                    locationPathName = Output,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
                var summary = report.summary;
                Debug.Log($"MAGIC_WARS_BUILD {summary.result}: {summary.outputPath} · {summary.totalSize / (1024f * 1024f):0.0} MB · {summary.totalErrors} errores · {summary.totalWarnings} avisos · {summary.totalTime}");
                if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }
    }
}
