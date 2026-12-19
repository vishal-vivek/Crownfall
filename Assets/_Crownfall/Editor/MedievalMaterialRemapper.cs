using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEditor;

namespace Crownfall.EditorTools
{
    public static class MedievalMaterialRemapper
    {
        private const string Root =
            "Assets/_Crownfall/Art/Medieval";

        private const string ReportRoot =
            @"D:\Projects\CrownfallBackups\UnityValidation";

        private static readonly string[] Targets =
        {
            Root + "/Buildings/BLD_001_TownCentre/BLD_001_TownCentre.fbx",
            Root + "/Siege/SGE_004_Trebuchet/SGE_004_Trebuchet.fbx"
        };

        [Serializable]
        private class Record
        {
            public string model;
            public string source;
            public string destination;
            public bool verified;
        }

        [Serializable]
        private class Report
        {
            public string timestamp;
            public int modelsProcessed;
            public int mappingsApplied;
            public int mappingsVerified;
            public int preservedMaterials;
            public bool completed;
            public string failure;

            public List<Record> mappings =
                new List<Record>();

            public List<string> preserved =
                new List<string>();
        }

        private class ModelPlan
        {
            public string path;

            public Dictionary<string, Material> mappings =
                new Dictionary<string, Material>();

            public List<string> preserved =
                new List<string>();
        }

        private static string Normalize(string name)
        {
            return Regex.Replace(name, @"\.\d{3}$", "");
        }

        private static Dictionary<string, Material> SharedMaterials()
        {
            var result = new Dictionary<string, Material>();

            foreach (string guid in AssetDatabase.FindAssets(
                "t:Material",
                new[] { Root + "/SharedMaterials" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                Material material =
                    AssetDatabase.LoadAssetAtPath<Material>(path);

                if (material == null)
                    throw new Exception("Invalid material: " + path);

                if (result.ContainsKey(material.name))
                    throw new Exception("Duplicate material name.");

                result.Add(material.name, material);
            }

            if (result.Count != 16)
                throw new Exception("Expected 16 shared materials.");

            return result;
        }

        private static Material[] GetMaterials(string path)
        {
            GameObject model =
                AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (model == null)
                throw new Exception("Model missing: " + path);

            return model
                .GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials)
                .Where(m => m != null)
                .Distinct()
                .ToArray();
        }

        [MenuItem(
            "Crownfall/Medieval Assets/03 - Remap Shared Materials")]
        public static void Remap()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var report = new Report
            {
                timestamp = DateTime.Now.ToString("o")
            };

            try
            {
                var shared = SharedMaterials();
                var plans = new List<ModelPlan>();

                // Complete preflight before changing any importer.

                foreach (string path in Targets)
                {
                    var importer =
                        AssetImporter.GetAtPath(path) as ModelImporter;

                    if (importer == null)
                        throw new Exception("Invalid model importer.");

                    var plan = new ModelPlan { path = path };

                    foreach (Material source in GetMaterials(path))
                    {
                        string normalized = Normalize(source.name);

                        if (shared.TryGetValue(
                            normalized, out Material destination))
                        {
                            plan.mappings.Add(
                                source.name, destination);
                        }
                        else
                        {
                            if (normalized.StartsWith("CF_MAT_"))
                                throw new Exception(
                                    "Unknown shared material: " +
                                    normalized);

                            plan.preserved.Add(source.name);
                        }
                    }

                    int expected =
                        path.Contains("TownCentre") ? 7 : 6;

                    if (plan.mappings.Count != expected)
                        throw new Exception(
                            "Unexpected mapping count: " + path);

                    plans.Add(plan);
                }

                if (plans.Sum(p => p.mappings.Count) != 13 ||
                    plans.Sum(p => p.preserved.Count) != 8)
                {
                    throw new Exception(
                        "Preflight material counts do not match.");
                }

                foreach (ModelPlan plan in plans)
                {
                    var importer =
                        AssetImporter.GetAtPath(plan.path)
                        as ModelImporter;

                    foreach (var pair in plan.mappings)
                    {
                        var identifier =
                            new AssetImporter.SourceAssetIdentifier(
                                typeof(Material), pair.Key);

                        importer.AddRemap(identifier, pair.Value);

                        report.mappings.Add(new Record
                        {
                            model = plan.path,
                            source = pair.Key,
                            destination = pair.Value.name
                        });

                        report.mappingsApplied++;
                    }

                    importer.SaveAndReimport();

                    importer =
                        AssetImporter.GetAtPath(plan.path)
                        as ModelImporter;

                    var remaps = importer.GetExternalObjectMap();

                    Material[] actual = GetMaterials(plan.path);

                    foreach (var pair in plan.mappings)
                    {
                        var identifier =
                            new AssetImporter.SourceAssetIdentifier(
                                typeof(Material), pair.Key);

                        bool correct =
                            remaps.TryGetValue(
                                identifier, out UnityEngine.Object value)
                            && value == pair.Value
                            && actual.Contains(pair.Value);

                        if (!correct)
                            throw new Exception(
                                "Remap verification failed: " +
                                pair.Key);

                        report.mappings.Last(r =>
                            r.model == plan.path &&
                            r.source == pair.Key).verified = true;

                        report.mappingsVerified++;
                    }

                    foreach (string name in plan.preserved)
                    {
                        if (!actual.Any(m => m.name == name))
                            throw new Exception(
                                "Special material missing: " + name);

                        report.preserved.Add(
                            plan.path + " | " + name);

                        report.preservedMaterials++;
                    }

                    report.modelsProcessed++;
                }

                report.completed =
                    report.modelsProcessed == 2 &&
                    report.mappingsVerified == 13 &&
                    report.preservedMaterials == 8;
            }
            catch (Exception ex)
            {
                report.failure = ex.ToString();

                Debug.LogError(
                    "Material remapping stopped.\n" + ex +
                    "\nDo not rerun. Use recovery if required.");
            }
            finally
            {
                Directory.CreateDirectory(ReportRoot);

                string path = Path.Combine(
                    ReportRoot,
                    "MaterialRemapping_" +
                    DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
                    ".json");

                File.WriteAllText(
                    path, JsonUtility.ToJson(report, true));

                Debug.Log(
                    "=== MATERIAL REMAPPING ===\n" +
                    $"Models: {report.modelsProcessed}/2\n" +
                    $"Mappings: {report.mappingsVerified}/13\n" +
                    $"Preserved: {report.preservedMaterials}/8\n" +
                    $"Completed: {report.completed}\n" +
                    $"Report: {path}");
            }
        }
    }
}
