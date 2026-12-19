using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImHuman.Presentation
{
    /// <summary>Space Buddy crew staging. Team palette is independent of HUMAN/AI identity.</summary>
    [DisallowMultipleComponent]
    public sealed class SpaceBuddySeatPreview : MonoBehaviour
    {
        public bool PreviewActive { get; private set; }
        public Transform Head { get; private set; }
        public SpaceBuddySeatedIdle Idle { get; private set; }
        public SpaceBuddyHelmet Helmet { get; private set; }
        public bool BlueTeam => transform.position.z < 0;
        [SerializeField] private bool reclining;
        [SerializeField] private bool arcadePose;
        internal bool ArcadePose => arcadePose;
        internal bool StandingPreview { private get; set; }
        private GameObject model;
        private readonly List<GameObject> originals = new List<GameObject>();
        private readonly List<Material> ownedMaterials = new List<Material>();
        private ArmPose[] arms;
        private ArmPose supportingArm;
        private sealed class ArmPose
        {
            public Transform upper, lower, hand;
            public Quaternion upperRest, lowerRest, wristRest;
            public float side;
        }

        private void Start() { Apply(); }

        public void Apply()
        {
            if (PreviewActive) return;
            var prefab = Resources.Load<GameObject>("SpaceBuddy/SpaceBuddyPrepared");
            if (prefab == null)
            {
                Debug.LogWarning("Space Buddy is not imported yet. Wait for glTFast/package import, then restart Play. Original astronaut retained.", this);
                return;
            }
            try
            {
                model = Instantiate(prefab, transform, false);
                model.name = BlueTeam ? "Space Buddy - Vintage Blue" : "Space Buddy - Dusty Coral";
                foreach (Animator animator in model.GetComponentsInChildren<Animator>()) animator.enabled = false;
                foreach (Animation animation in model.GetComponentsInChildren<Animation>()) animation.enabled = false;
                RestoreBindPose();
                PoseAndFit();
                OpaqueVisor();
                DyeSuit();
                Idle = model.AddComponent<SpaceBuddySeatedIdle>();
                Idle.Configure(Bone("Spine1"), Bone("Neck"), Head, MaintainHands, Guid.NewGuid().GetHashCode());
                Idle.SetSeat(transform);
                Idle.StandingPreview = StandingPreview;
                Idle.Reclining = reclining;
                model.AddComponent<CrewEmoteView>().Configure(Head, Idle);
                Helmet = model.AddComponent<SpaceBuddyHelmet>();
                Helmet.Configure(Head, Bone("VisorHinge"), transform, Idle);
                string[] body = { "Torso", "Helmet rim", "Visor", "Chest panel", "Status light", "Arm", "Glove", "Thigh", "Shin", "Boot" };
                foreach (Transform child in transform)
                    if (body.Contains(child.name) && child.gameObject.activeSelf)
                    {
                        originals.Add(child.gameObject);
                        child.gameObject.SetActive(false);
                    }
                PreviewActive = true;
                Debug.Log("Space Buddy crew member ready: " + name + (BlueTeam ? " / Vintage Blue" : " / Dusty Coral"), this);
            }
            catch (Exception exception)
            {
                if (model != null)
                {
                    model.SetActive(false);
                    if (Application.isPlaying) Destroy(model); else DestroyImmediate(model);
                }
                foreach (GameObject original in originals) if (original != null) original.SetActive(true);
                Debug.LogException(exception, this);
            }
        }

        private static int Depth(Transform bone)
        {
            int depth = 0;
            while (bone.parent != null) { bone = bone.parent; depth++; }
            return depth;
        }

        private void RestoreBindPose()
        {
            // The GLB's default node rotations are a salsa frame. Recover rest transforms from skin bind poses.
            var world = new Dictionary<Transform, Matrix4x4>();
            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Matrix4x4[] bind = renderer.sharedMesh.bindposes;
                Transform[] bones = renderer.bones;
                for (int i = 0; i < Mathf.Min(bind.Length, bones.Length); i++)
                    if (bones[i] != null) world[bones[i]] = renderer.transform.localToWorldMatrix * bind[i].inverse;
                renderer.updateWhenOffscreen = true;
            }
            if (world.Count == 0) throw new InvalidOperationException("Space Buddy has no usable skin/bind pose.");
            foreach (Transform bone in world.Keys.OrderBy(Depth))
            {
                Matrix4x4 local = bone.parent.worldToLocalMatrix * world[bone];
                bone.localPosition = local.GetColumn(3);
                bone.localRotation = local.rotation;
                bone.localScale = local.lossyScale;
            }
        }

        private Transform Bone(string suffix)
        {
            return model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t =>
                new string(t.name.Where(char.IsLetterOrDigit).ToArray()).EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("Space Buddy bone missing: " + suffix);
        }

        private static void Aim(Transform bone, Transform child, Vector3 target)
        {
            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude > .000001f) bone.rotation = Quaternion.FromToRotation(current, target) * bone.rotation;
        }

        private void PoseAndFit()
        {
            Bounds complete = new Bounds();
            bool hasBounds = false;
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Bounds bounds = skin.sharedMesh.bounds;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 point = skin.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z)));
                            if (!hasBounds) { complete = new Bounds(point, Vector3.zero); hasBounds = true; }
                            else complete.Encapsulate(point);
                        }
            }
            float height = complete.size.y;
            if (height < .001f) throw new InvalidOperationException("Space Buddy bounds are invalid.");
            model.transform.localScale *= 2.15f / height;
            Head = Bone("Head");
            Transform eye = model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "EyeL");
            Vector3 faceDirection = eye != null ? eye.position - Head.position : -model.transform.forward;
            faceDirection = Vector3.ProjectOnPlane(faceDirection, transform.up);
            if (faceDirection.sqrMagnitude > .000001f)
                model.transform.rotation = Quaternion.FromToRotation(faceDirection, transform.forward) * model.transform.rotation;
            if (StandingPreview)
            {
                PoseStanding(complete.min.y, height);
                return;
            }
            Transform hips = Bone("Hips");
            Aim(hips, Bone("Spine"), transform.up);
            Aim(Bone("Spine"), Bone("Spine1"), transform.up);
            Aim(Bone("Spine1"), Bone("Spine2"), transform.up);
            Aim(Bone("Neck"), Head, transform.up);
            if (arcadePose)
            {
                Transform spine = Bone("Spine");
                spine.rotation = Quaternion.AngleAxis(12, transform.right) * spine.rotation;
                Head.rotation = Quaternion.AngleAxis(8, transform.right) * Head.rotation;
            }
            Vector3 hipOffset = reclining ? new Vector3(0, .29f, -.04f) : new Vector3(0, .70f, -.06f);
            model.transform.position += transform.TransformPoint(hipOffset) - hips.position;
            var armList = new List<ArmPose>();
            foreach (string side in new[] { "Left", "Right" })
            {
                Transform thigh = Bone(side + "UpLeg"), calf = Bone(side + "Leg"), foot = Bone(side + "Foot"), toe = Bone(side + "ToeBase");
                Aim(thigh, calf, reclining ? -transform.up + transform.forward * .35f : transform.forward - transform.up * .18f);
                Aim(calf, foot, reclining ? -transform.up - transform.forward * .25f : -transform.up);
                Aim(foot, toe, reclining ? -transform.up + transform.forward * .5f : transform.forward);
                var arm = new ArmPose
                {
                    upper = Bone(side + "Arm"), lower = Bone(side + "ForeArm"), hand = Bone(side + "Hand"),
                    // Infer actual side after import instead of assuming glTF handedness.
                };
                arm.side = Mathf.Sign(transform.InverseTransformPoint(arm.upper.position).x);
                if (arm.side == 0) arm.side = side == "Left" ? -1 : 1;
                arm.upperRest = arm.upper.localRotation;
                arm.lowerRest = arm.lower.localRotation;
                arm.wristRest = arm.hand.localRotation;
                armList.Add(arm);
            }
            arms = armList.ToArray();
            if (reclining)
            {
                const float pitchAngle = -84;
                float rollAngle = BlueTeam ? -56 : 56;
                Quaternion pitch = Quaternion.AngleAxis(pitchAngle, transform.right);
                Quaternion roll = Quaternion.AngleAxis(rollAngle, transform.forward);
                model.transform.RotateAround(hips.position, transform.right, pitchAngle);
                model.transform.RotateAround(hips.position, transform.forward, rollAngle);
                supportingArm = arms.OrderBy(arm => arm.upper.position.y).First();
                Transform face = Bone("EyeL");
                Vector3 look = roll * pitch * transform.forward + transform.forward * .42f;
                Aim(Head, face, look);
            }
            MaintainHands();
        }

        private void PoseStanding(float originalFloor, float originalHeight)
        {
            foreach (string side in new[] { "Left", "Right" })
            {
                Transform upper = Bone(side + "Arm"), lower = Bone(side + "ForeArm"), hand = Bone(side + "Hand");
                float outward = Mathf.Sign(transform.InverseTransformPoint(upper.position).x);
                Aim(upper, lower, -transform.up + transform.right * (outward * .29f));
                Aim(lower, hand, -transform.up + transform.forward * .29f);
            }
            float floor = transform.position.y + (originalFloor - transform.position.y) * (2.15f / originalHeight);
            model.transform.position += Vector3.up * (transform.position.y - floor);
        }

        private void MaintainHands()
        {
            if (arms == null || this == null) return;
            foreach (ArmPose arm in arms)
            {
                if (arm.upper == null || arm.lower == null || arm.hand == null) continue;
                arm.upper.localRotation = arm.upperRest;
                arm.lower.localRotation = arm.lowerRest;
                arm.hand.localRotation = arm.wristRest;
                Vector3 shoulder = arm.upper.position;
                float a = Vector3.Distance(shoulder, arm.lower.position);
                float b = Vector3.Distance(arm.lower.position, arm.hand.position);
                if (a < .0001f || b < .0001f) continue;
                // Hands rest beside the thighs, above the armrests, rather than pointing at the belly.
                Vector3 gesture = Idle != null ? Idle.HandOffset(arm.side) : Vector3.zero;
                Vector3 target = transform.TransformPoint(new Vector3(arm.side * .43f, .84f, .30f) + gesture);
                Vector3 hint = transform.TransformPoint(new Vector3(arm.side * .68f, .99f, -.14f));
                if (arcadePose)
                {
                    target = transform.TransformPoint(new Vector3(arm.side * .31f, .86f, .46f) + gesture);
                    hint = transform.TransformPoint(new Vector3(arm.side * .54f, .91f, .05f));
                }
                if (reclining)
                {
                    if (arm == supportingArm)
                    {
                        target = Head.position + Vector3.right * .27f - transform.up * .28f + transform.forward * .14f;
                        hint = transform.TransformPoint(new Vector3(BlueTeam ? .22f : -.22f, .13f, -.30f));
                    }
                    else
                    {
                        target = transform.TransformPoint(new Vector3(arm.side * .19f, .44f, .36f));
                        hint = transform.TransformPoint(new Vector3(arm.side * .44f, .46f, .09f));
                    }
                }
                Vector3 direction = (target - shoulder).normalized;
                float distance = Mathf.Clamp(Vector3.Distance(shoulder, target), Mathf.Abs(a - b) + .0001f, a + b - .0001f);
                Vector3 pole = Vector3.ProjectOnPlane(hint - shoulder, direction).normalized;
                if (pole.sqrMagnitude < .001f) pole = transform.right * arm.side;
                float cos = Mathf.Clamp((a * a + distance * distance - b * b) / (2 * a * distance), -1, 1);
                Vector3 elbow = shoulder + direction * (a * cos) + pole * (a * Mathf.Sqrt(1 - cos * cos));
                Aim(arm.upper, arm.lower, elbow - shoulder);
                Aim(arm.lower, arm.hand, shoulder + direction * distance - arm.lower.position);
                arm.hand.localRotation = arm.wristRest;
            }
        }

        private void OpaqueVisor()
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || materials[i].name.IndexOf("Visor", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var visor = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Space Buddy opaque visor" };
                    visor.SetColor("_BaseColor", new Color(.025f, .10f, .16f, 1));
                    visor.SetFloat("_Metallic", .65f);
                    visor.SetFloat("_Smoothness", .85f);
                    visor.SetFloat("_Cull", 0);
                    ownedMaterials.Add(visor);
                    materials[i] = visor;
                }
                renderer.sharedMaterials = materials;
            }
            foreach (Transform child in model.GetComponentsInChildren<Transform>())
                if (child.name == "EyeL" || child.name == "EyeR") child.gameObject.SetActive(false);
        }

        private void DyeSuit()
        {
            Color vintage = BlueTeam ? new Color(.16f, .48f, .90f) : new Color(.90f, .22f, .20f);
            var tinted = new Dictionary<Material, Material>();
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                Material[] list = renderer.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                {
                    Material source = list[i];
                    if (source == null || source.name.IndexOf("Visor", StringComparison.OrdinalIgnoreCase) >= 0
                        || source.name.IndexOf("Padding", StringComparison.OrdinalIgnoreCase) >= 0
                        || source.name.IndexOf("OriginalPortrait", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (!tinted.TryGetValue(source, out Material material))
                    {
                        material = new Material(source) { name = BlueTeam ? "Vintage Blue suit" : "Dusty Coral suit" };
                        foreach (string property in new[] { "baseColorFactor", "_BaseColor", "_Color" })
                            if (material.HasProperty(property)) material.SetColor(property, vintage);
                        if (material.HasProperty("metallicFactor")) material.SetFloat("metallicFactor", .18f);
                        if (material.HasProperty("roughnessFactor")) material.SetFloat("roughnessFactor", .65f);
                        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", .18f);
                        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .35f);
                        tinted[source] = material;
                        ownedMaterials.Add(material);
                    }
                    list[i] = material;
                }
                renderer.sharedMaterials = list;
            }
        }

        private void OnDestroy()
        {
            foreach (Material material in ownedMaterials)
                if (material != null)
                {
                    if (Application.isPlaying) Destroy(material); else DestroyImmediate(material);
                }
        }
    }
}
