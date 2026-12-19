using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace Crownfall.EditorTools
{
    public static class MedievalMaterialBuilder
    {
        private const string Root =
            "Assets/_Crownfall/Art/Medieval/SharedMaterials";

        private const string ReportRoot =
            @"D:\Projects\CrownfallBackups\UnityValidation";

        private const int TextureSize = 1024;

        private static readonly string[] MaterialNames =
        {
            "MAT_001_WeatheredOak",
            "MAT_002_TimberPlanks",
            "MAT_003_RoughStone",
            "MAT_004_LimePlaster",
            "MAT_005_Thatch",
            "MAT_006_ClayRoofTiles",
            "MAT_007_ForgedIron",
            "MAT_008_Leather",
            "MAT_009_Linen",
            "MAT_010_Grass",
            "MAT_011_CompactedEarth",
            "MAT_012_CultivatedSoil",
            "MAT_013_FactionRed",
            "MAT_014_FactionBlue",
            "MAT_015_FactionGreen",
            "MAT_016_FactionYellow"
        };

        private static readonly string[] Maps =
        {
            "Albedo.png",
            "Normal.png",
            "MetallicSmoothness.png",
            "AO.png"
        };

        [Serializable]
        private class MaterialRecord
        {
            public string name;
            public string path;
            public string shader;
            public string albedo;
            public string normal;
            public string metallicSmoothness;
            public string occlusion;
            public bool allMapsAssigned;
            public bool textureSettingsVerified;
        }

        [Serializable]
        private class BuildReport
        {
            public string timestamp;
            public string unityVersion;
            public string buildTarget;

            public int expectedMaterials = 16;
            public int expectedTextures = 64;

            public int configuredTextures;
            public int createdMaterials;
            public int validatedMaterials;

            public int maximumTextureSize = TextureSize;

            public string androidCompression = "ASTC_6x6";

            public bool completed;
            public bool modelRemappingPerformed;
            public bool productionApproved;

            public string failure;

            public List<MaterialRecord> materials =
                new List<MaterialRecord>();
        }

        [MenuItem(
            "Crownfall/Medieval Assets/02 - Build Shared URP Materials")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError(
                    "Exit Play Mode before building materials.");
                return;
            }

            var report = new BuildReport
            {
                timestamp = DateTime.Now.ToString("o"),
                unityVersion = Application.unityVersion,
                buildTarget =
                    EditorUserBuildSettings.activeBuildTarget.ToString()
            };

            try
            {
                Shader shader = Shader.Find(
                    "Universal Render Pipeline/Lit");

                if (shader == null)
                    throw new Exception("URP Lit shader not found.");

                Preflight();

                for (int i = 0; i < MaterialNames.Length; i++)
                {
                    string name = MaterialNames[i];
                    string folder = Root + "/" + name;

                    EditorUtility.DisplayProgressBar(
                        "Crownfall Shared Materials",
                        name,
                        (float)i / MaterialNames.Length);

                    foreach (string map in Maps)
                    {
                        ConfigureTexture(
                            folder + "/" + map,
                            map);

                        report.configuredTextures++;
                    }

                    MaterialRecord record =
                        CreateMaterial(folder, name, shader);

                    report.createdMaterials++;
                    report.materials.Add(record);

                    if (!record.allMapsAssigned ||
                        !record.textureSettingsVerified)
                    {
                        throw new Exception(
                            "Material validation failed: " + name);
                    }

                    report.validatedMaterials++;
                }

                AssetDatabase.SaveAssets();

                report.completed =
                    report.configuredTextures == 64 &&
                    report.createdMaterials == 16 &&
                    report.validatedMaterials == 16;
            }
            catch (Exception ex)
            {
                report.completed = false;
                report.failure = ex.ToString();

                Debug.LogError(
                    "[Crownfall] Material build stopped.\n" +
                    ex +
                    "\nDo not rerun until partial changes are reviewed.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                WriteReport(report);
            }
        }

        private static void Preflight()
        {
            if (!AssetDatabase.IsValidFolder(Root))
                throw new Exception("Shared material folder missing.");

            if (EditorUserBuildSettings.activeBuildTarget !=
                BuildTarget.Android)
            {
                throw new Exception("Android build target required.");
            }

            foreach (string name in MaterialNames)
            {
                string folder = Root + "/" + name;

                if (!AssetDatabase.IsValidFolder(folder))
                    throw new Exception("Missing folder: " + folder);

                string materialPath = folder + "/CF_" + name + ".mat";

                if (File.Exists(materialPath) ||
                    File.Exists(materialPath + ".meta") ||
                    AssetDatabase.LoadMainAssetAtPath(materialPath) != null)
                {
                    throw new Exception(
                        "Existing material detected: " + materialPath);
                }

                foreach (string map in Maps)
                {
                    string path = folder + "/" + map;

                    if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
                        throw new Exception("Texture missing: " + path);

                    if (!(AssetImporter.GetAtPath(path) is TextureImporter))
                        throw new Exception("Invalid importer: " + path);
                }
            }
        }

        private static void ConfigureTexture(
            string path,
            string map)
        {
            var importer =
                AssetImporter.GetAtPath(path) as TextureImporter;

            if (importer == null)
                throw new Exception("Missing importer: " + path);

            bool isNormal = map == "Normal.png";
            bool isAlbedo = map == "Albedo.png";
            bool isMetallic = map == "MetallicSmoothness.png";

            importer.textureType = isNormal
                ? TextureImporterType.NormalMap
                : TextureImporterType.Default;

            importer.sRGBTexture = isAlbedo;
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.maxTextureSize = TextureSize;

            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 2;

            importer.alphaIsTransparency = false;

            importer.alphaSource = isMetallic
                ? TextureImporterAlphaSource.FromInput
                : TextureImporterAlphaSource.None;

            importer.textureCompression =
                TextureImporterCompression.Compressed;

            TextureImporterPlatformSettings android =
                importer.GetPlatformTextureSettings("Android");

            android.name = "Android";
            android.overridden = true;
            android.maxTextureSize = TextureSize;

            android.format = TextureImporterFormat.ASTC_6x6;
            android.compressionQuality = 50;

            importer.SetPlatformTextureSettings(android);

            importer.SaveAndReimport();
        }

        private static Texture2D LoadTexture(string path)
        {
            Texture2D texture =
                AssetDatabase.LoadAssetAtPath<Texture2D>(path);

            if (texture == null)
                throw new Exception("Texture load failed: " + path);

            return texture;
        }

        private static MaterialRecord CreateMaterial(
            string folder,
            string name,
            Shader shader)
        {
            string path = folder + "/CF_" + name + ".mat";

            string albedoPath = folder + "/Albedo.png";
            string normalPath = folder + "/Normal.png";
            string metallicPath = folder + "/MetallicSmoothness.png";
            string aoPath = folder + "/AO.png";

            Texture2D albedo = LoadTexture(albedoPath);
            Texture2D normal = LoadTexture(normalPath);
            Texture2D metallic = LoadTexture(metallicPath);
            Texture2D ao = LoadTexture(aoPath);

            Material material = new Material(shader);

            material.name = "CF_" + name;

            material.SetFloat("_WorkflowMode", 1f);

            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", albedo);

            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);

            material.SetTexture("_MetallicGlossMap", metallic);
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);

            material.SetFloat(
                "_SmoothnessTextureChannel", 0f);

            material.SetTexture("_OcclusionMap", ao);
            material.SetFloat("_OcclusionStrength", 1f);

            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");

            material.DisableKeyword("_SPECULAR_SETUP");
            material.DisableKeyword(
                "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");

            AssetDatabase.CreateAsset(material, path);

            EditorUtility.SetDirty(material);

            bool mapsAssigned =
                material.GetTexture("_BaseMap") == albedo &&
                material.GetTexture("_BumpMap") == normal &&
                material.GetTexture("_MetallicGlossMap") == metallic &&
                material.GetTexture("_OcclusionMap") == ao;

            bool settingsVerified = Maps.All(
                map => VerifyTexture(folder + "/" + map, map));

            return new MaterialRecord
            {
                name = material.name,
                path = path,
                shader = material.shader.name,
                albedo = albedoPath,
                normal = normalPath,
                metallicSmoothness = metallicPath,
                occlusion = aoPath,
                allMapsAssigned = mapsAssigned,
                textureSettingsVerified = settingsVerified
            };
        }

        private static bool VerifyTexture(
            string path,
            string map)
        {
            var importer =
                AssetImporter.GetAtPath(path) as TextureImporter;

            if (importer == null)
                return false;

            var android =
                importer.GetPlatformTextureSettings("Android");

            bool correctType = map == "Normal.png"
                ? importer.textureType == TextureImporterType.NormalMap
                : importer.textureType == TextureImporterType.Default;

            bool alphaCorrect =
                map != "MetallicSmoothness.png" ||
                importer.alphaSource ==
                    TextureImporterAlphaSource.FromInput;

            return correctType &&
                alphaCorrect &&
                importer.sRGBTexture == (map == "Albedo.png") &&
                importer.mipmapEnabled &&
                !importer.isReadable &&
                importer.maxTextureSize == TextureSize &&
                android.overridden &&
                android.maxTextureSize == TextureSize &&
                android.format == TextureImporterFormat.ASTC_6x6;
        }

        private static void WriteReport(BuildReport report)
        {
            Directory.CreateDirectory(ReportRoot);

            string path = Path.Combine(
                ReportRoot,
                "SharedMaterialBuild_" +
                DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
                ".json");

            File.WriteAllText(
                path,
                JsonUtility.ToJson(report, true));

            Debug.Log(
                "=== CROWNFALL SHARED MATERIAL BUILD ===\n" +
                $"Configured textures: {report.configuredTextures}/64\n" +
                $"Created materials: {report.createdMaterials}/16\n" +
                $"Validated materials: {report.validatedMaterials}/16\n" +
                $"Completed: {report.completed}\n" +
                "Model remapping performed: False\n" +
                "Production approved: False\n" +
                $"Report: {path}");
        }
    }
}
