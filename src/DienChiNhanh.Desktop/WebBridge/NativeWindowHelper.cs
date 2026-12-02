using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace DienChiNhanh.Desktop.WebBridge;

/// <summary>
/// Hỗ trợ thao tác cửa sổ Windows gốc (kéo thả cửa sổ frameless và Dark/Light mode DWM).
/// </summary>
internal static class NativeWindowHelper
{
    private const int WmNcLButtonDown = 0x00A1;
    private const int HtCaption = 0x0002;
    private const int DwmwaUseImmersiveDarkMode = 20;

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void BeginDragMove(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        ReleaseCapture();
        SendMessage(handle, WmNcLButtonDown, new IntPtr(HtCaption), IntPtr.Zero);
    }

    public static void ApplyWindowTheme(Window window, bool isDark)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var value = isDark ? 1 : 0;
            _ = DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkMode, ref value, sizeof(int));
        }
        catch
        {
            // Bỏ qua trên các bản Windows cũ không hỗ trợ thuộc tính DWM này.
        }
    }
}
