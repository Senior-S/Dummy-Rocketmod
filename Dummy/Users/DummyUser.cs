using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dummy.Players;
using Dummy.Threads;
using Dummy.Helpers;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace Dummy.Users;

public class DummyUser : IAsyncDisposable, IEquatable<DummyUser>
{
    public DummyUser(DummyPlayer player, bool disableSimulation, HashSet<CSteamID>? owners = null)
    {
        Player = player;
        Owners = owners ?? new HashSet<CSteamID>();
        Actions = new DummyUserActionThread(this);
        Simulation = new DummyUserSimulationThread(this);

        Actions.Enabled = true;
        Simulation.Enabled = !disableSimulation;
        AsyncHelper.Run(() => Simulation.StartAsync());
    }

    public DummyUserActionThread Actions { get; }

    public DummyUserSimulationThread Simulation { get; }

    public DummyPlayer Player { get; }

    public HashSet<CSteamID> Owners { get; }

    public CSteamID SteamID => Player.SteamId;

    public string Id => SteamID.ToString();

    public SteamPlayer SteamPlayer => Player.SteamPlayer;

    public Task PrintMessageAsync(string message)
    {
        return PrintMessageAsync(message, Color.white, true, null);
    }

    public Task PrintMessageAsync(string message, Color color)
    {
        return PrintMessageAsync(message, color, true, null);
    }

    public Task PrintMessageAsync(string message, Color color, bool isRich, string iconUrl)
    {
        foreach (CSteamID owner in Owners)
        {
            SteamPlayer ownerPlayer = PlayerTool.getSteamPlayer(owner);
            if (ownerPlayer == null)
            {
                continue;
            }

            ChatManager.serverSendMessage(message, color, toPlayer: ownerPlayer, mode: EChatMode.SAY,
                iconURL: iconUrl, useRichTextFormatting: isRich);
        }

        return Task.CompletedTask;
    }

    public bool Equals(DummyUser other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return other.SteamID == SteamID;
    }

    public override bool Equals(object obj)
    {
        return obj is DummyUser other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Player.GetHashCode();
    }

    public async ValueTask DisposeAsync()
    {
        await Simulation.DisposeAsync();
        await Actions.DisposeAsync();

        if (PlayerTool.getPlayer(SteamID) != null)
        {
            Provider.kick(SteamID, "Dummy removed");
        }
    }
}
