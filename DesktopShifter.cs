using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;

class Program
{
    // ==================== P/Invoke Declarations ====================
    [DllImport("kernel32.dll")]
    static extern IntPtr GetConsoleWindow();

    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    const int SW_HIDE = 0;

    [DllImport("user32.dll")]
    public static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("user32.dll")]
    public static extern int GetSystemMetrics(int nIndex);
    const int SM_CXSCREEN = 0;
    const int SM_CYSCREEN = 1;

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vKey);
    const int VK_ESCAPE = 0x1B;

    [DllImport("gdi32.dll")]
    public static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest,
                                     IntPtr hdcSrc, int xSrc, int ySrc, uint rop);
    [DllImport("gdi32.dll")]
    public static extern bool StretchBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest,
                                         IntPtr hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, uint rop);
    [DllImport("gdi32.dll")]
    public static extern bool PatBlt(IntPtr hdc, int x, int y, int w, int h, uint rop);
    [DllImport("gdi32.dll")]
    public static extern bool Ellipse(IntPtr hdc, int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")]
    public static extern bool Rectangle(IntPtr hdc, int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")]
    public static extern IntPtr CreateSolidBrush(int crColor);
    [DllImport("gdi32.dll")]
    public static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
    [DllImport("gdi32.dll")]
    public static extern bool DeleteObject(IntPtr hObject);

    [DllImport("winmm.dll")]
    public static extern uint waveOutOpen(out IntPtr phwo, uint uDeviceID, ref WAVEFORMATEX pwfx,
                                          IntPtr dwCallback, IntPtr dwInstance, uint fdwOpen);
    [DllImport("winmm.dll")]
    public static extern uint waveOutPrepareHeader(IntPtr hwo, ref WAVEHDR pwh, uint cbwh);
    [DllImport("winmm.dll")]
    public static extern uint waveOutWrite(IntPtr hwo, ref WAVEHDR pwh, uint cbwh);
    [DllImport("winmm.dll")]
    public static extern uint waveOutUnprepareHeader(IntPtr hwo, ref WAVEHDR pwh, uint cbwh);
    [DllImport("winmm.dll")]
    public static extern uint waveOutClose(IntPtr hwo);

    [StructLayout(LayoutKind.Sequential)]
    public struct WAVEFORMATEX
    {
        public ushort wFormatTag;
        public ushort nChannels;
        public uint nSamplesPerSec;
        public uint nAvgBytesPerSec;
        public ushort nBlockAlign;
        public ushort wBitsPerSample;
        public ushort cbSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct WAVEHDR
    {
        public IntPtr lpData;
        public uint dwBufferLength;
        public uint dwBytesRecorded;
        public IntPtr dwUser;
        public uint dwFlags;
        public uint dwLoops;
        public IntPtr lpNext;
        public IntPtr reserved;
    }

    // Constants
    const uint WAVE_MAPPER = 0xFFFFFFFF;
    const uint WAVE_FORMAT_PCM = 1;
    const uint CALLBACK_NULL = 0;
    const uint SRCCOPY = 0x00CC0020;
    const uint SRCINVERT = 0x00660046;
    const uint DSTINVERT = 0x00550009;
    const uint PATINVERT = 0x005A0049;
    const uint MERGECOPY = 0x00C000CA;

    static volatile bool running = true;
    static Random rand = new Random();

    // ==================== Sound Generation & Playback ====================

    static byte[] GenerateSound1()
    {
        int size = 8000 * 30;
        byte[] buffer = new byte[size];
        for (uint t = 0; t < size; t++)
        {
            // Translated from: t<<1^(t<<1)+(t>>7)&t>>12|t>>4-(1^7&t>>19)|t>>7
            uint val = (t << 1) ^ (((t << 1) + (t >> 7)) & (t >> 12)) |
                       ((t >> 4) - ((1u ^ 7u) & (t >> 19))) |
                       (t >> 7);
            buffer[t] = (byte)val;
        }
        return buffer;
    }

    static byte[] GenerateSound2()
    {
        int size = 8000 * 30;
        byte[] buffer = new byte[size];
        for (uint t = 0; t < size; t++)
        {
            // t*((t/2>>10|t%16*t>>8)&8*t>>12&18)|-(t/16)+64
            uint part1 = t * (((t / 2 >> 10) | ((t % 16) * (t >> 8))) & (8 * (t >> 12) & 18));
            uint part2 = (uint)(-(t / 16)) + 64;
            buffer[t] = (byte)(part1 | part2);
        }
        return buffer;
    }

    static byte[] GenerateSound3()
    {
        int size = 8000 * 30;
        byte[] buffer = new byte[size];
        for (uint t = 0; t < size; t++)
        {
            // 43*(4*t>>43|4*t>>4)
            uint val = 43 * ((4 * t >> 43) | (4 * t >> 4));
            buffer[t] = (byte)val;
        }
        return buffer;
    }

    static byte[] GenerateSound4()
    {
        int size = 22050 * 30;
        byte[] buffer = new byte[size];
        for (uint t = 0; t < size; t++)
        {
            // t>>6^t&t>>9^t>>12|(t<<(t>>6)%4^-t&-t>>13)%128^-t>>1
            uint neg = ~t + 1u;   // proper unsigned negation (matches C++ DWORD -t)
            uint a = (t >> 6) ^ t & (t >> 9) ^ (t >> 12);
            uint b = ((t << (int)((t >> 6) % 4)) ^ (neg & (neg >> 13))) % 128u;
            uint c = neg >> 1;
            buffer[t] = (byte)(a | b ^ c);
        }
        return buffer;
    }
    static byte[] GenerateSound5()
    {
        int size = 8000 * 30;
        byte[] buffer = new byte[size];
        for (uint t = 0; t < size; t++)
        {
            // t>>6^t&t>>9^t>>12|((t>>6|t<<1)+(t>>5|t<<3|t>>3)|t>>2|t<<1)
            uint left = (t >> 6) ^ t & (t >> 9) ^ (t >> 12);
            uint inner = ((t >> 6) | (t << 1)) + ((t >> 5) | (t << 3) | (t >> 3));
            uint right = (inner | (t >> 2) | (t << 1));
            buffer[t] = (byte)(left | right);
        }
        return buffer;
    }

    static byte[] GenerateSound6()
    {
        int size = 8000 * 30;
        byte[] buffer = new byte[size];
        for (uint t = 0; t < size; t++)
        {
            // t>>(t%32?4:3)|(t%128?t>>3:t>>3|t>>9)
            uint shift = (t % 32 != 0) ? 4u : 3u;
            uint part1 = t >> (int)shift;
            uint part2 = (t % 128 != 0) ? (t >> 3) : ((t >> 3) | (t >> 9));
            buffer[t] = (byte)(part1 | part2);
        }
        return buffer;
    }

    static byte[] GenerateSound7()
    {
        int size = 8000 * 30;
        byte[] buffer = new byte[size];
        for (uint t = 0; t < size; t++)
        {
            // t*(0xCA98>>(t>>9&14)&15)|t>>8
            uint val = t * ((0xCA98u >> (int)((t >> 9) & 14)) & 15) | (t >> 8);
            buffer[t] = (byte)val;
        }
        return buffer;
    }

    static void PlayBuffer(byte[] data, int sampleRate)
    {
        if (data == null || data.Length == 0) return;

        WAVEFORMATEX wfx = new WAVEFORMATEX
        {
            wFormatTag = (ushort)WAVE_FORMAT_PCM,
            nChannels = 1,
            nSamplesPerSec = (uint)sampleRate,
            nAvgBytesPerSec = (uint)sampleRate,
            nBlockAlign = 1,
            wBitsPerSample = 8,
            cbSize = 0
        };

        IntPtr hWaveOut;
        uint result = waveOutOpen(out hWaveOut, WAVE_MAPPER, ref wfx, IntPtr.Zero, IntPtr.Zero, CALLBACK_NULL);
        if (result != 0) return; // failed to open

        IntPtr audioPtr = Marshal.AllocHGlobal(data.Length);
        Marshal.Copy(data, 0, audioPtr, data.Length);

        WAVEHDR header = new WAVEHDR
        {
            lpData = audioPtr,
            dwBufferLength = (uint)data.Length,
            dwBytesRecorded = 0,
            dwUser = IntPtr.Zero,
            dwFlags = 0,
            dwLoops = 0,
            lpNext = IntPtr.Zero,
            reserved = IntPtr.Zero
        };

        uint hdrSize = (uint)Marshal.SizeOf(typeof(WAVEHDR));
        waveOutPrepareHeader(hWaveOut, ref header, hdrSize);
        waveOutWrite(hWaveOut, ref header, hdrSize);

        // Keep resources alive for full 30 seconds while audio plays asynchronously
        Thread.Sleep(30000);

        waveOutUnprepareHeader(hWaveOut, ref header, hdrSize);
        waveOutClose(hWaveOut);
        Marshal.FreeHGlobal(audioPtr);
    }

    static void PlayPhaseSound(int phase)
    {
        byte[] buffer;
        int sampleRate;

        switch (phase)
        {
            case 1: buffer = GenerateSound1(); sampleRate = 8000; break;
            case 2: buffer = GenerateSound2(); sampleRate = 8000; break;
            case 3: buffer = GenerateSound3(); sampleRate = 8000; break;
            case 4: buffer = GenerateSound4(); sampleRate = 22050; break;
            case 5: buffer = GenerateSound5(); sampleRate = 8000; break;
            case 6: buffer = GenerateSound6(); sampleRate = 8000; break;
            case 7: buffer = GenerateSound7(); sampleRate = 8000; break;
            default: return;
        }

        PlayBuffer(buffer, sampleRate);
    }

    // ==================== Chaotic Desktop GDI Effects ====================

    static void DoChaoticDesktopEffect(int durationMs)
    {
        IntPtr desktopDC = GetDC(IntPtr.Zero);
        if (desktopDC == IntPtr.Zero) return;

        int screenW = GetSystemMetrics(SM_CXSCREEN);
        int screenH = GetSystemMetrics(SM_CYSCREEN);

        Stopwatch sw = Stopwatch.StartNew();

        while (sw.ElapsedMilliseconds < durationMs && running)
        {
            // === CHAOTIC BLIT STORM (core glitch effect) ===
            for (int i = 0; i < 30; i++)
            {
                int x = rand.Next(screenW);
                int y = rand.Next(screenH);
                int ww = rand.Next(30, 250);
                int hh = rand.Next(30, 250);

                int sx = rand.Next(Math.Max(1, screenW - ww));
                int sy = rand.Next(Math.Max(1, screenH - hh));

                uint rop = (rand.Next(3) == 0) ? SRCINVERT : SRCCOPY;
                BitBlt(desktopDC, x, y, ww, hh, desktopDC, sx, sy, rop);
            }

            // === SCREEN INVERT FLASHES ===
            if (rand.Next(8) == 0)
            {
                BitBlt(desktopDC, 0, 0, screenW, screenH, desktopDC, 0, 0, DSTINVERT);
            }

            // === STRETCH / TEAR DISTORTION ===
            if (rand.Next(6) == 0)
            {
                int dx = rand.Next(-40, 40);
                int dy = rand.Next(-40, 40);
                StretchBlt(desktopDC, dx, dy, screenW + rand.Next(-60, 60), screenH + rand.Next(-60, 60),
                           desktopDC, 0, 0, screenW, screenH, SRCCOPY);
            }

            // === RANDOM SHAPES (rects + ellipses) ===
            if (rand.Next(4) == 0)
            {
                IntPtr brush = CreateSolidBrush(rand.Next(0xFFFFFF));
                IntPtr oldBrush = SelectObject(desktopDC, brush);

                int x1 = rand.Next(screenW);
                int y1 = rand.Next(screenH);
                int x2 = x1 + rand.Next(20, 180);
                int y2 = y1 + rand.Next(20, 180);

                if (rand.Next(2) == 0)
                    Ellipse(desktopDC, x1, y1, x2, y2);
                else
                    Rectangle(desktopDC, x1, y1, x2, y2);

                SelectObject(desktopDC, oldBrush);
                DeleteObject(brush);
            }

            // === PATBLT PATTERN INVERTS ===
            if (rand.Next(12) == 0)
            {
                int px = rand.Next(screenW);
                int py = rand.Next(screenH);
                PatBlt(desktopDC, px, py, rand.Next(100, 400), rand.Next(100, 400), PATINVERT);
            }

            // === EXTRA AGGRESSIVE GLITCH (more blits) ===
            if (rand.Next(5) == 0)
            {
                for (int k = 0; k < 15; k++)
                {
                    int bx = rand.Next(screenW - 80);
                    int by = rand.Next(screenH - 80);
                    BitBlt(desktopDC, bx, by, 80, 80, desktopDC, bx + rand.Next(-30, 30), by + rand.Next(-30, 30), SRCINVERT);
                }
            }

            Thread.Sleep(8); // ~125 "frames" per second - chaotic but runnable
        }

        ReleaseDC(IntPtr.Zero, desktopDC);
    }

    // ==================== Escape Key Watcher ====================
    static void EscapeWatcher()
    {
        while (running)
        {
            if ((GetAsyncKeyState(VK_ESCAPE) & 0x8000) != 0)
            {
                running = false;
                Environment.Exit(0);
            }
            Thread.Sleep(80);
        }
    }

    // ==================== Main Entry ====================
    static void Main()
    {
        // Hide console window (if compiled as console app)
        IntPtr consoleHwnd = GetConsoleWindow();
        if (consoleHwnd != IntPtr.Zero)
            ShowWindow(consoleHwnd, SW_HIDE);

        // Start global ESC key watcher for instant termination
        new Thread(EscapeWatcher).Start();

        // Run 7 phases - each exactly ~30 seconds with its sound + chaotic desktop drawing
        for (int phase = 1; phase <= 7 && running; phase++)
        {
            // Start sound playback in background thread (it will Sleep internally for 30s)
            Thread soundThread = new Thread(() => PlayPhaseSound(phase));
            soundThread.IsBackground = true;
            soundThread.Start();

            // Main thread does chaotic GDI desktop effects for 30 seconds
            DoChaoticDesktopEffect(30000);
        }

        running = false;
    }
}
