using System;
using UnityEngine;

namespace ImHuman.Online
{
    internal sealed class VoicePlayback : IDisposable
    {
        private readonly object sync = new();
        private readonly float[] buffer = new float[VoiceWire.Samples * 12];
        private readonly AudioSource source;
        private readonly AudioClip clip;
        private int read, count;
        private bool primed;
        internal float LastPacket { get; private set; }

        internal VoicePlayback(Transform host)
        {
            source = host.gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0;
            source.bypassListenerEffects = true;
            source.playOnAwake = false;
            source.loop = true;
            clip = AudioClip.Create("Crew voice", VoiceWire.Rate, 1, VoiceWire.Rate, true, Read);
            source.clip = clip;
            source.Play();
        }

        internal void Push(float[] samples, float now)
        {
            LastPacket = now;
            lock (sync)
            {
                if (count + samples.Length > buffer.Length)
                {
                    read = (read + samples.Length) % buffer.Length;
                    count -= samples.Length;
                }
                foreach (float sample in samples)
                {
                    buffer[(read + count) % buffer.Length] = sample;
                    count++;
                }
            }
        }

        private void Read(float[] output)
        {
            Array.Clear(output, 0, output.Length);
            lock (sync)
            {
                int target = Math.Min(buffer.Length, Math.Max(VoiceWire.Samples * 3, output.Length * 2));
                if (!primed && count < target) return;
                primed = true;
                int available = Math.Min(count, output.Length);
                for (int i = 0; i < available; i++) output[i] = buffer[(read + i) % buffer.Length];
                read = (read + available) % buffer.Length;
                count -= available;
                if (available < output.Length) primed = false;
            }
        }

        public void Dispose()
        {
            if (source != null) { source.Stop(); UnityEngine.Object.Destroy(source); }
            if (clip != null) UnityEngine.Object.Destroy(clip);
            lock (sync) { count = 0; primed = false; }
        }
    }
}
