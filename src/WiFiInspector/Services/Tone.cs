using System.Runtime.InteropServices;

namespace WiFiInspector.Services;

/// <summary>Short sine-wave beeps for Locate mode, played asynchronously from an in-memory WAV via winmm.</summary>
internal static partial class Tone
{
    private const uint SND_MEMORY = 0x0004, SND_ASYNC = 0x0001, SND_NODEFAULT = 0x0002;

    [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PlaySound(IntPtr sound, IntPtr module, uint flags);

    private static readonly Dictionary<int, IntPtr> Cache = [];

    public static void Play(int frequency, int durationMs)
    {
        frequency = frequency / 50 * 50; // bucket to keep the cache small
        if (!Cache.TryGetValue(frequency, out var buffer))
        {
            byte[] wav = BuildWav(frequency, durationMs);
            buffer = Marshal.AllocHGlobal(wav.Length); // kept for app lifetime (async playback reads it)
            Marshal.Copy(wav, 0, buffer, wav.Length);
            Cache[frequency] = buffer;
        }
        PlaySound(buffer, IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
    }

    private static byte[] BuildWav(int freq, int ms)
    {
        const int rate = 44100;
        int samples = rate * ms / 1000;
        using var mem = new MemoryStream();
        using var w = new BinaryWriter(mem);
        w.Write("RIFF"u8); w.Write(36 + samples * 2); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(samples * 2);
        for (int i = 0; i < samples; i++)
        {
            double env = Math.Min(1, Math.Min(i, samples - i) / (rate * 0.005)); // 5 ms fade to avoid clicks
            w.Write((short)(Math.Sin(2 * Math.PI * freq * i / rate) * 9000 * env));
        }
        return mem.ToArray();
    }
}
