using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImHuman.Presentation
{
    internal sealed class ShipWardrobeStage
    {
        private readonly Scene scene;
        private readonly GameObject root;
        private readonly Transform stand;
        private readonly ShipPreviewController ship;
        private readonly ShipWardrobeFeed feed;
        private readonly List<Material> materials = new();
        private float yaw = 8f;
        private bool dragging;
        private Vector2Int lastSize;

        internal SpaceBuddyHelmet Helmet { get; }
        internal bool CloseUp { get; private set; }

        internal ShipWardrobeStage(ShipPreviewController ship)
        {
            this.ship = ship;
            scene = SceneManager.CreateScene("Ship Wardrobe");
            root = new GameObject("Wardrobe compartment");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = new Vector3(0, 0, -2048);

            var alloy = MakeMaterial(new Color(.046f, .073f, .10f), .45f, new Color(.026f, .044f, .059f));
            var walls = MakeMaterial(new Color(.020f, .032f, .052f), .18f, new Color(.010f, .016f, .026f));
            var stripe = MakeMaterial(new Color(.12f, .44f, .52f), .2f, new Color(.09f, .58f, .63f));
            var amber = MakeMaterial(new Color(.38f, .20f, .11f), .2f, new Color(.54f, .14f, .045f));
            Part("Deck", PrimitiveType.Cube, new Vector3(0, -.15f, .25f), new Vector3(9, .3f, 9), alloy);
            Part("Rear bulkhead", PrimitiveType.Cube, new Vector3(0, 2f, -2.35f), new Vector3(9, 4, .24f), walls);
            Part("Port bulkhead", PrimitiveType.Cube, new Vector3(-4.45f, 2f, .25f), new Vector3(.24f, 4, 9), walls);
            Part("Starboard bulkhead", PrimitiveType.Cube, new Vector3(4.45f, 2f, .25f), new Vector3(.24f, 4, 9), walls);
            Part("Overhead panel", PrimitiveType.Cube, new Vector3(0, 3.85f, .25f), new Vector3(9, .25f, 9), walls);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 1.7f - .25f;
                Part("Gear locker", PrimitiveType.Cube, new Vector3(x, 1.32f, -2.05f), new Vector3(1.48f, 2.45f, .53f), alloy);
                Part("Locker recess", PrimitiveType.Cube, new Vector3(x, 1.32f, -1.77f), new Vector3(1.3f, 2.25f, .07f), walls);
                Part("Locker handle", PrimitiveType.Cube, new Vector3(x + .38f, 1.32f, -1.69f), new Vector3(.07f, .27f, .08f), alloy);
                Part("Locker status", PrimitiveType.Cube, new Vector3(x + .36f, 2.24f, -1.71f), new Vector3(.20f, .032f, .06f), i == 1 ? amber : stripe);
                Part("Deck seam", PrimitiveType.Cube, new Vector3(x, .005f, .4f), new Vector3(.022f, .012f, 5.6f), walls);
            }
            Part("Fitting dais trim", PrimitiveType.Cylinder, new Vector3(0, .068f, 0), new Vector3(1.66f, .064f, 1.44f), stripe);
            Part("Fitting dais", PrimitiveType.Cylinder, new Vector3(0, .105f, 0), new Vector3(1.61f, .06f, 1.39f), alloy);
            Part("Overhead strip", PrimitiveType.Cube, new Vector3(0, 3.67f, -.4f), new Vector3(3.0f, .04f, .07f), stripe);
            AddSpot("Face key", new Vector3(-1.1f, 2.7f, 2.3f), new Vector3(0, 1.5f, 0), new Color(.91f, .96f, 1f), 5.0f);
            AddSpot("Soft fill", new Vector3(1.1f, 1.55f, 2.1f), new Vector3(0, 1.35f, 0), new Color(.69f, .83f, 1f), 4.3f);
            AddSpot("Amber rim", new Vector3(.9f, 2.9f, -1.15f), new Vector3(0, 1.1f, 0), new Color(1f, .61f, .34f), 4.2f);

            AddSpot("Locker wash", new Vector3(-1.7f, 3.25f, .25f), new Vector3(-.8f, 1.0f, -2.05f),
                new Color(.57f, .73f, .84f), 4.4f);

            stand = new GameObject("Standing Space Buddy").transform;
            stand.SetParent(root.transform, false);
            stand.localPosition = Vector3.up * .165f;
            var buddy = stand.gameObject.AddComponent<SpaceBuddySeatPreview>();
            buddy.StandingPreview = true;
            buddy.Apply();
            Helmet = buddy.Helmet;

            var shader = Resources.Load<Shader>("Presentation/WardrobeLens");
            if (ship.previewCamera != null && shader != null && shader.isSupported)
                feed = new ShipWardrobeFeed(ship.previewCamera, shader);
            Frame(true);
        }

        internal void SetCloseUp(bool closeUp)
        {
            if (CloseUp == closeUp) return;
            CloseUp = closeUp;
            Frame(false);
        }

        internal void DrawPreview(float panelEdge)
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (lastSize != size) Frame(false);
            feed?.Draw();
            var input = Event.current;
            if (input == null) return;
            if (input.type == EventType.MouseDown && input.button == 0 &&
                input.mousePosition.x >= panelEdge)
            {
                dragging = true;
                input.Use();
            }
            else if (input.type == EventType.MouseDrag && dragging)
            {
                yaw = Mathf.Clamp(yaw - input.delta.x * .48f, -160f, 160f);
                stand.localRotation = Quaternion.Euler(0, yaw, 0);
                input.Use();
            }
            else if (input.rawType == EventType.MouseUp) dragging = false;
        }

        private void Frame(bool cut)
        {
            if (ship.previewCamera == null) return;
            Vector3 focus = CloseUp && Helmet != null ? Helmet.FaceAnchor.position : stand.position + Vector3.up * 1.46f;
            float height = CloseUp ? 1.45f : 3.66f;
            float distance = height / (2f * Mathf.Tan(ship.previewCamera.fieldOfView * Mathf.Deg2Rad * .5f));
            lastSize = new Vector2Int(Screen.width, Screen.height);
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            float horizontalOffset = height * aspect * .20f;
            Vector3 center = focus + Vector3.right * horizontalOffset;
            ship.FrameMenu(center + Vector3.forward * distance, center, cut);
            if (cut) stand.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        internal void Dispose()
        {
            feed?.Release();
            if (root != null) root.SetActive(false);
            foreach (var material in materials) Object.Destroy(material);
            if (scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
        }

        private Material MakeMaterial(Color color, float metal, Color emission = default)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", .40f);
            if (emission != default)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
            }
            materials.Add(material);
            return material;
        }

        private void Part(string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(part.GetComponent<Collider>());
        }

        private void AddSpot(string name, Vector3 localPosition, Vector3 target, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = localPosition;
            light.transform.LookAt(root.transform.TransformPoint(target));
            light.type = LightType.Spot;
            light.range = 7;
            light.spotAngle = 81;
            light.innerSpotAngle = 47;
            light.intensity = intensity;
            light.color = color;
        }
    }
}
