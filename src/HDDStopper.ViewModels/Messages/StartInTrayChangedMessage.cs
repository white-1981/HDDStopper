namespace HDDStopper.ViewModels.Messages;

public class StartInTrayChangedMessage(bool isEnabled)
{
    public bool IsEnabled { get; } = isEnabled;
}
