using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace BounceMeter
{
    internal sealed partial class Player : IDisposable
    {
        public readonly BeatPattern Pattern = new BeatPattern();
        public volatile bool Failed;
        public bool SilentTest;

        const int blockSamples = Rhythm.SampleRate / 100;
        const int blockBytes = blockSamples * sizeof(short);
        const int queueDepth = 5;
        const uint waveMapper = uint.MaxValue, callbackEvent = 0x50000;
        const int inQueue = 0x10;
        static readonly long blockTicks = Stopwatch.Frequency / 100;
        static readonly int len = Marshal.SizeOf(typeof(Header));
        static readonly int flags = Marshal.OffsetOf(typeof(Header), "flags").ToInt32();

        // Only the audio thread calls waveOut. A new ID distinguishes even a Stop/Start
        // pair that arrives while the driver is returning the previous buffers.
        const int Closing = -1;
        volatile int request;
        int nextId;
        int deviceSession;
        Thread thread;
        AutoResetEvent wake;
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

        // Called from the UI thread during initialization. No samples are submitted yet.
        public void Prepare()
        {
            if (request == Closing)
                throw new ObjectDisposedException("Player");
            if (thread != null)
                return;
            wake = new AutoResetEvent(false);
            thread = new Thread(Run)
            {
                IsBackground = true,
                Priority = ThreadPriority.AboveNormal,
                Name = "BounceMeter audio"
            };
            thread.Start();
        }

        public void Start()
        {
            Prepare();
            lock (gate)
            {
                Failed = false;
                position = 0;
                speed = Pattern.Bpm;
                stamp = Stopwatch.GetTimestamp();
                request = ++nextId;
            }
            wake.Set();
        }

        public void Stop()
        {
            if (request <= 0)
                return;
            request = 0;
            wake.Set();
        }

        public void Dispose()
        {
            if (request == Closing)
                return;
            request = Closing;
            if (thread != null)
            {
                wake.Set();
                thread.Join();
                wake.Dispose();
            }
        }

        static void Check(int code)
        {
            if (code != 0)
                throw new InvalidOperationException();
        }

        void Run()
        {
            var samples = new short[blockSamples];
            // Load the embedded clips and compile the mixer off the first-press path.
            new Rhythm().Fill(samples, Pattern.Bpm, Pattern.Beats, Pattern.Volumes, Pattern.Tones, Pattern.Bank);
            while (request != Closing)
            {
                // A device opened for an earlier request might now be stale.
                // Until our first successful write, permit one fresh open for
                // the current request. A failure on that open uses visual time.
                deviceSession = request;
                try
                {
                    RunDevice(samples);
                }
                catch (InvalidOperationException)
                {
                    // If pre-opening failed, retry on Play. On a playback failure,
                    // keep the visual beat running until the next Start request.
                    while (deviceSession > 0 && request == deviceSession)
                    {
                        lock (gate)
                        {
                            if (request != deviceSession)
                                break;
                            Failed = true;
                            long now = Stopwatch.GetTimestamp();
                            position += (now - stamp) / (double)Stopwatch.Frequency * speed / 60;
                            stamp = now;
                            speed = Pattern.Bpm;
                        }
                        wake.WaitOne(30);
                    }
                    while (request == 0)
                        wake.WaitOne();
                }
            }
        }

        void RunDevice(short[] samples)
        {
            IntPtr h = IntPtr.Zero;
            var fmt = new Format
            {
                tag = 1,
                channels = 1,
                rate = Rhythm.SampleRate,
                bytes = Rhythm.SampleRate * sizeof(short),
                block = 2,
                bits = 16
            };
            int prepared = 0;
            var buffers = new IntPtr[queueDepth];
            try
            {
                // Let Windows route the default stream when the output changes.
                Check(waveOutOpen(out h, waveMapper, ref fmt, wake.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, callbackEvent));
                for (int i = 0; i < buffers.Length; i++)
                {
                    IntPtr p = buffers[i] = Marshal.AllocHGlobal(len + blockBytes);
                    Marshal.StructureToPtr(new Header { data = IntPtr.Add(p, len), size = blockBytes }, p, false);
                    Check(waveOutPrepareHeader(h, p, len));
                    prepared++;
                }

                // The device event also wakes us for commands. Stopped playback
                // needs no polling, timer or stream of silent buffers.
                int session;
                while ((session = request) != Closing)
                {
                    if (session == 0)
                    {
                        wake.WaitOne();
                        continue;
                    }

                    Play(h, buffers, samples, session);
                    Check(waveOutReset(h));
                }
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

        void Play(IntPtr h, IntPtr[] buffers, short[] samples, int session)
        {
            var rhythm = new Rhythm();
            var starts = new double[queueDepth];
            var rates = new int[queueDepth];
            int index = 0;
            long due = 0;
            while (request == session)
            {
                IntPtr p = buffers[index];
                if ((Marshal.ReadInt32(p, flags) & inQueue) != 0)
                {
                    // Allow a routing change or system resume to complete. Commands
                    // and buffer completions both interrupt this wait immediately.
                    if (!wake.WaitOne(1500) && (Marshal.ReadInt32(p, flags) & inQueue) != 0)
                        throw new InvalidOperationException();
                    continue;
                }

                starts[index] = rhythm.beat + rhythm.phase;
                rates[index] = Pattern.Bpm;
                rhythm.Fill(samples, rates[index], Pattern.Beats, Pattern.Volumes, Pattern.Tones, Pattern.Bank);
                if (SilentTest)
                    Array.Clear(samples, 0, samples.Length);
                Marshal.Copy(samples, 0, IntPtr.Add(p, len), samples.Length);
                if (request != session)
                    break;
                Check(waveOutWrite(h, p, len));
                index = (index + 1) % queueDepth;

                // The first write starts playback. Subsequent writes replace a
                // completed block, so the next slot now holds the audible beat.
                int front = 0;
                long now = Stopwatch.GetTimestamp();
                if (rhythm.frames == blockSamples)
                {
                    deviceSession = session;
                    due = now;
                }
                else if (rhythm.frames <= queueDepth * blockSamples)
                    continue;
                else
                {
                    front = index;
                    due += blockTicks;
                    // Advance on the sample timeline, gently correcting for clock
                    // drift instead of copying each callback's scheduling jitter.
                    long error = now - due;
                    due += Math.Abs(error) >= queueDepth * blockTicks ? error : error / 16;
                }
                lock (gate)
                {
                    if (request != session)
                        break;
                    position = starts[front];
                    speed = rates[front];
                    stamp = due;
                }
            }
        }
    }
}
