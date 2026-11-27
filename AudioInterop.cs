using System.Runtime.InteropServices;

namespace AudioSwitcher;

public sealed record AudioDeviceInfo(string Id, string Name, bool IsDefault)
{
    public bool IsHeadphones
    {
        get
        {
            var lower = Name.ToLowerInvariant();
            return lower.Contains("headphone")
                || lower.Contains("headset")
                || lower.Contains("auricular")
                || lower.Contains("cascos")
                || lower.Contains("casque")
                || lower.Contains("écouteur")
                || lower.Contains("ecouteur")
                || lower.Contains("kopfhörer")
                || lower.Contains("kopfhorer")
                || lower.Contains("fone")
                || lower.Contains("cuffie")
                || lower.Contains("earbud")
                || lower.Contains("airpod")
                || lower.Contains("buds")
                || lower.Contains("hands-free")
                || lower.Contains("audífono")
                || lower.Contains("audifono");
        }
    }
}

public sealed class AudioManager : IDisposable
{
    private readonly IMMDeviceEnumerator _enumerator;
    private readonly NotificationClient _notificationClient;
    private bool _disposed;

    public event Action? DevicesChanged;

    public AudioManager()
    {
        _enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        _notificationClient = new NotificationClient(() => DevicesChanged?.Invoke());
        _enumerator.RegisterEndpointNotificationCallback(_notificationClient);
    }

    public List<AudioDeviceInfo> GetPlaybackDevices()
    {
        var result = new List<AudioDeviceInfo>();
        string? defaultId = GetDefaultPlaybackDeviceId();

        Marshal.ThrowExceptionForHR(_enumerator.EnumAudioEndpoints(EDataFlow.eRender, DeviceState.ACTIVE, out var collection));
        try
        {
            Marshal.ThrowExceptionForHR(collection.GetCount(out uint count));
            for (uint i = 0; i < count; i++)
            {
                Marshal.ThrowExceptionForHR(collection.Item(i, out var device));
                try
                {
                    Marshal.ThrowExceptionForHR(device.GetId(out string id));
                    string name = GetDeviceFriendlyName(device) ?? id;
                    result.Add(new AudioDeviceInfo(id, name, string.Equals(id, defaultId, StringComparison.OrdinalIgnoreCase)));
                }
                finally
                {
                    Marshal.ReleaseComObject(device);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(collection);
        }

        result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        return result;
    }

    public string? GetDefaultPlaybackDeviceId()
    {
        int hr = _enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out var device);
        if (hr != 0 || device == null)
        {
            return null;
        }

        try
        {
            Marshal.ThrowExceptionForHR(device.GetId(out string id));
            return id;
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    public AudioDeviceInfo? GetDefaultPlaybackDevice()
    {
        var devices = GetPlaybackDevices();
        return devices.FirstOrDefault(d => d.IsDefault) ?? devices.FirstOrDefault();
    }

    public void SetDefaultPlaybackDevice(string deviceId)
    {
        var policyConfig = (IPolicyConfig)new PolicyConfigClient();
        try
        {
            Marshal.ThrowExceptionForHR(policyConfig.SetDefaultEndpoint(deviceId, ERole.eConsole));
            Marshal.ThrowExceptionForHR(policyConfig.SetDefaultEndpoint(deviceId, ERole.eMultimedia));
            Marshal.ThrowExceptionForHR(policyConfig.SetDefaultEndpoint(deviceId, ERole.eCommunications));
        }
        finally
        {
            Marshal.ReleaseComObject(policyConfig);
        }
    }

    public AudioDeviceInfo? SwitchToNextDevice(HashSet<string> excludedDeviceIds)
    {
        var allDevices = GetPlaybackDevices();
        if (allDevices.Count == 0)
        {
            return null;
        }

        var cycleDevices = allDevices
            .Where(d => !excludedDeviceIds.Contains(d.Id))
            .ToList();

        if (cycleDevices.Count == 0)
        {
            cycleDevices = allDevices;
        }

        if (cycleDevices.Count == 1)
        {
            var only = cycleDevices[0];
            if (!only.IsDefault)
            {
                SetDefaultPlaybackDevice(only.Id);
            }
            return only with { IsDefault = true };
        }

        int currentIndex = cycleDevices.FindIndex(d => d.IsDefault);
        int nextIndex = currentIndex >= 0 ? (currentIndex + 1) % cycleDevices.Count : 0;
        var nextDevice = cycleDevices[nextIndex];

        SetDefaultPlaybackDevice(nextDevice.Id);
        return nextDevice with { IsDefault = true };
    }

    public (int VolumePercent, bool IsMuted)? GetDefaultVolume()
    {
        return WithDefaultEndpointVolume(vol =>
        {
            Marshal.ThrowExceptionForHR(vol.GetMasterVolumeLevelScalar(out float level));
            Marshal.ThrowExceptionForHR(vol.GetMute(out bool muted));
            return ((int)Math.Round(level * 100f), muted);
        });
    }

    public (int VolumePercent, bool IsMuted)? AdjustDefaultVolume(int deltaPercent)
    {
        return WithDefaultEndpointVolume(vol =>
        {
            Marshal.ThrowExceptionForHR(vol.GetMasterVolumeLevelScalar(out float current));
            Marshal.ThrowExceptionForHR(vol.GetMute(out bool muted));

            int currentPct = (int)Math.Round(current * 100f);
            int targetPct = Math.Clamp(currentPct + deltaPercent, 0, 100);
            float targetScalar = targetPct / 100f;

            Guid ctx = Guid.Empty;
            if (muted && deltaPercent > 0 && targetPct > 0)
            {
                Marshal.ThrowExceptionForHR(vol.SetMute(false, ref ctx));
                muted = false;
            }

            Marshal.ThrowExceptionForHR(vol.SetMasterVolumeLevelScalar(targetScalar, ref ctx));
            return (targetPct, muted);
        });
    }

    public (int VolumePercent, bool IsMuted)? ToggleDefaultMute()
    {
        return WithDefaultEndpointVolume(vol =>
        {
            Marshal.ThrowExceptionForHR(vol.GetMasterVolumeLevelScalar(out float level));
            Marshal.ThrowExceptionForHR(vol.GetMute(out bool muted));
            Guid ctx = Guid.Empty;
            bool newMuted = !muted;
            Marshal.ThrowExceptionForHR(vol.SetMute(newMuted, ref ctx));
            return ((int)Math.Round(level * 100f), newMuted);
        });
    }

    private T? WithDefaultEndpointVolume<T>(Func<IAudioEndpointVolume, T> action) where T : struct
    {
        int hr = _enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out var device);
        if (hr != 0 || device == null)
        {
            return null;
        }

        try
        {
            Guid iid = typeof(IAudioEndpointVolume).GUID;
            const uint CLSCTX_ALL = 23;
            hr = device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out object obj);
            if (hr != 0 || obj is not IAudioEndpointVolume endpointVolume)
            {
                return null;
            }

            try
            {
                return action(endpointVolume);
            }
            finally
            {
                Marshal.ReleaseComObject(endpointVolume);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    private static string? GetDeviceFriendlyName(IMMDevice device)
    {
        int hr = device.OpenPropertyStore(StorageAccessMode.STGM_READ, out var store);
        if (hr != 0 || store == null)
        {
            return null;
        }

        try
        {
            var key = PropertyKey.PKEY_Device_FriendlyName;
            hr = store.GetValue(ref key, out var value);
            if (hr != 0)
            {
                return null;
            }

            try
            {
                return value.GetStringValue();
            }
            finally
            {
                PropVariantClear(ref value);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;

        try
        {
            _enumerator.UnregisterEndpointNotificationCallback(_notificationClient);
        }
        catch
        {
            // Ignore shutdown errors
        }

        Marshal.ReleaseComObject(_enumerator);
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant pvar);

    private sealed class NotificationClient : IMMNotificationClient
    {
        private readonly Action _onChanged;

        public NotificationClient(Action onChanged) => _onChanged = onChanged;

        public void OnDeviceStateChanged(string deviceId, uint newState) => _onChanged();
        public void OnDeviceAdded(string pwstrDeviceId) => _onChanged();
        public void OnDeviceRemoved(string deviceId) => _onChanged();
        public void OnDefaultDeviceChanged(EDataFlow flow, ERole role, string defaultDeviceId)
        {
            if (flow == EDataFlow.eRender && role == ERole.eMultimedia)
            {
                _onChanged();
            }
        }
        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }
    }
}

#region Core Audio COM Definitions

internal enum EDataFlow
{
    eRender = 0,
    eCapture = 1,
    eAll = 2
}

internal enum ERole
{
    eConsole = 0,
    eMultimedia = 1,
    eCommunications = 2
}

[Flags]
internal enum DeviceState : uint
{
    ACTIVE = 0x00000001,
    DISABLED = 0x00000002,
    NOTPRESENT = 0x00000004,
    UNPLUGGED = 0x00000008,
    MASK_ALL = 0x0000000F
}

internal enum StorageAccessMode : uint
{
    STGM_READ = 0x00000000
}

[StructLayout(LayoutKind.Sequential)]
internal struct PropertyKey
{
    public Guid fmtid;
    public uint pid;

    public static readonly PropertyKey PKEY_Device_FriendlyName = new()
    {
        fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
        pid = 14
    };
}

[StructLayout(LayoutKind.Explicit)]
internal struct PropVariant
{
    [FieldOffset(0)] public ushort vt;
    [FieldOffset(2)] public ushort wReserved1;
    [FieldOffset(4)] public ushort wReserved2;
    [FieldOffset(6)] public ushort wReserved3;
    [FieldOffset(8)] public IntPtr pointerValue;
    [FieldOffset(16)] public IntPtr padding;

    private const ushort VT_LPWSTR = 31;

    public string? GetStringValue()
    {
        if (vt == VT_LPWSTR && pointerValue != IntPtr.Zero)
        {
            return Marshal.PtrToStringUni(pointerValue);
        }
        return null;
    }
}

[ComImport]
[Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
internal class MMDeviceEnumerator { }

[ComImport]
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDeviceEnumerator
{
    [PreserveSig]
    int EnumAudioEndpoints(EDataFlow dataFlow, DeviceState dwStateMask, out IMMDeviceCollection ppDevices);

    [PreserveSig]
    int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppEndpoint);

    [PreserveSig]
    int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);

    [PreserveSig]
    int RegisterEndpointNotificationCallback(IMMNotificationClient pClient);

    [PreserveSig]
    int UnregisterEndpointNotificationCallback(IMMNotificationClient pClient);
}

[ComImport]
[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDeviceCollection
{
    [PreserveSig]
    int GetCount(out uint pcDevices);

    [PreserveSig]
    int Item(uint nDevice, out IMMDevice ppDevice);
}

[ComImport]
[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDevice
{
    [PreserveSig]
    int Activate(ref Guid iid, uint dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);

    [PreserveSig]
    int OpenPropertyStore(StorageAccessMode stgmAccess, out IPropertyStore ppProperties);

    [PreserveSig]
    int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);

    [PreserveSig]
    int GetState(out uint pdwState);
}

[ComImport]
[Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyStore
{
    [PreserveSig]
    int GetCount(out uint cProps);

    [PreserveSig]
    int GetAt(uint iProp, out PropertyKey pkey);

    [PreserveSig]
    int GetValue(ref PropertyKey key, out PropVariant pv);

    [PreserveSig]
    int SetValue(ref PropertyKey key, ref PropVariant propvar);

    [PreserveSig]
    int Commit();
}

[ComImport]
[Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMNotificationClient
{
    void OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, uint newState);
    void OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId);
    void OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
    void OnDefaultDeviceChanged(EDataFlow flow, ERole role, [MarshalAs(UnmanagedType.LPWStr)] string defaultDeviceId);
    void OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId, PropertyKey key);
}

[ComImport]
[Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
internal class PolicyConfigClient { }

[ComImport]
[Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPolicyConfig
{
    [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr ppFormat);
    [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, int bDefault, IntPtr ppFormat);
    [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName);
    [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
    [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, int bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
    [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pmftPeriod);
    [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pMode);
    [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr mode);
    [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, ref PropertyKey key, out PropVariant pv);
    [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, ref PropertyKey key, ref PropVariant pv);
    [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, ERole role);
    [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, int bVisible);
}

[ComImport]
[Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioEndpointVolume
{
    [PreserveSig] int RegisterControlChangeNotify(IntPtr pNotify);
    [PreserveSig] int UnregisterControlChangeNotify(IntPtr pNotify);
    [PreserveSig] int GetChannelCount(out uint pnChannelCount);
    [PreserveSig] int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
    [PreserveSig] int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
    [PreserveSig] int GetMasterVolumeLevel(out float pfLevelDB);
    [PreserveSig] int GetMasterVolumeLevelScalar(out float pfLevel);
    [PreserveSig] int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
    [PreserveSig] int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
    [PreserveSig] int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
    [PreserveSig] int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
    [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
    [PreserveSig] int GetVolumeStepInfo(out uint pnStep, out uint pnStepCount);
    [PreserveSig] int VolumeStepUp(ref Guid pguidEventContext);
    [PreserveSig] int VolumeStepDown(ref Guid pguidEventContext);
    [PreserveSig] int QueryHardwareSupport(out uint pdwHardwareSupportMask);
    [PreserveSig] int GetVolumeRange(out float pflVolumeMindB, out float pflVolumeMaxdB, out float pflVolumeIncrementdB);
}

#endregion
