using System;
using System.Collections;
using System.Collections.Generic;
using ImHuman.Online;
using UnityEngine;

namespace ImHuman.Presentation
{
    internal sealed class CrewGroupReveal : MonoBehaviour
    {
        private readonly List<HelmetRevealView> opened = new();
        private readonly HashSet<string> openedIds = new();
        private int animations;
        private int round;
        private readonly Dictionary<string, Faces.CuteFaceEmotePlayer> faces = new();

        /// <summary>Demo only for now: Cute Mini respondents get the original face kit and a reaction emotion.</summary>
        internal bool useFaceKit = true;   // reveal reactions on the original face kit (online and demo)
        private ShipAudioDirector focusedAudio;

        internal IEnumerator Play(ShipPreviewController cameraRig, ShipAudioDirector audio, ShipMatch match,
            Func<string, Transform> findSeat)
        {
            focusedAudio = audio;
            focusedAudio?.SetRevealFocus(true);
            cameraRig.StopSeatedLook();
            cameraRig.FrameCrewRow(match.askingTeam == "BLUE" ? 1 : 0);
            var results = match.result?.respondents ?? Array.Empty<RespondentResult>();
            // From the server turn, not a local counter, so every client (also after a reconnect) picks the same reaction.
            round = match.round * 2 + match.half;
            foreach (var result in results)
            {
                if (openedIds.Contains(result.respondentId)) continue;
                Transform seat = findSeat(result.respondentId);
                if (seat == null) continue;
                var view = seat.GetComponent<HelmetRevealView>() ?? seat.gameObject.AddComponent<HelmetRevealView>();
                if (result.identity == "HUMAN")
                {
                    var appearance = result.appearance?.ForReveal() ?? AvatarAppearance.DefaultMini;
                    appearance.miniFace = result.identified ? 13 : 7;
                    view.SetPortrait(appearance);
                    AttachFace(view, appearance, result);
                }
                opened.Add(view);
                openedIds.Add(result.respondentId);
                animations++;
                StartCoroutine(Open(view, result, audio));
            }
            while (animations > 0) yield return null;
            // Faces stay visible and tagged together; all reactions start on the same frame.
            foreach (var result in results)
            {
                Transform seat = findSeat(result.respondentId);
                if (seat == null) continue;
                seat.GetComponent<HelmetRevealView>()?.ShowNameTag(cameraRig.previewCamera, result.nickname, result.identity == "HUMAN",
                    result.timedOut ? ImHuman.Localization.UiLocale.T("Timp expirat · −1 punct personal") : null);
            }
            float reactionDuration = .25f;
            foreach (var result in results)
            {
                if (result.timedOut) continue;
                bool respondentWon = !result.identified;
                var buddy = findSeat(result.respondentId)?.GetComponent<SpaceBuddySeatPreview>();
                buddy?.Helmet?.SetAiOutcome(!respondentWon);
                buddy?.Idle?.SetActivity(respondentWon ? CrewActivity.Celebrate : CrewActivity.Angry);
                if (faces.TryGetValue(result.respondentId, out var face) && face != null)
                    SafePlay(face, Faces.CuteFaceRevealReactions.EmotionFor(respondentWon, false, result.respondentId, round));
                float duration = audio?.RespondentReaction(result.identity == "HUMAN", result.appearance?.head == 1, respondentWon) ?? 0;
                reactionDuration = Mathf.Max(reactionDuration, duration + .12f);
            }
            yield return new WaitForSeconds(reactionDuration);
            focusedAudio?.SetRevealFocus(false);
            focusedAudio = null;
        }

        private IEnumerator Open(HelmetRevealView view, RespondentResult result, ShipAudioDirector audio = null)
        {
            yield return view.Reveal(result.identity == "HUMAN");
            if (result.timedOut && result.identity == "HUMAN")
            {
                view.GetComponent<SpaceBuddySeatPreview>()?.Idle?.SetActivity(CrewActivity.Angry);
                if (faces.TryGetValue(result.respondentId, out var face) && face != null)
                    SafePlay(face, Faces.CuteFaceRevealReactions.EmotionFor(false, true, result.respondentId, round));
                audio?.RespondentReaction(true, result.appearance?.head == 1, false);
            }
            animations--;
        }

        internal void ShowEarly(ShipPreviewController ship, RespondentResult[] results, Func<string, Transform> findSeat)
        {
            foreach (var result in results ?? Array.Empty<RespondentResult>())
            {
                if (!result.timedOut || result.identity != "HUMAN" || !openedIds.Add(result.respondentId)) continue;
                var seat = findSeat(result.respondentId);
                if (seat == null) { openedIds.Remove(result.respondentId); continue; }
                var view = seat.GetComponent<HelmetRevealView>() ?? seat.gameObject.AddComponent<HelmetRevealView>();
                var appearance = result.appearance?.ForReveal() ?? AvatarAppearance.DefaultMini;
                appearance.miniFace = 13;
                view.SetPortrait(appearance);
                AttachFace(view, appearance, result);
                opened.Add(view);
                animations++;
                StartCoroutine(OpenEarly(view, result, ship.previewCamera, ship.GetComponent<ShipAudioDirector>()));
            }
        }

        private IEnumerator OpenEarly(HelmetRevealView view, RespondentResult result, Camera camera, ShipAudioDirector audio)
        {
            yield return Open(view, result, audio);
            view.ShowNameTag(camera, result.nickname, true, ImHuman.Localization.UiLocale.T("Timp expirat · −1 punct personal"));
        }

        private static void SafePlay(Faces.CuteFaceEmotePlayer face, string emotion)
        {
            try { face.Play(emotion, -1); }
            catch (Exception error) { Debug.LogException(error); }   // a face problem must not stop the reveal coroutine
        }

        private void AttachFace(HelmetRevealView view, AvatarAppearance appearance, RespondentResult result)
        {
            faces.Remove(result.respondentId);
            if (!useFaceKit || appearance.useSunbox) return;
            try
            {
                var face = view.UseFaceKit(Faces.CuteFaceRevealReactions.LookFor(appearance, result.respondentId));
                if (face != null) faces[result.respondentId] = face;
            }
            catch (Exception error) { Debug.LogException(error); }   // the reveal continues with the stock face
        }

        internal void Close()
        {
            faces.Clear();
            StopAllCoroutines();
            focusedAudio?.SetRevealFocus(false);
            focusedAudio = null;
            foreach (var view in opened) if (view != null) view.Close();
            opened.Clear();
            openedIds.Clear();
            animations = 0;
        }

        private void OnDisable() => Close();
    }
}
