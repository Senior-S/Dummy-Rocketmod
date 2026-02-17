namespace Dummy.Models;

public class ConfigurationOptions
{
    public byte amountDummies { get; set; } = 5;
    public bool isAdmin { get; set; }
    public bool canExecuteCommands { get; set; } = true;
    public bool disableSimulations { get; set; } = true;
}
