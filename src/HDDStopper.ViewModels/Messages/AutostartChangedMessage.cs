namespace HDDStopper.ViewModels.Messages;

public class AutostartChangedMessage(bool isEnabled)
{
    public bool IsEnabled { get; } = isEnabled;
}
