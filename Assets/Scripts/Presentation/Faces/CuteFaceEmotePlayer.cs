using System.Collections;
using UnityEngine;

namespace ImHuman.Presentation.Faces
{
    /// <summary>
    /// Short facial reactions for the raised visor: quick attack, short hold, smooth return to neutral.
    /// A small chuckle, shake or sigh only in the first seconds; anime effects are optional and only play during the reaction.
    /// </summary>
    [RequireComponent(typeof(CuteFaceKit))]
    public sealed class CuteFaceEmotePlayer : MonoBehaviour
    {
        public const float Attack = .14f, Release = .38f, DefaultHold = 1.4f, MotionTime = 1.6f;

        private CuteFaceKit kit;
        private Coroutine running;

        public string Current { get; private set; } = "neutral";
        public bool Playing => running != null;

        private CuteFaceKit Kit => kit != null ? kit : kit = GetComponent<CuteFaceKit>();

        /// <summary>Plays one reaction and returns to neutral. hold &lt; 0 keeps the emotion until the next call.</summary>
        public void Play(string emotionId, float hold = DefaultHold, bool effects = true)
        {
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(Run(emotionId, hold, effects));
        }

        /// <summary>Jumps straight to an emotion, without animation (previews, screenshots).</summary>
        public void Set(string emotionId, bool effects = true)
        {
            var kit = Kit;
            if (running != null) { StopCoroutine(running); running = null; }
            kit.HideEffects();
            Current = emotionId;
            kit.Show(kit.PoseFor(emotionId), kit.EyeStateOf(emotionId, 0), kit.EyeStateOf(emotionId, 1), kit.MouthOf(emotionId));
            if (effects) foreach (var fx in kit.EffectsOf(emotionId)) kit.SetEffect(fx, 1);
        }

        private IEnumerator Run(string emotionId, float hold, bool effects)
        {
            var kit = Kit;
            var from = kit.CurrentPose;
            var to = kit.PoseFor(emotionId);
            string[] fxIds = effects ? kit.EffectsOf(emotionId) : new string[0];
            kit.HideEffects();
            Current = emotionId;
            yield return Blend(from, to, Attack, emotionId, true);
            var motion = kit.MotionOf(emotionId);
            string left = kit.EyeStateOf(emotionId, 0), right = kit.EyeStateOf(emotionId, 1), mouth = kit.MouthOf(emotionId);
            for (float t = 0; hold < 0 || t < hold; t += Time.deltaTime)
            {
                for (int i = 0; i < fxIds.Length; i++) AnimateEffect(fxIds[i], t, i);
                // A chuckle, a shaking fit or a sigh, only while the reaction is fresh; then the face holds still.
                float fresh = 1 - Mathf.SmoothStep(0, 1, (t - MotionTime) / .5f);
                if (fresh > 0 && motion.freq > 0)
                {
                    float wave = Mathf.Sin(t * motion.freq * Mathf.PI * 2);
                    var pose = to;
                    for (int side = 0; side < 2; side++) { var p = pose[side]; p.browRaise += motion.brows * wave * fresh; pose[side] = p; }
                    kit.Show(pose, left, right, mouth, 1 + motion.mouth * Mathf.Abs(wave) * fresh);
                }
                yield return null;
            }
            if (hold < 0) yield break;
            var neutral = kit.PoseFor("neutral");
            for (float t = 0; t < .16f; t += Time.deltaTime)
            {
                float k = 1 - t / .16f;
                foreach (var fx in fxIds) kit.SetEffect(fx, k);
                yield return null;
            }
            kit.HideEffects();
            Current = "neutral";
            yield return Blend(kit.CurrentPose, neutral, Release, "neutral", false);
            running = null;
        }

        // Discrete parts (closed eyes, mouth) swap at the start of the attack; continuous parts ease with a small overshoot.
        private IEnumerator Blend(CuteFaceKit.Pose from, CuteFaceKit.Pose to, float duration, string emotionId, bool punch)
        {
            var kit = Kit;
            string left = kit.EyeStateOf(emotionId, 0), right = kit.EyeStateOf(emotionId, 1), mouth = kit.MouthOf(emotionId);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float x = t / duration;
                float eased = punch ? EaseOutBack(x) : Mathf.SmoothStep(0, 1, x);
                float pop = punch ? 1 + .10f * Mathf.Sin(Mathf.PI * x) : 1;
                // A wink reads as a wink only if the eye was open a moment before.
                bool winkLate = punch && x < .6f;
                kit.Show(CuteFaceKit.Pose.Lerp(from, to, eased), winkLate && left == "wink" ? "open" : left,
                    winkLate && right == "wink" ? "open" : right, mouth, pop);
                if (punch) foreach (var fx in kit.EffectsOf(emotionId)) kit.SetEffect(fx, 0);
                yield return null;
            }
            kit.Show(to, left, right, mouth);
        }

        private void AnimateEffect(string id, float t, int index)
        {
            var kit = Kit;
            float appear = Mathf.Clamp01((t - index * .06f) / .18f);
            float pop = appear < 1 ? EaseOutBack(appear) : 1;
            switch (id)
            {
                case "sweat": kit.SetEffect(id, pop, Mathf.Min(t, 1.2f) * .010f); break;
                case "anger_mark": kit.SetEffect(id, pop * (1 + .14f * Mathf.Max(0, Mathf.Sin(t * 9)) * (t < 1.1f ? 1 : 0))); break;
                case "sparkles": kit.SetEffect(id, pop * (.9f + .1f * Mathf.Sin(t * 12))); break;
                case "shock_lines": kit.SetEffect(id, pop * (1 + .08f * Mathf.Sin(t * 20) * (t < .6f ? 1 : 0))); break;
                case "tears": kit.SetEffect(id, pop, Mathf.PingPong(t * .012f, .004f)); break;
                case "shade": kit.SetEffect(id, Mathf.SmoothStep(0, 1, t / .45f)); break;                       // slides darker
                case "burst": kit.SetEffect(id, pop * (1 + .07f * Mathf.Sin(t * 22) * (t < MotionTime ? 1 : 0))); break;
                case "gloom": kit.SetEffect(id, Mathf.SmoothStep(0, 1, t / .5f), .003f * Mathf.Sin(t * 2.2f) * (t < MotionTime * 1.5f ? 1 : 0)); break;
                case "wink_star": kit.SetEffect(id, Mathf.Clamp01((t - .05f) / .2f) < 1 ? EaseOutBack(Mathf.Clamp01((t - .05f) / .2f)) * 1.15f : .92f + .08f * Mathf.Cos((t - .25f) * 9) * (t < MotionTime ? 1 : 0)); break;
                default: kit.SetEffect(id, pop); break;
            }
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }
    }
}
