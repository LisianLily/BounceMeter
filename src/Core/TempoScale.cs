namespace BounceMeter
{
    // The wheel selects discrete reference speeds. Manual BPM remains continuous
    // in one-BPM steps, including values outside the first and last presets.
    internal sealed class TempoScale
    {
        public const int MinBpm = 20;
        public const int MaxBpm = 300;

        public readonly string Name;
        public readonly int Bpm;

        private TempoScale(string name, int bpm)
        {
            Name = name;
            Bpm = bpm;
        }

        // Settled readings from the iOS picker, in display order.
        private static readonly TempoScale[] entries =
        {
            new TempoScale("Larghissimo", 24),
            new TempoScale("Grave", 40),
            new TempoScale("Lento", 45),
            new TempoScale("Largo", 50),
            new TempoScale("Larghetto", 55),
            new TempoScale("Adagio", 65),
            new TempoScale("Adagietto", 69),
            new TempoScale("Andante", 77),
            new TempoScale("Andantino", 83),
            new TempoScale("Moderato", 97),
            new TempoScale("Allegretto", 109),
            new TempoScale("Allegro", 132),
            new TempoScale("Vivace", 140),
            new TempoScale("Vivacissimo", 150),
            new TempoScale("Allegrissimo", 167),
            new TempoScale("Presto", 177),
            new TempoScale("Prestissimo", 190)
        };

        public static int Count { get { return entries.Length; } }

        public static TempoScale At(int index)
        {
            return entries[index];
        }

        public static int NearestIndex(int bpm)
        {
            // The recording doesn't show every boundary. Prefer the faster
            // term on an exact tie without rounding the actual BPM.
            for (int i = 0; i < entries.Length - 1; i++)
                if (2 * bpm < entries[i].Bpm + entries[i + 1].Bpm)
                    return i;
            return entries.Length - 1;
        }
    }
}
