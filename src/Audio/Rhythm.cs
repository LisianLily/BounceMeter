using System;
using System.IO;
using System.Threading;

namespace BounceMeter
{
    // Each sample belongs to the same timeline, independent of UI frame rate.
    internal sealed class Rhythm
    {
        public const int SampleRate = 48000;
        public double phase;
        public int beat;
        public long frames;
        int age;
        // Each bank uses the same gray, white, black order.
        static readonly short[][] clips =
        {
            Load(0),
            Load(1),
            Load(2),
            Load(3),
            Load(4),
            Load(5),
            Load(6),
            Load(7),
            Load(8)
        };
        static short[] Load(int n)
        {
            using (var input = typeof(Rhythm).Assembly.GetManifestResourceStream("tone" + n + ".pcm"))
            using (var reader = new BinaryReader(input))
            {
                var clip = new short[input.Length / 2 + 1];
                for (int i = 0; i < clip.Length - 1; i++)
                    clip[i] = reader.ReadInt16();
                return clip;
            }
        }

        short[] current;
        double gain;
        public void Fill(short[] data, int bpm, int beats, int[] volumes, int[] tones, int bank)
        {
            double step = bpm / (SampleRate * 60.0);
            for (int i = 0; i < data.Length; i++)
            {
                if (phase >= 1 - 1e-10)
                {
                    phase = Math.Max(0, phase - 1);
                    beat = (beat + 1) % beats;
                    age = 0;
                }

                if (age == 0)
                {
                    current = clips[bank * 3 + Volatile.Read(ref tones[beat])];
                    gain = Volatile.Read(ref volumes[beat]) / 100.0;
                }

                // Linear 24 kHz to 48 kHz interpolation. Latch the voice until the next hit.
                int k = age / 2;
                double sample = k >= current.Length - 1 ? 0 : (age % 2 == 0 ? current[k] : (current[k] + current[k + 1]) * 0.5);
                data[i] = (short)(sample * gain);
                phase += step;
                age++;
                frames++;
            }
        }
    }
}
