using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ImHuman.Presentation
{
    /// <summary>Articulated imported visor, dark inner shell, and reveal-only human portrait.</summary>
    public sealed class SpaceBuddyHelmet : MonoBehaviour
    {
        public bool IsReady { get; private set; }
        public bool IsOpen { get; private set; }
        public Transform FaceAnchor { get; private set; }
        private Transform head, hinge, seat;
        private Quaternion closed;
        private Bounds visorOpening;
        private Vector3 hingeAxis;
        private GameObject portrait;
        private GameObject customPortrait;
        private GameObject interior;
        private AiHelmetMonitor monitor;
        public void SetAiOutcome(bool identified) { monitor?.SetExpression(!identified, identified); }

        /// <summary>The Cute Mini or Sunbox portrait created by ApplyAppearance, if any.</summary>
        internal GameObject CustomPortrait => customPortrait;

        public bool ApplyAppearance(AvatarAppearance appearance)
        {
            if (!IsReady) return false;
            GameObject replacement;
            if (appearance.useSunbox)
            {
                if (!AvatarPortrait.TryCreate(portrait.transform, appearance, out var sunbox)) return false;
                replacement = sunbox.gameObject;
            }
            else
            {
                replacement = CuteMiniPortrait.Create(portrait.transform, appearance, visorOpening);
                if (replacement == null) return false;
            }

            RestoreOriginalAppearance();
            customPortrait = replacement;
            foreach (Transform child in portrait.transform)
                child.gameObject.SetActive(child == replacement.transform);
            return true;
        }

        public void RestoreOriginalAppearance()
        {
            if (customPortrait == null) return;
            customPortrait.SetActive(false);
            Destroy(customPortrait);
            customPortrait = null;
            foreach (Transform child in portrait.transform)
                if (child.name is "OriginalHumanFace" or "OriginalHumanPadding" or "EyeL" or "EyeR")
                    child.gameObject.SetActive(true);
        }
        private SpaceBuddySeatedIdle idle;
        private readonly List<Material> materials = new List<Material>();
        private Mesh liner;
        private AudioSource motor;
        private AudioClip motorClip;
        private const float MotorVolume = .16f;
        private float openness;
        private bool shownHuman;
        private bool menuGlass;
        private Renderer[] visorRenderers;
        private Material[][] opaqueVisorMaterials;
        private UnityEngine.Rendering.ShadowCastingMode[] opaqueVisorShadows;
        private Material raisedGlass;
        private bool raisedGlassVisible;

        // Only the separate menu mascot calls this. Match conceal/reveal stays opaque.
        internal void ShowMenuHumanThroughGlass()
        {
            if (!IsReady) return;
            SetOpen(0, true);
            portrait.SetActive(true); interior.SetActive(false); monitor?.SetVisible(false);
            if (menuGlass) return;
            menuGlass = true;
            foreach (var renderer in hinge.GetComponentsInChildren<Renderer>())
            {
                var glass = Material("Menu-only transparent visor", new Color(.70f, .89f, .96f, .055f), 0, .62f);
                glass.SetFloat("_Surface", 1); glass.SetFloat("_Blend", 0); glass.SetFloat("_ZWrite", 0);
                glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                glass.SetShaderPassEnabled("ShadowCaster", false);
                renderer.sharedMaterial = glass;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public void Configure(Transform headBone, Transform visorHinge, Transform seatRoot, SpaceBuddySeatedIdle motion)
        {
            if (IsReady) return;
            head = headBone; hinge = visorHinge; seat = seatRoot; idle = motion;
            closed = hinge.localRotation;
            visorRenderers = hinge.GetComponentsInChildren<Renderer>();
            opaqueVisorMaterials = new Material[visorRenderers.Length][];
            opaqueVisorShadows = new UnityEngine.Rendering.ShadowCastingMode[visorRenderers.Length];
            for (int i = 0; i < visorRenderers.Length; i++)
            {
                opaqueVisorMaterials[i] = visorRenderers[i].sharedMaterials;
                opaqueVisorShadows[i] = visorRenderers[i].shadowCastingMode;
            }
            raisedGlass = Material("Raised visor blue glass", new Color(.58f, .79f, .95f, .10f), 0, .7f);
            raisedGlass.SetFloat("_Surface", 1); raisedGlass.SetFloat("_Blend", 0); raisedGlass.SetFloat("_ZWrite", 0);
            raisedGlass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            raisedGlass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            raisedGlass.SetFloat("_Cull", 0);
            raisedGlass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            raisedGlass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            raisedGlass.SetShaderPassEnabled("ShadowCaster", false);
            hingeAxis = head.InverseTransformDirection(seat.right).normalized;
            var filter = hinge.GetComponentInChildren<MeshFilter>();
            if (filter == null) throw new System.InvalidOperationException("Prepared model has no rigid visor mesh.");
            Bounds meshBounds = filter.sharedMesh.bounds;
            Bounds opening = new Bounds(head.InverseTransformPoint(filter.transform.TransformPoint(meshBounds.center)), Vector3.zero);
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        opening.Encapsulate(head.InverseTransformPoint(filter.transform.TransformPoint(meshBounds.center
                            + Vector3.Scale(meshBounds.extents, new Vector3(x, y, z)))));
            visorOpening = opening;
            Material dark = Material("Helmet interior", new Color(.018f, .027f, .037f), 0, .2f);
            FaceAnchor = new GameObject("Face camera focus").transform;
            FaceAnchor.SetParent(head, false);
            FaceAnchor.localPosition = new Vector3(opening.center.x, opening.center.y, opening.min.z + opening.size.z * .3f);
            dark.SetFloat("_Cull", 0);
            liner = BuildLiner(opening);
            interior = new GameObject("Empty helmet interior", typeof(MeshFilter), typeof(MeshRenderer));
            interior.transform.SetParent(head, false);
            interior.GetComponent<MeshFilter>().sharedMesh = liner;
            interior.GetComponent<MeshRenderer>().sharedMaterial = dark;
            interior.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            BindOriginalPortrait();
            monitor = gameObject.AddComponent<AiHelmetMonitor>();
            monitor.Configure(head);
            motor = gameObject.AddComponent<AudioSource>();
            motor.spatialBlend = .45f;
            motor.volume = MotorVolume;
            motor.playOnAwake = false;
            motorClip = MotorSound();
            IsReady = true;
            SetOpen(0, false);
        }

        public IEnumerator Reveal(bool human)
        {
            if (!IsReady) yield break;
            idle.SetActivity(CrewActivity.Reveal);
            monitor?.SetExpression(false, false);
            var opening = Resources.Load<AudioClip>("ShipAudio/UX/deschide-viziera") ?? motorClip;
            if (Application.isPlaying) motor.PlayOneShot(opening);
            for (float t = 0; t < 1.25f; t += Time.deltaTime)
            {
                SetOpen(Mathf.SmoothStep(0, 1, t / 1.25f), human);
                yield return null;
            }
            SetOpen(1, human);
            if (Application.isPlaying)
            {
                float fade = motor.volume;
                for (float elapsed = 0; elapsed < .12f && motor.isPlaying; elapsed += Time.deltaTime)
                {
                    motor.volume = fade * (1 - elapsed / .12f);
                    yield return null;
                }
                motor.Stop();
                motor.volume = fade;
            }
        }

        public void SetOpen(float amount, bool human)
        {
            if (!IsReady) return;
            amount = Mathf.Clamp01(amount);
            openness = amount;
            shownHuman = human;
            hinge.localRotation = Quaternion.AngleAxis(-112f * amount, hingeAxis) * closed;
            bool transparent = amount > .03f;
            if (!menuGlass && transparent != raisedGlassVisible)
            {
                raisedGlassVisible = transparent;
                for (int i = 0; i < visorRenderers.Length; i++)
                {
                    var renderer = visorRenderers[i];
                    if (transparent)
                    {
                        var glassSlots = new Material[opaqueVisorMaterials[i].Length];
                        for (int slot = 0; slot < glassSlots.Length; slot++) glassSlots[slot] = raisedGlass;
                        renderer.sharedMaterials = glassSlots;
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    else
                    {
                        renderer.sharedMaterials = opaqueVisorMaterials[i];
                        renderer.shadowCastingMode = opaqueVisorShadows[i];
                    }
                }
            }
            bool showPortrait = human && amount > .03f;
            portrait.SetActive(showPortrait);
            interior.SetActive(!showPortrait);
            monitor?.SetVisible(!human && amount > .65f);
            IsOpen = amount > .01f;
        }

        public IEnumerator Conceal()
        {
            if (!IsReady) yield break;
            float start = openness;
            bool human = shownHuman;
            idle.SetActivity(CrewActivity.Reveal);
            if (Application.isPlaying && start > .01f) motor.PlayOneShot(motorClip);
            for (float t = 0; t < .8f; t += Time.deltaTime)
            {
                SetOpen(Mathf.Lerp(start, 0, Mathf.SmoothStep(0, 1, t / .8f)), human);
                yield return null;
            }
            Close();
        }

        public void Close()
        {
            if (motor != null)
            {
                motor.Stop();
                motor.volume = MotorVolume;
            }
            if (!IsReady) return;
            SetOpen(0, false);
            idle.SetActivity(CrewActivity.Idle);
        }

        private Mesh BuildLiner(Bounds bounds)
        {
            const int rings = 14, segments = 48;
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            float rx = bounds.size.x * .49f, ry = bounds.size.y * .49f;
            float front = bounds.min.z + .15f;
            float depth = bounds.size.z * .85f;
            for (int r = 0; r <= rings; r++)
            {
                float phi = (1f - r / (float)rings) * Mathf.PI / 2;
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s * Mathf.PI * 2 / segments;
                    vertices.Add(new Vector3(bounds.center.x + rx * Mathf.Sin(phi) * Mathf.Cos(angle),
                        bounds.center.y + ry * Mathf.Sin(phi) * Mathf.Sin(angle), front - depth * Mathf.Cos(phi)));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    int a = r * (segments + 1) + s, b = a + segments + 1;
                    indices.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var mesh = new Mesh { name = "Space Buddy inner helmet bowl" };
            mesh.SetVertices(vertices); mesh.SetTriangles(indices, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private void BindOriginalPortrait()
        {
            portrait = new GameObject("Human portrait - reveal only");
            portrait.transform.SetParent(head, false);
            portrait.SetActive(false);
            foreach (string name in new[] { "OriginalHumanFace", "OriginalHumanPadding", "EyeL", "EyeR" })
            {
                Transform part = head.Find(name);
                if (part == null)
                {
                    Debug.LogWarning("Space Buddy portrait part missing: " + name, this);
                    continue;
                }
                part.SetParent(portrait.transform, false);
                part.gameObject.SetActive(true);
            }
        }

        private Material Material(string name, Color color, float metallic, float smoothness)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color); material.SetFloat("_Metallic", metallic); material.SetFloat("_Smoothness", smoothness);
            materials.Add(material);
            return material;
        }

        private static AudioClip MotorSound()
        {
            const int rate = 16000, count = 7200;
            var samples = new float[count];
            var noise = new System.Random(71);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate, envelope = Mathf.Sin(Mathf.PI * i / count);
                samples[i] = envelope * (.16f * Mathf.Sin(2 * Mathf.PI * (150 * t + 80 * t * t)) + ((float)noise.NextDouble() - .5f) * .025f);
            }
            var clip = AudioClip.Create("Soft visor mechanism", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            foreach (Material material in materials) Release(material);
            Release(liner); Release(motorClip);
        }
        private static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
    }
}

