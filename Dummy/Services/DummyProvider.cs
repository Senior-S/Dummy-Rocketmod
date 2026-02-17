using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Reflection;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Dummy.API;
using Dummy.API.Exceptions;
using Dummy.Extensions;
using Dummy.Helpers;
using Dummy.Models;
using Dummy.Users;
using Rocket.Core.Logging;
using Rocket.Unturned.Chat;
using Rocket.Unturned.Player;
using SDG.NetTransport;
using SDG.NetTransport.Loopback;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace Dummy.Services;

public class DummyProvider : IDummyProvider, IDisposable
{
    public DummyProvider(DummyPlugin plugin)
    {
        m_Plugin = plugin;
        DummyUsers = new HashSet<DummyUser>();

        Provider.onCommenceShutdown += ProviderOnCommenceShutdown;
        Provider.onServerDisconnected += OnServerDisconnected;

        _ = DontAutoKickTask();
    }

    private readonly DummyPlugin m_Plugin;

    public HashSet<DummyUser> DummyUsers { get; }

    public IReadOnlyCollection<DummyUser> Dummies => DummyUsers;

    private bool m_Disposed;
    private bool m_IsShuttingDown;

    public Task<DummyUser> AddDummyAsync(CSteamID? id, HashSet<CSteamID>? owners)
    {
        return AddDummyAsync(id, owners, null, null);
    }

    public Task<DummyUser> AddCopiedDummyAsync(CSteamID? id, HashSet<CSteamID>? owners, UnturnedPlayer? userCopy)
    {
        return AddDummyAsync(id, owners, userCopy, null);
    }

    public Task<DummyUser> AddDummyByParameters(CSteamID? id, HashSet<CSteamID>? owners,
        ConfigurationSettings? settings)
    {
        return AddDummyAsync(id, owners, null, settings);
    }

    public async Task<DummyUser> AddDummyAsync(CSteamID? id, HashSet<CSteamID>? owners = null,
        UnturnedPlayer? userCopy = null, ConfigurationSettings? settings = null)
    {
        Configuration configuration = m_Plugin.Configuration.Instance ?? new Configuration();
        configuration.options ??= new ConfigurationOptions();
        configuration.events ??= new ConfigurationEvents();
        configuration.connection ??= new ConfigurationConnection();
        configuration.@default ??= new ConfigurationSettings();
        configuration.logs ??= new ConfigurationLogs();

        ConfigurationSettings configSettings = settings ?? configuration.@default ?? new ConfigurationSettings();
        configSettings.skins ??= new Clothing();

        owners ??= new HashSet<CSteamID>();

        CSteamID steamId = id ?? GetAvailableId();
        ValidateSpawn(steamId);

        SteamPlayerID playerId;
        SteamPending pending;

        if (userCopy != null)
        {
            SteamPlayer userSteamPlayer = userCopy.SteamPlayer();
            if (userSteamPlayer == null)
            {
                throw new ArgumentException("Unable to resolve source player", nameof(userCopy));
            }

            SteamPlayerID sourceId = userSteamPlayer.playerID;
            playerId = new SteamPlayerID(
                steamId,
                configSettings.characterId,
                string.IsNullOrWhiteSpace(configSettings.playerName) ? sourceId.playerName : configSettings.playerName,
                string.IsNullOrWhiteSpace(configSettings.characterName) ? sourceId.characterName : configSettings.characterName,
                string.IsNullOrWhiteSpace(configSettings.nickName) ? sourceId.nickName : configSettings.nickName,
                configSettings.steamGroupId == 0 ? sourceId.group : new CSteamID(configSettings.steamGroupId));

            pending = CreateSteamPending(
                GetTransportConnection(),
                playerId,
                userSteamPlayer.isPro,
                userSteamPlayer.face,
                userSteamPlayer.hair,
                userSteamPlayer.beard,
                userSteamPlayer.skin,
                userSteamPlayer.color,
                userSteamPlayer.markerColor,
                Color.white,
                userSteamPlayer.IsLeftHanded,
                (ulong)userSteamPlayer.shirtItem,
                (ulong)userSteamPlayer.pantsItem,
                (ulong)userSteamPlayer.hatItem,
                (ulong)userSteamPlayer.backpackItem,
                (ulong)userSteamPlayer.vestItem,
                (ulong)userSteamPlayer.maskItem,
                (ulong)userSteamPlayer.glassesItem,
                Array.Empty<ulong>(),
                userSteamPlayer.skillset,
                userSteamPlayer.language,
                userSteamPlayer.lobbyID);

            pending.hasProof = true;
            pending.hasGroup = true;
            pending.hasAuthentication = true;
        }
        else
        {
            Color skinColor = ParseColor(configSettings.skinColor, Color.white);
            Color hairColor = ParseColor(configSettings.hairColor, Color.white);
            Color markerColor = ParseColor(configSettings.markerColor, Palette.ADMIN);
            Color beardColor = ParseColor(configSettings.beardColor, Color.white);
            byte[] hwid = configSettings.hwid.GetBytes();

            if (hwid.Length != 20)
            {
                hwid = new byte[20];
                using RandomNumberGenerator rng = RandomNumberGenerator.Create();
                rng.GetBytes(hwid);
            }

            playerId = new SteamPlayerID(
                steamId,
                configSettings.characterId,
                configSettings.playerName,
                configSettings.characterName,
                configSettings.nickName,
                new CSteamID(configSettings.steamGroupId),
                hwid);

            Clothing skins = configSettings.skins;
            pending = CreateSteamPending(
                GetTransportConnection(),
                playerId,
                configSettings.isPro,
                configSettings.faceId,
                configSettings.hairId,
                configSettings.beardId,
                skinColor,
                hairColor,
                markerColor,
                beardColor,
                configSettings.isLeftHanded,
                skins.shirt,
                skins.pants,
                skins.hat,
                skins.backpack,
                skins.vest,
                skins.mask,
                skins.glasses,
                Array.Empty<ulong>(),
                configSettings.playerSkillset,
                configSettings.language,
                new CSteamID(configSettings.lobbyId));

            pending.hasAuthentication = true;
            pending.hasGroup = true;
            pending.hasProof = true;
        }

        pending.assignedAdmin = configuration.options.isAdmin;
        PrepareInventoryDetails(pending);

        await PreAddDummyAsync(pending, configuration.events, configuration.logs.enableJoinLeaveLog);

        try
        {
            SteamPlayer? steamPlayer = null;

            await MainThreadHelper.RunOnMainThreadAsync(() =>
            {
                using (DummyLoopbackRegistry.BeginAcceptScope())
                {
                    Provider.accept(
                        playerId,
                        pending.assignedPro,
                        pending.assignedAdmin,
                        pending.face,
                        pending.hair,
                        pending.beard,
                        pending.skin,
                        pending.color,
                        pending.markerColor,
                        pending.hand,
                        pending.shirtItem,
                        pending.pantsItem,
                        pending.hatItem,
                        pending.backpackItem,
                        pending.vestItem,
                        pending.maskItem,
                        pending.glassesItem,
                        pending.skinItems,
                        pending.skinTags,
                        pending.skinDynamicProps,
                        pending.skillset,
                        pending.language,
                        pending.lobbyID);
                }

                steamPlayer = Provider.clients.LastOrDefault();
                if (steamPlayer?.playerID.steamID != playerId.steamID)
                {
                    throw new DummyCanceledSpawnException(
                        $"Plugin or game rejected connection of dummy {pending.playerID.steamID}");
                }

                DummyLoopbackRegistry.Register(steamPlayer.transportConnection);
            });

            DummyUser dummy = new DummyUser(
                new Players.DummyPlayer(steamPlayer),
                configuration.options.disableSimulations,
                owners);

            PostAddDummy(dummy, configuration.logs.enableJoinLeaveLog);
            return dummy;
        }
        catch (DummyCanceledSpawnException)
        {
            Provider.pending.Remove(pending);
            throw;
        }
        catch
        {
            int index = Provider.clients.FindIndex(x => x.playerID == playerId);
            if (index >= 0)
            {
                DummyLoopbackRegistry.Unregister(Provider.clients[index].transportConnection);
                Provider.clients.RemoveAt(index);
            }

            throw;
        }
    }

    public async Task<bool> RemoveDummyAsync(CSteamID id)
    {
        bool removed = false;
        await MainThreadHelper.RunOnMainThreadAsync(() =>
        {
            DummyUser dummy = FindDummyUser(id);
            if (dummy == null)
            {
                return;
            }

            DummyUsers.Remove(dummy);
            try
            {
                dummy.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
            finally
            {
                DummyLoopbackRegistry.Unregister(dummy.SteamPlayer.transportConnection);
            }

            removed = true;
        });

        return removed;
    }

    public async Task ClearDummiesAsync()
    {
        await MainThreadHelper.RunOnMainThreadAsync(() =>
        {
            foreach (DummyUser dummy in DummyUsers.ToArray())
            {
                DummyUsers.Remove(dummy);
                try
                {
                    dummy.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
                finally
                {
                    DummyLoopbackRegistry.Unregister(dummy.SteamPlayer.transportConnection);
                }
            }
        });
    }

    public Task<DummyUser?> FindDummyUserAsync(ulong id)
    {
        return FindDummyUserAsync((CSteamID)id);
    }

    public Task<DummyUser?> FindDummyUserAsync(CSteamID id)
    {
        return Task.FromResult<DummyUser?>(FindDummyUser(id));
    }

    public DummyUser? FindDummyUser(CSteamID id)
    {
        return DummyUsers.FirstOrDefault(x => x.SteamID == id);
    }

    private async UniTask PreAddDummyAsync(SteamPending pending, ConfigurationEvents events, bool logJoinLeave)
    {
        await MainThreadHelper.RunOnMainThreadAsync(() =>
        {
            Provider.pending.Add(pending);

            if (CommandWindow.shouldLogJoinLeave && !logJoinLeave)
            {
                CommandWindow.shouldLogJoinLeave = false;
            }

            if (events.callOnCheckBanStatusWithHwid)
            {
                pending.transportConnection.TryGetIPv4Address(out uint ip);
                bool isBanned = false;
                string banReason = string.Empty;
                uint banRemainingDuration = 0U;

                if (SteamBlacklist.checkBanned(pending.playerID.steamID, ip, pending.playerID.GetHwids(),
                        out SteamBlacklistID steamBlacklistId))
                {
                    isBanned = true;
                    banReason = steamBlacklistId.reason;
                    banRemainingDuration = steamBlacklistId.getTime();
                }

                try
                {
                    Provider.onCheckBanStatusWithHWID?.Invoke(
                        pending.playerID,
                        ip,
                        ref isBanned,
                        ref banReason,
                        ref banRemainingDuration);
                }
                catch (Exception ex)
                {
                    MainThreadLogger.LogException(ex, "Dummy: exception from onCheckBanStatusWithHWID");
                }

                if (isBanned)
                {
                    Provider.pending.Remove(pending);
                    throw new DummyCanceledSpawnException(
                        $"Dummy {pending.playerID.steamID} is banned. Ban reason: {banReason}, duration: {banRemainingDuration}");
                }
            }

            if (events.callOnCheckValidWithExplanation)
            {
                bool isValid = true;
                string explanation = string.Empty;

                try
                {
                    Provider.onCheckValidWithExplanation(new ValidateAuthTicketResponse_t
                    {
                        m_SteamID = pending.playerID.steamID,
                        m_eAuthSessionResponse = EAuthSessionResponse.k_EAuthSessionResponseOK,
                        m_OwnerSteamID = pending.playerID.steamID
                    }, ref isValid, ref explanation);
                }
                catch (Exception ex)
                {
                    MainThreadLogger.LogException(ex, "Dummy: exception from onCheckValidWithExplanation");
                }

                if (!isValid)
                {
                    Provider.pending.Remove(pending);
                    throw new DummyCanceledSpawnException(
                        $"Plugin rejected connection of dummy {pending.playerID.steamID}. Reason: {explanation}");
                }
            }
        });
    }

    private static void PrepareInventoryDetails(SteamPending pending)
    {
        pending.shirtItem = (int)pending.packageShirt;
        pending.pantsItem = (int)pending.packagePants;
        pending.hatItem = (int)pending.packageHat;
        pending.backpackItem = (int)pending.packageBackpack;
        pending.vestItem = (int)pending.packageVest;
        pending.maskItem = (int)pending.packageMask;
        pending.glassesItem = (int)pending.packageGlasses;
        pending.skinItems = Array.Empty<int>();
        pending.skinTags = Array.Empty<string>();
        pending.skinDynamicProps = Array.Empty<string>();
    }

    private void PostAddDummy(DummyUser dummy, bool logJoinLeave)
    {
        if (!CommandWindow.shouldLogJoinLeave && !logJoinLeave)
        {
            CommandWindow.shouldLogJoinLeave = true;
        }

        DummyUsers.Add(dummy);
    }

    private async Task RotateDummyTask(DummyUser dummy, float rotateYaw)
    {
        while (!m_Disposed && dummy.Simulation.Enabled)
        {
            await Task.Delay(1);
            await MainThreadHelper.RunOnMainThreadAsync(() =>
            {
                Player player = dummy.Player.Player;
                if (player == null)
                {
                    return;
                }

                dummy.Simulation.SetRotation(player.look.yaw + rotateYaw, player.look.pitch, 1f);
            });
        }
    }

    private void ValidateSpawn(CSteamID id)
    {
        if (Provider.clients.Any(x => x.playerID.steamID == id))
        {
            throw new DummyContainsException(id.m_SteamID);
        }

        byte max = m_Plugin.Configuration.Instance?.options?.amountDummies ?? 0;
        if (max != 0 && DummyUsers.Count + 1 > max)
        {
            throw new DummyOverflowsException((byte)DummyUsers.Count, max);
        }
    }

    private async Task DontAutoKickTask()
    {
        while (!m_Disposed)
        {
            try
            {
                int timeoutSeconds = Math.Max(1,
                    (int)Math.Floor(Provider.configData.Server.Timeout_Game_Seconds * 0.5f));

                foreach (DummyUser dummy in DummyUsers.ToArray())
                {
                    dummy.SteamPlayer.timeLastPacketWasReceivedFromClient = Time.realtimeSinceStartup;
                }

                await Task.Delay(TimeSpan.FromSeconds(timeoutSeconds));
            }
            catch (Exception ex)
            {
                MainThreadLogger.LogException(ex, "Dummy: auto-kick keepalive failed");
                await Task.Delay(1000);
            }
        }
    }

    private void OnServerDisconnected(CSteamID steamId)
    {
        DummyUser dummy = FindDummyUser(steamId);
        if (dummy == null)
        {
            return;
        }

        if (DummyUsers.Remove(dummy))
        {
            dummy.Actions.Enabled = false;
            dummy.Simulation.Enabled = false;
            AsyncHelper.Run(() => DelayDispose(dummy));
        }
    }

    private static async Task DelayDispose(DummyUser dummy)
    {
        await Task.Delay(1);
        try
        {
            await MainThreadHelper.RunOnMainThreadAsync(() => dummy.DisposeAsync().AsTask().GetAwaiter().GetResult());
        }
        finally
        {
            DummyLoopbackRegistry.Unregister(dummy.SteamPlayer.transportConnection);
        }
    }

    private void ProviderOnCommenceShutdown()
    {
        m_IsShuttingDown = true;
    }

    public CSteamID GetAvailableId()
    {
        CSteamID result = new CSteamID(1);
        while (DummyUsers.Any(x => x.SteamID == result) || Provider.clients.Any(x => x.playerID.steamID == result))
        {
            result.m_SteamID++;
        }

        return result;
    }

    public ITransportConnection GetTransportConnection()
    {
        return TransportConnection_Loopback.DedicatedServer;
    }

    public void Dispose()
    {
        if (m_Disposed)
        {
            return;
        }

        m_Disposed = true;

        Provider.onCommenceShutdown -= ProviderOnCommenceShutdown;
        Provider.onServerDisconnected -= OnServerDisconnected;

        if (m_IsShuttingDown)
        {
            return;
        }

        foreach (DummyUser user in DummyUsers.ToArray())
        {
            try
            {
                user.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
            finally
            {
                DummyLoopbackRegistry.Unregister(user.SteamPlayer.transportConnection);
            }
        }

        DummyUsers.Clear();
    }

    private static SteamPending CreateSteamPending(
        ITransportConnection transportConnection,
        SteamPlayerID playerId,
        bool isPro,
        byte face,
        byte hair,
        byte beard,
        Color skin,
        Color hairColor,
        Color markerColor,
        Color beardColor,
        bool isLeftHanded,
        ulong shirt,
        ulong pants,
        ulong hat,
        ulong backpack,
        ulong vest,
        ulong mask,
        ulong glasses,
        ulong[] packageSkins,
        EPlayerSkillset skillset,
        string language,
        CSteamID lobbyId)
    {
        object[] argsWithBeardAndPlatform =
        {
            transportConnection, playerId, isPro, face, hair, beard,
            skin, hairColor, markerColor, beardColor, isLeftHanded,
            shirt, pants, hat, backpack, vest, mask, glasses,
            packageSkins, skillset, language, lobbyId, EClientPlatform.Windows
        };

        object[] argsWithoutBeardWithPlatform =
        {
            transportConnection, playerId, isPro, face, hair, beard,
            skin, hairColor, markerColor, isLeftHanded,
            shirt, pants, hat, backpack, vest, mask, glasses,
            packageSkins, skillset, language, lobbyId, EClientPlatform.Windows
        };

        object[] argsWithBeardNoPlatform =
        {
            transportConnection, playerId, isPro, face, hair, beard,
            skin, hairColor, markerColor, beardColor, isLeftHanded,
            shirt, pants, hat, backpack, vest, mask, glasses,
            packageSkins, skillset, language, lobbyId
        };

        object[] argsWithoutBeardNoPlatform =
        {
            transportConnection, playerId, isPro, face, hair, beard,
            skin, hairColor, markerColor, isLeftHanded,
            shirt, pants, hat, backpack, vest, mask, glasses,
            packageSkins, skillset, language, lobbyId
        };

        return TryCreate(argsWithBeardAndPlatform)
               ?? TryCreate(argsWithoutBeardWithPlatform)
               ?? TryCreate(argsWithBeardNoPlatform)
               ?? TryCreate(argsWithoutBeardNoPlatform)
               ?? throw new MissingMethodException("No compatible SteamPending constructor was found.");
    }

    private static SteamPending TryCreate(object[] args)
    {
        ConstructorInfo[] constructors = typeof(SteamPending).GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        foreach (ConstructorInfo ctor in constructors)
        {
            ParameterInfo[] parameters = ctor.GetParameters();
            if (parameters.Length != args.Length)
            {
                continue;
            }

            bool isMatch = true;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (args[i] == null)
                {
                    continue;
                }

                Type argType = args[i].GetType();
                if (!parameters[i].ParameterType.IsAssignableFrom(argType))
                {
                    isMatch = false;
                    break;
                }
            }

            if (!isMatch)
            {
                continue;
            }

            if (ctor.Invoke(args) is SteamPending pending)
            {
                return pending;
            }
        }

        return null;
    }

    private static Color ParseColor(string value, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        if (ColorUtility.TryParseHtmlString(value, out Color parsed))
        {
            return parsed;
        }

        return UnturnedChat.GetColorFromName(value, fallback);
    }
}

