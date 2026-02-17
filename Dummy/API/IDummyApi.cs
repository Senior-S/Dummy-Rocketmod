using System.Collections.Generic;
using System.Threading.Tasks;
using Dummy.Models;
using Dummy.Users;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;

namespace Dummy.API;

public interface IDummyApi
{
    IReadOnlyCollection<DummyUser> Dummies { get; }

    Task<DummyUser> CreateDummyUserAsync(
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null);

    Task<DummyUser> CreateDummyUserFromPlayerAsync(
        UnturnedPlayer sourcePlayer,
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null);

    Task<Player> CreateDummyAsync(
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null);

    Task<Player> CreateDummyFromPlayerAsync(
        UnturnedPlayer sourcePlayer,
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null);

    Task<DummyUser?> FindDummyAsync(ulong id);
    Task<DummyUser?> FindDummyAsync(CSteamID id);
    Task<Player?> FindDummyPlayerAsync(ulong id);
    Task<Player?> FindDummyPlayerAsync(CSteamID id);

    Task<bool> RemoveDummyAsync(ulong id);
    Task<bool> RemoveDummyAsync(CSteamID id);
    Task ClearDummiesAsync();
}
