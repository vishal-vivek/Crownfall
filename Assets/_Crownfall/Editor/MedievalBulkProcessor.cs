using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEditor;

namespace Crownfall.EditorTools
{
    public static class MedievalBulkProcessor
    {
        private const string Root =
            "Assets/_Crownfall/Art/Medieval";

        private const string Bulk =
            Root + "/BulkLibrary";

        private const string ReportRoot =
            @"D:\Projects\CrownfallBackups\UnityValidation";

        [Serializable]
        private class ModelResult
        {
            public string asset;
            public string category;
            public string path;

            public int materialsBefore;
            public int materialsAfter;
            public int texturesBefore;
            public int texturesAfter;

            public int extractedTextures;
            public int remappedMaterials;
            public int optimizedTextures;

            public bool loaded;
            public bool completed;

            public string failure;

            public List<string> observations =
                new List<string>();
        }

        [Serializable]
        private class Report
        {
            public string timestamp;
            public int discoveredModels;
            public int processedModels;
            public int failedModels;
            public int texturedModels;
            public int modelsWithoutTextures;
            public int extractedTextures;
            public int remappedMaterials;
            public int optimizedTextures;
            public bool completed;
            public bool productionApproved;
            public string failure;

            public List<ModelResult> models =
                new List<ModelResult>();
        }

        private static string Normalize(string name)
        {
            return Regex.Replace(name, @"\.\d{3}$", "");
        }

        private static Dictionary<string, Material> LoadShared()
        {
            var result = new Dictionary<string, Material>();

            foreach (string guid in AssetDatabase.FindAssets(
                "t:Material",
                new[] { Root + "/SharedMaterials" }))
            {
                string path =
                    AssetDatabase.GUIDToAssetPath(guid);

                var material =
                    AssetDatabase.LoadAssetAtPath<Material>(path);

                if (material == null)
                    throw new Exception("Invalid shared material.");

                result.Add(material.name, material);
            }

            if (result.Count != 16)
                throw new Exception("Expected 16 shared materials.");

            return result;
        }

        private static Material[] Materials(string path)
        {
            var model =
                AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (model == null)
                throw new Exception("Model could not be loaded.");

            return model
                .GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials)
                .Where(m => m != null)
                .Distinct()
                .ToArray();
        }

        private static int TextureCount(Material[] materials)
        {
            var textures = new HashSet<Texture>();

            foreach (var material in materials)
            {
                foreach (string property in
                    material.GetTexturePropertyNames())
                {
                    var texture = material.GetTexture(property);

                    if (texture != null)
                        textures.Add(texture);
                }
            }

            return textures.Count;
        }

        private static string[] TexturePaths(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return new string[0];

            return AssetDatabase.FindAssets(
                    "t:Texture2D", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .ToArray();
        }

        private static int OptimizeTextures(
            string folder, Material[] materials)
        {
            int count = 0;

            var normalMaps = new HashSet<string>();

            foreach (var material in materials)
            {
                if (!material.HasProperty("_BumpMap"))
                    continue;

                var texture = material.GetTexture("_BumpMap");

                if (texture != null)
                    normalMaps.Add(
                        AssetDatabase.GetAssetPath(texture));
            }

            foreach (string path in TexturePaths(folder))
            {
                var importer =
                    AssetImporter.GetAtPath(path)
                    as TextureImporter;

                if (importer == null)
                    continue;

                if (normalMaps.Contains(path))
                {
                    importer.textureType =
                        TextureImporterType.NormalMap;

                    importer.sRGBTexture = false;
                }

                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = true;
                importer.isReadable = false;

                var android =
                    importer.GetPlatformTextureSettings("Android");

                android.name = "Android";
                android.overridden = true;
                android.maxTextureSize = 1024;
                android.format =
                    TextureImporterFormat.ASTC_6x6;

                android.compressionQuality = 50;

                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();

                count++;
            }

            return count;
        }

        private static void Process(
            string path,
            Dictionary<string, Material> shared,
            ModelResult result)
        {
            var importer =
                AssetImporter.GetAtPath(path) as ModelImporter;

            if (importer == null)
                throw new Exception("Model importer missing.");

            var before = Materials(path);

            result.loaded = true;
            result.materialsBefore = before.Length;
            result.texturesBefore = TextureCount(before);

            // Separate extraction folder for every FBX.
            // Prevent collisions between Idle, Walk, Run, etc.

            string parent =
                Path.GetDirectoryName(path).Replace('\\', '/');

            string folderName =
                Path.GetFileNameWithoutExtension(path)
                + "_ExtractedTextures";

            string folder = parent + "/" + folderName;

            bool needsExtraction =
                before.Length > 0 &&
                result.texturesBefore == 0;

            if (needsExtraction)
            {
                if (AssetDatabase.IsValidFolder(folder))
                    throw new Exception(
                        "Extraction folder already exists.");

                AssetDatabase.CreateFolder(parent, folderName);

                importer.ExtractTextures(folder);

                AssetDatabase.ImportAsset(
                    path, ImportAssetOptions.ForceUpdate);

                result.extractedTextures =
                    TexturePaths(folder).Length;
            }

            importer =
                AssetImporter.GetAtPath(path) as ModelImporter;

            var current = Materials(path);

            var mappings =
                new Dictionary<string, Material>();

            foreach (var material in current)
            {
                string normalized = Normalize(material.name);

                if (shared.TryGetValue(
                    normalized, out Material destination))
                {
                    // Never remap an already external material.
                    if (AssetDatabase.GetAssetPath(material)
                        != path)
                        continue;

                    mappings.Add(material.name, destination);
                }
                else if (normalized.StartsWith("CF_MAT_"))
                {
                    result.observations.Add(
                        "Unrecognized material: " +
                        material.name);
                }
            }

            foreach (var pair in mappings)
            {
                var identifier =
                    new AssetImporter.SourceAssetIdentifier(
                        typeof(Material), pair.Key);

                importer.AddRemap(identifier, pair.Value);
            }

            if (mappings.Count > 0)
                importer.SaveAndReimport();

            var finalMaterials = Materials(path);

            importer =
                AssetImporter.GetAtPath(path) as ModelImporter;

            var external = importer.GetExternalObjectMap();

            foreach (var pair in mappings)
            {
                var identifier =
                    new AssetImporter.SourceAssetIdentifier(
                        typeof(Material), pair.Key);

                if (!external.TryGetValue(
                        identifier, out UnityEngine.Object value)
                    || value != pair.Value
                    || !finalMaterials.Contains(pair.Value))
                {
                    throw new Exception(
                        "Remapping verification failed: " +
                        pair.Key);
                }

                result.remappedMaterials++;
            }

            if (result.extractedTextures > 0)
            {
                result.optimizedTextures =
                    OptimizeTextures(folder, finalMaterials);
            }

            finalMaterials = Materials(path);

            result.materialsAfter = finalMaterials.Length;
            result.texturesAfter = TextureCount(finalMaterials);

            if (result.texturesAfter == 0)
            {
                result.observations.Add(
                    "No assigned textures; review whether " +
                    "solid-color or missing dependency.");
            }

            if (needsExtraction &&
                result.extractedTextures == 0 &&
                result.remappedMaterials == 0)
            {
                result.observations.Add(
                    "No recoverable textures found.");
            }

            // No changes to rig type, animation clips,
            // mesh geometry, hierarchy or scale.

            result.completed = true;
        }

        [MenuItem(
            "Crownfall/Medieval Assets/04 - Process Bulk Library")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var report = new Report
            {
                timestamp = DateTime.Now.ToString("o"),
                productionApproved = false
            };

            try
            {
                if (EditorUserBuildSettings.activeBuildTarget
                    != BuildTarget.Android)
                {
                    throw new Exception(
                        "Android must be the active build target.");
                }

                var shared = LoadShared();

                string[] paths = AssetDatabase
                    .FindAssets("t:Model", new[] { Bulk })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => p.EndsWith(
                        ".fbx",
                        StringComparison.OrdinalIgnoreCase))
                    .Distinct()
                    .OrderBy(p => p)
                    .ToArray();

                report.discoveredModels = paths.Length;

                if (paths.Length != 226)
                    throw new Exception(
                        "Expected 226 bulk models.");

                // Refuse to rerun on a partially processed library.

                foreach (string path in paths)
                {
                    string folder =
                        Path.GetDirectoryName(path)
                            .Replace('\\', '/') + "/" +
                        Path.GetFileNameWithoutExtension(path) +
                        "_ExtractedTextures";

                    if (AssetDatabase.IsValidFolder(folder))
                        throw new Exception(
                            "Previously processed folder: " +
                            folder);

                    var importer =
                        AssetImporter.GetAtPath(path)
                        as ModelImporter;

                    if (importer == null)
                        throw new Exception(
                            "Importer missing: " + path);

                    if (importer.GetExternalObjectMap().Any(
                        p => p.Key.type == typeof(Material)))
                    {
                        throw new Exception(
                            "Existing material remaps: " + path);
                    }
                }

                for (int i = 0; i < paths.Length; i++)
                {
                    string path = paths[i];

                    EditorUtility.DisplayProgressBar(
                        "Crownfall Bulk Asset Processing",
                        (i + 1) + " / " + paths.Length +
                        " - " + Path.GetFileName(path),
                        (float)i / paths.Length);

                    var result = new ModelResult
                    {
                        asset =
                            Path.GetFileNameWithoutExtension(path),
                        path = path,
                        category =
                            path.Substring(Bulk.Length + 1)
                                .Split('/')[0]
                    };

                    report.models.Add(result);

                    try
                    {
                        Process(path, shared, result);

                        report.processedModels++;

                        if (result.texturesAfter > 0)
                            report.texturedModels++;
                        else
                            report.modelsWithoutTextures++;

                        report.extractedTextures +=
                            result.extractedTextures;

                        report.remappedMaterials +=
                            result.remappedMaterials;

                        report.optimizedTextures +=
                            result.optimizedTextures;
                    }
                    catch (Exception ex)
                    {
                        result.failure = ex.ToString();

                        report.failedModels++;

                        Debug.LogError(
                            "Bulk processing stopped at: " +
                            path + "\n" + ex);

                        // Fail fast rather than continue
                        // modifying hundreds of assets.
                        break;
                    }
                }

                report.completed =
                    report.processedModels == 226 &&
                    report.failedModels == 0;
            }
            catch (Exception ex)
            {
                report.failure = ex.ToString();

                Debug.LogError(ex);
            }
            finally
            {
                EditorUtility.ClearProgressBar();

                AssetDatabase.SaveAssets();

                Directory.CreateDirectory(ReportRoot);

                string reportPath = Path.Combine(
                    ReportRoot,
                    "MedievalBulkProcessing_" +
                    DateTime.Now.ToString(
                        "yyyyMMdd_HHmmss_fff") +
                    ".json");

                File.WriteAllText(
                    reportPath,
                    JsonUtility.ToJson(report, true));

                Debug.Log(
                    "=== CROWNFALL BULK PROCESSING ===\n" +
                    $"Processed: {report.processedModels}/226\n" +
                    $"Failures: {report.failedModels}\n" +
                    $"Textured models: {report.texturedModels}\n" +
                    $"Extracted textures: {report.extractedTextures}\n" +
                    $"Material remaps: {report.remappedMaterials}\n" +
                    $"Optimized textures: {report.optimizedTextures}\n" +
                    $"Completed: {report.completed}\n" +
                    $"Report: {reportPath}");
            }
        }
    }
}
