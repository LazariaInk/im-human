using UnityEngine;

namespace ImHuman.Presentation
{
    internal static class CuteMiniPortrait
    {
        private const string Models = "CuteMini/Meshes/";
        private static readonly string[] Faces =
        {
            "Usual_01", "Happy_01", "Surpriced_01", "Confuse_01", "Usual_02", "Neutral_01", "Neutral_02",
            "Happy_02", "Surpriced_02", "Sad_01", "Sad_02", "Cry_01", "Anger_01", "Angry_01", "Angry_02",
            "Evil_01", "Evil_02", "Love_01", "Shout_01", "Tongue_01"
        };
        internal static readonly string[] FaceLabels =
        {
            "Neutru", "Bucuros", "Surprins", "Confuz", "Relaxat", "Calm", "Serios", "Zâmbitor", "Uimit",
            "Trist", "Abătut", "Plânge", "Supărat", "Nervos", "Furios", "Șiret", "Poznaș", "Îndrăgostit",
            "Strigă", "Scoate limba"
        };
        private static readonly string[] Glasses = { null, "05", "06", "14" };
        private static readonly string[] Hair = { null, "Female_06", "Female_Single_008", "Male_12", "Male_13" };
        private static readonly string[] Hats = { null, "03", null, "25", "44", "48" };
        private static readonly Color[] HairColors =
        {
            Color.clear, new Color(.052f, .039f, .036f), new Color(.29f, .13f, .068f),
            new Color(.83f, .58f, .25f), new Color(.64f, .20f, .086f),
            new Color(.66f, .68f, .72f), new Color(.61f, .27f, .49f), new Color(.19f, .53f, .71f)
        };
        private static readonly Color[] Skin =
        {
            new Color(1f, .94f, .88f), Color.white, new Color(.87f, .71f, .60f),
            new Color(.69f, .49f, .38f), new Color(.47f, .31f, .24f)
        };

        // Helmet-local placement of the portrait root, calibrated in the character preview.
        // Raised 2.25 units (from y -17.2) so the mouth clears the helmet collar at the reveal camera.
        internal static readonly Vector3 HelmetOffset = new(-.2f, -14.95f, -2.9f);

        internal static GameObject Create(Transform parent, AvatarAppearance appearance, Bounds visorOpening, bool fitToHelmet = true, bool faceKit = true)
        {
            var model = Resources.Load<GameObject>(Models + "Heads/Head");
            string gender = appearance.head == 1 ? "Female" : "Male";
            string expression = Faces[Mathf.Clamp(appearance.miniFace, 0, Faces.Length - 1)];
            var face = Resources.Load<GameObject>(Models + "Faces/" + gender + "_Emotion_" + expression);
            int hat = AvatarAppearance.NormalizeMiniHat(appearance.miniHat);
            string hairstyle = hat == 0 ? Hair[Mathf.Clamp(appearance.miniHair, 0, Hair.Length - 1)] : null;
            var hair = hairstyle == null ? null : Resources.Load<GameObject>(Models + "Clothes/Hairstyle_" + hairstyle);
            string glassesId = Glasses[Mathf.Clamp(appearance.miniGlasses, 0, Glasses.Length - 1)];
            var glasses = glassesId == null ? null : Resources.Load<GameObject>(Models + "Clothes/Glasses_" + glassesId);
            string hatId = Hats[hat];
            var hatModel = hatId == null ? null : Resources.Load<GameObject>(Models + "Clothes/Hat_" + hatId);
            bool useMask = appearance.miniMask == 1;
            var mask = useMask ? Resources.Load<GameObject>(Models + "Clothes/Mask_02") : null;
            if (model == null || face == null || (hairstyle != null && hair == null) ||
                (glassesId != null && glasses == null) || (hatId != null && hatModel == null) || (useMask && mask == null))
                return null;

            var root = new GameObject("Cute Mini portrait");
            var skull = Object.Instantiate(model, root.transform, false);
            Object.Instantiate(face, root.transform, false);
            var hairPart = hair != null ? Object.Instantiate(hair, root.transform, false) : null;

            var glassesPart = glasses != null ? Object.Instantiate(glasses, root.transform, false) : null;
            var hatPart = hatModel != null ? Object.Instantiate(hatModel, root.transform, false) : null;
            var maskPart = mask != null ? Object.Instantiate(mask, root.transform, false) : null;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", Skin[Mathf.Clamp(appearance.miniSkin, 0, Skin.Length - 1)]);

            // Shared helmet-local fit calibrated in the character preview.
            root.transform.SetParent(parent, false);
            root.transform.SetLocalPositionAndRotation(HelmetOffset,
                Quaternion.Euler(8.129f, -18.629f, -2.783f));
            root.transform.localScale = new Vector3(27.64447f, 30.77106f, 27.4173f);
            if (fitToHelmet)
            {
                var fit = root.AddComponent<HelmetAccessoryFit>();
                fit.Fit(hairPart, parent, visorOpening);
                fit.Fit(glassesPart, parent, visorOpening);
                fit.Fit(hatPart, parent, visorOpening);
                fit.Fit(maskPart, parent, visorOpening);
            }
            int tintIndex = Mathf.Clamp(appearance.miniHairColor, 0, HairColors.Length - 1);
            if (hairPart != null && tintIndex != 0)
            {
                var hairTint = new MaterialPropertyBlock();
                hairTint.SetColor("_BaseColor", HairColors[tintIndex]);
                hairTint.SetTexture("_BaseMap", Texture2D.whiteTexture);
                foreach (var renderer in hairPart.GetComponentsInChildren<Renderer>(true))
                    renderer.SetPropertyBlock(hairTint);
            }
            foreach (var renderer in skull.GetComponentsInChildren<Renderer>(true))
                renderer.SetPropertyBlock(tint);
            // The original face kit replaces the stock face everywhere; the stock face stays only if the kit is missing.
            // A face kit problem must never break the match flow: log it and keep the stock face.
            try
            {
                var look = faceKit ? ImHuman.Presentation.Faces.CuteFaceRevealReactions.LookFor(appearance) : null;
                if (look != null)
                    ImHuman.Presentation.Faces.CuteFaceKit.ReplaceMiniFace(root, look)?.GetComponent<ImHuman.Presentation.Faces.CuteFaceEmotePlayer>()
                        ?.Set(ImHuman.Presentation.Faces.CuteFaceRevealReactions.EmotionForMiniFace(appearance.miniFace));
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                foreach (var partial in root.GetComponentsInChildren<ImHuman.Presentation.Faces.CuteFaceKit>(true))
                    if (partial != null) Object.Destroy(partial.gameObject);
            }
            return root;
        }
    }
}
