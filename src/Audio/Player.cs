using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace BounceMeter
{
    internal sealed partial class Player
    {
        public readonly BeatPattern Pattern = new BeatPattern();

        public volatile bool Failed;
        public bool SilentTest;
        volatile bool stop;
        Thread thread;
        readonly object gate = new object();
        long stamp;
        double position;
        int speed;
        public double Position
        {
            get
            {
                lock (gate)
                    return stamp == 0 ? 0 : Math.Max(0, position + (Stopwatch.GetTimestamp() - stamp) / (double)Stopwatch.Frequency * speed / 60);
            }
        }

        public void Start()
        {
            stop = Failed = false;
            lock (gate)
                stamp = 0;
            thread = new Thread(Run)
            {
                IsBackground = true,
                Priority = ThreadPriority.AboveNormal
            };
            thread.Start();
        }

        public void Stop()
        {
            stop = true;
            if (thread != null)
                thread.Join();
            thread = null;
        }

        static void Check(int code)
        {
            if (code != 0)
                throw new InvalidOperationException();
        }

        void Run()
        {
            IntPtr h = IntPtr.Zero;
            const int blockSamples = Rhythm.SampleRate / 100;
            const int blockBytes = blockSamples * sizeof(short);
            const int queueDepth = 5;
            const int queuedSamples = blockSamples * queueDepth;
            var fmt = new Format
            {
                tag = 1,
                channels = 1,
                rate = Rhythm.SampleRate,
                bytes = Rhythm.SampleRate * sizeof(short),
                block = 2,
                bits = 16
            };
            int len = Marshal.SizeOf(typeof(Header)), prepared = 0;
            int flags = Marshal.OffsetOf(typeof(Header), "flags").ToInt32();
            var buffers = new IntPtr[queueDepth];
            var samples = new short[blockSamples];
            var rhythm = new Rhythm();
            using (var ready = new System.Threading.AutoResetEvent(false))
            {
                try
                {
                    Check(waveOutOpen(out h, uint.MaxValue, ref fmt, ready.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x50000));
                    for (int i = 0; i < buffers.Length; i++)
                    {
                        IntPtr p = buffers[i] = Marshal.AllocHGlobal(len + blockBytes);
                        Marshal.StructureToPtr(new Header { data = IntPtr.Add(p, len), size = blockBytes }, p, false);
                        Check(waveOutPrepareHeader(h, p, len));
                        prepared++;
                    }

                    int index = 0;
                    while (!stop)
                    {
                        IntPtr p = buffers[index];
                        if ((Marshal.ReadInt32(p, flags) & 16) != 0)
                        {
                            ready.WaitOne(15);
                            continue;
                        }

                        int rate = Pattern.Bpm;
                        rhythm.Fill(samples, rate, Pattern.Beats, Pattern.Volumes, Pattern.Tones, Pattern.Bank);
                        if (SilentTest)
                            Array.Clear(samples, 0, samples.Length);
                        Marshal.Copy(samples, 0, IntPtr.Add(p, len), samples.Length);
                        Check(waveOutWrite(h, p, len));
                        index = (index + 1) % buffers.Length;
                        if (rhythm.frames >= queuedSamples)
                        {
                            lock (gate)
                            {
                                // Subtract the five queued 10 ms blocks from the renderer cursor.
                                position = rhythm.beat + rhythm.phase - (queuedSamples / (double)Rhythm.SampleRate) * rate / 60;
                                if (position < 0 && rhythm.frames > queuedSamples)
                                    position += Pattern.Beats;
                                speed = rate;
                                stamp = Stopwatch.GetTimestamp();
                            }
                        }
                    }
                }
                catch (InvalidOperationException)
                {
                    Failed = true;
                }
                finally
                {
                    if (h != IntPtr.Zero)
                        waveOutReset(h);
                    for (int i = 0; i < buffers.Length; i++)
                    {
                        if (i < prepared)
                            waveOutUnprepareHeader(h, buffers[i], len);
                        if (buffers[i] != IntPtr.Zero)
                            Marshal.FreeHGlobal(buffers[i]);
                    }

                    if (h != IntPtr.Zero)
                        waveOutClose(h);
                }
            }

            if (Failed)
            {
                long last = Stopwatch.GetTimestamp();
                double pos = 0;
                while (!stop)
                {
                    long now = Stopwatch.GetTimestamp();
                    lock (gate)
                    {
                        speed = Pattern.Bpm;
                        pos += (now - last) / (double)Stopwatch.Frequency * speed / 60;
                        stamp = last = now;
                        position = pos;
                    }

                    Thread.Sleep(15);
                }
            }
        }
    }
}
