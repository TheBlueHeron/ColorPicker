using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using ColorPicker.Views;

namespace ColorPicker;

/// <summary>
/// Contains P/Invoke declarations.
/// </summary>
internal sealed partial class NativeMethods
{
    #region Objects and variables

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const uint WDA_NONE = 0x00000000;
    private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
    private const int WH_MOUSE_LL = 14;
    private const int WM_LBUTTONDOWN = 0x0201;

    internal delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
    internal static IntPtr mHookId = IntPtr.Zero;

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    #endregion

    #region API

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetCursorPos(out POINT lpPoint);

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial IntPtr GetModuleHandleW(string lpModuleName);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial IntPtr SetWindowsHookExW(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool UnhookWindowsHookEx(IntPtr hhk);

    #endregion

    /// <summary>
    /// Sets the title-bar colour mode for the given <paramref name="window"/> to match <paramref name="dark"/>.
    /// Must be called after the window handle has been created (i.e. after <see cref="Window.SourceInitialized"/>).
    /// </summary>
    internal static void ApplyTheme(Window window, bool dark)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }
        var value = dark ? 1 : 0;
        _ = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int));
    }

    /// <summary>
    /// Callback for the hook.
    /// </summary>
    /// <returns>The Id of the next hook</returns>
    private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_LBUTTONDOWN)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (Application.Current.MainWindow is MainWindow mw)
                {
                    mw.ToggleFreeze();
                }
            });
        }
        return CallNextHookEx(mHookId, nCode, wParam, lParam);
    }

    /// <summary>
    /// Sets the global mouse hook.
    /// </summary>
    /// <returns>The Id of the hook</returns>
    internal static IntPtr SetHook()
    {
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        if (curModule != null)
        {
            return SetWindowsHookExW(WH_MOUSE_LL, HookCallback, GetModuleHandleW(curModule.ModuleName), 0);
        }
        return IntPtr.Zero;
    }    

    /// <summary>
    /// Sets whether the specified <paramref name="window"/> is included in screen capture operations.
    /// </summary>
    /// <remarks>This method can be used to prevent a window from appearing in screen captures.
    /// The effect may depend on the operating system version and user permissions.</remarks>
    /// <param name="handle">The window</param>
    /// <param name="include"><see langword="true"/> to include the window in screen capture operations; <see langword="false"/> to exclude it</param>
    /// <returns><see langword="true"/> if the operation succeeds; otherwise, <see langword="false"/>.</returns>
    internal static bool SetWindowIncludeInCapture(Window window, bool include)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }
        return SetWindowDisplayAffinity(hwnd, include ? WDA_NONE : WDA_EXCLUDEFROMCAPTURE);
    }
}