using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImHuman.Presentation
{
    // Visual effect only. Identity is supplied at reveal; this view stores no match identities.
    public sealed class HelmetRevealView : MonoBehaviour
    {
        private Transform hinge;
        private GameObject face;
        private Mesh shell;
        private Material skin;
        private bool ready;
        private SpaceBuddyHelmet imported;

        private Camera tagCamera;
        private string tagName;
        private string tagDetail;
        private bool tagHuman;
        private float tagStarted;
        private GUIStyle tagTitle, tagIdentity;

        internal void ShowNameTag(Camera camera, string nickname, bool human, string detail = null)
        {
            tagCamera = camera;
            tagName = nickname;
            tagDetail = detail;
            tagHuman = human;
            tagStarted = Time.unscaledTime;
        }

        private void OnGUI()
        {
            using var theme = CrewUiTheme.Use();
            if (Event.current.type != EventType.Repaint || tagCamera == null ||
                string.IsNullOrWhiteSpace(tagName)) return;
            var anchor = imported?.FaceAnchor;
            var point = anchor != null ? anchor.position + Vector3.up * .50f
                : transform.position + Vector3.up * 2.45f;
            if (!string.IsNullOrEmpty(tagDetail)) point -= Vector3.up * 1.2f;
            var screen = tagCamera.WorldToScreenPoint(point);
            if (screen.z <= 0 || screen.x < 0 || screen.x > Screen.width) return;

            tagTitle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, font = CrewUiTheme.HeadingFont, richText = false
            };
            tagIdentity ??= new GUIStyle(tagTitle);
            tagTitle.fontSize = Mathf.Clamp(Screen.height / 25, 22, 42);
            tagIdentity.fontSize = Mathf.Clamp(Screen.height / 45, 16, 25);
            var accent = tagHuman ? new Color(.38f, .91f, 1f) : new Color(.49f, .7f, 1f);
            tagTitle.normal.textColor = new Color(.83f, .97f, 1f);
            tagIdentity.normal.textColor = accent;
            float laneWidth = Screen.width / 3f;
            float maxWidth = laneWidth - 18;
            while (tagTitle.fontSize > 14 && tagTitle.CalcSize(new GUIContent(tagName)).x + 32 > maxWidth)
                tagTitle.fontSize--;
            float width = Mathf.Min(maxWidth, Mathf.Max(Mathf.Min(180, maxWidth),
                tagTitle.CalcSize(new GUIContent(tagName)).x + 32));
            if (!string.IsNullOrEmpty(tagDetail))
            {
                while (tagIdentity.fontSize > 11 && tagIdentity.CalcSize(new GUIContent(tagDetail)).x + 24 > maxWidth)
                    tagIdentity.fontSize--;
                width = Mathf.Min(maxWidth, Mathf.Max(width, tagIdentity.CalcSize(new GUIContent(tagDetail)).x + 24));
            }
            float height = tagTitle.fontSize + tagIdentity.fontSize + 22;
            float progress = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.unscaledTime - tagStarted) / .24f));
            float lane = Mathf.Clamp(Mathf.Floor(screen.x / laneWidth), 0, 2);
            float x = Mathf.Clamp(screen.x - width * .5f, lane * laneWidth + 8, (lane + 1) * laneWidth - width - 8);
            float y = Mathf.Clamp(Screen.height - screen.y - height + 7 * (1 - progress), 8, Screen.height - height - 8);
            var previousColor = GUI.color;
            var previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            var plate = new Rect(x, y, width, height);
            GUI.color = new Color(1, 1, 1, progress);
            CrewUiTheme.DrawPanel(plate, "surface");

            if (progress < 1)
                GuiStrip(new Rect(x + 1, y + (height - 2) * progress, width - 2, 1),
                    accent, .7f * (1 - progress));

            GUI.color = new Color(1, 1, 1, progress);
            GUI.Label(new Rect(x + 8, y + 4, width - 16, tagTitle.fontSize + 8), tagName, tagTitle);
            GUI.Label(new Rect(x + 8, y + tagTitle.fontSize + 9, width - 16, tagIdentity.fontSize + 6),
                tagDetail ?? (tagHuman ? ImHuman.Localization.UiLocale.T("OM") : ImHuman.Localization.UiLocale.T("AI")), tagIdentity);
            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
        }

        private static void GuiStrip(Rect rect, Color color, float opacity)
        {
            color.a = opacity;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        public void Prepare()
        {
            if (ready) return;
            var buddy = GetComponent<SpaceBuddySeatPreview>();
            if (buddy != null && buddy.PreviewActive && buddy.Helmet != null && buddy.Helmet.IsReady)
            {
                imported = buddy.Helmet;
                ready = true;
                return;
            }
            Transform rim = transform.Find("Helmet rim");
            Transform visor = transform.Find("Visor");
            if (rim == null || visor == null) return;
            Material suit = rim.GetComponent<Renderer>().sharedMaterial;
            Material dark = visor.GetComponent<Renderer>().sharedMaterial;
            rim.gameObject.SetActive(false);
            shell = BuildShell();
            var helmet = new GameObject("Hollow helmet", typeof(MeshFilter), typeof(MeshRenderer));
            helmet.transform.SetParent(transform, false);
            helmet.transform.localPosition = new Vector3(0, 1.9f, 0);
            helmet.GetComponent<MeshFilter>().sharedMesh = shell;
            helmet.GetComponent<MeshRenderer>().sharedMaterial = suit;
            hinge = new GameObject("Visor hinge").transform;
            hinge.SetParent(transform, false);
            hinge.localPosition = new Vector3(0, 2.15f, 0);
            visor.SetParent(hinge, true);

            skin = new Material(suit) { name = "Demo face" };
            skin.SetColor("_BaseColor", new Color(0.84f, 0.57f, 0.38f));
            face = Sphere("Demo human face", transform, new Vector3(0, 1.9f, 0.035f), new Vector3(0.46f, 0.53f, 0.46f), skin);
            foreach (int side in new[] { -1, 1 })
                Sphere("Eye", face.transform, new Vector3(side * 0.18f, 0.08f, 0.45f), new Vector3(0.11f, 0.11f, 0.08f), dark);
            face.SetActive(false);
            ready = true;
        }

        internal void SetPortrait(AvatarAppearance appearance)
        {
            Prepare();
            if (imported == null) return;
            imported.RestoreOriginalAppearance();
            imported.ApplyAppearance(appearance);
        }

        /// <summary>Swaps the Cute Mini stock face for the original face kit. Null for Sunbox or older helmets.</summary>
        internal Faces.CuteFaceEmotePlayer UseFaceKit(Faces.CuteFaceLook look)
        {
            Prepare();
            var root = imported?.CustomPortrait;
            if (root == null) return null;
            var existing = root.GetComponentInChildren<Faces.CuteFaceEmotePlayer>(true);
            if (existing != null) return existing;
            var mini = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Cute Mini portrait");
            return mini == null ? null : Faces.CuteFaceKit.ReplaceMiniFace(mini.gameObject, look)?.GetComponent<Faces.CuteFaceEmotePlayer>();
        }

        public IEnumerator Reveal(bool showHumanFace)
        {
            Prepare();
            if (!ready) yield break;
            if (imported != null)
            {
                yield return imported.Reveal(showHumanFace);
                yield break;
            }
            face.SetActive(showHumanFace);
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                hinge.localRotation = Quaternion.Euler(-110f * Mathf.SmoothStep(0, 1, t), 0, 0);
                yield return null;
            }
            hinge.localRotation = Quaternion.Euler(-110, 0, 0);
        }

        public void Close()
        {
            tagCamera = null;
            StopAllCoroutines();
            if (!ready) return;
            if (imported != null)
            {
                imported.Close();
                imported.RestoreOriginalAppearance();
                return;
            }
            hinge.localRotation = Quaternion.identity;
            face.SetActive(false);
        }

        public IEnumerator Conceal()
        {
            tagCamera = null;
            if (!ready) yield break;
            if (imported != null) { yield return imported.Conceal(); yield break; }
            Quaternion start = hinge.localRotation;
            for (float t = 0; t < .8f; t += Time.deltaTime)
            {
                hinge.localRotation = Quaternion.Slerp(start, Quaternion.identity, Mathf.SmoothStep(0, 1, t / .8f));
                yield return null;
            }
            Close();
        }

        private static GameObject Sphere(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Destroy(go.GetComponent<Collider>());
            return go;
        }

        private static Mesh BuildShell()
        {
            const int rings = 16, segments = 40;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int layer = 0; layer < 2; layer++)
                for (int ring = 0; ring <= rings; ring++)
                {
                    float phi = Mathf.Lerp(0.88f, Mathf.PI - 0.005f, ring / (float)rings);
                    for (int segment = 0; segment <= segments; segment++)
                    {
                        float theta = segment * Mathf.PI * 2 / segments;
                        float radius = layer == 0 ? 0.39f : 0.35f;
                        vertices.Add(new Vector3(Mathf.Cos(theta) * Mathf.Sin(phi),
                            Mathf.Sin(theta) * Mathf.Sin(phi), Mathf.Cos(phi)) * radius);
                    }
                }
            int layerSize = (rings + 1) * (segments + 1);
            for (int layer = 0; layer < 2; layer++)
                for (int ring = 0; ring < rings; ring++)
                    for (int s = 0; s < segments; s++)
                    {
                        int a = layer * layerSize + ring * (segments + 1) + s;
                        int b = a + segments + 1;
                        if (layer == 0) triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                        else triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                    }
            for (int s = 0; s < segments; s++)
                triangles.AddRange(new[] { s, s + layerSize, s + 1, s + 1, s + layerSize, s + layerSize + 1 });
            var mesh = new Mesh { name = "Preview hollow helmet" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (shell != null) Destroy(shell);
            if (skin != null) Destroy(skin);
        }
    }
}
