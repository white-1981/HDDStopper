namespace HDDStopper.ViewModels.Models;

public class IdleOption(int seconds, string title)
{
    public int Seconds { get; } = seconds;
    public string Title { get; } = title;
}
