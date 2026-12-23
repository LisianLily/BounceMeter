using System;
using System.Collections.Generic;

namespace BounceMeter
{
    internal sealed class TapTempo
    {
        readonly List<long> taps = new List<long>();
        // Average up to five intervals. A long pause starts a new measurement.
        public int? Record(long now)
        {
            if (taps.Count > 0 && now - taps[taps.Count - 1] > 3100)
                taps.Clear();
            taps.Add(now);
            if (taps.Count > 6)
                taps.RemoveAt(0);
            if (taps.Count < 2 || now <= taps[0])
                return null;
            return (int)Math.Round(60000.0 * (taps.Count - 1) / (now - taps[0]));
        }
    }
}
