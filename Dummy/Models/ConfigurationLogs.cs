namespace Dummy.Models;

public class ConfigurationLogs
{
    public bool enableChatReceiveLog { get; set; } = true;
    public bool enableDamageLog { get; set; } = true;
    public bool enableDeathLog { get; set; } = true;
    public bool enableJoinLeaveLog { get; set; }
}
