using System;
using HarmonyLib;
using SDG.Unturned;
using Steamworks;

namespace Dummy.Players;

public class DummyPlayer : IEquatable<DummyPlayer>
{
    private static readonly System.Reflection.FieldInfo BattlEyeIdField =
        AccessTools.Field(typeof(SteamPlayer), "battlEyeId");

    public DummyPlayer(SteamPlayer steamPlayer)
    {
        SteamPlayer = steamPlayer;
        BattlEyeId = BattlEyeIdField != null ? (int)BattlEyeIdField.GetValue(steamPlayer) : -1;
    }

    public SteamPlayer SteamPlayer { get; }

    public Player Player => SteamPlayer.player;

    public CSteamID SteamId => SteamPlayer.playerID.steamID;

    public int BattlEyeId { get; }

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
