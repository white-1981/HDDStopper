namespace HDDStopper.ViewModels.Messages;

public class PanelOpacityChangedMessage(int percent)
{
    public int Percent { get; } = percent;
}
