using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SnowSim.Editor.Urp
{
    /// <summary>
    /// LOCAL STEP: run "SnowSim/Apply URP Settings" (or BatchSteps from the command line), then
    /// commit Assets/_Project/Settings/ (+ .meta), any URP global settings asset Unity creates,
    /// and ProjectSettings/GraphicsSettings.asset + QualitySettings.asset.
    /// Creates the project's URP pipeline asset and renderer if missing, makes it the default
    /// pipeline, and assigns it to every quality level.
    /// This assembly compiles only when URP is installed (SNOWSIM_URP from versionDefines).
    /// </summary>
    public static class UrpSettingsApplier
    {
        public const string ParentFolder = "Assets/_Project";
        public const string Folder = ParentFolder + "/Settings";
        public const string PipelinePath = Folder + "/SnowSim_URP.asset";
        public const string RendererPath = Folder + "/SnowSim_URP_Renderer.asset";

        [MenuItem("SnowSim/Apply URP Settings")]
        public static void Apply()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath)
                        ?? CreatePipelineAsset();

            GraphicsSettings.defaultRenderPipeline = asset;
            AssignToQualityLevels(asset);

            AssetDatabase.SaveAssets();
            Debug.Log($"[UrpSettingsApplier] {PipelinePath} is the default pipeline and is set on " +
                      $"all {QualitySettings.names.Length} quality levels.");
        }

        static UniversalRenderPipelineAsset CreatePipelineAsset()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder(ParentFolder, "Settings");

            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, RendererPath);

            var asset = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(asset, PipelinePath);
            return asset;
        }

        static void AssignToQualityLevels(RenderPipelineAsset asset)
        {
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
        }
    }
}
