using Serilog.Core;
using Serilog.Events;

namespace HDDStopper.Logger;

public class ShortClassNameEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        if (!logEvent.Properties.TryGetValue("SourceContext", out var value)) return;

        var scalar = value as ScalarValue;
        if (scalar?.Value is not string fullName) return;

        var shortName = GetShortName(fullName);
        logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty("SourceContext", shortName));
    }

    private static string GetShortName(string fullName)
    {
        var lastDot = fullName.LastIndexOf('.');
        var name = lastDot >= 0
            ? fullName.Substring(lastDot + 1)
            : fullName;

        var plus = name.LastIndexOf('+');
        if (plus >= 0)
            name = name.Substring(plus + 1);

        var tick = name.IndexOf('`');
        if (tick > 0)
            name = name.Substring(0, tick);

        return name;
    }
}
