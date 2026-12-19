using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crownfall.Presentation
{
    public sealed class MedievalShowcase : MonoBehaviour
    {
        public MedievalAssetCatalog catalog;

        static readonly string[] Factions = { "Red", "Blue", "Green", "Yellow" };
        static readonly Color32[] FactionSwatches = {
            new Color32(238,52,47,255), new Color32(49,124,247,255),
            new Color32(48,190,92,255), new Color32(253,215,48,255)
        };
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly List<Animator> animators = new List<Animator>();
        MedievalAssetCatalog.Entry selected;
        Camera cameraView;
        Mesh grid;
        Material gridMaterial;
        GameObject huntingTarget;
        Vector3 focus;
        Vector2 assetScroll, animationScroll;
        string query = "";
        string[] categories = { "All categories" };
        int category, faction, count = 1, frames;
        float elapsed, fps, yaw = 140, pitch = 34, size = 4, zoom = 1;
        bool orbiting, needsFraming, mixedArmy;
        Vector2 pointer;

        void Start()
        {
            cameraView = Camera.main;
            if (!catalog) return;
            categories = categories.Concat(catalog.entries.Where(e=>catalog.IsAvailable(e.id)).Select(e => e.category)
                .Where(c => !string.IsNullOrEmpty(c)).Distinct().OrderBy(c => c)).ToArray();
            selected = catalog.entries.FirstOrDefault(e => e.prefab && catalog.IsAvailable(e.id));
            Spawn();
        }

        void Spawn()
        {
            foreach (var item in spawned)
            {
                item.SetActive(false);
                Destroy(item);
            }
            spawned.Clear();
            animators.Clear();
            if (huntingTarget) { huntingTarget.SetActive(false); Destroy(huntingTarget); huntingTarget=null; }
            if (selected == null || !selected.prefab || !catalog.IsAvailable(selected.id)) return;
            if (mixedArmy)
            {
                var army = catalog.mixedArmyIds.Select(catalog.Find).Where(p => p).ToArray();
                for (int i = 0; i < army.Length; i++)
                {
                    var item = Instantiate(army[i], new Vector3((i % 4 - 1.5f) * 2.35f, 0, (i / 4 - .5f) * 3.4f), Quaternion.identity);
                    spawned.Add(item);
                }
                needsFraming = true;
                ApplyFaction();
                return;
            }
            var sample = Instantiate(selected.prefab);
            spawned.Add(sample);
            foreach (var skin in sample.GetComponentsInChildren<SkinnedMeshRenderer>())
                skin.updateWhenOffscreen = true;
            var footprint = PoseBounds(sample);
            float spacing = 1.35f * Mathf.Max(1, footprint.size.x, footprint.size.z);
            bool hunting = selected.attackState == "Hunt_ArcherAttack";
            int instanceCount = hunting ? 1 : count;
            int columns = Mathf.CeilToInt(Mathf.Sqrt(instanceCount));
            int rows = Mathf.CeilToInt((float)instanceCount / columns);
            for (int i = 0; i < instanceCount; i++)
            {
                var item = i == 0 ? sample : Instantiate(selected.prefab);
                if (i != 0) spawned.Add(item);
                item.transform.position = new Vector3((i % columns - (columns - 1) * .5f) * spacing, 0,
                    (i / columns - (rows - 1) * .5f) * spacing);
                var animator = item.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.runtimeAnimatorController);
                if (animator) animators.Add(animator);
            }
            if (hunting)
            {
                huntingTarget=CreateHuntingTarget(sample.transform.position+new Vector3(0,1.15f,5), catalog.factionMaterials);
                var emitter=sample.GetComponentInChildren<MedievalProjectileEmitter>();
                if(emitter)emitter.PreviewTarget=huntingTarget.transform;
            }
            needsFraming = true;
            ApplyFaction();
        }

        public static GameObject CreateHuntingTarget(Vector3 face, Material[] palette)
        {
            var target = new GameObject("Hunting preview target");
            target.transform.position = face;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Target stand";
            post.transform.SetParent(target.transform, false);
            post.transform.localPosition = new Vector3(0, -.74f, .095f);
            post.transform.localScale = new Vector3(.10f, .83f, .10f);
            AddRing(.96f, .08f, 2);
            AddRing(.70f, .045f, 3);
            AddRing(.34f, .015f, 0);
            AddRing(.70f, .115f, 3);
            AddRing(.34f, .15f, 0);
            return target;

            void AddRing(float diameter, float depth, int color)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.transform.SetParent(target.transform, false);
                ring.transform.localPosition = new Vector3(0, 0, depth);
                ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
                ring.transform.localScale = new Vector3(diameter, .035f, diameter);
                if (palette.Length > color && palette[color]) ring.GetComponent<Renderer>().sharedMaterial = palette[color];
            }
        }

        static Bounds PoseBounds(GameObject item)
        {
            Bounds? result = null;
            foreach (var renderer in item.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                var bounds = renderer.bounds;
                var merged = result ?? bounds;
                merged.Encapsulate(bounds);
                result = merged;
            }
            return result ?? new Bounds(Vector3.zero, Vector3.one);
        }

        void Frame()
        {
            if (spawned.Count == 0) return;
            var specimen = PoseBounds(spawned[0]);
            var bounds = specimen;
            foreach (var item in spawned)
            {
                bounds.Encapsulate(PoseBounds(item));
            }
            if (huntingTarget) bounds.Encapsulate(PoseBounds(huntingTarget));
            focus = bounds.center;
            size = Mathf.Max(.45f, bounds.extents.magnitude * 1.12f);
            zoom = 1;
            PositionCamera();
            BuildGrid(Mathf.Max(specimen.size.x, specimen.size.z));
        }

        void PositionCamera()
        {
            if (!cameraView) return;
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            cameraView.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * (size * 3 + 4), rotation);
            float panelRatio = PanelWidth / Mathf.Max(1, Screen.width);
            cameraView.rect = new Rect(panelRatio, 0, 1 - panelRatio, 1);
            cameraView.ResetAspect();
            cameraView.orthographicSize = size * zoom / Mathf.Min(1, cameraView.aspect);
            cameraView.nearClipPlane = .01f;
            cameraView.farClipPlane = Mathf.Max(300, size * 12);
        }

        void BuildGrid(float spacing)
        {
            if (!grid) grid = new Mesh { name = "Preview Grid" };
            if (!gridMaterial)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (!shader) return;
                gridMaterial = new Material(shader);
                gridMaterial.SetColor(BaseColor, new Color(.31f, .36f, .34f));
            }
            float step = Mathf.Max(.5f, Mathf.Pow(10, Mathf.Floor(Mathf.Log10(Mathf.Max(.1f, spacing)))));
            int half = Mathf.Clamp(Mathf.CeilToInt(size * 2.5f / step), 12, 80);
            var vertices = new List<Vector3>();
            float ground = selected.previewGroundHeight + .012f;
            for (int i = -half; i <= half; i++)
            {
                vertices.Add(new Vector3(i * step, ground, -half * step));
                vertices.Add(new Vector3(i * step, ground, half * step));
                vertices.Add(new Vector3(-half * step, ground, i * step));
                vertices.Add(new Vector3(half * step, ground, i * step));
            }
            grid.Clear();
            grid.SetVertices(vertices);
            grid.SetIndices(Enumerable.Range(0, vertices.Count).ToArray(), MeshTopology.Lines, 0);
        }

        void ApplyFaction()
        {
            foreach (var item in spawned)
                catalog.ApplyFaction(item, faction);
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            frames++;
            if (elapsed >= .5f)
            {
                fps = frames / elapsed;
                frames = 0;
                elapsed = 0;
            }
            if (grid && gridMaterial && cameraView)
                Graphics.DrawMesh(grid, Matrix4x4.identity, gridMaterial, gameObject.layer, cameraView);
        }

        void LateUpdate()
        {
            if (!needsFraming) return;
            needsFraming = false;
            Frame();
        }

        static float PanelWidth => Mathf.Min(340, Screen.width * .46f);

        void OnGUI()
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.mousePosition.x > PanelWidth && (e.button == 0 || e.button == 1))
            {
                orbiting = true;
                pointer = e.mousePosition;
                e.Use();
            }
            if (e.type == EventType.MouseUp) orbiting = false;
            if (e.type == EventType.MouseDrag && orbiting)
            {
                var delta = e.mousePosition - pointer;
                pointer = e.mousePosition;
                yaw += delta.x * .45f;
                pitch = Mathf.Clamp(pitch + delta.y * .35f, 5, 85);
                PositionCamera();
                e.Use();
            }
            if (e.type == EventType.ScrollWheel && e.mousePosition.x > PanelWidth)
            {
                zoom = Mathf.Clamp(zoom * Mathf.Exp(e.delta.y * .075f), .2f, 5);
                PositionCamera();
                e.Use();
            }

            GUILayout.BeginArea(new Rect(5, 5, PanelWidth - 10, Screen.height - 10), GUI.skin.box);
            GUILayout.Label($"Medieval Assets   |   {fps:F0} FPS");
            GUILayout.Label("Search by asset name or ID");
            query = GUILayout.TextField(query);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("‹", GUILayout.Width(30))) category = (category + categories.Length - 1) % categories.Length;
            GUILayout.Label(categories[category], GUILayout.ExpandWidth(true));
            if (GUILayout.Button("›", GUILayout.Width(30))) category = (category + 1) % categories.Length;
            GUILayout.EndHorizontal();
            assetScroll = GUILayout.BeginScrollView(assetScroll, GUILayout.Height(Mathf.Max(65, Screen.height * .36f)));
            if (catalog)
            foreach (var entry in catalog.entries)
            {
                if (!entry.prefab || !catalog.IsAvailable(entry.id) || (category != 0 && entry.category != categories[category]) ||
                    entry.id.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (!GUILayout.Button(entry == selected ? "• " + entry.id : entry.id) || entry == selected && !mixedArmy) continue;
                selected = entry;
                mixedArmy = false;
                animationScroll = Vector2.zero;
                Spawn();
            }
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            foreach (int option in new[] { 1, 25, 100, 200 })
            {
                if (!GUILayout.Button(option == 1 ? "Single" : option.ToString()) || option == count && !mixedArmy) continue;
                count = option;
                mixedArmy = false;
                Spawn();
            }
            GUILayout.EndHorizontal();
            if (catalog && catalog.mixedArmyIds.Length > 0 && GUILayout.Button(mixedArmy ? "Mixed army selected" : "Preview mixed army"))
            {
                mixedArmy = true;
                Spawn();
            }
            var originalColor = GUI.contentColor;
            GUI.contentColor = FactionSwatches[faction];
            GUILayout.Label("●  Selected faction: " + Factions[faction]);
            GUI.contentColor = originalColor;
            int next = GUILayout.SelectionGrid(faction, Factions, 2);
            if (next != faction)
            {
                faction = next;
                ApplyFaction();
            }
            if (GUILayout.Button("Frame preview")) Frame();
            GUILayout.Label("Drag to orbit · Scroll to zoom");
            animationScroll = GUILayout.BeginScrollView(animationScroll);
            if (selected != null && !mixedArmy)
            foreach (string state in selected.animationStates ?? Array.Empty<string>())
            {
                if (!GUILayout.Button(state)) continue;
                int hash = Animator.StringToHash("Base Layer." + state);
                foreach (var animator in animators)
                    if (animator.HasState(0, hash)) animator.Play(hash, 0, 0);
                needsFraming = true;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void OnDestroy()
        {
            if (grid) Destroy(grid);
            if (gridMaterial) Destroy(gridMaterial);
        }
    }
}
