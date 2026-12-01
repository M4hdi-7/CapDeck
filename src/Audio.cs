using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CapDeck;

/// <summary>Per-app and master volume through Windows Core Audio. Only called when the phone asks, so there's no idle cost.</summary>
static class Audio
{
    /// <summary>Volume (0..1) of the app's audio, or the master volume if the app has no audio session. Target names what was read.</summary>
    public static (float Volume, string Target) Get(string? processName, string appLabel)
    {
        if (processName != null)
        {
            foreach (var v in AppVolumes(processName))
            {
                if (v.GetMasterVolume(out float level) == 0) return (level, appLabel);
            }
        }
        return (MasterVolume()?.GetLevel() ?? 0, "System");
    }

    public static string Set(string? processName, string appLabel, float level)
    {
        level = Math.Clamp(level, 0f, 1f);
        if (processName != null)
        {
            bool any = false;
            var ctx = Guid.Empty;
            foreach (var v in AppVolumes(processName))
            {
                v.SetMasterVolume(level, ref ctx);
                any = true;
            }
            if (any) return appLabel;
        }
        MasterVolume()?.SetLevel(level);
        return "System";
    }

    /// <summary>Mutes or unmutes one app's audio (the app's own mute, as in the volume mixer). True if anything changed,
    /// so an app the user had muted is never unmuted by us.</summary>
    public static bool MuteApp(string processName, bool mute)
    {
        bool changed = false;
        var ctx = Guid.Empty;
        foreach (var v in AppVolumes(processName))
        {
            if (v.GetMute(out bool m) == 0 && m == mute) continue;
            if (v.SetMute(mute, ref ctx) == 0) changed = true;
        }
        return changed;
    }

    static IEnumerable<ISimpleAudioVolume> AppVolumes(string processName)
    {
        var list = new List<ISimpleAudioVolume>();
        try
        {
            var device = DefaultDevice();
            if (device == null) return list;
            var iid = typeof(IAudioSessionManager2).GUID;
            if (device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out var obj) != 0) return list;
            var manager = (IAudioSessionManager2)obj;
            if (manager.GetSessionEnumerator(out var sessions) != 0) return list;
            sessions.GetCount(out int count);
            for (int i = 0; i < count; i++)
            {
                if (sessions.GetSession(i, out var s) != 0 || s is not IAudioSessionControl2 control) continue;
                if (control.GetProcessId(out uint pid) != 0 || pid == 0) continue;
                if (string.Equals(ProcessName(pid), processName, StringComparison.OrdinalIgnoreCase) && s is ISimpleAudioVolume vol)
                    list.Add(vol);
            }
        }
        catch (Exception ex) { Log.Write("Audio sessions: " + ex.Message); }
        return list;
    }

    static string? ProcessName(uint pid)
    {
        try { using var p = Process.GetProcessById((int)pid); return p.ProcessName; }
        catch { return null; }
    }

    static IMMDevice? DefaultDevice()
    {
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        return enumerator.GetDefaultAudioEndpoint(0 /* render */, 1 /* multimedia */, out var device) == 0 ? device : null;
    }

    sealed class Master(IAudioEndpointVolume v)
    {
        public float GetLevel() => v.GetMasterVolumeLevelScalar(out float l) == 0 ? l : 0;
        public void SetLevel(float l) { var ctx = Guid.Empty; v.SetMasterVolumeLevelScalar(l, ref ctx); }
    }

    static Master? MasterVolume()
    {
        try
        {
            var device = DefaultDevice();
            if (device == null) return null;
            var iid = typeof(IAudioEndpointVolume).GUID;
            return device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out var obj) == 0 ? new Master((IAudioEndpointVolume)obj) : null;
        }
        catch (Exception ex)
        {
            Log.Write("Master volume: " + ex.Message);
            return null;
        }
    }

    const int CLSCTX_ALL = 23;

    // ---- Core Audio COM interfaces (only the methods we call, in vtable order) ----

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IMMNotificationClient client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IMMNotificationClient client);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PROPERTYKEY { public Guid fmtid; public int pid; }

    // PROPVARIANT is 24 bytes on x64; we only read the string pointer of VT_LPWSTR values.
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    struct PROPVARIANT
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public IntPtr pointer;
    }

    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT pv);

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
    }

    [ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMNotificationClient
    {
        void OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, int state);
        void OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);
        void OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
        void OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string? id);
        void OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, PROPERTYKEY key);
    }

    // Undocumented, but it's what Windows' own Sound settings use, and every output switcher (SoundSwitch, EarTrumpet) relies on it.
    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
    class PolicyConfigClient { }

    [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr format);
        [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, int isDefault, IntPtr format);
        [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr endpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string id, int isDefault, IntPtr defaultPeriod, IntPtr minPeriod);
        [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr period);
        [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr mode);
        [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr mode);
        [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr key, IntPtr value);
        [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr key, IntPtr value);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string id, int visible);
    }

    // ---- output devices ----

    public sealed record Output(string Id, string Name, bool IsDefault);

    /// <summary>Active playback devices, with the current default marked.</summary>
    public static List<Output> Outputs()
    {
        var list = new List<Output>();
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            string? defaultId = null;
            if (enumerator.GetDefaultAudioEndpoint(0, 1, out var def) == 0 && def.GetId(out var did) == 0) defaultId = did;
            if (enumerator.EnumAudioEndpoints(0 /* render */, 1 /* active */, out var devices) != 0) return list;
            devices.GetCount(out uint count);
            for (uint i = 0; i < count; i++)
            {
                if (devices.Item(i, out var d) != 0 || d.GetId(out var id) != 0) continue;
                list.Add(new Output(id, FriendlyName(d) ?? "Audio device", id == defaultId));
            }
        }
        catch (Exception ex) { Log.Write("Listing outputs failed: " + ex.Message); }
        return list;
    }

    /// <summary>Makes a device the default for everything: apps, media and calls.</summary>
    public static bool SetDefaultOutput(string id)
    {
        try
        {
            var policy = (IPolicyConfig)new PolicyConfigClient();
            int hr = 0;
            for (int role = 0; role < 3; role++) hr |= policy.SetDefaultEndpoint(id, role);
            return hr == 0;
        }
        catch (Exception ex)
        {
            Log.Write("Switching output failed: " + ex.Message);
            return false;
        }
    }

    /// <summary>"Headphones (WH-1000XM4)" becomes "Headphones"; if two devices share that word, the part in brackets is used.</summary>
    public static string ShortName(Output o, IReadOnlyList<Output> all)
    {
        static (string head, string inner) Split(string n)
        {
            int p = n.IndexOf(" (", StringComparison.Ordinal);
            return p > 0 && n.EndsWith(')') ? (n[..p], n[(p + 2)..^1]) : (n, n);
        }
        var (head, inner) = Split(o.Name);
        bool clash = all.Count(x => Split(x.Name).head.Equals(head, StringComparison.OrdinalIgnoreCase)) > 1;
        return clash ? inner : head;
    }

    public static bool IsHeadphones(string name)
    {
        var n = name.ToLowerInvariant();
        return n.Contains("headphone") || n.Contains("headset") || n.Contains("earphone") || n.Contains("buds") ||
               n.Contains("airpods") || n.Contains("hands-free") || n.Contains("earbud");
    }

    static string? FriendlyName(IMMDevice d)
    {
        try
        {
            if (d.OpenPropertyStore(0 /* read */, out var store) != 0) return null;
            var key = new PROPERTYKEY { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
            if (store.GetValue(ref key, out var pv) != 0) return null;
            try { return pv.vt == 31 /* VT_LPWSTR */ ? Marshal.PtrToStringUni(pv.pointer) : null; }
            finally { PropVariantClear(ref pv); }
        }
        catch { return null; }
    }

    // ---- device change notifications ----

    static IMMDeviceEnumerator? _watchEnumerator;
    static DeviceWatcher? _watcher;

    /// <summary>Calls back (on a Windows audio thread) when outputs are plugged in, removed or the default changes.</summary>
    public static void Watch(Action changed)
    {
        try
        {
            _watchEnumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            _watcher = new DeviceWatcher(changed);
            _watchEnumerator.RegisterEndpointNotificationCallback(_watcher);
        }
        catch (Exception ex) { Log.Write("Can't watch audio devices: " + ex.Message); }
    }

    sealed class DeviceWatcher(Action changed) : IMMNotificationClient
    {
        // Never call back into Core Audio from here; just signal.
        public void OnDeviceStateChanged(string id, int state) => changed();
        public void OnDeviceAdded(string id) => changed();
        public void OnDeviceRemoved(string id) => changed();
        public void OnDefaultDeviceChanged(int flow, int role, string? id) { if (flow == 0 && role == 1) changed(); }
        public void OnPropertyValueChanged(string id, PROPERTYKEY key) { }
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr sessionGuid, int flags, out IntPtr control);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr sessionGuid, int flags, out IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        // IAudioSessionControl
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, ref Guid ctx);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid ctx);
        [PreserveSig] int GetGroupingParam(out Guid group);
        [PreserveSig] int SetGroupingParam(ref Guid group, ref Guid ctx);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr client);
        // IAudioSessionControl2
        [PreserveSig] int GetSessionIdentifier(out IntPtr id);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
        [PreserveSig] int GetProcessId(out uint pid);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolume(out float level);
        [PreserveSig] int SetMute(bool mute, ref Guid ctx);
        [PreserveSig] int GetMute(out bool mute);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid ctx);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid ctx);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid ctx);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    // ---- microphone ----

    static List<IMMDevice> ActiveDevices(int flow)
    {
        var list = new List<IMMDevice>();
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            if (enumerator.EnumAudioEndpoints(flow, 1 /* active */, out var devices) != 0) return list;
            devices.GetCount(out uint count);
            for (uint i = 0; i < count; i++)
                if (devices.Item(i, out var d) == 0) list.Add(d);
        }
        catch (Exception ex) { Log.Write("Listing devices failed: " + ex.Message); }
        return list;
    }

    static IEnumerable<IAudioEndpointVolume> MicEndpoints()
    {
        var iid = typeof(IAudioEndpointVolume).GUID;
        foreach (var d in ActiveDevices(1 /* capture */))
            if (d.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out var obj) == 0) yield return (IAudioEndpointVolume)obj;
    }

    /// <summary>True if every microphone is muted, false if any is live, null if there's no microphone.</summary>
    public static bool? MicMuted()
    {
        try
        {
            bool any = false;
            foreach (var ep in MicEndpoints())
            {
                if (ep.GetMute(out bool muted) != 0) continue;
                any = true;
                if (!muted) return false;
            }
            return any ? true : null;
        }
        catch (Exception ex)
        {
            Log.Write("Reading mic mute failed: " + ex.Message);
            return null;
        }
    }

    /// <summary>Mutes or unmutes every microphone at the Windows level, so no app can hear you.</summary>
    public static bool SetMicMuted(bool muted)
    {
        bool ok = false;
        try
        {
            var ctx = Guid.Empty;
            foreach (var ep in MicEndpoints()) ok |= ep.SetMute(muted, ref ctx) == 0;
        }
        catch (Exception ex) { Log.Write("Setting mic mute failed: " + ex.Message); }
        return ok;
    }

    /// <summary>Whether one of these processes is recording from a microphone right now (how we spot a Teams call).</summary>
    public static bool IsUsingMic(params string[] processNames)
    {
        try
        {
            var iid = typeof(IAudioSessionManager2).GUID;
            foreach (var d in ActiveDevices(1 /* capture */))
            {
                if (d.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out var obj) != 0) continue;
                if (((IAudioSessionManager2)obj).GetSessionEnumerator(out var sessions) != 0) continue;
                sessions.GetCount(out int count);
                for (int i = 0; i < count; i++)
                {
                    if (sessions.GetSession(i, out var s) != 0 || s is not IAudioSessionControl2 control) continue;
                    if (control.GetState(out int state) != 0 || state != 1 /* active */) continue;
                    if (control.GetProcessId(out uint pid) != 0 || pid == 0) continue;
                    var name = ProcessName(pid);
                    if (name != null && processNames.Contains(name, StringComparer.OrdinalIgnoreCase)) return true;
                }
            }
        }
        catch (Exception ex) { Log.Write("Checking mic use failed: " + ex.Message); }
        return false;
    }
}
