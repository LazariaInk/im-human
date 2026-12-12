using UnityEngine;

namespace ImHuman.Presentation
{
    // Only the scene feed is degraded. Menu UI is drawn afterwards at screen resolution.
    internal sealed class ShipSecurityFeed
    {
        private readonly Camera camera;
        private readonly RenderTexture previousTarget;
        private readonly Material filter;
        private readonly GUIStyle label;
        private RenderTexture feed;
        private readonly Camera displayCamera;
        internal Texture Texture => feed;
        internal Material Filter => filter;
        internal void Sample(float elapsed) { Resize(); filter.SetFloat("_FeedTime", elapsed); }
        internal void UseCanvasOutput() => filter.SetFloat("_CanvasOutput", 1);

        internal ShipSecurityFeed(Camera camera, Shader shader)
        {
            this.camera = camera;
            // The real camera renders to a texture; keep a display camera active so
            // Game View does not place its "No cameras rendering" notice over the menu.
            displayCamera = new GameObject("Menu feed display").AddComponent<Camera>();
            displayCamera.clearFlags = CameraClearFlags.SolidColor;
            displayCamera.backgroundColor = Color.black;
            displayCamera.cullingMask = 0;
            displayCamera.depth = -100;
            displayCamera.allowHDR = false;
            displayCamera.allowMSAA = false;
            previousTarget = camera.targetTexture;
            filter = new Material(shader);
            label = new GUIStyle
            {
                alignment = TextAnchor.MiddleRight,
                fontStyle = FontStyle.Bold,
                fontSize = 14,
                richText = false
            };
            label.normal.textColor = new Color(.81f, .84f, .86f);
            Resize();
        }

        internal void Resize()
        {
            int height = Mathf.Clamp(Mathf.RoundToInt(512f * Screen.height / Mathf.Max(1, Screen.width)), 144, 512);
            if (feed != null && feed.height == height) return;
            if (feed != null)
            {
                camera.targetTexture = previousTarget;
                feed.Release();
                Object.Destroy(feed);
            }
            feed = new RenderTexture(512, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "Menu security camera",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            camera.targetTexture = feed;
        }

        internal void Draw(float elapsed, bool showLabels = true)
        {
            if (feed == null || Event.current.type != EventType.Repaint) return;
            filter.SetFloat("_CanvasOutput", 0);
            filter.SetFloat("_FeedTime", elapsed);
            Graphics.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), feed, filter);
            if (!showLabels) return;
            float x = Mathf.Max(8, Screen.width - 282);
            GUI.Label(new Rect(x, 77, 256, 24), "CAM 03  /  OBSERVAȚIE", label);
            int seconds = Mathf.FloorToInt(elapsed);
            string recording = (seconds % 2 == 0 ? "● REC" : "○ REC") +
                               $"    {seconds / 60:00}:{seconds % 60:00}";
            GUI.Label(new Rect(x, Screen.height - 82, 256, 24), recording, label);
        }

        internal void Release()
        {
            if (displayCamera != null) Object.Destroy(displayCamera.gameObject);
            if (camera != null && camera.targetTexture == feed) camera.targetTexture = previousTarget;
            if (feed != null)
            {
                feed.Release();
                Object.Destroy(feed);
            }
            Object.Destroy(filter);
        }
    }
}
