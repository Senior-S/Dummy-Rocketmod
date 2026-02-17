using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dummy.Models;
using Dummy.Users;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;

namespace Dummy.API;

public static class DummyApiHost
{
    public static bool IsAvailable => Instance != null;

    public static IDummyApi? Instance => DummyPlugin.Instance?.Api;

    public static IDummyApi Require()
    {
        return Instance ?? throw new InvalidOperationException("Dummy API is unavailable. Is the Dummy plugin loaded?");
    }

    public static Task<Player> CreateDummyAsync(
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null)
    {
        return Require().CreateDummyAsync(id, owners, name, settings);
    }

    public static Task<Player> CreateDummyFromPlayerAsync(
        UnturnedPlayer sourcePlayer,
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null)
    {
        return Require().CreateDummyFromPlayerAsync(sourcePlayer, id, owners, name, settings);
    }

    public static Task<DummyUser> CreateDummyUserAsync(
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null)
    {
        return Require().CreateDummyUserAsync(id, owners, name, settings);
    }

    public static Task<DummyUser> CreateDummyUserFromPlayerAsync(
        UnturnedPlayer sourcePlayer,
        CSteamID? id = null,
        IEnumerable<CSteamID>? owners = null,
        string? name = null,
        ConfigurationSettings? settings = null)
    {
        return Require().CreateDummyUserFromPlayerAsync(sourcePlayer, id, owners, name, settings);
    }
}
