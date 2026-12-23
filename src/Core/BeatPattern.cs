using System;
using System.Threading;

namespace BounceMeter
{
    // Pattern fields travel together when a preset is saved or restored.
    // Audio captures each note at its onset, so edits do not alter a ringing note.
    internal sealed class BeatPattern
    {
        public const int Capacity = 16;
        public readonly int[] Volumes = new int[Capacity];
        public readonly int[] Tones = new int[Capacity];
        public volatile int Beats = 1;
        public volatile int Bpm = 77;
        public volatile int Bank;

        public BeatPattern()
        {
            Reset(65, 0);
        }

        public void Reset(int volume, int tone)
        {
            for (int i = 0; i < Capacity; i++)
            {
                Volumes[i] = volume;
                Tones[i] = tone;
            }
        }

        public void Restore(string levels, string voices)
        {
            string[] volumes = levels.Split(':'), tones = voices.Split(':');
            for (int i = 0; i < Capacity && i < volumes.Length && i < tones.Length; i++)
            {
                int level, tone;
                if (int.TryParse(volumes[i], out level) && int.TryParse(tones[i], out tone))
                {
                    Volatile.Write(ref Volumes[i], Math.Max(0, Math.Min(100, level)));
                    Volatile.Write(ref Tones[i], Math.Max(0, Math.Min(2, tone)));
                }
            }
        }

        public string Serialize()
        {
            return string.Join(":", Volumes) + "," + string.Join(":", Tones);
        }
    }
}
