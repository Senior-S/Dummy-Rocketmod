namespace Dummy.Models;

public class ConfigurationEvents
{
    public bool allowDamage { get; set; } = false;
    public bool callOnCheckValidWithExplanation { get; set; } = true;
    public bool callOnCheckBanStatusWithHwid { get; set; } = true;
}
