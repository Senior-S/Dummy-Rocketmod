using System;
using Rocket.API;
using Steamworks;

namespace Dummy.Players;

public class DummyCommandActor : IRocketPlayer
{
    private readonly bool m_IsAdmin;

    public DummyCommandActor(CSteamID steamId, string displayName, bool isAdmin)
    {
        Id = steamId.ToString();
        DisplayName = displayName;
        m_IsAdmin = isAdmin;
    }

    public string Id { get; }

    public string DisplayName { get; }

    public bool IsAdmin => m_IsAdmin;

    public int CompareTo(object obj)
    {
        if (obj is not IRocketPlayer other)
        {
            return 1;
        }

        return string.Compare(Id, other.Id, StringComparison.Ordinal);
    }
}
