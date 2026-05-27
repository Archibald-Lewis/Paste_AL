using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Paste_AL.Helpers;

namespace Paste_AL.Services;

public class HotkeyService : IDisposable
{
    private IntPtr _hookId = IntPtr.Zero;
    private NativeMethods.LowLevelKeyboardProc? _proc;
    private readonly Dispatcher _dispatcher;

    public event Action? HotkeyPressed;

    public HotkeyService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public void Install()
    {
        if (_hookId != IntPtr.Zero) return;

        _proc = HookCallback;
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        if (curModule?.ModuleName is null) return;

        var moduleHandle = NativeMethods.GetModuleHandle(curModule.ModuleName);
        _hookId = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL, _proc, moduleHandle, 0);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int vkCode = Marshal.ReadInt32(lParam);
            bool isKeyDown = wParam == (IntPtr)NativeMethods.WM_KEYDOWN ||
                             wParam == (IntPtr)NativeMethods.WM_SYSKEYDOWN;

            if (isKeyDown && vkCode == NativeMethods.VK_V)
            {
                bool altDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_ALT) & 0x8000) != 0;
                bool ctrlDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_CONTROL) & 0x8000) != 0;
                bool shiftDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_SHIFT) & 0x8000) != 0;

                if (altDown && !ctrlDown && !shiftDown)
                {
                    // Marshal to UI thread via WPF Dispatcher
                    _dispatcher.BeginInvoke(() => HotkeyPressed?.Invoke());

                    // Return 1 to eat the key — prevent 'V' from being typed
                    return (IntPtr)1;
                }
            }
        }

        return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    public void Uninstall()
    {
        if (_hookId != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }

    public void Dispose() => Uninstall();
}
