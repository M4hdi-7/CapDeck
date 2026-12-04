using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace CapDeck;

/// <summary>
/// Numbers for the live tiles: CPU, RAM, battery, disk and network. Plain Windows calls, no sensors or WMI,
/// sampled only while a phone shows a page with a tile on it (see Server).
/// </summary>
sealed class Stats
{
    public static readonly string[] Kinds = ["cpu", "ram", "battery", "disk", "net", "clock"];

    ulong _idle, _kernel, _user;
    long _rx, _tx;
    DateTime _netAt;

    /// <summary>The laptop's battery, or null on a desktop (no battery) or when Windows doesn't know.</summary>
    public static (int Pct, bool Charging)? Battery() =>
        GetSystemPowerStatus(out var ps) && ps.BatteryLifePercent <= 100 && (ps.BatteryFlag & 128) == 0
            ? (ps.BatteryLifePercent, ps.ACLineStatus == 1) : null;

    /// <summary>Takes a sample and writes it as the "stats" message.</summary>
    public void Write(Utf8JsonWriter j)
    {
        j.WriteString("t", "stats");

        // CPU: share of non-idle time since the last sample (kernel time includes idle time).
        if (GetSystemTimes(out var idleFt, out var kernelFt, out var userFt))
        {
            ulong idle = idleFt.Value, kernel = kernelFt.Value, user = userFt.Value;
            if (_kernel != 0)
            {
                ulong di = idle - _idle, dk = kernel - _kernel, du = user - _user, total = dk + du;
                if (total > 0) j.WriteNumber("cpu", Math.Round(100.0 * (total - di) / total));
            }
            _idle = idle; _kernel = kernel; _user = user;
        }

        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (GlobalMemoryStatusEx(ref mem))
        {
            j.WriteNumber("ramUsed", Gb(mem.ullTotalPhys - mem.ullAvailPhys));
            j.WriteNumber("ramTotal", Gb(mem.ullTotalPhys));
        }

        // Battery: 255 means unknown, flag 128 means there's no battery at all.
        if (GetSystemPowerStatus(out var ps) && ps.BatteryLifePercent <= 100 && (ps.BatteryFlag & 128) == 0)
        {
            j.WriteNumber("bat", ps.BatteryLifePercent);
            j.WriteBoolean("charging", ps.ACLineStatus == 1);
        }

        try
        {
            var c = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\");
            j.WriteNumber("diskFree", Gb((ulong)c.AvailableFreeSpace));
            j.WriteNumber("diskTotal", Gb((ulong)c.TotalSize));
        }
        catch { }

        // Network: bytes per second over every connected adapter except loopback and tunnels.
        long rx = 0, tx = 0;
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                var s = ni.GetIPStatistics();
                rx += s.BytesReceived; tx += s.BytesSent;
            }
            var now = DateTime.UtcNow;
            double secs = (now - _netAt).TotalSeconds;
            if (_netAt != default && secs > 0.2 && rx >= _rx && tx >= _tx)
            {
                j.WriteNumber("down", Math.Round((rx - _rx) / secs));
                j.WriteNumber("up", Math.Round((tx - _tx) / secs));
            }
            _rx = rx; _tx = tx; _netAt = now;
        }
        catch { }
    }

    static double Gb(ulong bytes) => Math.Round(bytes / 1073741824.0, 1);

    /// <summary>What tapping a tile opens.</summary>
    public static string? TapTarget(string? stat) => stat switch
    {
        "cpu" or "ram" => "taskmgr.exe",
        "battery" => "ms-settings:batterysaver",
        "disk" => "ms-settings:storagesense",
        "net" => "ms-settings:network-status",
        _ => null,
    };

    [StructLayout(LayoutKind.Sequential)]
    struct FILETIME64 { public uint Low, High; public readonly ulong Value => ((ulong)High << 32) | Low; }

    [StructLayout(LayoutKind.Sequential)]
    struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SYSTEM_POWER_STATUS { public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag; public int BatteryLifeTime, BatteryFullLifeTime; }

    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out FILETIME64 idle, out FILETIME64 kernel, out FILETIME64 user);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);
}
