using System.Windows.Forms;
using System.Windows.Media;

using Color = System.Drawing.Color;
using Pen = System.Drawing.Pen;
using SolidBrush = System.Drawing.SolidBrush;

namespace HDDStopper.Services;

/// <summary>Рисует контекстное меню трея в цветах текущей темы (кисти <c>Theme.*</c> читаются при каждой отрисовке).</summary>
internal sealed class TrayMenuRenderer() : ToolStripProfessionalRenderer(new ProfessionalColorTable { UseSystemColors = false })
{
    private const int MenuRadius = 8;
    private const int ItemRadius = 5;

    /// <summary>Скругляет окно меню (WinForms-меню прямоугольное — обрезаем регионом).</summary>
    public static void ApplyRoundedRegion(ToolStrip strip)
    {
        if (strip.Width <= 0 || strip.Height <= 0) return;
        using var path = RoundedRect(new System.Drawing.Rectangle(0, 0, strip.Width, strip.Height), MenuRadius);
        strip.Region = new System.Drawing.Region(path);
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var brush = new SolidBrush(Opaque("Theme.Window"));
        e.Graphics.FillRectangle(brush, 0, 0, e.ToolStrip.Width, e.ToolStrip.Height);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var pen = new Pen(Opaque("Theme.Border"));
        using var path = RoundedRect(new System.Drawing.Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1), MenuRadius);
        e.Graphics.DrawPath(pen, path);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedRect(System.Drawing.Rectangle r, int radius)
    {
        var d = radius * 2;
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled) return;

        var bounds = new System.Drawing.Rectangle(3, 1, e.Item.Width - 6, e.Item.Height - 2);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(Over("Theme.Hover", "Theme.Window"));
        using var path = RoundedRect(bounds, ItemRadius);
        e.Graphics.FillPath(brush, path);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(Opaque("Theme.Border"));
        var y = e.Item.Height / 2;
        e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = Opaque(e.Item.Enabled ? "Theme.Text" : "Theme.Disabled");
        e.TextRectangle = new System.Drawing.Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, e.Item.Height);
        e.TextFormat |= TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        base.OnRenderItemText(e);
    }

    private static Color Opaque(string key) => Over(key, "Theme.Window");

    // Кисти темы могут быть полупрозрачными — накладываем на фон, т.к. меню WinForms не умеет альфу
    private static Color Over(string key, string backKey)
    {
        var top = Get(key);
        var back = Get(backKey);
        var a = top.A / 255.0;
        return Color.FromArgb(
            (int)(top.R * a + back.R * (1 - a)),
            (int)(top.G * a + back.G * (1 - a)),
            (int)(top.B * a + back.B * (1 - a)));
    }

    private static System.Windows.Media.Color Get(string key) =>
        ((SolidColorBrush)System.Windows.Application.Current.Resources[key]).Color;
}
