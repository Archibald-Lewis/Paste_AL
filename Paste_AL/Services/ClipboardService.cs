using Paste_AL.Helpers;

namespace Paste_AL.Services;

public class ClipboardService
{
    public static void SetText(string text)
    {
        try
        {
            System.Windows.Clipboard.SetText(text);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Paste_AL] Clipboard set failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Simulate Ctrl+V into the target window.
    /// AttachThreadInput → SetForegroundWindow → keybd_event for Ctrl+V.
    /// </summary>
    public static void PasteToForeground(IntPtr targetHwnd)
    {
        // Give our window time to fully hide
        Thread.Sleep(80);

        try
        {
            // Attach to target thread so SetForegroundWindow is allowed
            uint currentThreadId = NativeMethods.GetCurrentThreadId();
            uint targetThreadId = NativeMethods.GetWindowThreadProcessId(targetHwnd, out _);

            bool attached = false;
            if (currentThreadId != targetThreadId)
            {
                attached = NativeMethods.AttachThreadInput(currentThreadId, targetThreadId, true);
            }

            // Switch to target window
            NativeMethods.SetForegroundWindow(targetHwnd);
            NativeMethods.SetFocus(targetHwnd);
            Thread.Sleep(50);

            if (attached)
            {
                NativeMethods.AttachThreadInput(currentThreadId, targetThreadId, false);
            }

            // Use keybd_event — simpler than SendInput, no struct alignment issues
            const uint KEYEVENTF_KEYUP = 0x0002;

            NativeMethods.keybd_event(NativeMethods.VK_CONTROL, 0, 0, UIntPtr.Zero);                    // Ctrl down
            Thread.Sleep(10);
            NativeMethods.keybd_event(NativeMethods.VK_V, 0, 0, UIntPtr.Zero);                          // V down
            Thread.Sleep(10);
            NativeMethods.keybd_event(NativeMethods.VK_V, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);            // V up
            Thread.Sleep(10);
            NativeMethods.keybd_event(NativeMethods.VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);      // Ctrl up
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Paste_AL] Paste simulation failed: {ex.Message}");
        }
    }
}
