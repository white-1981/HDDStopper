namespace HDDStopper.ViewModels.Messages;

public class ThemeChangedMessage(bool isDark)
{
    public bool IsDark { get; } = isDark;
}
