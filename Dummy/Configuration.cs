using Dummy.Models;
using Rocket.API;

namespace Dummy;

public class Configuration : IRocketPluginConfiguration
{
    public ConfigurationOptions options { get; set; } = new();
    public ConfigurationEvents events { get; set; } = new();
    public ConfigurationConnection connection { get; set; } = new();
    public ConfigurationSettings @default { get; set; } = new();
    public ConfigurationLogs logs { get; set; } = new();

    public void LoadDefaults()
    {
        options = new ConfigurationOptions();
        events = new ConfigurationEvents();
        connection = new ConfigurationConnection();
        @default = new ConfigurationSettings();
        logs = new ConfigurationLogs();
    }
}
