using SDG.Unturned;

namespace Dummy.Models;

public class ConfigurationSettings
{
    public bool isPro { get; set; } = true;
    public byte characterId { get; set; }
    public string playerName { get; set; } = "dummy";
    public string characterName { get; set; } = "dummy";
    public string nickName { get; set; } = "dummy";
    public string ip { get; set; } = "192.168.0.1";
    public ushort port { get; set; } = 25565;
    public string hwid { get; set; } = "13FA0C5BD7554B2CBDB2AEAC8D9B06B8";
    public ulong steamGroupId { get; set; }
    public string skinColor { get; set; } = "#94764B";
    public byte beardId { get; set; } = 5;
    public string beardColor { get; set; } = "#FFFFFF";
    public byte hairId { get; set; } = 9;
    public string hairColor { get; set; } = "#FFFFFF";
    public byte faceId { get; set; } = 31;
    public string markerColor { get; set; } = "Orange";
    public bool isLeftHanded { get; set; }
    public Clothing skins { get; set; } = new();
    public EPlayerSkillset playerSkillset { get; set; } = EPlayerSkillset.POLICE;
    public string language { get; set; } = "English";
    public ulong lobbyId { get; set; }
}
