using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

namespace Crownfall.EditorTools
{
    public static class MedievalAssetValidator
    {
        private const string Root =
            "Assets/_Crownfall/Art/Medieval";

        private const string ReportRoot =
            @"D:\Projects\CrownfallBackups\UnityValidation";

        [Serializable]
        private class ValidationReport
        {
            public string timestamp;
            public string unityVersion;
            public string buildTarget;
            public string renderPipeline;

            public int discoveredModels;
            public int loadedModels;
            public int failedModels;
            public int totalVertices;
            public long totalTriangles;

            public int skinnedModels;
            public int modelsWithAnimations;
            public int modelsWithTextures;
            public int validHumanoidAvatars;

            public bool importSettingsModified;
            public bool productionApproved;

            public List<ModelRecord> models =
                new List<ModelRecord>();
        }

        [Serializable]
        private class ModelRecord
        {
            public string asset;
            public string path;
            public string category;

            public bool loaded;
            public string animationType;
            public string avatarSetup;
            public float scaleFactor;
            public bool readWriteEnabled;

            public int meshCount;
            public int vertices;
            public long triangles;
            public int renderers;
            public int skinnedRenderers;
            public int boneCount;

            public Vector3 dimensions;
            public Vector3 boundsCenter;
            public float minimumY;

            public int materialCount;
            public int textureCount;
            public int embeddedTextureCount;

            public bool hasAvatar;
            public bool validAvatar;
            public bool humanoidAvatar;

            public List<string> materials =
                new List<string>();

            public List<string> textures =
                new List<string>();

            public List<string> animations =
                new List<string>();

            public List<string> observations =
                new List<string>();
        }

        [MenuItem(
            "Crownfall/Medieval Assets/01 - Validate Imported Models")]
        public static void Validate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError(
                    "[Crownfall] Exit Play Mode before validation.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(Root))
            {
                Debug.LogError(
                    "[Crownfall] Medieval asset directory missing.");
                return;
            }

            string[] paths = Directory
                .GetFiles(Root, "*", SearchOption.AllDirectories)
                .Where(p => p.EndsWith(
                    ".fbx", StringComparison.OrdinalIgnoreCase))
                .Select(p => p.Replace('\\', '/'))
                .OrderBy(p => p)
                .ToArray();

            var pipeline = GraphicsSettings.currentRenderPipeline;

            var report = new ValidationReport
            {
                timestamp = DateTime.Now.ToString("o"),
                unityVersion = Application.unityVersion,
                buildTarget =
                    EditorUserBuildSettings.activeBuildTarget.ToString(),
                renderPipeline = pipeline != null
                    ? pipeline.name
                    : "Built-in",
                discoveredModels = paths.Length,
                importSettingsModified = false,
                productionApproved = false
            };

            try
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    string path = paths[i];

                    EditorUtility.DisplayProgressBar(
                        "Crownfall Asset Validation",
                        Path.GetFileName(path),
                        (float)i / Math.Max(1, paths.Length));

                    ModelRecord record;

                    try
                    {
                        record = InspectModel(path);
                    }
                    catch (Exception ex)
                    {
                        record = new ModelRecord
                        {
                            path = path,
                            asset = Path.GetFileNameWithoutExtension(path),
                            loaded = false
                        };

                        record.observations.Add(ex.ToString());
                    }

                    report.models.Add(record);

                    if (!record.loaded)
                    {
                        report.failedModels++;
                        continue;
                    }

                    report.loadedModels++;
                    report.totalVertices += record.vertices;
                    report.totalTriangles += record.triangles;

                    if (record.skinnedRenderers > 0)
                        report.skinnedModels++;

                    if (record.animations.Count > 0)
                        report.modelsWithAnimations++;

                    if (record.textureCount > 0)
                        report.modelsWithTextures++;

                    if (record.validAvatar && record.humanoidAvatar)
                        report.validHumanoidAvatars++;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Directory.CreateDirectory(ReportRoot);

            string reportPath = Path.Combine(
                ReportRoot,
                "MedievalImportValidation_" +
                DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
                ".json");

            File.WriteAllText(
                reportPath,
                JsonUtility.ToJson(report, true));

            Debug.Log(
                "=== CROWNFALL MEDIEVAL VALIDATION ===\n" +
                $"Discovered models: {report.discoveredModels}\n" +
                $"Loaded models: {report.loadedModels}\n" +
                $"Failed models: {report.failedModels}\n" +
                $"Total vertices: {report.totalVertices}\n" +
                $"Total triangles: {report.totalTriangles}\n" +
                $"Skinned models: {report.skinnedModels}\n" +
                $"Models with animations: {report.modelsWithAnimations}\n" +
                $"Models with textures: {report.modelsWithTextures}\n" +
                $"Valid humanoid avatars: {report.validHumanoidAvatars}\n" +
                "Import settings modified: False\n" +
                $"Report: {reportPath}");
        }

        private static ModelRecord InspectModel(string path)
        {
            var record = new ModelRecord
            {
                asset = Path.GetFileNameWithoutExtension(path),
                path = path,
                category = path.Substring(Root.Length + 1)
                    .Split('/')[0]
            };

            var importer =
                AssetImporter.GetAtPath(path) as ModelImporter;

            if (importer == null)
            {
                record.observations.Add("ModelImporter unavailable.");
                return record;
            }

            record.animationType =
                importer.animationType.ToString();

            record.avatarSetup =
                importer.avatarSetup.ToString();

            record.scaleFactor = importer.globalScale;
            record.readWriteEnabled = importer.isReadable;

            GameObject model =
                AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (model == null)
            {
                record.observations.Add("Model failed to load.");
                return record;
            }

            var subAssets = AssetDatabase.LoadAllAssetsAtPath(path);

            var meshes = new HashSet<Mesh>();
            var bones = new HashSet<Transform>();
            var materials = new HashSet<Material>();
            var textures = new HashSet<Texture>();

            foreach (var filter in
                model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh != null)
                    meshes.Add(filter.sharedMesh);
            }

            var skinned =
                model.GetComponentsInChildren<SkinnedMeshRenderer>(true);

            record.skinnedRenderers = skinned.Length;

            foreach (var renderer in skinned)
            {
                if (renderer.sharedMesh != null)
                    meshes.Add(renderer.sharedMesh);

                foreach (var bone in renderer.bones)
                {
                    if (bone != null)
                        bones.Add(bone);
                }
            }

            record.boneCount = bones.Count;
            record.meshCount = meshes.Count;

            foreach (var mesh in meshes)
            {
                record.vertices += mesh.vertexCount;

                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    if (mesh.GetTopology(s) == MeshTopology.Triangles)
                        record.triangles += mesh.GetIndexCount(s) / 3;
                }
            }

            var renderers =
                model.GetComponentsInChildren<Renderer>(true);

            record.renderers = renderers.Length;

            bool hasBounds = false;
            Bounds combined = new Bounds();

            foreach (var renderer in renderers)
            {
                if (!hasBounds)
                {
                    combined = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(renderer.bounds);
                }

                foreach (var material in renderer.sharedMaterials)
                {
                    if (material != null)
                        materials.Add(material);
                }
            }

            if (hasBounds)
            {
                record.dimensions = combined.size;
                record.boundsCenter = combined.center;
                record.minimumY = combined.min.y;
            }

            foreach (var material in materials)
            {
                string shaderName = material.shader != null
                    ? material.shader.name
                    : "Missing shader";

                record.materials.Add(
                    material.name + " | " + shaderName);

                foreach (string property in
                    material.GetTexturePropertyNames())
                {
                    Texture texture = material.GetTexture(property);

                    if (texture == null)
                        continue;

                    textures.Add(texture);

                    record.textures.Add(
                        material.name + " | " +
                        property + " | " +
                        texture.name + " | " +
                        texture.width + "x" + texture.height + " | " +
                        AssetDatabase.GetAssetPath(texture));
                }
            }

            record.materialCount = materials.Count;
            record.textureCount = textures.Count;

            record.embeddedTextureCount =
                subAssets.OfType<Texture2D>().Count();

            foreach (var clip in subAssets.OfType<AnimationClip>())
            {
                if (clip.name.StartsWith("__preview__"))
                    continue;

                record.animations.Add(
                    clip.name + " | " +
                    clip.length.ToString("F3") + " sec | " +
                    clip.frameRate.ToString("F1") + " FPS");
            }

            var avatars = subAssets.OfType<Avatar>().ToArray();

            record.hasAvatar = avatars.Length > 0;
            record.validAvatar = avatars.Any(a => a.isValid);
            record.humanoidAvatar = avatars.Any(
                a => a.isValid && a.isHuman);

            if (record.meshCount == 0)
                record.observations.Add("No mesh found.");

            if (record.materialCount == 0)
                record.observations.Add("No assigned materials.");

            if (record.textureCount == 0)
                record.observations.Add(
                    "No assigned textures; inspect material dependencies.");

            if (record.category == "Characters")
            {
                if (record.skinnedRenderers == 0)
                    record.observations.Add(
                        "Character has no skinned renderer.");

                if (!record.humanoidAvatar)
                    record.observations.Add(
                        "Humanoid avatar not configured or invalid.");

                if (record.dimensions.y < 1.0f ||
                    record.dimensions.y > 2.5f)
                    record.observations.Add(
                        "Character height requires inspection.");
            }

            record.loaded = true;
            return record;
        }
    }
}
