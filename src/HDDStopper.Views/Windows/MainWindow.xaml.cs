using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace HDDStopper.Views.Windows;

public partial class MainWindow
{
    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    private const int GwlStyle = -16;
    private const int WsMinimizeBox = 0x20000;
    private const int WsMaximizeBox = 0x10000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    // Скрыть только «развернуть» нельзя: Windows показывает кнопки сворачивания и разворачивания парой.
    // Закрытие и так прячет окно в трей, поэтому убираем обе — остаётся только «закрыть»
    private void OnSourceInitialized(object sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        SetWindowLong(handle, GwlStyle, GetWindowLong(handle, GwlStyle) & ~(WsMinimizeBox | WsMaximizeBox));
    }

    /// <summary>Тёмный заголовок и акрил; без поддержки системой остаётся сплошной фон темы.</summary>
    public void ApplyBackdrop(bool isDark)
    {
        if (WindowBackdrop.Apply(this, isDark))
            Background = Brushes.Transparent;
        else
            SetResourceReference(BackgroundProperty, "Theme.Window");
    }
}
