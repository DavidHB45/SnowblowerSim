using System;
using System.Threading;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace SnowSim.Editor
{
    /// <summary>
    /// Command-line entry points for LOCAL STEPs, so Claude Code on Dave's machine can run them:
    /// Unity.exe -batchmode -quit -projectPath unity -executeMethod SnowSim.Editor.BatchSteps.Name -logFile -
    /// Each step is its own process: a package change only compiles on the next launch.
    /// Order for P0: AddUrpPackage → P0Setup → SnowSim.Editor.Urp.UrpSettingsApplier.Apply.
    /// A failed step exits Unity with code 1.
    /// </summary>
    public static class BatchSteps
    {
        public const string UrpPackage = "com.unity.render-pipelines.universal";

        // Files the Unity 6 project template drops in that this project does not use.
        static readonly string[] TemplateLeftovers = { "Assets/Resources/BillingMode.json" };

        /// <summary>Adds URP at the version this Editor recommends (no pinned number to go stale).</summary>
        public static void AddUrpPackage() => Run(() =>
        {
            var request = Client.Add(UrpPackage);
            while (!request.IsCompleted) Thread.Sleep(200);
            if (request.Status != StatusCode.Success)
                throw new Exception($"Adding {UrpPackage} failed: {request.Error?.message}");
            Debug.Log($"[BatchSteps] Added {request.Result.name}@{request.Result.version}.");
        });

        /// <summary>P0 LOCAL STEPs: project settings, Boot scene + build settings, Core guard.</summary>
        public static void P0Setup() => Run(() =>
        {
            ProjectSettingsApplier.Apply();
            BuildSettingsApplier.Apply();
            DeleteTemplateLeftovers();
            CoreImportGuard.Run();
        });

        static void DeleteTemplateLeftovers()
        {
            foreach (var path in TemplateLeftovers)
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) == null) continue;
                AssetDatabase.DeleteAsset(path);
                Debug.Log($"[BatchSteps] Deleted template leftover {path}.");
            }

            const string resources = "Assets/Resources";
            if (AssetDatabase.IsValidFolder(resources) &&
                AssetDatabase.FindAssets(string.Empty, new[] { resources }).Length == 0)
                AssetDatabase.DeleteAsset(resources);
        }

        static void Run(Action step)
        {
            try
            {
                step();
                AssetDatabase.SaveAssets();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }
    }
}
