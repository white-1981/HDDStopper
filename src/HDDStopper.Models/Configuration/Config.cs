namespace HDDStopper.Models.Configuration;

public class Config
{
    public bool FromFile { get; set; }

    public bool IsDarkTheme { get; set; }

    public bool IsAutostart { get; set; }

    /// <summary>Не показывать окно при запуске, сразу уходить в трей.</summary>
    public bool IsStartInTray { get; set; }

    /// <summary>Останавливать диски без обращений в течение <see cref="IdleSeconds"/>.</summary>
    public bool IsAutoStop { get; set; } = true;

    public int IdleSeconds { get; set; } = 1800;

    /// <summary>Непрозрачность панелей (<c>Theme.Surface/Header</c>), %.</summary>
    public int PanelOpacity { get; set; } = 70;

    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}
