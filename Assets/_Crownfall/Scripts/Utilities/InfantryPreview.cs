
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;

namespace Crownfall.Presentation
{
    public sealed class InfantryPreview : MonoBehaviour
    {
        public GameObject prefab;

        private GameObject army;
        private GameObject ui;

        private Animator[] animators;
        private UIDocument document;
        private PanelSettings panel;

        private int count = 25;
        private float frame;
        private float zoom = 1f;
        private float yaw = 45f;

        private Vector3 cameraTarget = Vector3.zero;

        private string state = "Idle";

        private Label metrics;
        private Label result;

        private bool testing;

        private readonly string[] states =
        {
            "Idle", "Walk", "Run",
            "Attack", "Block", "Hit", "Death"
        };

        private void Start()
        {
            ConfigureLighting();
            Spawn(count);
            StartCoroutine(BuildUI());
        }

        private void ConfigureLighting()
        {
            var sun = FindFirstObjectByType<Light>();

            if (sun)
            {
                sun.intensity = 2f;
                sun.shadows = LightShadows.Soft;
            }

            RenderSettings.ambientMode =
                UnityEngine.Rendering.AmbientMode.Flat;

            RenderSettings.ambientLight =
                new Color(0.65f, 0.65f, 0.65f);
        }

        private void Update()
        {
            frame = frame == 0
                ? Time.unscaledDeltaTime
                : Mathf.Lerp(
                    frame,
                    Time.unscaledDeltaTime,
                    0.05f
                );

            if (metrics != null)
            {
                metrics.text =
                    $"{count} units | {state}\n" +
                    $"{1f / Mathf.Max(frame, 0.0001f):F1} FPS" +
                    $" | {frame * 1000f:F1} ms";
            }
        }

        private IEnumerator BuildUI()
        {
            var template =
                Resources.Load<PanelSettings>(
                    "CrownfallPanelSettings"
                );

            if (template == null)
            {
                Debug.LogError(
                    "[Crownfall UI] Panel Settings not found."
                );

                yield break;
            }

            // Create an owned runtime copy.
            panel = Instantiate(template);

            panel.scaleMode =
                PanelScaleMode.ScaleWithScreenSize;

            panel.referenceResolution =
                new Vector2Int(1920, 1080);

            panel.sortingOrder = 100;

            // Configure before enabling the document.
            ui = new GameObject("Infantry Controls");
            ui.SetActive(false);

            document = ui.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.sortingOrder = 100;

            ui.SetActive(true);

            // Allow Unity to initialize the runtime panel.
            yield return null;
            yield return null;

            var root = document.rootVisualElement;

            if (root == null)
            {
                Debug.LogError(
                    "[Crownfall UI] Root visual element missing."
                );

                yield break;
            }

            root.Clear();

            root.style.position = Position.Absolute;
            root.style.left = 0;
            root.style.top = 0;
            root.style.right = 0;
            root.style.bottom = 0;

            root.style.display = DisplayStyle.Flex;
            root.style.visibility = Visibility.Visible;
            root.style.opacity = 1f;

            root.pickingMode = PickingMode.Ignore;

            var box = new VisualElement();

            box.name = "CrownfallControlPanel";

            box.style.position = Position.Absolute;
            box.style.left = 16;
            box.style.top = 16;
            box.style.width = 340;
            box.style.maxHeight = 1040;

            box.style.paddingLeft = 14;
            box.style.paddingRight = 14;
            box.style.paddingTop = 12;
            box.style.paddingBottom = 12;

            box.style.backgroundColor =
                new Color(0.08f, 0.09f, 0.11f, 0.97f);

            box.style.color = Color.white;
            box.style.display = DisplayStyle.Flex;
            box.style.visibility = Visibility.Visible;
            box.style.opacity = 1f;

            box.pickingMode = PickingMode.Position;

            root.Add(box);

            var title = new Label("CROWNFALL");

            title.style.fontSize = 25;
            title.style.unityFontStyleAndWeight =
                FontStyle.Bold;

            title.style.color =
                new Color(0.95f, 0.79f, 0.45f);

            box.Add(title);

            box.Add(new Label("Infantry Preview"));

            metrics = new Label("Initializing...");
            metrics.style.fontSize = 17;
            metrics.style.marginTop = 10;
            metrics.style.marginBottom = 10;

            box.Add(metrics);

            AddHeading(box, "ARMY SIZE");

            var sizes = CreateButtonRow();
            box.Add(sizes);

            foreach (int n in new[] { 1, 25, 50, 100, 200, 400 })
            {
                int value = n;

                Add(
                    sizes,
                    n.ToString(),
                    () =>
                    {
                        if (!testing)
                            Spawn(value);
                    },
                    true
                );
            }

            AddHeading(box, "ANIMATIONS");

            var animationRow = CreateButtonRow();
            box.Add(animationRow);

            foreach (string s in states)
            {
                string value = s;

                Add(
                    animationRow,
                    s,
                    () =>
                    {
                        if (!testing)
                            Play(value);
                    },
                    true
                );
            }

            AddHeading(box, "CAMERA");

            var cameraRow = CreateButtonRow();
            box.Add(cameraRow);

            Add(cameraRow, "Zoom in", () =>
            {
                zoom = Mathf.Max(0.3f, zoom * 0.8f);
                CameraFit();
            }, true);

            Add(cameraRow, "Zoom out", () =>
            {
                zoom = Mathf.Min(3f, zoom * 1.25f);
                CameraFit();
            }, true);

            Add(cameraRow, "Rotate", () =>
            {
                yaw += 45f;
                CameraFit();
            }, true);

            Add(cameraRow, "Pan left",
                () => Pan(-2f), true);

            Add(cameraRow, "Pan right",
                () => Pan(2f), true);

            Add(cameraRow, "Reset camera", () =>
            {
                zoom = 1f;
                yaw = 45f;
                cameraTarget = Vector3.zero;
                CameraFit();
            }, true);

            AddHeading(box, "PERFORMANCE");

            Add(box, "Benchmark all sizes", () =>
            {
                if (!testing)
                    StartCoroutine(Benchmark());
            });

            result = new Label("Benchmark: ready");

            result.style.whiteSpace = WhiteSpace.Normal;
            result.style.marginTop = 8;

            box.Add(result);

            yield return null;
            yield return null;

            Debug.Log(
                "[Crownfall UI] Document initialized." +
                $" Attached: {root.panel != null}" +
                $" | Root: {root.resolvedStyle.width:F0}" +
                $" x {root.resolvedStyle.height:F0}" +
                $" | Controls: {box.childCount}" +
                $" | Panel: {box.resolvedStyle.width:F0}" +
                $" x {box.resolvedStyle.height:F0}"
            );
        }

        private VisualElement CreateButtonRow()
        {
            var row = new VisualElement();

            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;

            return row;
        }

        private void AddHeading(
            VisualElement parent,
            string text)
        {
            var label = new Label(text);

            label.style.fontSize = 14;

            label.style.unityFontStyleAndWeight =
                FontStyle.Bold;

            label.style.color =
                new Color(0.95f, 0.79f, 0.45f);

            label.style.marginTop = 12;
            label.style.marginBottom = 5;

            parent.Add(label);
        }

        private void Add(
            VisualElement parent,
            string label,
            System.Action action,
            bool compact = false)
        {
            var button = new Button(action)
            {
                text = label
            };

            button.style.minHeight = 36;
            button.style.fontSize = 15;

            button.style.backgroundColor =
                new Color(0.24f, 0.28f, 0.33f);

            button.style.color = Color.white;

            button.style.marginBottom = 4;
            button.style.marginRight = 4;

            button.style.paddingLeft = 8;
            button.style.paddingRight = 8;

            if (compact)
                button.style.minWidth = 96;

            parent.Add(button);
        }

        private void Pan(float x)
        {
            var camera = Camera.main;

            if (!camera)
                return;

            cameraTarget += camera.transform.right * x;
            CameraFit();
        }

        private void CameraFit()
        {
            var camera = Camera.main;

            if (!camera)
                return;

            float radians = yaw * Mathf.Deg2Rad;

            camera.transform.position =
                cameraTarget + new Vector3(
                    Mathf.Sin(radians) * 35f,
                    35f,
                    -Mathf.Cos(radians) * 35f
                );

            camera.transform.LookAt(cameraTarget);

            camera.orthographicSize =
                Mathf.Max(
                    3f,
                    Mathf.CeilToInt(Mathf.Sqrt(count)) * 1.8f
                ) * zoom;
        }

        private void Spawn(int n)
        {
            if (!prefab)
            {
                Debug.LogError(
                    "[Crownfall] Infantry prefab missing."
                );

                return;
            }

            if (army)
            {
                army.SetActive(false);
                Destroy(army);
            }

            army = new GameObject("Preview Army");

            count = n;
            animators = new Animator[n];

            int side =
                Mathf.CeilToInt(Mathf.Sqrt(n));

            for (int i = 0; i < n; i++)
            {
                var position = new Vector3(
                    (i % side - (side - 1) * 0.5f) * 2.2f,
                    0f,
                    (i / side - (side - 1) * 0.5f) * 2.2f
                );

                var soldier = Instantiate(
                    prefab,
                    position,
                    Quaternion.identity,
                    army.transform
                );

                animators[i] =
                    soldier.GetComponentInChildren<Animator>();
            }

            Play(state);
            CameraFit();
        }

        private void Play(string animationState)
        {
            state = animationState;

            if (animators == null)
                return;

            foreach (var animator in animators)
            {
                if (!animator)
                    continue;

                animator.Play(
                    animationState,
                    0,
                    animationState == "Idle"
                        ? Random.value
                        : 0f
                );
            }
        }

        private IEnumerator Benchmark()
        {
            testing = true;

            string previousState = state;
            int previousCount = count;

            if (result != null)
                result.text = "Benchmark running...";

            foreach (int n in new[] { 25, 50, 100, 200, 400 })
            {
                state = "Idle";

                Spawn(n);

                yield return new WaitForSecondsRealtime(2f);

                float elapsed = 0f;
                int frames = 0;

                while (elapsed < 5f)
                {
                    yield return null;

                    elapsed += Time.unscaledDeltaTime;
                    frames++;
                }

                string line =
                    $"{n} units: {frames / elapsed:F1} FPS, " +
                    $"{1000f * elapsed / frames:F2} ms";

                Debug.Log("[Crownfall benchmark] " + line);

                if (result != null)
                    result.text = line;
            }

            state = previousState;

            Spawn(previousCount);

            testing = false;

            if (result != null)
            {
                result.text =
                    "Complete. See Console for results.";
            }
        }

        private void OnDestroy()
        {
            if (army)
                Destroy(army);

            if (ui)
            {
                ui.SetActive(false);
                Destroy(ui);
            }

            // Destroy only our runtime copy.
            // The original Resources asset is preserved.
            if (panel)
                Destroy(panel);
        }
    }
}
