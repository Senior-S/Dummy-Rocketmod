using System.Collections.Generic;
using System.Threading.Tasks;
using Dummy.API.Exceptions;
using Dummy.Models;
using Dummy.Users;
using Rocket.Unturned.Player;
using Steamworks;

namespace Dummy.API;

public interface IDummyProvider
{
    IReadOnlyCollection<DummyUser> Dummies { get; }

    Task<DummyUser> AddDummyAsync(CSteamID? id, HashSet<CSteamID>? owners);
    Task<DummyUser> AddCopiedDummyAsync(CSteamID? id, HashSet<CSteamID>? owners, UnturnedPlayer? userCopy);
    Task<DummyUser> AddDummyByParameters(CSteamID? id, HashSet<CSteamID>? owners, ConfigurationSettings? settings);

    Task<DummyUser> AddDummyAsync(
        CSteamID? id,
        HashSet<CSteamID>? owners = null,
        UnturnedPlayer? userCopy = null,
        ConfigurationSettings? settings = null);

    Task<bool> RemoveDummyAsync(CSteamID id);
    Task ClearDummiesAsync();
    Task<DummyUser?> FindDummyUserAsync(ulong id);
    Task<DummyUser?> FindDummyUserAsync(CSteamID id);
}
