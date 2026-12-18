namespace HDDStopper.ViewModels.Messages;

public class AutoStopSettingsChangedMessage(bool isEnabled, int idleSeconds)
{
    public bool IsEnabled { get; } = isEnabled;
    public int IdleSeconds { get; } = idleSeconds;
}
