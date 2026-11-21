using System.Runtime.InteropServices;

namespace WiFiInspector.Services;

/// <summary>
/// P/Invoke surface for the Native Wifi API (wlanapi.dll).
/// Replaces the WRAPI/NDIS driver ("sharpwrapi_Win32") used by the 2010 app,
/// which does not work on modern Windows.
/// </summary>
internal static partial class WlanNative
{
    public const uint ClientVersion2 = 2;
    public const int ErrorSuccess = 0;
    public const int ErrorAccessDenied = 5;
    public const int ErrorNotFound = 1168;

    public enum InterfaceOpcode : uint
    {
        CurrentConnection = 7,
        ChannelNumber = 8,
        Rssi = 0x10000102,
    }

    public enum Dot11BssType : uint { Infrastructure = 1, Independent = 2, Any = 3 }

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanOpenHandle(uint clientVersion, IntPtr reserved, out uint negotiatedVersion, out IntPtr clientHandle);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanCloseHandle(IntPtr clientHandle, IntPtr reserved);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanEnumInterfaces(IntPtr clientHandle, IntPtr reserved, out IntPtr interfaceList);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanScan(IntPtr clientHandle, in Guid interfaceGuid, IntPtr dot11Ssid, IntPtr ieData, IntPtr reserved);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanGetNetworkBssList(IntPtr clientHandle, in Guid interfaceGuid, IntPtr dot11Ssid,
        Dot11BssType bssType, [MarshalAs(UnmanagedType.Bool)] bool securityEnabled, IntPtr reserved, out IntPtr bssList);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanGetAvailableNetworkList(IntPtr clientHandle, in Guid interfaceGuid, uint flags, IntPtr reserved, out IntPtr networkList);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanQueryInterface(IntPtr clientHandle, in Guid interfaceGuid, InterfaceOpcode opCode,
        IntPtr reserved, out uint dataSize, out IntPtr data, IntPtr opcodeValueType);

    [LibraryImport("wlanapi.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int WlanSetProfile(IntPtr clientHandle, in Guid interfaceGuid, uint flags, string profileXml,
        string? allUserProfileSecurity, [MarshalAs(UnmanagedType.Bool)] bool overwrite, IntPtr reserved, out uint reasonCode);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanConnect(IntPtr clientHandle, in Guid interfaceGuid, in WlanConnectionParameters parameters, IntPtr reserved);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanDisconnect(IntPtr clientHandle, in Guid interfaceGuid, IntPtr reserved);

    [LibraryImport("wlanapi.dll")]
    public static partial void WlanFreeMemory(IntPtr memory);

    [StructLayout(LayoutKind.Sequential)]
    public struct WlanConnectionParameters
    {
        public uint ConnectionMode;   // 0 = wlan_connection_mode_profile
        public IntPtr Profile;        // LPCWSTR profile name
        public IntPtr Dot11Ssid;
        public IntPtr DesiredBssidList;
        public Dot11BssType BssType;
        public uint Flags;
    }
}
