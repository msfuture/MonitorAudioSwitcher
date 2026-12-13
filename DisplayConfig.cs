using System.Runtime.InteropServices;

namespace MonitorAudioSwitcher;

/// <summary>
/// Liest und setzt die Monitor-Konfiguration über die Windows CCD-API
/// (QueryDisplayConfig / SetDisplayConfig).
/// </summary>
public static class DisplayConfig
{
    // ---------- Native Strukturen ----------

    [StructLayout(LayoutKind.Sequential)]
    public struct LUID
    {
        public uint LowPart;
        public int HighPart;
        public override readonly string ToString() => $"{HighPart:X8}:{LowPart:X8}";
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DISPLAYCONFIG_RATIONAL
    {
        public uint Numerator;
        public uint Denominator;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DISPLAYCONFIG_PATH_SOURCE_INFO
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DISPLAYCONFIG_PATH_TARGET_INFO
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public int outputTechnology;
        public int rotation;
        public int scaling;
        public DISPLAYCONFIG_RATIONAL refreshRate;
        public int scanLineOrdering;
        public int targetAvailable;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DISPLAYCONFIG_PATH_INFO
    {
        public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
        public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
        public uint flags;
    }

    /// <summary>
    /// DISPLAYCONFIG_MODE_INFO (64 Byte). Die Union (Target-/Source-/DesktopImage-Mode)
    /// wird als 6 x 8 Byte Rohdaten abgelegt – wir müssen sie nicht interpretieren,
    /// sondern nur speichern und unverändert zurückgeben.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DISPLAYCONFIG_MODE_INFO
    {
        public int infoType;
        public uint id;
        public LUID adapterId;
        public ulong u0, u1, u2, u3, u4, u5;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_DEVICE_INFO_HEADER
    {
        public int type;
        public int size;
        public LUID adapterId;
        public uint id;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAYCONFIG_ADAPTER_NAME
    {
        public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string adapterDevicePath;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAYCONFIG_TARGET_DEVICE_NAME
    {
        public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
        public uint flags;
        public int outputTechnology;
        public ushort edidManufactureId;
        public ushort edidProductCodeId;
        public uint connectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string monitorFriendlyDeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string monitorDevicePath;
    }

    // ---------- Konstanten ----------

    private const uint QDC_ALL_PATHS = 0x00000001;
    private const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;

    private const uint SDC_APPLY = 0x00000080;
    private const uint SDC_USE_SUPPLIED_DISPLAY_CONFIG = 0x00000020;
    private const uint SDC_SAVE_TO_DATABASE = 0x00000200;
    private const uint SDC_ALLOW_CHANGES = 0x00000400;
    private const uint SDC_NO_OPTIMIZATION = 0x00000100;

    private const int DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;
    private const int DISPLAYCONFIG_DEVICE_INFO_GET_ADAPTER_NAME = 4;

    private const int DISPLAYCONFIG_MODE_INFO_TYPE_TARGET = 2;
    private const uint DISPLAYCONFIG_PATH_MODE_IDX_INVALID = 0xFFFFFFFF;

    private const int ERROR_SUCCESS = 0;
    private const int ERROR_INSUFFICIENT_BUFFER = 122;

    // ---------- P/Invoke ----------

    [DllImport("user32.dll")]
    private static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

    [DllImport("user32.dll")]
    private static extern int QueryDisplayConfig(uint flags,
        ref uint numPathArrayElements, [Out] DISPLAYCONFIG_PATH_INFO[] pathArray,
        ref uint numModeInfoArrayElements, [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray,
        IntPtr currentTopologyId);

    [DllImport("user32.dll")]
    private static extern int SetDisplayConfig(uint numPathArrayElements, [In] DISPLAYCONFIG_PATH_INFO[]? pathArray,
        uint numModeInfoArrayElements, [In] DISPLAYCONFIG_MODE_INFO[]? modeInfoArray, uint flags);

    [DllImport("user32.dll")]
    private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_ADAPTER_NAME requestPacket);

    [DllImport("user32.dll")]
    private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME requestPacket);

    // ---------- Öffentliche API ----------

    public static (DISPLAYCONFIG_PATH_INFO[] Paths, DISPLAYCONFIG_MODE_INFO[] Modes) Query(bool onlyActive)
    {
        uint flags = onlyActive ? QDC_ONLY_ACTIVE_PATHS : QDC_ALL_PATHS;
        while (true)
        {
            int err = GetDisplayConfigBufferSizes(flags, out uint numPaths, out uint numModes);
            if (err != ERROR_SUCCESS) throw new InvalidOperationException($"GetDisplayConfigBufferSizes fehlgeschlagen (Fehler {err}).");

            var paths = new DISPLAYCONFIG_PATH_INFO[numPaths];
            var modes = new DISPLAYCONFIG_MODE_INFO[numModes];
            err = QueryDisplayConfig(flags, ref numPaths, paths, ref numModes, modes, IntPtr.Zero);
            if (err == ERROR_INSUFFICIENT_BUFFER) continue; // Konfiguration hat sich zwischendurch geändert
            if (err != ERROR_SUCCESS) throw new InvalidOperationException($"QueryDisplayConfig fehlgeschlagen (Fehler {err}).");

            Array.Resize(ref paths, (int)numPaths);
            Array.Resize(ref modes, (int)numModes);
            return (paths, modes);
        }
    }

    /// <summary>Liest das aktuell aktive Monitor-Setup.</summary>
    public static DisplaySetup Capture()
    {
        var (paths, modes) = Query(onlyActive: true);
        var setup = new DisplaySetup { Paths = paths, Modes = modes };

        foreach (var luid in paths.Select(p => p.sourceInfo.adapterId)
                     .Concat(paths.Select(p => p.targetInfo.adapterId))
                     .Distinct())
        {
            var name = GetAdapterPath(luid);
            if (name != null) setup.Adapters[luid.ToString()] = name;
        }

        foreach (var p in paths)
            setup.MonitorNames.Add(GetMonitorName(p.targetInfo.adapterId, p.targetInfo.id) ?? $"Monitor {p.targetInfo.id}");

        return setup;
    }

    /// <summary>Wendet ein gespeichertes Monitor-Setup an.</summary>
    public static void Apply(DisplaySetup setup)
    {
        var paths = (DISPLAYCONFIG_PATH_INFO[])setup.Paths.Clone();
        var modes = (DISPLAYCONFIG_MODE_INFO[])setup.Modes.Clone();

        // Adapter-LUIDs ändern sich u.U. nach einem Neustart. Daher über den
        // (stabilen) Geräte-Pfad des Grafikadapters auf die aktuelle LUID abbilden.
        var currentByPath = new Dictionary<string, LUID>(StringComparer.OrdinalIgnoreCase);
        var (allPaths, _) = Query(onlyActive: false);
        foreach (var luid in allPaths.Select(p => p.sourceInfo.adapterId).Concat(allPaths.Select(p => p.targetInfo.adapterId)).Distinct())
        {
            var name = GetAdapterPath(luid);
            if (name != null) currentByPath[name] = luid;
        }

        LUID Map(LUID old)
        {
            if (setup.Adapters.TryGetValue(old.ToString(), out var path) && currentByPath.TryGetValue(path, out var now))
                return now;
            return old;
        }

        for (int i = 0; i < paths.Length; i++)
        {
            paths[i].sourceInfo.adapterId = Map(paths[i].sourceInfo.adapterId);
            paths[i].targetInfo.adapterId = Map(paths[i].targetInfo.adapterId);
        }
        for (int i = 0; i < modes.Length; i++)
            modes[i].adapterId = Map(modes[i].adapterId);

        const uint baseFlags = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_SAVE_TO_DATABASE | SDC_ALLOW_CHANGES;

        int err = SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length, modes, baseFlags | SDC_NO_OPTIMIZATION);
        if (err == ERROR_SUCCESS) return;

        err = SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length, modes, baseFlags);
        if (err == ERROR_SUCCESS) return;

        // Letzter Versuch: nur Topologie/Position vorgeben, Ziel-Modi (Signal-Timings)
        // von Windows selbst bestimmen lassen.
        for (int i = 0; i < paths.Length; i++)
            paths[i].targetInfo.modeInfoIdx = DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
        err = SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length, modes, baseFlags);
        if (err == ERROR_SUCCESS) return;

        throw new InvalidOperationException(
            $"SetDisplayConfig fehlgeschlagen (Fehler {err}). Sind alle Monitore des Profils angeschlossen und eingeschaltet?");
    }

    // ---------- Hilfsfunktionen ----------

    private static string? GetAdapterPath(LUID luid)
    {
        var req = new DISPLAYCONFIG_ADAPTER_NAME
        {
            header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
            {
                type = DISPLAYCONFIG_DEVICE_INFO_GET_ADAPTER_NAME,
                size = Marshal.SizeOf<DISPLAYCONFIG_ADAPTER_NAME>(),
                adapterId = luid,
            }
        };
        return DisplayConfigGetDeviceInfo(ref req) == ERROR_SUCCESS ? req.adapterDevicePath : null;
    }

    private static string? GetMonitorName(LUID adapter, uint targetId)
    {
        var req = new DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
            {
                type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME,
                size = Marshal.SizeOf<DISPLAYCONFIG_TARGET_DEVICE_NAME>(),
                adapterId = adapter,
                id = targetId,
            }
        };
        if (DisplayConfigGetDeviceInfo(ref req) != ERROR_SUCCESS) return null;
        return string.IsNullOrWhiteSpace(req.monitorFriendlyDeviceName) ? null : req.monitorFriendlyDeviceName;
    }
}

/// <summary>Serialisierbares Monitor-Setup.</summary>
public class DisplaySetup
{
    public DisplayConfig.DISPLAYCONFIG_PATH_INFO[] Paths { get; set; } = [];
    public DisplayConfig.DISPLAYCONFIG_MODE_INFO[] Modes { get; set; } = [];
    /// <summary>LUID (als Text) → Geräte-Pfad des Grafikadapters.</summary>
    public Dictionary<string, string> Adapters { get; set; } = new();
    /// <summary>Nur zur Anzeige.</summary>
    public List<string> MonitorNames { get; set; } = new();
}
