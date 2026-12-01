using System.Runtime.InteropServices;

namespace CapDeck;

/// <summary>Tray icon and menu on a hidden Win32 window. No WinForms, to keep memory down.</summary>
sealed class Tray
{
    const uint WM_APP = 0x8000;
    const uint WM_TRAY = WM_APP + 1;
    const uint WM_QUIT_APP = WM_APP + 2;
    const uint WM_INVOKE = WM_APP + 3;
    readonly System.Collections.Concurrent.ConcurrentQueue<Action> _queue = new();

    /// <summary>Runs work on the tray's UI thread (the clipboard must be used from the window's thread).</summary>
    public Task<T> Invoke<T>(Func<T> work)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _queue.Enqueue(() =>
        {
            try { tcs.SetResult(work()); }
            catch (Exception ex) { tcs.SetException(ex); }
        });
        Native.PostMessage(_hwnd, WM_INVOKE, IntPtr.Zero, IntPtr.Zero);
        return tcs.Task;
    }
    const uint WM_LBUTTONUP = 0x0202, WM_RBUTTONUP = 0x0205;

    public record MenuItem(string? Text, Action? OnClick = null, bool Enabled = true, bool Checked = false)
    {
        public static readonly MenuItem Separator = new((string?)null);
    }

    readonly Native.WndProc _proc;
    IntPtr _hwnd, _icon;
    uint _taskbarCreated;
    string _tip = "CapDeck";

    public Func<IReadOnlyList<MenuItem>>? BuildMenu { get; set; }

    /// <summary>Session lock/unlock (WM_WTSSESSION_CHANGE) and sleep/wake (WM_POWERBROADCAST), with their wParam.</summary>
    public Action<uint, int>? SystemMessage { get; set; }
    const uint WM_WTSSESSION_CHANGE = 0x02B1, WM_POWERBROADCAST = 0x0218;

    public Tray() => _proc = WndProc;

    public void Create(IntPtr icon)
    {
        _icon = icon;
        var hInstance = Native.GetModuleHandle(null);
        var wc = new Native.WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<Native.WNDCLASSEX>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_proc),
            hInstance = hInstance,
            lpszClassName = "CapDeckTrayWindow",
        };
        Native.RegisterClassEx(ref wc);
        // A hidden top-level window (not message-only) so we receive TaskbarCreated if Explorer restarts.
        _hwnd = Native.CreateWindowEx(0, wc.lpszClassName, "CapDeck", 0, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);
        _taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
        AddIcon();
    }

    public IntPtr Handle => _hwnd;

    public void SetTip(string tip)
    {
        _tip = tip;
        var d = Data(Native.NIF_TIP);
        Native.Shell_NotifyIcon(Native.NIM_MODIFY, ref d);
    }

    public void Balloon(string title, string text)
    {
        var d = Data(Native.NIF_INFO);
        d.szInfoTitle = Truncate(title, 63);
        d.szInfo = Truncate(text, 255);
        d.dwInfoFlags = Native.NIIF_INFO | Native.NIIF_NOSOUND;
        Native.Shell_NotifyIcon(Native.NIM_MODIFY, ref d);
    }

    /// <summary>Runs the message loop until Quit is called.</summary>
    public void Run()
    {
        while (Native.GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            Native.TranslateMessage(ref msg);
            Native.DispatchMessage(ref msg);
        }
    }

    public void Quit() => Native.PostMessage(_hwnd, WM_QUIT_APP, IntPtr.Zero, IntPtr.Zero);

    public bool CopyText(string text)
    {
        if (!Native.OpenClipboard(_hwnd)) return false;
        try
        {
            Native.EmptyClipboard();
            var bytes = (text.Length + 1) * 2;
            var mem = Native.GlobalAlloc(Native.GMEM_MOVEABLE, (UIntPtr)bytes);
            if (mem == IntPtr.Zero) return false;
            var ptr = Native.GlobalLock(mem);
            Marshal.Copy(text.ToCharArray(), 0, ptr, text.Length);
            Marshal.WriteInt16(ptr, text.Length * 2, 0);
            Native.GlobalUnlock(mem);
            if (Native.SetClipboardData(Native.CF_UNICODETEXT, mem) == IntPtr.Zero)
            {
                Native.GlobalFree(mem);
                return false;
            }
            return true;
        }
        finally { Native.CloseClipboard(); }
    }

    IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_TRAY)
        {
            uint ev = (uint)(lParam.ToInt64() & 0xFFFF);
            if (ev is WM_RBUTTONUP or WM_LBUTTONUP) ShowMenu();
            return IntPtr.Zero;
        }
        if (msg == WM_INVOKE)
        {
            while (_queue.TryDequeue(out var work)) work();
            return IntPtr.Zero;
        }
        if (msg == WM_QUIT_APP)
        {
            var d = Data(0);
            Native.Shell_NotifyIcon(Native.NIM_DELETE, ref d);
            Native.PostQuitMessage(0);
            return IntPtr.Zero;
        }
        if (msg is WM_WTSSESSION_CHANGE or WM_POWERBROADCAST)
        {
            try { SystemMessage?.Invoke(msg, (int)wParam.ToInt64()); }
            catch (Exception ex) { Log.Write("System message: " + ex.Message); }
            if (msg == WM_POWERBROADCAST) return new IntPtr(1);
        }
        if (msg == _taskbarCreated && _taskbarCreated != 0)
        {
            AddIcon();
            return IntPtr.Zero;
        }
        return Native.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    void AddIcon()
    {
        var d = Data(Native.NIF_MESSAGE | Native.NIF_ICON | Native.NIF_TIP);
        Native.Shell_NotifyIcon(Native.NIM_ADD, ref d);
    }

    void ShowMenu()
    {
        var items = BuildMenu?.Invoke();
        if (items == null || items.Count == 0) return;
        var menu = Native.CreatePopupMenu();
        try
        {
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.Text == null) Native.AppendMenu(menu, Native.MF_SEPARATOR, UIntPtr.Zero, null);
                else Native.AppendMenu(menu, Native.MF_STRING | (it.Enabled ? 0 : Native.MF_GRAYED) | (it.Checked ? 0x8u /* MF_CHECKED */ : 0),
                    (UIntPtr)(uint)(i + 1), it.Text);
            }
            Native.GetCursorPos(out var p);
            Native.SetForegroundWindow(_hwnd); // required so the menu closes when clicking elsewhere
            int cmd = Native.TrackPopupMenu(menu, Native.TPM_RETURNCMD | Native.TPM_RIGHTBUTTON | Native.TPM_NONOTIFY, p.X, p.Y, 0, _hwnd, IntPtr.Zero);
            Native.PostMessage(_hwnd, 0, IntPtr.Zero, IntPtr.Zero);
            if (cmd > 0 && cmd <= items.Count)
            {
                try { items[cmd - 1].OnClick?.Invoke(); }
                catch (Exception ex) { Log.Write("Menu action failed: " + ex.Message); }
            }
        }
        finally { Native.DestroyMenu(menu); }
    }

    Native.NOTIFYICONDATA Data(uint flags) => new()
    {
        cbSize = (uint)Marshal.SizeOf<Native.NOTIFYICONDATA>(),
        hWnd = _hwnd,
        uID = 1,
        uFlags = flags,
        uCallbackMessage = WM_TRAY,
        hIcon = _icon,
        szTip = Truncate(_tip, 127),
        szInfo = "",
        szInfoTitle = "",
    };

    static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}
