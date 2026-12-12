using UnityEngine;

namespace ImHuman.Presentation
{
    internal sealed class ShipWardrobeFeed
    {
        private readonly Camera camera;
        private readonly RenderTexture previous;
        private readonly Material material;
        private readonly Camera displayCamera;
        private RenderTexture target;

        internal ShipWardrobeFeed(Camera camera, Shader shader)
        {
            this.camera = camera;
            displayCamera = new GameObject("Wardrobe feed display").AddComponent<Camera>();
            displayCamera.clearFlags = CameraClearFlags.SolidColor;
            displayCamera.backgroundColor = Color.black;
            displayCamera.cullingMask = 0;
            displayCamera.depth = -100;
            displayCamera.allowHDR = false;
            displayCamera.allowMSAA = false;
            previous = camera.targetTexture;
            material = new Material(shader);
            Resize();
        }

        internal void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            Resize();
            Graphics.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), target, material);
        }

        private void Resize()
        {
            int width = Mathf.Max(1, Screen.width);
            int height = Mathf.Max(1, Screen.height);
            if (target != null && target.width == width && target.height == height) return;
            ReleaseTarget();
            target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "Wardrobe camera", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            camera.targetTexture = target;
        }

        internal void Release()
        {
            if (displayCamera != null) Object.Destroy(displayCamera.gameObject);
            ReleaseTarget();
            Object.Destroy(material);
        }

        private void ReleaseTarget()
        {
            if (target == null) return;
            if (camera != null && camera.targetTexture == target) camera.targetTexture = previous;
            target.Release();
            Object.Destroy(target);
        }
    }
}
