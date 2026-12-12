using UnityEngine;

namespace ImHuman.Presentation
{
    // Cosmetic world-space badges; no identity or match data.
    public sealed class CrewEmoteView : MonoBehaviour
    {
        private Transform head, badge;
        private SpaceBuddySeatedIdle idle;
        private Material ink;
        private Mesh mesh;
        private MeshFilter filter;
        private TextMesh symbol;
        private CrewActivity shown = CrewActivity.Idle;
        private float elapsed;
        public void Configure(Transform anchor, SpaceBuddySeatedIdle animation)
        {
            head = anchor; idle = animation;
            badge = new GameObject("Crew reaction hologram").transform;
            badge.SetParent(transform, false);
            filter = badge.gameObject.AddComponent<MeshFilter>();
            ink = ShipRuntimeMaterials.CreateUnlit();
            badge.gameObject.AddComponent<MeshRenderer>().sharedMaterial = ink;
            var label = new GameObject("Expression");
            label.transform.SetParent(badge, false);
            label.transform.localPosition = new Vector3(0, 0, -.1f);
            symbol = label.AddComponent<TextMesh>();
            symbol.anchor = TextAnchor.MiddleCenter;
            symbol.alignment = TextAlignment.Center;
            symbol.fontSize = 64;
            symbol.characterSize = .30f;
            symbol.color = new Color(.12f, .06f, .08f);
            badge.gameObject.SetActive(false);
        }
        private void LateUpdate()
        {
            if (idle == null || head == null || badge == null) return;
            CrewActivity value = idle.Activity;
            bool visible = value >= CrewActivity.Angry;
            badge.gameObject.SetActive(visible);
            if (!visible) return;
            if (shown != value)
            {
                shown = value; elapsed = 0; Build(value);
            }
            elapsed += Time.deltaTime;
            badge.position = head.position + Vector3.up * (1.15f + Mathf.Sin(elapsed * 3) * .035f);
            var camera = Camera.main;
            if (camera != null) badge.rotation = camera.transform.rotation;
            badge.localScale = Vector3.one * (.018f * (1 + Mathf.Sin(elapsed * 4) * .06f));
        }
        private void Build(CrewActivity value)
        {
            if (mesh != null) Destroy(mesh);
            int n = 64;
            Vector3[] vertices = new Vector3[n + 1];
            int[] triangles = new int[n * 3];
            symbol.text = value == CrewActivity.Angry ? ">:(" : value == CrewActivity.HandsUp ? "!" : ":)";
            for (int i = 0; i < n; i++)
            {
                float t = i * Mathf.PI * 2 / n;
                {
                    float radius = i % 8 < 4 ? 13 : 9;
                    vertices[i + 1] = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0) * radius;
                }
                triangles[i * 3] = 0; triangles[i * 3 + 1] = (i + 1) % n + 1; triangles[i * 3 + 2] = i + 1;
            }
            mesh = new Mesh { name = "Procedural reaction" }; mesh.vertices = vertices; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); filter.sharedMesh = mesh;
            ink.SetColor("_BaseColor", value == CrewActivity.Angry ? new Color(1, .22f, .05f) : new Color(1, .77f, .16f));
            // Render both sides while the badge turns toward the active camera.
            ink.SetFloat("_Cull", 0);
        }
        private void OnDestroy() { if (mesh != null) Destroy(mesh); if (ink != null) Destroy(ink); }
    }
}
