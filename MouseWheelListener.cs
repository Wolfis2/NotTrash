using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace AffixStars;

internal sealed class MouseWheelListener : IDisposable
{
    private const int MouseHook = 14;
    private const uint MouseWheel = 0x020A;
    private const uint TimerMessage = 0x0113;
    private const uint QuitMessage = 0x0012;
    private const int AltKey = 0x12;
    private readonly ManualResetEventSlim _ready = new(false);
    private readonly HookCallback _callback;
    private readonly Thread _thread;
    private IntPtr _hook;
    private uint _threadId;
    private int _delta;
    private int _stopping;
    private long _heartbeat;
    private string _error;

    public MouseWheelListener()
    {
        _callback = OnMouse;
        _thread = new Thread(Run) { IsBackground = true, Name = "NotTrash mouse wheel" };
    }

    public string Error => Volatile.Read(ref _error);
    public bool IsRunning => _thread.IsAlive && Error == null;

    public bool Start()
    {
        Refresh();
        _thread.Start();
        if (!_ready.Wait(TimeSpan.FromSeconds(3)))
        {
            Volatile.Write(ref _error, "Mouse wheel listener startup timed out.");
            return false;
        }
        if (Error != null) return false;
        if (IsRunning) return true;
        Volatile.Write(ref _error, "Mouse wheel listener stopped during startup.");
        return false;
    }

    public void Refresh() => Interlocked.Exchange(ref _heartbeat, Stopwatch.GetTimestamp());

    public int TakeDelta() => Interlocked.Exchange(ref _delta, 0);

    internal static int WheelDelta(uint mouseData) => (short)(mouseData >> 16);

    internal void RecordWheel(uint mouseData, bool altDown)
    {
        if (altDown && Stopwatch.GetElapsedTime(Interlocked.Read(ref _heartbeat)) <= TimeSpan.FromSeconds(1))
            Interlocked.Add(ref _delta, WheelDelta(mouseData));
    }

    private void Run()
    {
        nuint timer = 0;
        try
        {
            _threadId = GetCurrentThreadId();
            PeekMessage(out _, IntPtr.Zero, 0, 0, 0);
            _hook = SetWindowsHookEx(MouseHook, _callback, GetModuleHandle(null), 0);
            if (_hook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to install mouse wheel listener");
            timer = SetTimer(IntPtr.Zero, 0, 250, IntPtr.Zero);
            if (timer == 0) throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to start mouse wheel listener timer");
            _ready.Set();
            if (Volatile.Read(ref _stopping) != 0) return;
            int result;
            while ((result = GetMessage(out var message, IntPtr.Zero, 0, 0)) > 0)
            {
                if (message.Id == TimerMessage &&
                    Stopwatch.GetElapsedTime(Interlocked.Read(ref _heartbeat)) > TimeSpan.FromSeconds(1))
                    break;
                TranslateMessage(ref message);
                DispatchMessage(ref message);
            }
            if (result < 0) throw new Win32Exception(Marshal.GetLastWin32Error(), "Mouse wheel listener message loop failed");
        }
        catch (Exception ex)
        {
            Volatile.Write(ref _error, ex.ToString());
        }
        finally
        {
            if (timer != 0 && !KillTimer(IntPtr.Zero, timer))
                Volatile.Write(ref _error, new Win32Exception(Marshal.GetLastWin32Error(), "Unable to stop mouse wheel listener timer").ToString());
            if (_hook != IntPtr.Zero && !UnhookWindowsHookEx(_hook))
                Volatile.Write(ref _error, new Win32Exception(Marshal.GetLastWin32Error(), "Unable to remove mouse wheel listener").ToString());
            _ready.Set();
        }
    }

    private IntPtr OnMouse(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0 && message.ToInt64() == MouseWheel)
        {
            var input = Marshal.PtrToStructure<MouseInput>(data);
            RecordWheel(input.MouseData, (GetAsyncKeyState(AltKey) & 0x8000) != 0);
        }
        return CallNextHookEx(_hook, code, message, data);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _stopping, 1) != 0) return;
        if (_thread.IsAlive && _threadId != 0 && !PostThreadMessage(_threadId, QuitMessage, 0, IntPtr.Zero))
            Volatile.Write(ref _error, new Win32Exception(Marshal.GetLastWin32Error(), "Unable to stop mouse wheel listener").ToString());
        if (_thread.IsAlive && !_thread.Join(TimeSpan.FromSeconds(2)))
            Volatile.Write(ref _error, "Mouse wheel listener did not stop in time.");
        if (!_thread.IsAlive) _ready.Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public Point Position;
        public uint MouseData, Flags, Time;
        public nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public IntPtr Window;
        public uint Id;
        public nuint WParam;
        public IntPtr LParam;
        public uint Time;
        public Point Position;
        public uint Private;
    }

    private delegate IntPtr HookCallback(int code, IntPtr message, IntPtr data);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int id, HookCallback callback, IntPtr module, uint threadId);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetMessage(out Message message, IntPtr window, uint min, uint max);
    [DllImport("user32.dll")]
    private static extern bool PeekMessage(out Message message, IntPtr window, uint min, uint max, uint remove);
    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref Message message);
    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref Message message);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostThreadMessage(uint threadId, uint message, nuint wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern nuint SetTimer(IntPtr window, nuint id, uint milliseconds, IntPtr callback);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool KillTimer(IntPtr window, nuint id);
    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string name);
}
