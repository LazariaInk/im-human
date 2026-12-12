using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImHuman.Online
{
    internal sealed class ShipVoice : IDisposable
    {
        private readonly Transform host;
        private readonly Dictionary<string, VoicePlayback> speakers = new();
        private readonly HashSet<string> muted = new(StringComparer.OrdinalIgnoreCase);
        private readonly float[] pcm = new float[VoiceWire.Samples];
        private readonly float[] incoming = new float[VoiceWire.Samples];
        private byte[] header;
        private string device;
        private AudioClip microphone;
        private float[] capture;
        private double readPosition;
        private float startedAt;
        private bool heldLast, requested;

        internal bool Recording => microphone != null;
        internal string Error { get; private set; }

        internal ShipVoice(Transform host) { this.host = host; }

        internal void SetChannel(string roomId, string matchId)
        {
            ClearAudio();
            VoiceWire.TryHeader(roomId, matchId, out header);
            muted.Clear();
            Error = null;
        }

        internal void Receive(byte[] frame)
        {
            if (!VoiceWire.TryDecode(header, frame, out var sender, incoming) || muted.Contains(sender)) return;
            if (!speakers.TryGetValue(sender, out var player))
            {
                if (speakers.Count >= 12) return;
                speakers.Add(sender, player = new VoicePlayback(host));
            }
            player.Push(incoming, Time.unscaledTime);
        }

        internal bool IsMuted(string sender) => muted.Contains(sender);
        internal bool IsSpeaking(string sender) => speakers.TryGetValue(sender, out var voice) &&
            Time.unscaledTime - voice.LastPacket < .28f;

        internal void ToggleMute(string sender)
        {
            if (muted.Remove(sender)) return;
            muted.Add(sender);
            if (!speakers.TryGetValue(sender, out var voice)) return;
            speakers.Remove(sender);
            voice.Dispose();
        }

        internal void Tick(ShipSession session, bool typing)
        {
            bool held = Keyboard.current?.fKey.isPressed == true;
            bool permitted = session.Ready && session.VoiceReady && header != null && Application.isFocused && !typing;
            if (!held || !permitted) StopCapture();
            else if (!heldLast)
            {
                requested = true;
                StartCapture();
            }
            heldLast = held;
            if (requested && microphone != null) Pump(session);
        }

        private void StartCapture()
        {
            Error = null;
            var devices = Microphone.devices;
            if (devices.Length == 0) { Error = ImHuman.Localization.UiLocale.T("Microfon indisponibil."); return; }
            device = devices[0];
            try { microphone = Microphone.Start(device, true, 1, VoiceWire.Rate); }
            catch (UnityException) { Error = ImHuman.Localization.UiLocale.T("Microfonul nu a putut porni."); }
            if (microphone == null) { Error = ImHuman.Localization.UiLocale.T("Microfonul nu a putut porni."); return; }
            startedAt = Time.unscaledTime;
            readPosition = 0;
            int needed = Mathf.CeilToInt(VoiceWire.Samples * microphone.frequency / (float)VoiceWire.Rate) + 2;
            capture = new float[needed * microphone.channels];
        }

        private void Pump(ShipSession session)
        {
            int writePosition = Microphone.GetPosition(device);
            if (writePosition <= 0 && Time.unscaledTime - startedAt > 1 && !Microphone.IsRecording(device))
            {
                StopCapture();
                Error = ImHuman.Localization.UiLocale.T("Microfonul nu a putut porni.");
                return;
            }

            if (writePosition < 0) return;
            double ratio = microphone.frequency / (double)VoiceWire.Rate;
            double step = VoiceWire.Samples * ratio;
            double available = (writePosition - readPosition + microphone.samples) % microphone.samples;
            if (available > step * 8)
            {
                readPosition = (writePosition - step + microphone.samples) % microphone.samples;
                available = step;
            }

            int channels = microphone.channels;
            while (available >= capture.Length / channels)
            {
                int offset = (int)readPosition;
                if (!microphone.GetData(capture, offset)) break;
                for (int i = 0; i < pcm.Length; i++)
                {
                    double position = readPosition - offset + i * ratio;
                    int sample = (int)position;
                    float value = 0;
                    for (int c = 0; c < channels; c++)
                        value += Mathf.Lerp(capture[sample * channels + c], capture[(sample + 1) * channels + c], (float)(position - sample));
                    pcm[i] = value / channels;
                }
                session.SendVoice(VoiceWire.Encode(header, pcm));
                readPosition = (readPosition + step) % microphone.samples;
                available -= step;
            }
        }

        internal void StopCapture()
        {
            requested = false;
            if (microphone == null) return;
            Microphone.End(device);
            UnityEngine.Object.Destroy(microphone);
            microphone = null;
            capture = null;
        }

        internal void ClearAudio()
        {
            StopCapture();
            foreach (var speaker in speakers.Values) speaker.Dispose();
            speakers.Clear();
        }

        public void Dispose() => ClearAudio();
    }
}
