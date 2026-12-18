using CommunityToolkit.Mvvm.Messaging.Messages;

namespace HDDStopper.ViewModels.Messages;

public class ConfirmRequestMessage(string text) : RequestMessage<bool>
{
    public string Text { get; } = text;
}
