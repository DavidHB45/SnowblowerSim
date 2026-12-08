using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SnowSim.Editor
{
    /// <summary>
    /// Every SnowSim shader is created from code with Shader.Find, so player builds only contain it
    /// if it's in Graphics Settings > Always Included Shaders (U0 R11). Run by
    /// "SnowSim/Apply Project Settings" (LOCAL STEP: commit ProjectSettings/GraphicsSettings.asset).
    /// </summary>
    public static class AlwaysIncludedShaders
    {
        public const string ShaderFolder = "Assets/_Project/Shaders";
        const string GraphicsSettingsPath = "ProjectSettings/GraphicsSettings.asset";

        /// <summary>All shaders under Assets/_Project/Shaders.</summary>
        public static List<Shader> SnowSimShaders()
        {
            var list = new List<Shader>();
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { ShaderFolder }))
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
                if (shader != null) list.Add(shader);
            }
            return list;
        }

        /// <summary>Shaders in Always Included Shaders.</summary>
        public static List<Shader> Included()
        {
            var list = new List<Shader>();
            var prop = AlwaysIncludedProperty(out _);
            if (prop == null) return list;
            for (int k = 0; k < prop.arraySize; k++)
                if (prop.GetArrayElementAtIndex(k).objectReferenceValue is Shader s) list.Add(s);
            return list;
        }

        /// <summary>Add any missing SnowSim shader. Returns how many were added.</summary>
        public static int Apply()
        {
            var prop = AlwaysIncludedProperty(out var so);
            if (prop == null)
            {
                Debug.LogError("[AlwaysIncludedShaders] m_AlwaysIncludedShaders not found in GraphicsSettings.asset.");
                return 0;
            }
            var have = Included();
            int added = 0;
            foreach (var shader in SnowSimShaders())
            {
                if (have.Contains(shader)) continue;
                int at = prop.arraySize;
                prop.InsertArrayElementAtIndex(at);
                prop.GetArrayElementAtIndex(at).objectReferenceValue = shader;
                added++;
            }
            if (added > 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[AlwaysIncludedShaders] Added {added} SnowSim shader(s) to Always Included Shaders.");
            return added;
        }

        static SerializedProperty AlwaysIncludedProperty(out SerializedObject so)
        {
            so = null;
            var assets = AssetDatabase.LoadAllAssetsAtPath(GraphicsSettingsPath);
            if (assets == null || assets.Length == 0) return null;
            so = new SerializedObject(assets[0]);
            return so.FindProperty("m_AlwaysIncludedShaders");
        }
    }
}
