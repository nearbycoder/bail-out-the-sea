using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Compiles every variant that matters of our own shaders for the browser and for phones without making a build: tools/unity.sh ShaderCheck.Run. A shader that fails there draws nothing at all, and the browser says no word about it.</summary>
public static class ShaderCheck
{
    static readonly string[][] Sets = { new string[0], new[] { "_LITE" }, new[] { "_MAIN_LIGHT_SHADOWS" }, new[] { "_MAIN_LIGHT_SHADOWS", "_LITE" }, new[] { "INSTANCING_ON", "_MAIN_LIGHT_SHADOWS", "_SCREEN_SPACE_OCCLUSION" }, new[] { "INSTANCING_ON", "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT" } };
    public static void Run()
    {
        int bad = 0, good = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }))
        {
            var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g)); if (s == null) continue; var data = ShaderUtil.GetShaderData(s);
            for (int i = 0; i < data.SubshaderCount; i++) for (int p = 0; p < data.GetSubshader(i).PassCount; p++)
            {
                var pass = data.GetSubshader(i).GetPass(p);
                foreach (var (api, target) in new[] { (ShaderCompilerPlatform.GLES3x, BuildTarget.WebGL), (ShaderCompilerPlatform.Vulkan, BuildTarget.Android) }) foreach (var k in Sets) foreach (var stage in new[] { ShaderType.Vertex, ShaderType.Fragment })
                {
                    if (stage == ShaderType.Fragment && api == ShaderCompilerPlatform.GLES3x) continue;   // GLES keeps both halves in the vertex program
                    var r = pass.CompileVariant(stage, k, api, target);
                    if (r.Success) { good++; continue; } bad++;
                    foreach (var m in r.Messages) if (m.severity == ShaderCompilerMessageSeverity.Error) Debug.Log($"TEST shader {s.name} pass {pass.Name} {api} {stage} [{string.Join(" ", k)}]: {m.message} {m.file}:{m.line}");
                }
            }
        }
        Debug.Log($"TEST shaders: {good} programs compiled, {bad} failed"); if (bad > 0) EditorApplication.Exit(5);
    }
}
