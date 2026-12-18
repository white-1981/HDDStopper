using System;
using System.Xml;
using System.Xml.Linq;

using HDDStopper.Models.Extensions;

namespace HDDStopper.Models.Configuration;

public class ConfigProvider(Config config)
{
    public void Load(string filename)
    {
        using var reader = XmlReader.Create(filename, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
        });
        var root = XDocument.Load(reader).Root;
        if (root is null) return;

        config.IsDarkTheme = root.ReadBool(nameof(Config.IsDarkTheme));
        config.IsAutostart = root.ReadBool(nameof(Config.IsAutostart));
        config.IsStartInTray = root.ReadBool(nameof(Config.IsStartInTray));
        config.IsAutoStop = root.ReadBool(nameof(Config.IsAutoStop), config.IsAutoStop);
        config.IdleSeconds = Math.Max(1, root.ReadInt(nameof(Config.IdleSeconds), config.IdleSeconds));
        config.PanelOpacity = Percent(root.ReadInt(nameof(Config.PanelOpacity), config.PanelOpacity));

        config.Left = root.ReadDouble(nameof(Config.Left));
        config.Top = root.ReadDouble(nameof(Config.Top));
        config.Width = root.ReadDouble(nameof(Config.Width));
        config.Height = root.ReadDouble(nameof(Config.Height));

        config.FromFile = true;
    }

    public void Save(string filename)
    {
        var document = new XDocument(
            new XElement("Config",
                new XElement(nameof(Config.IsDarkTheme), config.IsDarkTheme),
                new XElement(nameof(Config.IsAutostart), config.IsAutostart),
                new XElement(nameof(Config.IsStartInTray), config.IsStartInTray),
                new XElement(nameof(Config.IsAutoStop), config.IsAutoStop),
                new XElement(nameof(Config.IdleSeconds), config.IdleSeconds),
                new XElement(nameof(Config.PanelOpacity), config.PanelOpacity),
                new XElement(nameof(Config.Left), config.Left),
                new XElement(nameof(Config.Top), config.Top),
                new XElement(nameof(Config.Width), config.Width),
                new XElement(nameof(Config.Height), config.Height)
            ));
        document.Save(filename);
    }

    private static int Percent(int value) => Math.Max(0, Math.Min(100, value));
}
