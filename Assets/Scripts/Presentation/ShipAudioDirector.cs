using UnityEngine;

namespace ImHuman.Presentation
{
    /// <summary>Local presentation audio. No networking, identities, or scoring.</summary>
    public sealed class ShipAudioDirector : MonoBehaviour
    {
        private AudioSource music, ambience, effects;
        private AudioClip menuMusic;
        private AudioClip[] matchMusic;
        private int matchTrack;
        private bool inMatch;
        private AudioClip ready, sent, vote, reveal, down, up;
        private AudioClip menuClick, gameClick, matchFound, aiHappy, aiSad;
        private AudioClip[] femaleWin, femaleLoss, maleWin, maleLoss;
        private AudioSource suspense;
        private float musicVolume, ambientVolume, effectsVolume, duck = 1;
        private bool revealFocus, settings;
        public bool ShowQuickControls { get; set; } = true;
        public float MusicVolume => musicVolume;
        public float AmbientVolume => ambientVolume;
        public float EffectsVolume => effectsVolume;

        public void SetVolumes(float musicLevel, float ambientLevel, float effectsLevel)
        {
            musicVolume = Mathf.Clamp01(musicLevel);
            ambientVolume = Mathf.Clamp01(ambientLevel);
            effectsVolume = Mathf.Clamp01(effectsLevel);
            PlayerPrefs.SetFloat("ShipAudio.Music", musicVolume);
            PlayerPrefs.SetFloat("ShipAudio.Ambient", ambientVolume);
            PlayerPrefs.SetFloat("ShipAudio.Effects", effectsVolume);
            ApplyVolumes();
        }
        private void Awake()
        {
            musicVolume = PlayerPrefs.GetFloat("ShipAudio.Music", .55f);
            ambientVolume = PlayerPrefs.GetFloat("ShipAudio.Ambient", .28f);
            effectsVolume = PlayerPrefs.GetFloat("ShipAudio.Effects", .65f);
            music = Source(null, true); ambience = Source("CabinAir", true); effects = Source(null, false);
            var soundtrack = Resources.LoadAll<AudioClip>("ShipAudio/ScifiLoops");
            System.Array.Sort(soundtrack, (left, right) => System.StringComparer.Ordinal.Compare(left.name, right.name));
            menuMusic = Load("ScifiLoops/02_Event_Horizon") ?? Load("LoungeMusic");
            matchMusic = System.Array.FindAll(soundtrack, clip => clip != menuMusic);
            if (matchMusic.Length == 0 && Load("LoungeMusic") is AudioClip fallback)
                matchMusic = new[] { fallback };
            music.clip = menuMusic;
            ready = Load("TerminalReady"); sent = Load("MessageSent"); vote = Load("VoteLocked");
            reveal = Load("UX/complete") ?? Load("Reveal");
            down = Load("PowerDown"); up = Load("PowerUp");
            menuClick = Load("UX/click"); gameClick = Load("UX/click-in-game");
            matchFound = Load("UX/match-found");
            aiHappy = Load("UX/ai-happy"); aiSad = Load("UX/ai-sad");
            suspense = Source("UX/heart-cinematic", false);
            femaleWin = LoadReactions("FemaleWin", 3);
            femaleLoss = LoadReactions("FemaleLoss", 3);
            maleWin = LoadReactions("MaleWin", 2);
            maleLoss = LoadReactions("MaleLoss", 4);
            ApplyVolumes();
            if (music.clip != null) music.Play();
            if (ambience.clip != null) ambience.Play();
        }
        private static AudioClip Load(string name) { return Resources.Load<AudioClip>("ShipAudio/" + name); }
        private static AudioClip[] LoadReactions(string group, int count)
        {
            var clips = new AudioClip[count];
            for (int i = 0; i < count; i++) clips[i] = Load($"Reactions/{group}-{i + 1}");
            return clips;
        }
        private AudioSource Source(string clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = loop; source.spatialBlend = 0;
            if (clip != null) source.clip = Load(clip);
            return source;
        }
        public void SetMatchMusic(bool value)
        {
            if (inMatch == value) return;
            inMatch = value;
            matchTrack = 0;
            music.Stop();
            music.loop = !inMatch || matchMusic.Length <= 1;
            music.clip = inMatch && matchMusic.Length > 0 ? matchMusic[0] : menuMusic;
            if (music.clip != null && isActiveAndEnabled) music.Play();
        }

        private void Update()
        {
            if (inMatch && matchMusic.Length > 1 && !music.isPlaying)
            {
                matchTrack = (matchTrack + 1) % matchMusic.Length;
                music.clip = matchMusic[matchTrack];
                music.Play();
            }
            duck = Mathf.MoveTowards(duck, revealFocus ? .25f : 1, Time.unscaledDeltaTime * .8f);
            ApplyVolumes();
        }
        private void ApplyVolumes()
        {
            music.volume = musicVolume * duck; ambience.volume = ambientVolume;
            effects.volume = effectsVolume;
            suspense.volume = effectsVolume;
        }
        public void SetRevealFocus(bool value)
        {
            if (revealFocus == value) return;
            revealFocus = value;
            if (!value) suspense.Stop();
            else if (suspense.clip != null && isActiveAndEnabled) suspense.Play();
        }

        public void MenuClick() { Play(menuClick); }
        public void GameClick() { Play(gameClick); }
        public void MatchFound() { Play(matchFound); }

        public float RespondentReaction(bool human, bool female, bool won)
        {
            var clips = female ? (won ? femaleWin : femaleLoss) : (won ? maleWin : maleLoss);
            var clip = human ? clips[Random.Range(0, clips.Length)] : won ? aiHappy : aiSad;
            Play(clip);
            return clip != null && isActiveAndEnabled && effectsVolume > 0 ? clip.length : 0;
        }
        private void Play(AudioClip clip) { if (clip != null && isActiveAndEnabled) effects.PlayOneShot(clip); }
        public void TerminalReady() { Play(ready); }
        public void MessageSent() { Play(sent); }
        public void VoteLocked() { Play(vote); }
        public void RevealComplete() { Play(reveal); }
        public void ProfileSaved() { Play(reveal); }
        public void PowerDown() { Play(down); }
        public void PowerUp() { Play(up); }
        private void OnGUI()
        {
            using var theme = CrewUiTheme.Use();
            if (!ShowQuickControls) return;
            float x = Mathf.Max(8, Screen.width - 230);
            if (GUI.Button(new Rect(x, 15, 215, 28), settings ? ImHuman.Localization.UiLocale.T("Închide audio") : ImHuman.Localization.UiLocale.T("Audio / volum"), CrewUiTheme.Button(false, 14)))
            {
                MenuClick();
                settings = !settings;
            }
            if (!settings) return;
            GUI.Box(new Rect(x, 48, 215, 176), GUIContent.none);
            GUI.Label(new Rect(x + 12, 58, 190, 20), ImHuman.Localization.UiLocale.T("Sunetele navei"), CrewUiTheme.Text(14, true));
            float newMusic = Slider(x, 78, ImHuman.Localization.UiLocale.T("Muzica"), musicVolume);
            float newAir = Slider(x, 120, ImHuman.Localization.UiLocale.T("Ambient"), ambientVolume);
            float newFx = Slider(x, 162, ImHuman.Localization.UiLocale.T("Efecte"), effectsVolume);
            if (musicVolume != newMusic || ambientVolume != newAir || effectsVolume != newFx)
                SetVolumes(newMusic, newAir, newFx);
        }
        private float Slider(float x, float y, string label, float value)
        {
            GUI.Label(new Rect(x + 12, y, 190, 20), label + "  " + Mathf.RoundToInt(value * 100) + "%", CrewUiTheme.Text(14));
            // Compact local controls: do not inherit the shared menu thumb's tall overflow.
            var track = new GUIStyle(CrewUiTheme.SliderTrack())
            {
                fixedHeight = 6, margin = new RectOffset(),
                overflow = new RectOffset(), padding = new RectOffset(0, 0, -5, -5)
            };
            var thumb = new GUIStyle(CrewUiTheme.SliderThumb())
            {
                fixedWidth = 12, fixedHeight = 16,
                overflow = new RectOffset(), margin = new RectOffset()
            };
            return GUI.HorizontalSlider(new Rect(x + 12, y + 27, 190, 6), value, 0, 1, track, thumb);
        }
        private void OnDisable()
        {
            if (music != null) music.Stop(); if (ambience != null) ambience.Stop();
            if (effects != null) effects.Stop();
            if (suspense != null) suspense.Stop();
            revealFocus = false;
            PlayerPrefs.Save();
        }
        private void OnEnable()
        {
            if (music != null && music.clip != null) music.Play();
            if (ambience != null && ambience.clip != null) ambience.Play();
        }
    }
}
