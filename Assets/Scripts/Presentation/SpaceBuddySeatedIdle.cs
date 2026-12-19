using System;
using UnityEngine;

namespace ImHuman.Presentation
{
    public enum CrewActivity { Idle, Listening, Thinking, Speaking, Reveal, Celebrate, Puzzled, Angry, HandsUp, Wave }
    public sealed class SpaceBuddySeatedIdle : MonoBehaviour
    {
        private Transform chest, neck, head, seat;
        private Quaternion chestRest, neckRest, headRest;
        private Action maintainHands;
        private System.Random random;
        private float time, phase, nextLook, activityTime, emoteRemaining;
        private Vector3 look, targetLook, gesture, leftGesture;
        [NonSerialized] private bool configured;
        private CrewActivity activity, returnActivity;
        private float nextAmbient = 18;
        internal bool StandingPreview { private get; set; }
        internal bool Reclining { private get; set; }
        public CrewActivity Activity => activity;
        public Transform Attention { get; set; }
        public void SetSeat(Transform value) { seat = value; }
        public void SetActivity(CrewActivity value)
        {
            activity = value; activityTime = 0; emoteRemaining = 0;
            if (value == CrewActivity.Reveal) targetLook = Vector3.zero;
        }
        public void PlayEmote(CrewActivity value)
        {
            if (activity == CrewActivity.Reveal) return;
            if (emoteRemaining <= 0) returnActivity = activity;
            activity = value; activityTime = 0;
            emoteRemaining = 3.2f;
        }
        public Vector3 HandOffset(float side) { return side > 0 ? gesture : leftGesture; }
        public void Configure(Transform chestBone, Transform neckBone, Transform headBone, Action handConstraint, int seed)
        {
            chest = chestBone; neck = neckBone; head = headBone;
            chestRest = chest.localRotation; neckRest = neck.localRotation; headRest = head.localRotation;
            maintainHands = handConstraint; random = new System.Random(seed);
            phase = Range(0, Mathf.PI * 2); nextLook = Range(1, 4); nextAmbient = Range(18, 35); configured = true;
        }
        private void LateUpdate()
        {
            if (!configured || random == null || chest == null || neck == null || head == null) return;
            time += Time.deltaTime; activityTime += Time.deltaTime;
            if (StandingPreview)
            {
                PoseWardrobeIdle();
                return;
            }
            if (Reclining)
            {
                float slowBreath = Mathf.Sin(time * 1.38f + phase);
                chest.localRotation = chestRest * Quaternion.Euler(.6f * slowBreath, 0, 0);
                head.localRotation = headRest;
                maintainHands?.Invoke();
                return;
            }
            if (time >= nextAmbient && activity == CrewActivity.Idle && emoteRemaining <= 0)
            {
                PlayEmote(CrewActivity.Wave);
                nextAmbient = time + Range(22, 40);
            }
            if (emoteRemaining > 0)
            {
                emoteRemaining -= Time.deltaTime;
                if (emoteRemaining <= 0) SetActivity(returnActivity);
            }
            if (time >= nextLook && activity != CrewActivity.Reveal)
            {
                targetLook = new Vector3(Range(-3, 3), Range(-12, 12), Range(-2, 2));
                if (seat != null)
                {
                    var crew = FindObjectsByType<SpaceBuddySeatPreview>();
                    if (crew.Length > 1)
                    {
                        var other = crew[random.Next(crew.Length)];
                        if (other.transform != seat && other.Head != null)
                        {
                            Vector3 direction = seat.InverseTransformDirection(other.Head.position - head.position);
                            targetLook.y = Mathf.Clamp(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, -38, 38);
                            targetLook.x = Mathf.Clamp(-Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg, -8, 8);
                        }
                    }
                }
                nextLook = time + Range(3.5f, 7);
            }
            Vector3 desiredLook = targetLook;
            if (Attention != null && seat != null && activity != CrewActivity.Reveal)
            {
                Vector3 direction = seat.InverseTransformDirection(Attention.position - head.position);
                desiredLook = new Vector3(
                    Mathf.Clamp(-Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg, -8, 8),
                    Mathf.Clamp(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, -38, 38), 0);
            }
            look = Vector3.Lerp(look, desiredLook, 1 - Mathf.Exp(-1.4f * Time.deltaTime));
            float breath = Mathf.Sin(time * Mathf.PI * 2 / 4.8f + phase);
            Vector3 expression = activity == CrewActivity.Reveal ? Vector3.zero : look;
            Vector3 hand = Vector3.zero, left = Vector3.zero;
            switch (activity)
            {
                case CrewActivity.Listening: expression.x += Mathf.Sin(activityTime * 1.3f) * 1.5f; break;
                case CrewActivity.Thinking: expression += new Vector3(3, -5, 3); break;
                case CrewActivity.Speaking:
                    expression.x += Mathf.Sin(activityTime * 4) * 2;
                    hand = new Vector3(.015f, .10f, .08f) * (.5f + .5f * Mathf.Sin(activityTime * 2.4f)); break;
                case CrewActivity.Celebrate:
                    expression.x -= Mathf.Sin(activityTime * 4) * 3;
                    hand = new Vector3(0, .25f, .04f); left = new Vector3(0, .20f, .04f); break;
                case CrewActivity.Puzzled: expression.z += Mathf.Sin(activityTime * 2) * 5; break;
                case CrewActivity.Angry:
                    expression.y = Mathf.Sin(activityTime * 8) * 7; expression.x += 6;
                    hand = new Vector3(-.10f, .30f, .16f); left = new Vector3(.10f, .30f, .16f); break;
                case CrewActivity.HandsUp:
                    hand = new Vector3(.12f, 1.10f, -.18f); left = new Vector3(-.12f, 1.10f, -.18f); expression.x = -6; break;
                case CrewActivity.Wave: hand = new Vector3(.02f + Mathf.Sin(activityTime * 9) * .09f, .65f, .05f); break;
            }
            float speed = 6;
            gesture = Vector3.Lerp(gesture, hand, 1 - Mathf.Exp(-speed * Time.deltaTime));
            leftGesture = Vector3.Lerp(leftGesture, left, 1 - Mathf.Exp(-speed * Time.deltaTime));
            float breathing = activity == CrewActivity.Reveal ? .2f : 1;
            chest.localRotation = chestRest * Quaternion.Euler(.8f * breath * breathing, look.y * .12f, .35f * breath * breathing);
            neck.localRotation = neckRest * Quaternion.Euler(-.2f * breath, 0, 0);
            head.localRotation = headRest * Quaternion.Euler(expression);
            maintainHands?.Invoke();
        }
        private void PoseWardrobeIdle()
        {
            if (time >= nextLook)
            {
                targetLook = new Vector3(Range(-2, 2), Range(-8, 8), Range(-2, 2));
                nextLook = time + Range(3, 6);
            }
            look = Vector3.Lerp(look, targetLook, 1f - Mathf.Exp(-1.5f * Time.deltaTime));
            float breath = Mathf.Sin(time * (2f * Mathf.PI / 4.3f) + phase);
            float sway = Mathf.Sin(time * (2f * Mathf.PI / 7.5f) + phase);
            chest.localRotation = chestRest * Quaternion.Euler(.9f * breath, -.18f * look.y, .6f * sway);
            neck.localRotation = neckRest * Quaternion.Euler(-.4f * breath, 0, 0);
            head.localRotation = headRest * Quaternion.Euler(look);
        }

        private float Range(float min, float max) { return min + (float)random.NextDouble() * (max - min); }
        private void OnDisable()
        {
            if (!configured) return;
            if (chest != null) chest.localRotation = chestRest;
            if (neck != null) neck.localRotation = neckRest;
            if (head != null) head.localRotation = headRest;
            maintainHands?.Invoke();
        }
    }
}
