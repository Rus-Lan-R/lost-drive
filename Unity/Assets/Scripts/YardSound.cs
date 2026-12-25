using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostDrive
{
    public sealed class YardSound : IDisposable
    {
        sealed class Cue
        {
            public readonly List<AudioClip> clips = new();
            public float ready;
            public int last = -1;
        }

        readonly AudioSource source;
        readonly Dictionary<string, Cue> bank = new();
        // Audio variation must not consume the yard's saved random sequence.
        readonly System.Random random = new();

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

            // One-shot effects use either cue.wav or cue-0.wav, cue-1.wav, ...
            foreach (var clip in Resources.LoadAll<AudioClip>("Sounds"))
            {
                int suffix = clip.name.LastIndexOf('-');
                string id = suffix < 0 ? clip.name : clip.name.Substring(0, suffix);
                if (!bank.TryGetValue(id, out var cue)) bank.Add(id, cue = new Cue());
                cue.clips.Add(clip);
            }
        }

        static float Interval(string id) => id switch
        {
            "step" or "scrunch" => .145f,
            "scrape" => .18f,
            "ratchet" or "pick" => .115f,
            "cash" or "metal" or "dig" => .16f,
            "claw" => .42f,
            "bell" or "horn" => .85f,
            "find" or "award" => .55f,
            _ => .075f
        };

        public void Play(string id)
        {
            if (id == null || muted || !bank.TryGetValue(id, out var cue)) return;
            // Limit bursts (e.g. a magnet collecting many items in one frame)
            // and let the first impact stand out during sustained editing.
            float now = Time.unscaledTime;
            if (now < cue.ready) return;
            bool repeating = cue.last >= 0 && now - cue.ready < .25f;
            cue.ready = now + Interval(id);

            int count = cue.clips.Count;
            int index = random.Next(count);
            if (count > 1 && index == cue.last)
                index = (index + 1 + random.Next(count - 1)) % count;
            cue.last = index;
            float level = repeating ? .78f : 1f;
            if (count > 1) level *= .90f + (float)random.NextDouble() * .10f;
            source.PlayOneShot(cue.clips[index], level);
        }

        public void Dispose()
        {
            if (source)
            {
                source.Stop();
                UnityEngine.Object.Destroy(source);
            }
            // The clips are shared Resources assets owned by Unity.
            bank.Clear();
        }
    }
}
