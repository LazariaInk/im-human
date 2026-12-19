using UnityEngine;
using UnityEngine.Rendering;

namespace HumanScenes.Visuals
{
    [DisallowMultipleComponent]
    public sealed class SpecimenStruggle : MonoBehaviour
    {
        [Range(0, 1)] public float effort = 0.85f;
        [Range(4, 20)] public float cycleSeconds = 8.5f;
        public Material saliva;
        [Tooltip("Offset from the tip of jaw_big, in model coordinates.")]
        public Vector3 lipOffset;
        [Range(0, 0.15f)] public float strandLength = 0.065f;

        struct Joint
        {
            public Transform bone;
            readonly Quaternion rest;

            public Joint(Transform t)
            {
                bone = t;
                rest = t ? t.localRotation : Quaternion.identity;
            }

            public void Bend(float x = 0, float y = 0, float z = 0)
            {
                if (bone) bone.localRotation = rest * Quaternion.Euler(x, y, z);
            }

            // Rotate the limb toward the front of the tube in the parent's basis.
            public void Reach(Transform tip, Vector3 forward, float angle)
            {
                if (!bone || !tip) return;
                Bend();
                var parent = bone.parent;
                var axis = Vector3.Cross(parent.InverseTransformVector(tip.position - bone.position),
                                         parent.InverseTransformVector(forward));
                if (axis.sqrMagnitude > 1e-10f)
                    bone.localRotation = Quaternion.AngleAxis(angle, axis.normalized) * rest;
            }
        }

        Joint chest, head, neck, jaw, mouth, left, right, elbowL, elbowR;
        Transform handL, handR, effects, drop;
        LineRenderer thread;
        float elapsed;

        void OnEnable()
        {
            var bones = GetComponentsInChildren<Transform>(true);
            Transform Find(string key) => System.Array.Find(bones, t => t.name == key);
            chest = new Joint(Find("chest"));
            neck = new Joint(Find("neck"));
            head = new Joint(Find("head"));
            mouth = new Joint(Find("mouth"));
            jaw = new Joint(Find("jaw_big"));
            left = new Joint(Find("upper_arm.L"));
            right = new Joint(Find("upper_arm.R"));
            elbowL = new Joint(Find("forearm.L"));
            elbowR = new Joint(Find("forearm.R"));
            handL = Find("hand.L");
            handR = Find("hand.R");
            elapsed = 0;
            if (!jaw.bone || !saliva) return;

            effects = new GameObject("Saliva").transform;
            effects.SetParent(transform, false);
            thread = effects.gameObject.AddComponent<LineRenderer>();
            thread.sharedMaterial = saliva;
            thread.useWorldSpace = true;
            thread.positionCount = 5;
            thread.startWidth = .005f;
            thread.endWidth = .002f;
            thread.shadowCastingMode = ShadowCastingMode.Off;
            thread.receiveShadows = false;
            drop = new GameObject("Droplet", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            drop.SetParent(effects, false);
            drop.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var renderer = drop.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = saliva;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            UpdateSaliva(0);
        }

        static float Pulse(float phase, float start, float peak, float end)
        {
            float u = phase < peak ? Mathf.InverseLerp(start, peak, phase)
                                   : Mathf.InverseLerp(end, peak, phase);
            return u * u * (3 - 2 * u);
        }

        void LateUpdate()
        {
            elapsed += Time.deltaTime;
            float t = elapsed / Mathf.Max(4, cycleSeconds) % 1;
            float a = Pulse(t, .28f, .34f, .43f);
            float b = Pulse(t, .45f, .49f, .65f);
            float push = a + b;
            float recoil = Pulse(t, .21f, .28f, .34f) + Pulse(t, .61f, .68f, .82f);
            float breath = Mathf.Sin(4 * Mathf.PI * t);
            float scan = Mathf.Sin(2 * Mathf.PI * t);
            float k = effort * Mathf.SmoothStep(0, 1, elapsed * 2);
            float shake = push * Mathf.Sin(2 * Mathf.PI * 37 * t);
            chest.Bend(k * (1.4f * breath + 5 * push - 3 * recoil), k * 3 * (a - b));
            neck.Bend(k * (6 * push - 3 * recoil), k * (6 * scan + shake));
            head.Bend(k * (3 * breath - 8 * push), k * 4 * scan, k * (4 * (a - b) + 2 * shake));
            jaw.Bend(k * (2 + 2 * breath + 14 * push + shake));
            mouth.Bend(k * (1 + breath + 4 * push));
            left.Reach(elbowL.bone, transform.forward, k * (16 * a + 10 * b));
            right.Reach(elbowR.bone, transform.forward, k * (9 * a + 17 * b));
            elbowL.Reach(handL, transform.forward, k * 12 * push);
            elbowR.Reach(handR, transform.forward, k * 12 * push);
            if (effects) UpdateSaliva(push);
        }

        void UpdateSaliva(float push)
        {
            effects.gameObject.SetActive(strandLength > 0);
            if (strandLength <= 0) return;
            Vector3 lip = jaw.bone.TransformPoint(Vector3.up * .092f + lipOffset);
            float phase = elapsed / 2.45f % 1;
            float grow = Mathf.SmoothStep(0, 1, phase / .79f);
            float fall = Mathf.Clamp01((phase - .79f) / .21f);
            float length = strandLength * (.14f + .86f * grow) * (1 - .86f * Mathf.SmoothStep(0, 1, fall * 4));
            Vector3 sway = transform.right * (.006f * Mathf.Sin(elapsed * 4) + .008f * push);
            for (int i = 0; i < 5; i++)
            {
                float u = i * .25f;
                thread.SetPosition(i, lip + Vector3.down * (length * u) + sway * (u * u * length / strandLength));
            }
            drop.position = fall == 0 ? thread.GetPosition(4) :
                lip + sway + Vector3.down * (strandLength + .24f * fall * fall);
            float size = (.004f + .009f * grow) * (1 - Mathf.SmoothStep(0, 1, (fall - .55f) / .45f));
            var scale = effects.lossyScale;
            drop.localScale = new Vector3(size / Mathf.Abs(scale.x), 1.6f * size / Mathf.Abs(scale.y), size / Mathf.Abs(scale.z));
        }

        void OnDisable()
        {
            chest.Bend(); neck.Bend(); head.Bend(); jaw.Bend(); mouth.Bend();
            left.Bend(); right.Bend(); elbowL.Bend(); elbowR.Bend();
            if (effects) Destroy(effects.gameObject);
        }
    }
}
