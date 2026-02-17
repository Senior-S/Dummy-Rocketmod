# Dummy API

## Main entrypoint

- `DummyApiHost` (static helper)

## Quick usage

```csharp
using Dummy.API;
using Rocket.Unturned.Player;
using Steamworks;

public async Task SpawnDummyFor(UnturnedPlayer caller)
{
    // Returns SDG.Unturned.Player
    var player = await DummyApiHost.CreateDummyAsync(
        name: "QuestDummy",
        owners: new[] { caller.CSteamID });
}
```

## Copy an existing player as dummy

```csharp
using Dummy.API;
using Rocket.Unturned.Player;

public async Task SpawnCopiedDummy(UnturnedPlayer source)
{
    var copied = await DummyApiHost.CreateDummyFromPlayerAsync(
        sourcePlayer: source,
        name: "CopiedDummy");
}
```

## Advanced usage (get `DummyUser`)

```csharp
using Dummy.API;
using Dummy.Users;

public async Task<DummyUser> SpawnAdvanced()
{
    return await DummyApiHost.CreateDummyUserAsync(name: "AdvancedDummy");
}
```

## Find / remove / clear

```csharp
using Dummy.API;
using Steamworks;

public async Task Cleanup(ulong id)
{
    var existing = await DummyApiHost.Require().FindDummyAsync(id);
    if (existing != null)
    {
        await DummyApiHost.Require().RemoveDummyAsync((CSteamID)id);
    }

    // Remove all dummies:
    // await DummyApiHost.Require().ClearDummiesAsync();
}
```

## Availability check

```csharp
if (!DummyApiHost.IsAvailable)
{
    // Dummy plugin is not loaded yet
    return;
}
```

## Reference notes for consuming plugins

- Add a project/assembly reference to `Dummy.dll`.
- Call `DummyApiHost` methods from async code.