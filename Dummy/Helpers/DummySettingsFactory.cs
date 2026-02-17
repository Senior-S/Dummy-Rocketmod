using Dummy.Models;

namespace Dummy.Helpers;

internal static class DummySettingsFactory
{
    public static ConfigurationSettings CreateWithOptionalName(ConfigurationSettings? source, string? name)
    {
        ConfigurationSettings settings = Clone(source);
        if (!string.IsNullOrWhiteSpace(name))
        {
            settings.playerName = name;
            settings.characterName = name;
            settings.nickName = name;
        }

        return settings;
    }

    public static ConfigurationSettings Clone(ConfigurationSettings? source)
    {
        source ??= new ConfigurationSettings();
        Clothing sourceSkins = source.skins ?? new Clothing();

        return new ConfigurationSettings
        {
            isPro = source.isPro,
            characterId = source.characterId,
            playerName = source.playerName,
            characterName = source.characterName,
            nickName = source.nickName,
            ip = source.ip,
            port = source.port,
            hwid = source.hwid,
            steamGroupId = source.steamGroupId,
            skinColor = source.skinColor,
            beardId = source.beardId,
            beardColor = source.beardColor,
            hairId = source.hairId,
            hairColor = source.hairColor,
            faceId = source.faceId,
            markerColor = source.markerColor,
            isLeftHanded = source.isLeftHanded,
            playerSkillset = source.playerSkillset,
            language = source.language,
            lobbyId = source.lobbyId,
            skins = new Clothing
            {
                shirt = sourceSkins.shirt,
                pants = sourceSkins.pants,
                hat = sourceSkins.hat,
                backpack = sourceSkins.backpack,
                vest = sourceSkins.vest,
                mask = sourceSkins.mask,
                glasses = sourceSkins.glasses
            }
        };
    }
}
