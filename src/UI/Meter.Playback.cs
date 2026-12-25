using System;
using System.Windows.Media;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        long lastTap = -1000;
        string notice = "";
        long until;
        static int Clamp(int n, int min, int max)
        {
            return Math.Max(min, Math.Min(max, n));
        }

        void Step(int col, int delta)
        {
            if (col == 0)
                audio.Pattern.Beats = Clamp(audio.Pattern.Beats + delta, 1, 16);
            else if (col == 1)
                audio.Pattern.Bpm = Clamp(audio.Pattern.Bpm + delta, TempoScale.MinBpm, TempoScale.MaxBpm);
            else
            {
                int current = Tempo;
                int next = Clamp(current + delta, 0, TempoScale.Count - 1);
                // Scrolling past the end must not reset a manual 300 BPM to 190.
                if (next != current || delta == 0)
                    audio.Pattern.Bpm = TempoScale.At(next).Bpm;
            }
            UpdateTrayTempo();
            InvalidateVisual();
        }

        double stoppedAt;
        bool animating;
        long redrawAt = long.MaxValue;
        bool failedAtDraw;
        bool NeedsAnimation
        {
            get { return playing || ball.Opacity > 0 || redrawAt != long.MaxValue; }
        }

        void Animate()
        {
            if (animating || !win.IsVisible)
                return;
            animating = true;
            CompositionTarget.Rendering += Frame;
        }

        void StopAnimation()
        {
            CompositionTarget.Rendering -= Frame;
            animating = false;
        }

        void Frame(object sender, EventArgs args)
        {
            FlushWindowMove();
            long now = clock.ElapsedMilliseconds;
            bool visible = StageVisible && win.WindowState != System.Windows.WindowState.Minimized;
            if (visible)
            {
                if (now >= redrawAt || failedAtDraw != audio.Failed)
                    InvalidateVisual();
                if (playing || ball.Opacity > 0)
                    UpdateMotion(now);
            }
            if (drag != DragTarget.Window && (!visible || !NeedsAnimation))
                StopAnimation();
        }

        void Toggle()
        {
            switched = clock.ElapsedMilliseconds;
            revealEnd = 0;
            playing = !playing;
            if (playing)
                audio.Start();
            else
            {
                stoppedAt = audio.Position;
                audio.Stop();
            }

            Animate();
            InvalidateVisual();
        }

        void Notify(string s)
        {
            notice = s;
            until = clock.ElapsedMilliseconds + 1300;
            Animate();
            InvalidateVisual();
        }

        void Tap(long now)
        {
            lastTap = now;
            Animate();
            int? estimate = tapTempo.Record(now);
            if (estimate.HasValue)
                audio.Pattern.Bpm = Clamp(estimate.Value, TempoScale.MinBpm, TempoScale.MaxBpm);
            UpdateTrayTempo();
            InvalidateVisual();
        }

        readonly TapTempo tapTempo = new TapTempo();
    }
}
