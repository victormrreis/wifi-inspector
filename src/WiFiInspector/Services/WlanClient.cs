using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using static WiFiInspector.Services.WlanNative;

namespace WiFiInspector.Services;

public sealed record WlanAdapter(Guid Id, string Description, string State);

/// <summary>One observed BSS (access point radio) from a scan.</summary>
public sealed record BssInfo
{
    public required string Ssid { get; init; }
    public required string Bssid { get; init; }
    public int Rssi { get; init; }
    public int LinkQuality { get; init; }
    public int FrequencyMHz { get; init; }
    public int Channel { get; init; }
    public string Band { get; init; } = "";
    public int ChannelWidthMHz { get; init; } = 20;
    public string Standard { get; init; } = "";
    public string Security { get; init; } = "";
    public string Cipher { get; init; } = "";
    public bool IsInfrastructure { get; init; } = true;
    public int? StationCount { get; init; }
    public int? ChannelUtilization { get; init; }
    public string? Country { get; init; }
    public int BeaconIntervalMs { get; init; }
    public double MaxRateMbps { get; init; }
    public bool RandomizedMac { get; init; }
}

public sealed record ConnectionInfo
{
    public required string ProfileName { get; init; }
    public required string Ssid { get; init; }
    public required string Bssid { get; init; }
    public int SignalQuality { get; init; }
    public int? Rssi { get; init; }
    public int? Channel { get; init; }
    public double RxRateMbps { get; init; }
    public double TxRateMbps { get; init; }
    public string Phy { get; init; } = "";
    public string Auth { get; init; } = "";
    public string Cipher { get; init; } = "";
}

public sealed class WlanException(string message, int code) : Exception(message)
{
    public int Code { get; } = code;
}

/// <summary>Managed wrapper over the Native Wifi API.</summary>
public sealed class WlanClient : IDisposable
{
    private IntPtr _handle;

    public WlanClient()
    {
        int rc = WlanOpenHandle(ClientVersion2, IntPtr.Zero, out _, out _handle);
        if (rc != ErrorSuccess)
            throw new WlanException($"Não foi possível abrir o serviço WLAN (WlanSvc). Código {rc}.", rc);
    }

    public IReadOnlyList<WlanAdapter> GetAdapters()
    {
        Check(WlanEnumInterfaces(_handle, IntPtr.Zero, out var list), "WlanEnumInterfaces");
        try
        {
            int count = Marshal.ReadInt32(list, 0);
            var result = new List<WlanAdapter>(count);
            for (int i = 0; i < count; i++)
            {
                IntPtr p = list + 8 + i * 532;
                var guid = Marshal.PtrToStructure<Guid>(p);
                string desc = Marshal.PtrToStringUni(p + 16) ?? "";
                int state = Marshal.ReadInt32(p + 16 + 512);
                result.Add(new WlanAdapter(guid, desc, StateName(state)));
            }
            return result;
        }
        finally { WlanFreeMemory(list); }
    }

    /// <summary>Asks the driver for a fresh scan. Results arrive within ~4 s.</summary>
    public void RequestScan(Guid adapter) => WlanScan(_handle, adapter, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);

    public IReadOnlyList<BssInfo> GetBssList(Guid adapter)
    {
        Check(WlanGetNetworkBssList(_handle, adapter, IntPtr.Zero, Dot11BssType.Any, false, IntPtr.Zero, out var list), "WlanGetNetworkBssList");
        try
        {
            int count = Marshal.ReadInt32(list, 4);
            var result = new List<BssInfo>(count);
            for (int i = 0; i < count; i++)
                result.Add(ParseBssEntry(list + 8 + i * 360));
            return result;
        }
        finally { WlanFreeMemory(list); }
    }

    /// <summary>SSIDs that have a saved profile (profile name keyed by SSID).</summary>
    public Dictionary<string, string> GetSavedProfiles(Guid adapter)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        if (WlanGetAvailableNetworkList(_handle, adapter, 0, IntPtr.Zero, out var list) != ErrorSuccess) return map;
        try
        {
            int count = Marshal.ReadInt32(list, 0);
            for (int i = 0; i < count; i++)
            {
                IntPtr p = list + 8 + i * 628;
                string profile = Marshal.PtrToStringUni(p) ?? "";
                string ssid = ReadSsid(p + 512);
                if (profile.Length > 0 && ssid.Length > 0) map.TryAdd(ssid, profile);
            }
        }
        finally { WlanFreeMemory(list); }
        return map;
    }

    public ConnectionInfo? GetCurrentConnection(Guid adapter)
    {
        if (WlanQueryInterface(_handle, adapter, InterfaceOpcode.CurrentConnection, IntPtr.Zero, out _, out var p, IntPtr.Zero) != ErrorSuccess)
            return null;
        try
        {
            int state = Marshal.ReadInt32(p, 0);
            if (state != 1) return null; // wlan_interface_state_connected
            string profile = Marshal.PtrToStringUni(p + 8) ?? "";
            IntPtr assoc = p + 520;
            return new ConnectionInfo
            {
                ProfileName = profile,
                Ssid = ReadSsid(assoc),
                Bssid = ReadMac(assoc + 40),
                Phy = PhyName(Marshal.ReadInt32(assoc + 48)),
                SignalQuality = Marshal.ReadInt32(assoc + 56),
                RxRateMbps = (uint)Marshal.ReadInt32(assoc + 60) / 1000.0,
                TxRateMbps = (uint)Marshal.ReadInt32(assoc + 64) / 1000.0,
                // WLAN_SECURITY_ATTRIBUTES follows the 68-byte association block.
                Auth = AuthName(Marshal.ReadInt32(p + 520 + 68 + 8)),
                Cipher = CipherName(Marshal.ReadInt32(p + 520 + 68 + 12)),
                Rssi = QueryInt(adapter, InterfaceOpcode.Rssi),
                Channel = QueryInt(adapter, InterfaceOpcode.ChannelNumber),
            };
        }
        finally { WlanFreeMemory(p); }
    }

    public void Connect(Guid adapter, string profileName)
    {
        IntPtr name = Marshal.StringToHGlobalUni(profileName);
        try
        {
            var prm = new WlanConnectionParameters { ConnectionMode = 0, Profile = name, BssType = Dot11BssType.Infrastructure };
            Check(WlanConnect(_handle, adapter, prm, IntPtr.Zero), "WlanConnect");
        }
        finally { Marshal.FreeHGlobal(name); }
    }

    public void Disconnect(Guid adapter) => Check(WlanDisconnect(_handle, adapter, IntPtr.Zero), "WlanDisconnect");

    /// <summary>Creates (or overwrites) a per-user profile for the SSID and returns its name.</summary>
    public string CreateProfile(Guid adapter, string ssid, string security, string? passphrase)
    {
        string auth, enc, keyBlock = "";
        if (security.StartsWith("WPA3-Personal", StringComparison.Ordinal)) { auth = "WPA3SAE"; enc = "AES"; }
        else if (security.Contains("Personal", StringComparison.Ordinal) || security == "WPA") { auth = security == "WPA" ? "WPAPSK" : "WPA2PSK"; enc = security == "WPA" ? "TKIP" : "AES"; }
        else if (security is "Aberta") { auth = "open"; enc = "none"; }
        else throw new WlanException("Este tipo de segurança requer configuração pelas Configurações do Windows.", 0);

        if (enc != "none")
        {
            if (string.IsNullOrEmpty(passphrase)) throw new WlanException("Senha obrigatória.", 0);
            keyBlock = $"<sharedKey><keyType>passPhrase</keyType><protected>false</protected><keyMaterial>{SecurityElement.Escape(passphrase)}</keyMaterial></sharedKey>";
        }

        string hex = Convert.ToHexString(Encoding.UTF8.GetBytes(ssid));
        string name = SecurityElement.Escape(ssid);
        string xml = $"""
            <?xml version="1.0"?>
            <WLANProfile xmlns="http://www.microsoft.com/networking/WLAN/profile/v1">
              <name>{name}</name>
              <SSIDConfig><SSID><hex>{hex}</hex><name>{name}</name></SSID></SSIDConfig>
              <connectionType>ESS</connectionType>
              <connectionMode>manual</connectionMode>
              <MSM><security>
                <authEncryption><authentication>{auth}</authentication><encryption>{enc}</encryption><useOneX>false</useOneX></authEncryption>
                {keyBlock}
              </security></MSM>
            </WLANProfile>
            """;
        int rc = WlanSetProfile(_handle, adapter, 0, xml, null, true, IntPtr.Zero, out uint reason);
        if (rc != ErrorSuccess) throw new WlanException($"Falha ao salvar o perfil (código {rc}, motivo {reason}).", rc);
        return ssid;
    }

    private int? QueryInt(Guid adapter, InterfaceOpcode op)
    {
        if (WlanQueryInterface(_handle, adapter, op, IntPtr.Zero, out _, out var p, IntPtr.Zero) != ErrorSuccess) return null;
        try { return Marshal.ReadInt32(p); } finally { WlanFreeMemory(p); }
    }

    // ---------- WLAN_BSS_ENTRY parsing (360 bytes) ----------
    private static BssInfo ParseBssEntry(IntPtr e)
    {
        string ssid = ReadSsid(e);
        string bssid = ReadMac(e + 40);
        int bssType = Marshal.ReadInt32(e + 48);
        int phy = Marshal.ReadInt32(e + 52);
        int rssi = Marshal.ReadInt32(e + 56);
        int quality = Marshal.ReadInt32(e + 60);
        int beacon = (ushort)Marshal.ReadInt16(e + 66);
        int capability = (ushort)Marshal.ReadInt16(e + 88);
        int freqKHz = Marshal.ReadInt32(e + 92);
        int rateLen = Marshal.ReadInt32(e + 96);
        double maxRate = 0;
        for (int i = 0; i < Math.Min(rateLen / 2, 126); i++)
            maxRate = Math.Max(maxRate, (Marshal.ReadInt16(e + 100 + i * 2) & 0x7FFF) * 0.5);
        int ieOffset = Marshal.ReadInt32(e + 352);
        int ieSize = Marshal.ReadInt32(e + 356);
        var ies = new byte[Math.Max(0, ieSize)];
        if (ieSize > 0) Marshal.Copy(e + ieOffset, ies, 0, ieSize);

        int freq = freqKHz / 1000;
        var ie = IeParser.Parse(ies, (capability & 0x10) != 0, freq);

        return new BssInfo
        {
            Ssid = ssid,
            Bssid = bssid,
            Rssi = rssi,
            LinkQuality = quality,
            FrequencyMHz = freq,
            Channel = ChannelFromFrequency(freq),
            Band = BandFromFrequency(freq),
            ChannelWidthMHz = ie.WidthMHz,
            Standard = ie.Standard ?? PhyName(phy),
            Security = ie.Security,
            Cipher = ie.Cipher,
            IsInfrastructure = bssType == 1,
            StationCount = ie.StationCount,
            ChannelUtilization = ie.ChannelUtilization,
            Country = ie.Country,
            BeaconIntervalMs = (int)Math.Round(beacon * 1.024),
            MaxRateMbps = maxRate,
            RandomizedMac = (Convert.ToByte(bssid[..2], 16) & 0x02) != 0,
        };
    }

    private static string ReadSsid(IntPtr p)
    {
        int len = Math.Clamp(Marshal.ReadInt32(p), 0, 32);
        if (len == 0) return "";
        var b = new byte[len];
        Marshal.Copy(p + 4, b, 0, len);
        if (b.All(x => x == 0)) return "";
        return Encoding.UTF8.GetString(b);
    }

    private static string ReadMac(IntPtr p)
    {
        var b = new byte[6];
        Marshal.Copy(p, b, 0, 6);
        return string.Join(":", b.Select(x => x.ToString("X2")));
    }

    public static int ChannelFromFrequency(int f) => f switch
    {
        2484 => 14,
        >= 2412 and < 2484 => (f - 2407) / 5,
        >= 5955 and <= 7115 => (f - 5950) / 5,
        >= 5000 and < 5955 => (f - 5000) / 5,
        _ => 0,
    };

    public static string BandFromFrequency(int f) => f switch
    {
        < 3000 => "2,4 GHz",
        >= 5925 => "6 GHz",
        _ => "5 GHz",
    };

    private static string StateName(int s) => s switch
    {
        0 => "Não pronto",
        1 => "Conectado",
        2 => "Ad hoc",
        3 => "Desconectando",
        4 => "Desconectado",
        5 => "Associando",
        6 => "Descobrindo",
        7 => "Autenticando",
        _ => "Desconhecido",
    };

    public static string PhyName(int phy) => phy switch
    {
        2 => "802.11 (DSSS)",
        4 => "802.11a",
        5 => "802.11b",
        6 => "802.11g",
        7 => "Wi-Fi 4 (802.11n)",
        8 => "Wi-Fi 5 (802.11ac)",
        9 => "802.11ad",
        10 => "Wi-Fi 6 (802.11ax)",
        11 => "Wi-Fi 7 (802.11be)",
        _ => "802.11",
    };

    private static string AuthName(int a) => a switch
    {
        1 => "Aberta",
        2 => "WEP compartilhada",
        3 => "WPA-Enterprise",
        4 => "WPA-Personal",
        6 => "WPA2-Enterprise",
        7 => "WPA2-Personal",
        9 => "WPA3-Enterprise 192",
        10 => "WPA3-Personal",
        11 => "WPA3-Enterprise",
        12 => "Enhanced Open (OWE)",
        _ => $"Tipo {a}",
    };

    private static string CipherName(int c) => c switch
    {
        0 => "Nenhuma",
        1 => "WEP-40",
        2 => "TKIP",
        4 => "AES-CCMP",
        5 => "WEP-104",
        6 => "AES-GCMP-256",
        0x101 => "WEP",
        _ => $"0x{c:X}",
    };

    private static void Check(int rc, string api)
    {
        if (rc == ErrorSuccess) return;
        string msg = rc switch
        {
            ErrorAccessDenied => "Acesso negado. Ative a Localização para este app em Configurações › Privacidade e segurança › Localização.",
            ErrorNotFound => "Adaptador Wi-Fi não encontrado.",
            _ => $"{api} falhou (código {rc}).",
        };
        throw new WlanException(msg, rc);
    }

    public void Dispose()
    {
        if (_handle != IntPtr.Zero)
        {
            WlanCloseHandle(_handle, IntPtr.Zero);
            _handle = IntPtr.Zero;
        }
    }
}
