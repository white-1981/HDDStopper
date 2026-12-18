using System.Globalization;
using System.Xml.Linq;

namespace HDDStopper.Models.Extensions;

internal static class XElementExtension
{
    public static int ReadInt(this XElement parent, string name, int defaultValue = 0) =>
        int.TryParse(parent.Element(name)?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : defaultValue;

    public static bool ReadBool(this XElement parent, string name, bool defaultValue = false) =>
        bool.TryParse(parent.Element(name)?.Value, out var value)
            ? value
            : defaultValue;

    public static double ReadDouble(this XElement parent, string name, double defaultValue = 0.0) =>
        double.TryParse(parent.Element(name)?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        && IsFinite(value)
            ? value
            : defaultValue;

    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}
