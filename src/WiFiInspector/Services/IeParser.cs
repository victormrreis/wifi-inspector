using System.Text;

namespace WiFiInspector.Services;

/// <summary>Decodes 802.11 Information Elements from beacons / probe responses.</summary>
internal static class IeParser
{
    public sealed class Result
    {
        public string Security = "Aberta";
        public string Cipher = "";
        public string? Standard;
        public int WidthMHz = 20;
        public int? StationCount;
        public int? ChannelUtilization;
        public string? Country;
    }

    public static Result Parse(byte[] ies, bool privacyBit, int freqMHz)
    {
        var r = new Result();
        bool ht = false, vht = false, he = false, eht = false, wpa1 = false;
        int[]? akms = null;
        int pairwise = -1;
        int htWidth = 20, vhtWidth = 0, heWidth6 = 0;

        int i = 0;
        while (i + 2 <= ies.Length)
        {
            int id = ies[i], len = ies[i + 1];
            if (i + 2 + len > ies.Length) break;
            var d = new ReadOnlySpan<byte>(ies, i + 2, len);
            switch (id)
            {
                case 7 when len >= 2:
                    r.Country = Encoding.ASCII.GetString(d[..2]).Trim('\0', ' ');
                    break;
                case 11 when len >= 5:
                    r.StationCount = d[0] | (d[1] << 8);
                    r.ChannelUtilization = (int)Math.Round(d[2] * 100 / 255.0);
                    break;
                case 45:
                    ht = true;
                    break;
                case 48:
                    (akms, pairwise) = ParseRsn(d);
                    break;
                case 61 when len >= 2:
                    int offset = d[1] & 0x03;
                    if ((d[1] & 0x04) != 0 && offset is 1 or 3) htWidth = 40;
                    break;
                case 191:
                    vht = true;
                    break;
                case 192 when len >= 3:
                    if (d[0] == 1)
                    {
                        int s0 = d[1], s1 = d[2];
                        vhtWidth = s1 == 0 ? 80 : Math.Abs(s1 - s0) == 8 ? 160 : 160; // 80+80 shown as 160
                    }
                    else if (d[0] is 2 or 3) vhtWidth = 160;
                    break;
                case 221 when len >= 4:
                    if (d[0] == 0x00 && d[1] == 0x50 && d[2] == 0xF2 && d[3] == 0x01) wpa1 = true;
                    break;
                case 255 when len >= 1:
                    int ext = d[0];
                    if (ext == 35) he = true;
                    else if (ext == 108) eht = true;
                    else if (ext == 36 && len >= 7) heWidth6 = ParseHe6GhzWidth(d[1..]);
                    break;
            }
            i += 2 + len;
        }

        // Generation
        if (eht) r.Standard = "Wi-Fi 7 (802.11be)";
        else if (he) r.Standard = freqMHz >= 5925 ? "Wi-Fi 6E (802.11ax)" : "Wi-Fi 6 (802.11ax)";
        else if (vht) r.Standard = "Wi-Fi 5 (802.11ac)";
        else if (ht) r.Standard = "Wi-Fi 4 (802.11n)";
        else if (freqMHz is > 0 and < 3000) r.Standard = "802.11b/g";
        else if (freqMHz > 0) r.Standard = "802.11a";

        r.WidthMHz = Math.Max(htWidth, Math.Max(vhtWidth, heWidth6));

        // Security
        if (akms is { Length: > 0 })
        {
            bool sae = akms.Any(a => a is 8 or 9 or 24 or 25);
            bool psk = akms.Any(a => a is 2 or 6);
            bool owe = akms.Contains(18);
            bool ent192 = akms.Any(a => a is 12 or 13);
            bool ent = akms.Any(a => a is 1 or 3 or 5 or 11);
            r.Security = ent192 ? "WPA3-Enterprise 192"
                : ent ? (akms.Any(a => a is 5) && !akms.Contains(1) ? "WPA3-Enterprise" : "WPA2-Enterprise")
                : sae && psk ? "WPA2/WPA3-Personal"
                : sae ? "WPA3-Personal"
                : psk ? "WPA2-Personal"
                : owe ? "Enhanced Open (OWE)"
                : "WPA2";
            r.Cipher = CipherName(pairwise);
        }
        else if (wpa1) { r.Security = "WPA"; r.Cipher = "TKIP"; }
        else if (privacyBit) { r.Security = "WEP"; r.Cipher = "WEP"; }

        return r;
    }

    private static (int[] akms, int pairwise) ParseRsn(ReadOnlySpan<byte> d)
    {
        try
        {
            int p = 2 + 4; // version + group cipher
            int pc = d[p] | (d[p + 1] << 8); p += 2;
            int pairwise = pc > 0 ? d[p + 3] : -1;
            p += pc * 4;
            int ac = d[p] | (d[p + 1] << 8); p += 2;
            var akms = new int[ac];
            for (int k = 0; k < ac; k++) akms[k] = d[p + k * 4 + 3];
            return (akms, pairwise);
        }
        catch (IndexOutOfRangeException) { return (Array.Empty<int>(), -1); }
    }

    private static int ParseHe6GhzWidth(ReadOnlySpan<byte> d)
    {
        // HE Operation Parameters (3) | BSS Color (1) | Basic MCS (2) | [VHT Op Info (3)] | [Co-hosted (1)] | [6 GHz Op Info (5)]
        int param = d[0] | (d[1] << 8) | (d[2] << 16);
        int p = 6;
        if ((param & (1 << 14)) != 0) p += 3;
        if ((param & (1 << 15)) != 0) p += 1;
        if ((param & (1 << 17)) == 0 || p + 2 > d.Length) return 0;
        return (d[p + 1] & 0x03) switch { 0 => 20, 1 => 40, 2 => 80, _ => 160 };
    }

    private static string CipherName(int suite) => suite switch
    {
        1 => "WEP-40",
        2 => "TKIP",
        4 => "AES-CCMP",
        5 => "WEP-104",
        8 => "GCMP-128",
        9 => "GCMP-256",
        10 => "CCMP-256",
        _ => "",
    };
}
