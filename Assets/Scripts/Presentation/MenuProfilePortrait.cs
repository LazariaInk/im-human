using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImHuman.Presentation
{
    // One rendered still per saved profile. No helmet, animation or CCTV filter.
    internal sealed class MenuProfilePortrait : MonoBehaviour
    {
        private Scene scene;
        private GameObject root, subject;
        private Camera camera;
        private Light keyLight, fillLight;
        private RenderTexture target;
        private Coroutine capture;
        private string applied;
        internal Texture Texture => target;

        internal void Refresh(AvatarAppearance appearance)
        {
            string key = JsonUtility.ToJson(appearance);
            if (key == applied) return;
            EnsureStudio();
            if (capture != null) StopCoroutine(capture);
            if (subject != null) { subject.SetActive(false); Destroy(subject); }
            root.SetActive(true);
            subject = new GameObject("Static saved face"); subject.transform.SetParent(root.transform, false);
            var face = CuteMiniPortrait.Create(subject.transform, appearance, default, false);
            if (face == null) { Debug.LogWarning("Profile portrait could not load Cute Mini assets.", this); camera.enabled = false; return; }
            // Derive the front from the expression mesh, instead of assuming the
            // imported FBX shares the astronaut helmet's forward axis.
            var front = BoundsOf(face.transform.GetChild(1).gameObject).center - BoundsOf(face.transform.GetChild(0).gameObject).center;
            front = Vector3.ProjectOnPlane(front, Vector3.up).normalized;
            if (front.sqrMagnitude < .01f) front = Vector3.forward;
            SetLayer(subject.transform);
            var bounds = BoundsOf(subject);
            subject.transform.localScale = Vector3.one * (1.5f / Mathf.Max(.001f, bounds.size.y));
            bounds = BoundsOf(subject);
            subject.transform.position += root.transform.position - bounds.center;
            bounds = BoundsOf(subject);
            camera.transform.position = bounds.center + front * 4;
            camera.transform.LookAt(bounds.center, Vector3.up);
            Vector3 right = Vector3.Cross(Vector3.up, -front).normalized;
            keyLight.transform.position = bounds.center + front * 2 - right * 1.3f + Vector3.up * 1.4f;
            fillLight.transform.position = bounds.center + front * 2 + right * 1.4f + Vector3.up * .35f;
            keyLight.transform.LookAt(bounds.center); fillLight.transform.LookAt(bounds.center);
            camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / camera.aspect) * 1.12f;
            camera.enabled = true;
            applied = key;
            capture = StartCoroutine(CaptureStill());
        }

        private void EnsureStudio()
        {
            if (root != null) return;
            scene = SceneManager.CreateScene("Static profile portrait");
            root = new GameObject("Profile portrait studio"); SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = new Vector3(-8192, 0, 0);
            target = new RenderTexture(256, 304, 24, RenderTextureFormat.ARGB32)
            { name = "Saved face portrait - static", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            target.Create();
            camera = new GameObject("Portrait capture camera").AddComponent<Camera>(); camera.transform.SetParent(root.transform, false);
            camera.orthographic = true; camera.aspect = 256f / 304;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << 31; camera.nearClipPlane = .05f; camera.farClipPlane = 12;
            camera.targetTexture = target; camera.allowHDR = false; camera.allowMSAA = false; camera.enabled = false;
            keyLight = Light("Portrait key", new Vector3(-1.5f, 1.5f, -2), 2.4f);
            fillLight = Light("Portrait fill", new Vector3(1.5f, .4f, -2), 1.3f);
        }
        private Light Light(string name, Vector3 position, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>(); light.transform.SetParent(root.transform, false);
            light.transform.localPosition = position; light.transform.LookAt(root.transform.position);
            light.type = LightType.Spot; light.spotAngle = 65; light.range = 7;
            light.intensity = intensity; light.cullingMask = 1 << 31;
            return light;
        }
        private IEnumerator CaptureStill()
        {
            yield return null;
            yield return null;
            camera.enabled = false; root.SetActive(false); capture = null;
        }
        private static Bounds BoundsOf(GameObject subject)
        {
            var renderers = subject.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
        private static void SetLayer(Transform node)
        { node.gameObject.layer = 31; foreach (Transform child in node) SetLayer(child); }
        private void OnDestroy()
        {
            if (capture != null) StopCoroutine(capture);
            if (root != null) root.SetActive(false);
            if (camera != null) camera.targetTexture = null;
            if (target != null) { target.Release(); Destroy(target); }
            if (scene.IsValid() && scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
        }
    }
}
