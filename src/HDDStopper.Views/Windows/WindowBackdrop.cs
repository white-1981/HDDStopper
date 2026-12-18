using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace HDDStopper.Views.Windows;

/// <summary>Тёмный заголовок и акриловый фон окна через DWM (Windows 11 22H2+; на старых системах остаётся обычный вид).</summary>
public static class WindowBackdrop
{
    private const int UseImmersiveDarkMode = 20;
    private const int SystemBackdropType = 38;
    private const int BackdropAcrylic = 3;

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left, Right, Top, Bottom;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    /// <summary>Тёмный заголовок и акрил; без поддержки системой остаётся сплошной фон темы.</summary>
    public static void Apply(Window window, bool isDark)
    {
        if (TryApplyAcrylic(window, isDark))
            window.Background = Brushes.Transparent;
        else
            window.SetResourceReference(Control.BackgroundProperty, "Theme.Window");
    }

    private static bool TryApplyAcrylic(Window window, bool isDark)
    {
        var handle = new WindowInteropHelper(window).EnsureHandle();

        var dark = isDark ? 1 : 0;
        DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref dark, sizeof(int));

        var backdrop = BackdropAcrylic;
        if (DwmSetWindowAttribute(handle, SystemBackdropType, ref backdrop, sizeof(int)) != 0)
            return false;

        var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        if (DwmExtendFrameIntoClientArea(handle, ref margins) != 0)
            return false;

        var source = HwndSource.FromHwnd(handle);
        source?.CompositionTarget?.BackgroundColor = Colors.Transparent;
        return true;
    }
}
