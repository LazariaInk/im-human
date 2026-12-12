using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ImHuman.Presentation
{
    // A self-contained runtime set. It sits outside the match camera's far plane.
    internal sealed class ShipEmergencyStage
    {
        internal static readonly Vector3 Origin = new(0, 0, 2048);
        internal static readonly Vector3 Deck = Origin + new Vector3(.65f, .34f, 0);
        private readonly List<Material> materials = new();
        private readonly List<Light> suspendedLights = new();
        private readonly Scene scene;
        private readonly Light spot;
        private readonly Material lens;
        private readonly Light faceFill;
        private readonly Light rim;
        private AmbientMode previousAmbientMode;
        private Color previousAmbientLight;
        private float previousReflectionIntensity;
        private bool visible;

        internal Transform Root { get; }

        internal ShipEmergencyStage()
        {
            scene = SceneManager.CreateScene("Emergency stage · menu");
            var root = new GameObject("Emergency stage");
            SceneManager.MoveGameObjectToScene(root, scene);
            Root = root.transform;
            Root.position = Origin;

            var steel = Material(new Color(.033f, .038f, .046f), .24f);
            var wall = Material(new Color(.012f, .015f, .019f), .08f);
            var trim = Material(new Color(.10f, .077f, .066f), .28f);
            lens = Material(new Color(.32f, .33f, .34f), .15f);
            lens.EnableKeyword("_EMISSION");
            Part("Floor", PrimitiveType.Cube, new Vector3(0, -.12f, -.6f), new Vector3(11, .24f, 9), steel);
            Part("Back bulkhead", PrimitiveType.Cube, new Vector3(0, 2.4f, 2.6f), new Vector3(11, 4.8f, .24f), wall);
            Part("Left bulkhead", PrimitiveType.Cube, new Vector3(-5.4f, 2.4f, -.6f), new Vector3(.24f, 4.8f, 9), wall);
            Part("Right bulkhead", PrimitiveType.Cube, new Vector3(5.4f, 2.4f, -.6f), new Vector3(.24f, 4.8f, 9), wall);
            Part("Ceiling", PrimitiveType.Cube, new Vector3(0, 4.75f, -.6f), new Vector3(11, .2f, 9), wall);
            for (int i = -2; i <= 2; i++)
                Part("Bulkhead rib", PrimitiveType.Cube, new Vector3(i * 2.08f, 2.4f, 2.39f),
                    new Vector3(.16f, 4.7f, .28f), steel);
            Part("Raised stage", PrimitiveType.Cylinder, new Vector3(.65f, .17f, 0), new Vector3(2.55f, .17f, 2.35f), steel);
            Part("Stage lip", PrimitiveType.Cylinder, new Vector3(.65f, .278f, 0), new Vector3(2.59f, .025f, 2.39f), trim);
            Part("Lamp suspension", PrimitiveType.Cylinder, new Vector3(.65f, 3.99f, 0), new Vector3(.09f, .77f, .09f), steel);
            Part("Emergency lamp housing", PrimitiveType.Cylinder, new Vector3(.65f, 3.18f, 0), new Vector3(.64f, .13f, .64f), steel);
            Part("Lamp lens", PrimitiveType.Sphere, new Vector3(.65f, 3.07f, 0), new Vector3(.53f, .17f, .53f), lens);
            spot = AddLight("Emergency spotlight", LightType.Spot, new Vector3(.65f, 2.96f, 0), new Color(.84f, .89f, 1f), 4f);
            spot.transform.localRotation = Quaternion.Euler(90, 0, 0);
            spot.spotAngle = 46;
            spot.innerSpotAngle = 33;
            spot.shadows = LightShadows.Soft;
            rim = AddLight("Faint silhouette light", LightType.Point, new Vector3(1.85f, 1.85f, 1.28f),
                new Color(.35f, .41f, .56f), 4f);
            rim.intensity = .075f;
            faceFill = AddLight("Stage bounce", LightType.Spot, new Vector3(1.20f, 1.35f, -1.62f),
                new Color(.73f, .82f, 1f), 3f);
            faceFill.transform.LookAt(Deck + Vector3.up * 1.05f);
            faceFill.spotAngle = 43;
        }

        internal void Show()
        {
            if (visible) return;
            visible = true;
            Root.gameObject.SetActive(true);
            previousAmbientMode = RenderSettings.ambientMode;
            previousAmbientLight = RenderSettings.ambientLight;
            previousReflectionIntensity = RenderSettings.reflectionIntensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.045f, .045f, .045f);
            RenderSettings.reflectionIntensity = .08f;
            foreach (var light in Object.FindObjectsByType<Light>())
            {
                if (light.type != LightType.Directional || !light.enabled || light.gameObject.scene == scene) continue;
                suspendedLights.Add(light);
                light.enabled = false;
            }
            Illuminate(0);
        }

        internal void Illuminate(float elapsed)
        {
            float wake = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - .65f) / 1.3f));
            float pulse = .54f + .46f * Mathf.Cos((elapsed - 1.95f) * Mathf.PI * 2 / 4.8f);
            float level = Mathf.Lerp(.09f, .42f + .58f * pulse, wake);
            spot.intensity = 8.5f * level;
            faceFill.intensity = 1.9f * level;
            lens.SetColor("_EmissionColor", new Color(.78f, .85f, .95f) * level);
        }

        internal void Hide()
        {
            Root.gameObject.SetActive(false);
            if (!visible) return;
            visible = false;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientLight = previousAmbientLight;
            RenderSettings.reflectionIntensity = previousReflectionIntensity;
            foreach (var light in suspendedLights)
                if (light != null) light.enabled = true;
            suspendedLights.Clear();
        }

        internal void PhotoLighting(int look, float time)
        {
            var key = look == 1 ? new Color(1f, .12f, .07f) :
                look == 2 ? new Color(1f, .73f, .44f) : new Color(.48f, .83f, 1f);
            float pulse = .88f + .12f * Mathf.Sin(time * .7f);
            spot.color = key;
            spot.intensity = (look == 1 ? 13 : 10) * pulse;
            spot.spotAngle = 54;
            faceFill.color = look == 1 ? new Color(.34f, .52f, 1f) : new Color(.73f, .84f, 1f);
            faceFill.intensity = look == 1 ? 1.3f : 2.8f;
            rim.color = look == 2 ? new Color(.15f, .65f, 1f) : new Color(.13f, .52f, 1f);
            rim.intensity = 2.2f;
            lens.SetColor("_EmissionColor", key * 1.8f);
        }

        internal void Dispose()
        {
            if (Root != null) Hide();
            foreach (var material in materials) Object.Destroy(material);
            if (Application.isPlaying && scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
        }

        private Material Material(Color color, float metallic)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", .38f);
            materials.Add(material);
            return material;
        }

        private void Part(string name, PrimitiveType shape, Vector3 position, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(Root, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(part.GetComponent<Collider>());
        }

        private Light AddLight(string name, LightType type, Vector3 position, Color color, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(Root, false);
            light.transform.localPosition = position;
            light.type = type;
            light.color = color;
            light.range = range;
            return light;
        }
    }
}
