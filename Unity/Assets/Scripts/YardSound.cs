using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostDrive
{
    public sealed class YardSound : IDisposable
    {
        const int Rate = 22050;
        readonly AudioSource source;
        readonly Dictionary<string, (AudioClip clip, float interval, float ready)> bank = new();

        public bool muted
        {
            get => !source || source.mute;
            set
            {
                if (!source || source.mute == value) return;
                source.mute = value;
                if (value) source.Stop();
            }
        }

        public YardSound(GameObject parent)
        {
            source = parent.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            // Bake whole mono clips once. WebGL needs non-streaming PCM at offset zero.
            var random = new System.Random(42);
            var buffer = new float[Rate];
            int used = 0;

            void Mix(int hz, int ms, float level, int delay = 0, int end = 0, bool noise = false)
            {
                int start = delay * Rate / 1000, count = ms * Rate / 1000;
                used = Math.Max(used, start + count);
                if (used > buffer.Length) Array.Resize(ref buffer, used);
                float phase = 0, low = 0, bass = 0;
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / (count - 1);
                    float frequency = Mathf.Lerp(hz, end == 0 ? hz : end, t);
                    float sample;
                    if (noise)
                    {
                        // Two smoothing speeds isolate a moving band of gravel or air.
                        float cutoff = Mathf.Min(.98f, 2f * Mathf.PI * frequency / Rate);
                        low += ((float)random.NextDouble() * 2f - 1f - low) * cutoff;
                        bass += (low - bass) * cutoff * .24f;
                        sample = low - bass;
                    }
                    else
                    {
                        phase += 2f * Mathf.PI * frequency / Rate;
                        sample = Mathf.Sin(phase);
                    }
                    float attack = Mathf.Min(1f, i / (Rate * .004f));
                    buffer[start + i] += sample * level * attack * (1f - t) * (1f - t);
                }
            }

            void Save(string id, float interval = .075f)
            {
                var samples = new float[used];
                Array.Copy(buffer, samples, used);
                Array.Clear(buffer, 0, used);
                var clip = AudioClip.Create("Yard/" + id, used, 1, Rate, false);
                used = 0;
                if (!clip) return;
                if (clip.SetData(samples, 0)) bank.Add(id, (clip, interval, 0f));
                else UnityEngine.Object.Destroy(clip);
            }

            void Chime(string id, params int[] notes)
            {
                for (int i = 0; i < notes.Length; i++)
                    Mix(notes[i], i == notes.Length - 1 ? 530 : 270, .105f, 77 * i);
                Save(id);
            }

            Mix(142, 134, .14f, end: 57);
            Mix(900, 280, .42f, end: 250, noise: true);
            Mix(2700, 120, .16f, 42, 720, true);
            Save("dig");

            Mix(510, 124, .19f, end: 180, noise: true);
            Mix(2630, 85, .04f, 15, 680, true);
            Save("step", .145f);

            Mix(410, 174, .24f, end: 100, noise: true);
            Mix(1950, 147, .094f, 25, 550, true);
            Mix(3010, 83, .055f, 63, 920, true);
            Mix(860, 170, .1f, 88, 270, true);
            Save("scrunch", .17f);

            Mix(360, 275, .26f, end:115, noise:true);
            Mix(1800, 150, .10f, 18, 490, true);
            Mix(690, 215, .16f, 59, 180, true);
            Mix(111, 205, .048f, 6, 72);
            Save("scrape", .155f);

            Mix(440, 220, .21f, end: 2150, noise: true);
            Mix(1650, 190, .10f, 41, 195, true);
            Save("swish");

            Mix(3730, 83, .11f, end: 1310, noise: true);
            Mix(548, 230, .09f);
            Mix(1391, 142, .052f);
            Mix(1876, 95, .032f, 31);
            Save("metal");

            // Two hammer strikes, with the higher partial decaying first.
            foreach(int start in new[]{0,162})
            {
                Mix(1470,570,.12f,start);
                Mix(2242,325,.07f,start);
                Mix(3912,136,.04f,start);
            }
            Save("bell",.6f);

            Mix(215, 210, .07f, end: 520);
            Mix(375, 145, .06f, 60, 125, true);
            Mix(775, 89, .084f, 180, 210);
            Save("claw", .35f);

            Mix(684, 91, .085f, end: 328);
            Save("click");

            Mix(427, 94, .085f, end: 927);
            Mix(1079, 77, .033f, 42, 1214);
            Save("pick", .115f);

            Mix(988, 140, .105f);
            Mix(1480, 280, .09f, 83);
            Mix(1976, 170, .04f, 84);
            Save("cash");

            Mix(931, 120, .075f);
            Mix(931, 85, .05f, 129);
            Save("ping");

            foreach (int hz in new[] { 196, 247 })
            {
                Mix(hz, 230, .115f);
                Mix(hz * 3, 220, .026f);
                Mix(hz, 330, .095f, 171, hz - 12);
                Mix(hz * 3, 320, .022f, 171, (hz - 12) * 3);
            }
            Save("horn", .8f);

            Chime("award", 659, 880, 1109, 1319);
            Chime("buy", 392, 494, 587);
            Chime("find", 659, 988, 1319);
            Chime("win", 392, 494, 587, 784, 988, 1175, 1568);
        }

        public void Play(string cue)
        {
            if (cue == null || muted || !bank.TryGetValue(cue, out var sound)) return;
            // The magnet can trigger many pickups in a single frame.
            float now = Time.unscaledTime;
            if (now < sound.ready) return;
            bank[cue] = (sound.clip, sound.interval, now + sound.interval);
            source.PlayOneShot(sound.clip);
        }

        public void Dispose()
        {
            if (source)
            {
                source.Stop();
                UnityEngine.Object.Destroy(source);
            }
            foreach (var sound in bank.Values) UnityEngine.Object.Destroy(sound.clip);
            bank.Clear();
        }
    }
}
