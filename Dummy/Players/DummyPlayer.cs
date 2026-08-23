using System;
using HarmonyLib;
using SDG.Unturned;
using Steamworks;

namespace Dummy.Players;

public class DummyPlayer : IEquatable<DummyPlayer>
{
    private static readonly System.Reflection.FieldInfo ThirdpartyAntiCheatIdField =
        AccessTools.Field(typeof(SteamPlayer), "thirdpartyAntiCheatId");

    public DummyPlayer(SteamPlayer steamPlayer)
    {
        SteamPlayer = steamPlayer;
        ThirdpartyAntiCheatId = ThirdpartyAntiCheatIdField != null ? (int)ThirdpartyAntiCheatIdField.GetValue(steamPlayer) : -1;
    }

    public SteamPlayer SteamPlayer { get; }

    public Player Player => SteamPlayer.player;

    public CSteamID SteamId => SteamPlayer.playerID.steamID;

    public int ThirdpartyAntiCheatId { get; }

    public bool Equals(DummyPlayer other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return other.SteamId == SteamId;
    }

    public override bool Equals(object obj)
    {
        return obj is DummyPlayer other && Equals(other);
    }

    public override int GetHashCode()
    {
        return SteamId.GetHashCode();
    }
}
