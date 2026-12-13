using System.Runtime.InteropServices;

namespace MonitorAudioSwitcher;

/// <summary>
/// Liest und setzt das Standard-Audioausgabegerät (Core Audio / MMDevice API
/// und das undokumentierte, aber seit Vista stabile IPolicyConfig-Interface).
/// </summary>
public static class Audio
{
    public record Device(string Id, string Name);

    private const int eRender = 0;
    private const int eConsole = 0, eMultimedia = 1, eCommunications = 2;
    private const int DEVICE_STATE_ACTIVE = 0x1;
    private const int STGM_READ = 0;

    /// <summary>Aktuelles Standard-Ausgabegerät (oder null, wenn keines vorhanden).</summary>
    public static Device? GetDefault()
    {
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        try
        {
            int hr = enumerator.GetDefaultAudioEndpoint(eRender, eMultimedia, out var device);
            if (hr != 0 || device == null) return null;
            return ToDevice(device);
        }
        finally { Marshal.ReleaseComObject(enumerator); }
    }

    /// <summary>Alle aktiven Ausgabegeräte.</summary>
    public static List<Device> GetActiveDevices()
    {
        var result = new List<Device>();
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        try
        {
            Marshal.ThrowExceptionForHR(enumerator.EnumAudioEndpoints(eRender, DEVICE_STATE_ACTIVE, out var collection));
            collection.GetCount(out uint count);
            for (uint i = 0; i < count; i++)
            {
                collection.Item(i, out var dev);
                result.Add(ToDevice(dev));
            }
        }
        finally { Marshal.ReleaseComObject(enumerator); }
        return result;
    }

    /// <summary>Setzt das Gerät als Standard für alle Rollen (Konsole, Multimedia, Kommunikation).</summary>
    public static void SetDefault(string deviceId)
    {
        var policy = (IPolicyConfig)new PolicyConfigComObject();
        try
        {
            Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(deviceId, eConsole));
            Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(deviceId, eMultimedia));
            Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(deviceId, eCommunications));
        }
        finally { Marshal.ReleaseComObject(policy); }
    }

    private static Device ToDevice(IMMDevice device)
    {
        device.GetId(out string id);
        string name = id;
        if (device.OpenPropertyStore(STGM_READ, out var store) == 0)
        {
            var key = PKEY_Device_FriendlyName;
            if (store.GetValue(ref key, out var pv) == 0)
            {
                // VT_LPWSTR = 31
                if (pv.vt == 31 && pv.pointerValue != IntPtr.Zero)
                    name = Marshal.PtrToStringUni(pv.pointerValue) ?? id;
                PropVariantClear(ref pv);
            }
            Marshal.ReleaseComObject(store);
        }
        Marshal.ReleaseComObject(device);
        return new Device(id, name);
    }

    // ---------- COM-Definitionen ----------

    private static PROPERTYKEY PKEY_Device_FriendlyName =
        new() { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };

    [StructLayout(LayoutKind.Sequential)]
    private struct PROPERTYKEY
    {
        public Guid fmtid;
        public int pid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROPVARIANT
    {
        public ushort vt;
        public ushort r1, r2, r3;
        public IntPtr pointerValue;
        public IntPtr p2;
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PROPVARIANT pvar);

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorComObject { }

    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class PolicyConfigComObject { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
    }

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
        [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);
        [PreserveSig] int Commit();
    }

    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat(IntPtr a, IntPtr b);
        [PreserveSig] int GetDeviceFormat(IntPtr a, int b, IntPtr c);
        [PreserveSig] int ResetDeviceFormat(IntPtr a);
        [PreserveSig] int SetDeviceFormat(IntPtr a, IntPtr b, IntPtr c);
        [PreserveSig] int GetProcessingPeriod(IntPtr a, int b, IntPtr c, IntPtr d);
        [PreserveSig] int SetProcessingPeriod(IntPtr a, IntPtr b);
        [PreserveSig] int GetShareMode(IntPtr a, IntPtr b);
        [PreserveSig] int SetShareMode(IntPtr a, IntPtr b);
        [PreserveSig] int GetPropertyValue(IntPtr a, int b, IntPtr c, IntPtr d);
        [PreserveSig] int SetPropertyValue(IntPtr a, int b, IntPtr c, IntPtr d);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int role);
        [PreserveSig] int SetEndpointVisibility(IntPtr a, int b);
    }
}
