using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MEHR.Foundation.Editor
{
    /// <summary>Creates the URP pipeline asset and makes it the project's render pipeline.</summary>
    public static class UrpConfiguration
    {
        public const string RendererAssetPath = "Assets/MEHR/Settings/MEHR_UniversalRenderer.asset";
        public const string PipelineAssetPath = "Assets/MEHR/Settings/MEHR_URP_Pipeline.asset";

        public static StepResult Apply()
        {
            Type assetType = ReflectionUtil.FindType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
            if (assetType == null)
            {
                return new StepResult("URP pipeline asset", Status.Blocked,
                    "UniversalRenderPipelineAsset not found: com.unity.render-pipelines.universal is not resolved in this project.");
            }

            Type rendererDataType = ReflectionUtil.FindType("UnityEngine.Rendering.Universal.UniversalRendererData");
            Directory.CreateDirectory("Assets/MEHR/Settings");

            UnityEngine.Object rendererData = null;
            if (rendererDataType != null)
            {
                rendererData = AssetDatabase.LoadAssetAtPath(RendererAssetPath, rendererDataType);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance(rendererDataType);
                    AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
                }
            }

            RenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath(PipelineAssetPath, assetType) as RenderPipelineAsset;
            string creationPath = "existing asset";

            if (pipeline == null)
            {
                MethodInfo factory = null;
                MethodInfo[] methods = assetType.GetMethods(BindingFlags.Public | BindingFlags.Static);
                for (int i = 0; i < methods.Length; i++)
                {
                    if (methods[i].Name == "Create" && methods[i].GetParameters().Length == 1)
                    {
                        factory = methods[i];
                        break;
                    }
                }

                if (factory != null)
                {
                    try
                    {
                        pipeline = factory.Invoke(null, new object[] { rendererData }) as RenderPipelineAsset;
                        creationPath = "UniversalRenderPipelineAsset.Create";
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning("[MEHR] URP Create() failed: " + exception.Message);
                    }
                }

                if (pipeline == null)
                {
                    pipeline = ScriptableObject.CreateInstance(assetType) as RenderPipelineAsset;
                    creationPath = "ScriptableObject.CreateInstance (factory unavailable)";
                }

                if (pipeline == null)
                {
                    return new StepResult("URP pipeline asset", Status.Fail, "Could not create a UniversalRenderPipelineAsset instance.");
                }

                AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);
            }

            if (rendererData != null)
            {
                SerializedObject serialized = new SerializedObject(pipeline);
                SerializedProperty list = serialized.FindProperty("m_RendererDataList");
                if (list != null)
                {
                    if (list.arraySize < 1)
                    {
                        list.arraySize = 1;
                    }

                    list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;

            int originalLevel = QualitySettings.GetQualityLevel();
            string[] qualityNames = QualitySettings.names;
            for (int i = 0; i < qualityNames.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }

            QualitySettings.SetQualityLevel(originalLevel, false);

            bool wasLinear = PlayerSettings.colorSpace == ColorSpace.Linear;
            if (!wasLinear)
            {
                PlayerSettings.colorSpace = ColorSpace.Linear;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string detail = string.Format(
                "Pipeline asset {0} ({1}); renderer data {2}; GraphicsSettings.defaultRenderPipeline set; {3} quality level(s) assigned; colour space Linear (changed: {4}).",
                PipelineAssetPath,
                creationPath,
                rendererDataType != null ? RendererAssetPath : "unavailable",
                qualityNames.Length,
                !wasLinear);

            return new StepResult("URP pipeline asset", Status.Pass, detail);
        }
    }
}
