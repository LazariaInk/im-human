using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImHuman.Presentation.Faces
{
    /// <summary>
    /// Original modular face for the Cute Mini head: permanent look plus an emotion pose.
    /// Every part of CuteFaceKit.fbx pivots at the centre of the face sphere, so poses are rotations
    /// about that pivot and parts slide over the head instead of sinking into it.
    /// Timing and animation live in <see cref="CuteFaceEmotePlayer"/>.
    /// </summary>
    public sealed class CuteFaceKit : MonoBehaviour
    {
        public struct SidePose
        {
            public float eyeScale, pupil, lookX, lookY, lid, lidRoll, browRaise, browRoll, browInward;

            public static SidePose Lerp(SidePose a, SidePose b, float t) => new SidePose
            {
                eyeScale = Mathf.LerpUnclamped(a.eyeScale, b.eyeScale, t), pupil = Mathf.LerpUnclamped(a.pupil, b.pupil, t),
                lookX = Mathf.LerpUnclamped(a.lookX, b.lookX, t), lookY = Mathf.LerpUnclamped(a.lookY, b.lookY, t),
                lid = Mathf.LerpUnclamped(a.lid, b.lid, t), lidRoll = Mathf.LerpUnclamped(a.lidRoll, b.lidRoll, t),
                browRaise = Mathf.LerpUnclamped(a.browRaise, b.browRaise, t), browRoll = Mathf.LerpUnclamped(a.browRoll, b.browRoll, t),
                browInward = Mathf.LerpUnclamped(a.browInward, b.browInward, t),
            };
        }

        /// <summary>Continuous part of an emotion: index 0 = character's left, 1 = right.</summary>
        public struct Pose
        {
            public SidePose left, right;
            public float mouthScale;
            public SidePose this[int side] { get => side == 0 ? left : right; set { if (side == 0) left = value; else right = value; } }
            public static Pose Lerp(Pose a, Pose b, float t) => new Pose
            {
                left = SidePose.Lerp(a.left, b.left, t), right = SidePose.Lerp(a.right, b.right, t),
                mouthScale = Mathf.LerpUnclamped(a.mouthScale, b.mouthScale, t),
            };
        }

        private sealed class Piece
        {
            public Transform transform;
            public Renderer renderer;
            public CuteFaceCatalog.Part part;
            public Quaternion rotation;
            public Vector3 scale;
            public Vector3 anchor;   // kit-root space, neutral
        }

        private static readonly string[] Sides = { "L", "R" };
        private readonly Dictionary<string, Piece> pieces = new();
        private CuteFaceCatalog catalog;
        private Vector3 pivot, right, up;
        private float[] rollSign = new float[2];
        private Vector3[] eyeAnchor = new Vector3[2];
        private Vector3 mouthAnchor;
        private readonly string[] eyeState = { "open", "open" };
        private string mouth = "line";
        private readonly HashSet<string> visibleEffects = new();
        private Pose pose;
        private Color hairColor = new(.16f, .09f, .06f), skinColor = Color.white;
        private MaterialPropertyBlock block;
        private static Texture2D shadeGradient;

        public CuteFaceLook Look { get; private set; }
        /// <summary>World-space point between the eyes, and the direction the face looks.</summary>
        public Vector3 FaceCenter => transform.TransformPoint((eyeAnchor[0] + eyeAnchor[1]) / 2);
        public Vector3 FaceForward => transform.TransformDirection((eyeAnchor[0] + eyeAnchor[1]) / 2 - pivot).normalized;
        public Vector3 FaceUp => transform.TransformDirection(up).normalized;

        /// <summary>
        /// Swaps the stock expression of a CuteMiniPortrait root for the kit, keeping its skin and hair tint.
        /// The stock face is destroyed; head, hair and accessories stay.
        /// </summary>
        public static CuteFaceKit ReplaceMiniFace(GameObject miniRoot, CuteFaceLook look)
        {
            Color skin = Color.white, hair = new(.16f, .09f, .06f);
            var block = new MaterialPropertyBlock();
            Transform face = null;
            Renderer headRenderer = null;
            foreach (Transform child in miniRoot.transform)
            {
                if (child.name.Contains("_Emotion_")) { face = child; continue; }
                var renderer = child.GetComponentInChildren<Renderer>();
                if (renderer != null && child.name.StartsWith("Head")) headRenderer = renderer;
                if (renderer == null || !renderer.HasPropertyBlock()) continue;
                renderer.GetPropertyBlock(block);
                if (child.name.StartsWith("Head")) skin = block.GetColor("_BaseColor");
                else if (child.name.StartsWith("Hairstyle_")) hair = block.GetColor("_BaseColor");
            }
            if (face == null) return null;
            var kit = Create(miniRoot.transform, look, skin, hair, headRenderer);
            if (kit == null) return null;
            kit.gameObject.AddComponent<CuteFaceEmotePlayer>();
            face.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(face.gameObject); else DestroyImmediate(face.gameObject);
            return kit;
        }
        public CuteFaceCatalog Catalog => catalog;
        public Pose CurrentPose => pose;

        /// <summary>Instantiates the kit under the same parent and local transform as a Cute Mini face prefab.</summary>
        public static CuteFaceKit Create(Transform parent, CuteFaceLook look, Color skin, Color hair, Renderer headRenderer = null)
        {
            var catalog = CuteFaceCatalog.Load();
            var prefab = Resources.Load<GameObject>(CuteFaceCatalog.ResourceFolder + "CuteFaceKit");
            if (catalog == null || prefab == null) return null;
            var instance = Instantiate(prefab, parent, false);
            instance.name = "Cute face kit";
            var kit = instance.AddComponent<CuteFaceKit>();
            kit.Initialize(catalog, headRenderer);
            kit.SetColors(skin, hair);
            kit.ApplyLook(look);
            return kit;
        }

        private Renderer head;

        private void Initialize(CuteFaceCatalog source, Renderer headRenderer)
        {
            catalog = source;
            head = headRenderer;
            block = new MaterialPropertyBlock();
            var info = catalog.parts.ToDictionary(p => p.name);
            // Lids must match the head exactly: same material as the head renderer (the helmet may light it differently).
            var skinMaterial = head != null ? head.sharedMaterial : Resources.Load<Material>("CuteMini/Materials/Color");
            foreach (var found in GetComponentsInChildren<Renderer>(true))
            {
                var renderer = found;
                if (!info.TryGetValue(renderer.name, out var part)) { renderer.gameObject.SetActive(false); continue; }
                var t = renderer.transform;
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : ((SkinnedMeshRenderer)renderer).sharedMesh;
                if (filter != null && mesh.blendShapeCount > 0)
                {
                    // Lids close through blend shapes; the importer gives a plain MeshRenderer, which cannot weight them.
                    var go = renderer.gameObject;
                    DestroyImmediate(renderer); DestroyImmediate(filter);
                    var skinnedLid = go.AddComponent<SkinnedMeshRenderer>();
                    skinnedLid.sharedMesh = mesh;
                    skinnedLid.updateWhenOffscreen = true;
                    renderer = skinnedLid;
                }
                pieces[part.name] = new Piece
                {
                    transform = t, renderer = renderer, part = part, rotation = t.localRotation, scale = t.localScale,
                    anchor = ToRoot(t, mesh.bounds.center),
                };
                renderer.sharedMaterial = part.material == "FK_Skin" && skinMaterial != null
                    ? skinMaterial : Resources.Load<Material>(CuteFaceCatalog.ResourceFolder + "Materials/" + part.material);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.gameObject.SetActive(false);
            }
            pivot = pieces.Values.First().transform.localPosition;
            for (int side = 0; side < 2; side++)
                eyeAnchor[side] = pieces[$"Eye_round_Base_{Sides[side]}"].anchor;
            mouthAnchor = pieces["Mouth_line_Ink"].anchor;
            Vector3 forward = ((eyeAnchor[0] + eyeAnchor[1]) / 2 - pivot).normalized;
            Vector3 brows = (pieces["Brow_straight_L"].anchor + pieces["Brow_straight_R"].anchor) / 2;
            up = Vector3.ProjectOnPlane(brows - mouthAnchor, forward).normalized;
            right = Vector3.ProjectOnPlane(eyeAnchor[0] - eyeAnchor[1], up).normalized;   // toward the character's left
            for (int side = 0; side < 2; side++)
            {
                Vector3 a = eyeAnchor[side] - pivot;
                Vector3 inner = a + Inner(side) * a.magnitude * .05f;
                Vector3 moved = Quaternion.AngleAxis(10, a) * inner;
                rollSign[side] = Vector3.Dot(moved - inner, up) > 0 ? 1 : -1;
            }
            pose = PoseFor("neutral");
        }

        private Vector3 ToRoot(Transform t, Vector3 local)
        {
            Vector3 point = t.localPosition + t.localRotation * Vector3.Scale(t.localScale, local);
            for (var p = t.parent; p != null && p != transform; p = p.parent)
                point = p.localPosition + p.localRotation * Vector3.Scale(p.localScale, point);
            return point;
        }

        private Vector3 Inner(int side) => side == 0 ? -right : right;

        public void SetColors(Color skin, Color hair)
        {
            skinColor = skin; hairColor = hair;
            if (Look != null) ApplyColors();
        }

        public void ApplyLook(CuteFaceLook look)
        {
            Look = look.Copy();
            ApplyColors();
            Show(pose, eyeState[0], eyeState[1], mouth);
        }

        private void ApplyColors()
        {
            Color iris = CuteFaceCatalog.ParseColor(catalog.irisColors, Look.iris, new Color(.2f, .5f, .9f));
            Color brow = Look.browColor == "hair" ? Darker(hairColor) : CuteFaceCatalog.ParseColor(catalog.browColors, Look.browColor, hairColor);
            Color lips = CuteFaceCatalog.ParseColor(catalog.lipColors, Look.lipColor, new Color(.85f, .45f, .45f));
            foreach (var piece in pieces.Values)
            {
                Color? tint = piece.part.material switch
                {
                    "FK_Iris" => iris, "FK_Brow" => brow, "FK_Lips" => lips, "FK_Skin" => skinColor, _ => null,
                };
                if (tint == null) { piece.renderer.SetPropertyBlock(null); continue; }
                if (piece.part.material == "FK_Skin" && head != null && head.HasPropertyBlock())
                {
                    head.GetPropertyBlock(block);
                    piece.renderer.SetPropertyBlock(block);
                    continue;
                }
                block.Clear();
                block.SetColor("_BaseColor", tint.Value);
                piece.renderer.SetPropertyBlock(block);
            }
        }

        // Hair tints are bright on the hair texture; brows read better a step darker.
        private static Color Darker(Color c) => Color.Lerp(c, Color.black, .25f);

        /// <summary>Continuous pose of an emotion for the current look (sleepy eyes keep their lid).</summary>
        public Pose PoseFor(string emotionId)
        {
            var emotion = catalog.FindEmotion(emotionId);
            float defaultLid = catalog.FindEyeShape(Look?.eyeShape ?? "round").defaultLid;
            var result = new Pose { mouthScale = catalog.MouthScale(Look?.mouthSize ?? "regular") };
            for (int side = 0; side < 2; side++)
            {
                var e = emotion.eyes[side]; var b = emotion.brows[side];
                result[side] = new SidePose
                {
                    eyeScale = e.scale, pupil = e.pupil, lookX = e.lookX, lookY = e.lookY,
                    lid = Mathf.Max(e.lid, defaultLid), lidRoll = e.lidRoll,
                    browRaise = b.raise, browRoll = b.roll, browInward = b.inward,
                };
            }
            return result;
        }

        public string EyeStateOf(string emotionId, int side) => catalog.FindEmotion(emotionId).eyes[side].state;
        public string MouthOf(string emotionId) => catalog.FindEmotion(emotionId).mouth;
        public string[] EffectsOf(string emotionId) => catalog.FindEmotion(emotionId).effects ?? new string[0];
        public CuteFaceCatalog.Motion MotionOf(string emotionId) => catalog.FindEmotion(emotionId).motion ?? new CuteFaceCatalog.Motion();

        /// <summary>Shows a pose with the given discrete eye states and mouth. Cheap; call every frame while animating.</summary>
        public void Show(Pose value, string leftEye, string rightEye, string mouthId, float mouthPop = 1)
        {
            pose = value; eyeState[0] = leftEye; eyeState[1] = rightEye; mouth = mouthId;
            foreach (var piece in pieces.Values)
                if (piece.part.group != "Effects") piece.transform.gameObject.SetActive(false);
            var shape = catalog.FindEyeShape(Look.eyeShape);
            float radius = catalog.pivot.radius;
            for (int side = 0; side < 2; side++)
            {
                string s = Sides[side]; var p = value[side];
                Vector3 a = eyeAnchor[side] - pivot;
                if (eyeState[side] == "open")
                {
                    Quaternion look = Toward(a, right, p.lookX * catalog.lookTravel / radius) * Toward(a, up, p.lookY * catalog.lookTravel / radius);
                    Place($"Eye_{shape.id}_Base_{s}", Quaternion.identity, p.eyeScale, eyeAnchor[side]);
                    Place($"Eye_{shape.id}_Rim_{s}", Quaternion.identity, p.eyeScale, eyeAnchor[side]);
                    Place($"Eye_{shape.id}_Glint_{s}", Quaternion.identity, p.eyeScale, eyeAnchor[side]);
                    Place($"Eye_{shape.id}_Iris_{s}", look, p.eyeScale, eyeAnchor[side]);
                    var pupil = pieces[$"Eye_{shape.id}_Pupil_{s}"];
                    Place(pupil, look, p.eyeScale * p.pupil, pupil.anchor);
                    // Lashes sit on the open lid line; on a heavy lid they would float above it.
                    if (Look.lashes != "none" && p.lid < .25f) Place($"Lash_{Look.lashes}_{shape.id}_{s}", Quaternion.identity, p.eyeScale, eyeAnchor[side]);
                    if (p.lid > .02f || Mathf.Abs(p.lidRoll) > .5f)
                    {
                        Lid($"Lid_{shape.id}_Skin_{s}", p, eyeAnchor[side]);
                        if (p.lid > .06f) Lid($"Lid_{shape.id}_Line_{s}", p, eyeAnchor[side]);
                    }
                }
                else
                {
                    float size = p.eyeScale * (eyeState[side] == "shock" ? shape.width / catalog.stateEyeWidth : 1);
                    foreach (var piece in pieces.Values)
                        if (piece.part.state == eyeState[side] && piece.part.side == s) Place(piece, Quaternion.identity, size, eyeAnchor[side]);
                }
                var brow = pieces[$"Brow_{Look.brows}_{s}"];
                Vector3 ba = brow.anchor - pivot;
                Quaternion browPose = Toward(ba, up, p.browRaise / radius) * Toward(ba, Inner(side), p.browInward / radius) * Roll(ba, side, p.browRoll);
                Place(brow, browPose, 1, brow.anchor);
            }
            float mouthSize = value.mouthScale * mouthPop;
            foreach (var piece in pieces.Values)
            {
                if (piece.part.mouth != mouthId) continue;
                if (piece.part.group == "Mouths" || (piece.part.group == "Lips" && piece.part.lips == Look.lips))
                    Place(piece, Quaternion.identity, mouthSize, mouthAnchor);
            }
        }

        /// <summary>amount 0 hides the effect; drift moves it down the face in metres (sweat, tears).</summary>
        public void SetEffect(string effectId, float amount, float drift = 0)
        {
            foreach (var piece in pieces.Values)
            {
                if (piece.part.effect != effectId) continue;
                bool visible = amount > .001f;
                piece.transform.gameObject.SetActive(visible);
                if (!visible) continue;
                Vector3 a = piece.anchor - pivot;
                if (piece.part.material == "FK_Shade")
                {
                    // A shadow fades in place instead of growing.
                    Place(piece, Toward(a, up, -drift / catalog.pivot.radius), 1, piece.anchor);
                    // Colour from the catalog (one flat, opaque tone once fully in), so it is right even before
                    // the kit materials are rebuilt; the material is Unlit + alpha blend only for the fade.
                    var swatch = catalog.materials.FirstOrDefault(m => m.name == "FK_Shade");
                    Color c = swatch != null && ColorUtility.TryParseHtmlString(swatch.color, out var flat)
                        ? flat : piece.renderer.sharedMaterial.GetColor("_BaseColor");
                    block.Clear();
                    block.SetColor("_BaseColor", new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(amount)));
                    // Alpha ramp along the shell's V: full violet at the crown, fading out below the eyes.
                    if (shadeGradient == null) shadeGradient = Resources.Load<Texture2D>(CuteFaceCatalog.ResourceFolder + "ShadeGradient");
                    if (shadeGradient != null) block.SetTexture("_BaseMap", shadeGradient);
                    piece.renderer.SetPropertyBlock(block);
                    continue;
                }
                Place(piece, Toward(a, up, -drift / catalog.pivot.radius), amount, piece.anchor);
            }
            if (amount > .001f) visibleEffects.Add(effectId); else visibleEffects.Remove(effectId);
        }

        public void HideEffects()
        {
            foreach (var id in visibleEffects.ToArray()) SetEffect(id, 0);
        }

        // Lids stay inside the eye outline; closure and slant are blend shapes, not movement.
        private void Lid(string name, SidePose p, Vector3 anchor)
        {
            if (!pieces.TryGetValue(name, out var piece) || piece.renderer is not SkinnedMeshRenderer skinned) return;
            Place(piece, Quaternion.identity, p.eyeScale, anchor);
            var mesh = skinned.sharedMesh;
            float tilt = p.lidRoll / catalog.lidRollFull * 100;
            skinned.SetBlendShapeWeight(mesh.GetBlendShapeIndex("Close"), Mathf.Clamp01(p.lid) * 100);
            skinned.SetBlendShapeWeight(mesh.GetBlendShapeIndex("TiltOuter"), Mathf.Max(0, tilt));
            skinned.SetBlendShapeWeight(mesh.GetBlendShapeIndex("TiltInner"), Mathf.Max(0, -tilt));
        }

        private void Place(string name, Quaternion rotation, float scale, Vector3 anchor)
        {
            if (pieces.TryGetValue(name, out var piece)) Place(piece, rotation, scale, anchor);
        }

        // Rotation about the pivot, then scale about the (rotated) anchor.
        private void Place(Piece piece, Quaternion rotation, float scale, Vector3 anchor)
        {
            var t = piece.transform;
            t.gameObject.SetActive(true);
            t.localRotation = rotation * piece.rotation;
            t.localScale = piece.scale * scale;
            t.localPosition = pivot + (1 - scale) * (rotation * (anchor - pivot));
        }

        private static Quaternion Toward(Vector3 from, Vector3 direction, float radians)
        {
            if (Mathf.Abs(radians) < 1e-6f) return Quaternion.identity;
            return Quaternion.FromToRotation(from, Vector3.RotateTowards(from, radians > 0 ? direction : -direction, Mathf.Abs(radians), 0));
        }

        // Positive degrees lift the inner end (toward the nose).
        private Quaternion Roll(Vector3 axis, int side, float degrees) =>
            Mathf.Abs(degrees) < .01f ? Quaternion.identity : Quaternion.AngleAxis(degrees * rollSign[side], axis);
    }
}
