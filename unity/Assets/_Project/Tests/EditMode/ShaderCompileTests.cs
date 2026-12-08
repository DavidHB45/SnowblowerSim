using NUnit.Framework;
using SnowSim.Editor;
using SnowSim.Snow;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowSim.Tests.EditMode
{
    public class ShaderCompileTests
    {
        private static Shader FindSnowSurface()
        {
            var shader = Shader.Find(SnowSurfaceMesh.ShaderName);
            Assert.IsNotNull(shader, $"Shader '{SnowSurfaceMesh.ShaderName}' not found");
            return shader;
        }

        [Test]
        public void SnowSurface_IsFound_AndCompilesWithoutErrors()
        {
            var shader = FindSnowSurface();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("No graphics device (-nographics): shader compilation can't be checked here. " +
                              "LOCAL STEP: run the EditMode tests in the Editor (unityMCP run_tests).");
            foreach (var m in ShaderUtil.GetShaderMessages(shader))
                if (m.severity == ShaderCompilerMessageSeverity.Error)
                    Assert.Fail($"{m.message} ({m.file}:{m.line}, {m.platform})");
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "ShaderUtil.ShaderHasError");
            Assert.IsTrue(shader.isSupported, "shader not supported on this device");
        }

        [Test]
        public void SnowSurface_HasTheFourUrpPasses()
        {
            var shader = FindSnowSurface();
            var names = new[] { "UniversalForward", "ShadowCaster", "DepthOnly", "DepthNormals" };
            var found = new bool[names.Length];
            var lightMode = new ShaderTagId("LightMode");
            for (int p = 0; p < shader.passCount; p++)
            {
                string tag = shader.FindPassTagValue(p, lightMode).name;
                // Unity upper-cases built-in pass types (ShadowCaster reads back as "SHADOWCASTER").
                for (int k = 0; k < names.Length; k++)
                    found[k] |= string.Equals(tag, names[k], System.StringComparison.OrdinalIgnoreCase);
            }
            for (int k = 0; k < names.Length; k++) Assert.IsTrue(found[k], $"missing pass {names[k]}");
        }

        [Test]
        public void EverySnowSimShader_IsAlwaysIncluded()
        {
            var shaders = AlwaysIncludedShaders.SnowSimShaders();
            Assert.IsNotEmpty(shaders);
            var included = AlwaysIncludedShaders.Included();
            foreach (var s in shaders)
                Assert.IsTrue(included.Contains(s),
                    $"'{s.name}' is not in Always Included Shaders: player builds would lose it. " +
                    "LOCAL STEP: run SnowSim/Apply Project Settings and commit ProjectSettings/GraphicsSettings.asset.");
        }

        [Test]
        public void Material_IsCreatedFromCode()
        {
            var m = SnowSurfaceMesh.CreateMaterial();
            Assert.IsNotNull(m);
            Assert.AreEqual(SnowSurfaceMesh.ShaderName, m.shader.name);
            Object.DestroyImmediate(m);
        }
    }
}
