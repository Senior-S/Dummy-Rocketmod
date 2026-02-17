using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dummy.Helpers;
using Dummy.Models;
using Dummy.Users;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;

namespace Dummy.API;

public sealed class DummyApi : IDummyApi
{
    public DummyApi(IDummyProvider provider)
    {
        m_Provider = provider ?? throw new ArgumentNullException(nameof(provider));
    }

    private readonly IDummyProvider m_Provider;

    public IReadOnlyCollection<DummyUser> Dummies => m_Provider.Dummies;

    public Task<DummyUser> CreateDummyUserAsync(
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null)
    {
        return m_Provider.AddDummyByParameters(
            id,
            ToOwnersSet(owners),
            CreateSpawnSettings(settings, name));
    }

    public Task<DummyUser> CreateDummyUserFromPlayerAsync(
        UnturnedPlayer sourcePlayer,
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null)
    {
        if (sourcePlayer == null)
        {
            throw new ArgumentNullException(nameof(sourcePlayer));
        }

        return m_Provider.AddDummyAsync(
            id,
            ToOwnersSet(owners),
            sourcePlayer,
            CreateSpawnSettings(settings, name));
    }

    public async Task<Player> CreateDummyAsync(
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null)
    {
        DummyUser dummy = await CreateDummyUserAsync(id, owners, name, settings);
        return dummy.Player.Player;
    }

    public async Task<Player> CreateDummyFromPlayerAsync(
        UnturnedPlayer sourcePlayer,
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null)
    {
        DummyUser dummy = await CreateDummyUserFromPlayerAsync(sourcePlayer, id, owners, name, settings);
        return dummy.Player.Player;
    }

    public Task<DummyUser?> FindDummyAsync(ulong id)
    {
        return FindDummyAsync((CSteamID)id);
    }

    public Task<DummyUser?> FindDummyAsync(CSteamID id)
    {
        return m_Provider.FindDummyUserAsync(id);
    }

    public async Task<Player?> FindDummyPlayerAsync(ulong id)
    {
        DummyUser dummy = await FindDummyAsync(id);
        return dummy?.Player.Player;
    }

    public async Task<Player?> FindDummyPlayerAsync(CSteamID id)
    {
        DummyUser dummy = await FindDummyAsync(id);
        return dummy?.Player.Player;
    }

    public Task<bool> RemoveDummyAsync(ulong id)
    {
        return RemoveDummyAsync((CSteamID)id);
    }

    public Task<bool> RemoveDummyAsync(CSteamID id)
    {
        return m_Provider.RemoveDummyAsync(id);
    }

    public Task ClearDummiesAsync()
    {
        return m_Provider.ClearDummiesAsync();
    }

    private static HashSet<CSteamID>? ToOwnersSet(IEnumerable<CSteamID>? owners)
    {
        return owners == null ? null : new HashSet<CSteamID>(owners);
    }

    private static ConfigurationSettings? CreateSpawnSettings(ConfigurationSettings? settings, string? name)
    {
        if (settings == null && string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        ConfigurationSettings source = settings ?? DummyPlugin.Instance?.Configuration.Instance?.@default;
        return DummySettingsFactory.CreateWithOptionalName(source, name);
    }
}
