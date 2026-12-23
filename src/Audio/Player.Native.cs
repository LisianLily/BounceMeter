using System;
using System.Runtime.InteropServices;

namespace BounceMeter
{
    internal sealed partial class Player
    {
        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        struct Format
        {
            public ushort tag, channels;
            public uint rate, bytes;
            public ushort block, bits, extra;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Header
        {
            public IntPtr data;
            public uint size, recorded;
            public IntPtr user;
            public uint flags, loops;
            public IntPtr next, reserved;
        }

        [DllImport("winmm.dll")]
        static extern int waveOutOpen(out IntPtr h, uint device, ref Format f, IntPtr callback, IntPtr user, uint flags);
        [DllImport("winmm.dll")]
        static extern int waveOutPrepareHeader(IntPtr h, IntPtr p, int len);
        [DllImport("winmm.dll")]
        static extern int waveOutWrite(IntPtr h, IntPtr p, int len);
        [DllImport("winmm.dll")]
        static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")]
        static extern int waveOutUnprepareHeader(IntPtr h, IntPtr p, int len);
        [DllImport("winmm.dll")]
        static extern int waveOutClose(IntPtr h);
    }
}
