using System;
using System.Reflection;
using System.Threading.Tasks;
using Dummy.API;
using Dummy.Helpers;
using Dummy.Models;
using Dummy.Patches;
using Dummy.Services;
using Dummy.Users;
using HarmonyLib;
using Rocket.API.Collections;
using Rocket.Core.Plugins;
using Rocket.Unturned.Chat;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace Dummy;

internal delegate IDummyProvider NeedDummyProvider();

public class DummyPlugin : RocketPlugin<Configuration>
{
    private static readonly ClientInstanceMethod<Vector3, byte> SendRevive =
        ClientInstanceMethod<Vector3, byte>.Get(typeof(PlayerLife), "ReceiveRevive");

    public static DummyPlugin Instance { get; private set; }

    public DummyProvider ProviderService { get; private set; }
    public IDummyApi? Api { get; private set; }

    private Harmony m_Harmony;

    protected override void Load()
    {
        UniTaskBootstrapper.EnsureInitialized();

        Instance = this;
        ProviderService = new DummyProvider(this);
        Api = new DummyApi(ProviderService);

        Patch_Provider.OnNeedDummy += GetProvider;

        m_Harmony = new Harmony($"Dummy.Rocket.{Guid.NewGuid():N}");
        m_Harmony.PatchAll(typeof(Patch_Provider).Assembly);

        Type type = AccessTools.TypeByName("SDG.Unturned.ServerMessageHandler_ReadyToConnect");
        if (type != null)
        {
            MethodInfo orgMethod = AccessTools.Method(type, "ReadMessage");
            MethodInfo patchMethod = SymbolExtensions.GetMethodInfo(() =>
                Patch_ServerMessageHandler_ReadyToConnect.ReadMessage(null));
            m_Harmony.CreateProcessor(orgMethod)
                .AddTranspiler(new HarmonyMethod(patchMethod))
                .Patch();
        }

        ChatManager.onServerSendingMessage += OnServerSendingMessage;
        UnturnedEvents.OnPlayerDamaged += OnPlayerDamaged;
        UnturnedPlayerEvents.OnPlayerDeath += OnPlayerDeath;

        MainThreadLogger.Log($"Dummy Rocket v{Assembly.GetName().Version}");
        MainThreadLogger.Log("Made with <3 by Evolution Plugins (RocketMod port by SeniorS)");
    }

    protected override void Unload()
    {
        ChatManager.onServerSendingMessage -= OnServerSendingMessage;
        UnturnedEvents.OnPlayerDamaged -= OnPlayerDamaged;
        UnturnedPlayerEvents.OnPlayerDeath -= OnPlayerDeath;

        Patch_Provider.OnNeedDummy -= GetProvider;

        if (m_Harmony != null)
        {
            m_Harmony.UnpatchAll(m_Harmony.Id);
            m_Harmony = null;
        }

        ProviderService?.ClearDummiesAsync().GetAwaiter().GetResult();
        ProviderService?.Dispose();
        ProviderService = null;
        Api = null;

        Instance = null;
    }

    public override TranslationList DefaultTranslations => new()
    {
        { "dummy_not_found", "Dummy with id ({0}) not found" },
        { "clear_success", "Dummies have been cleared" },
        { "create_success", "Dummy {0} has been created" },
        { "copy_success", "Dummy {0} has been created" },
        { "remove_success", "Dummy {0} has been removed" },
        { "remove_fail", "Dummy {0} has not been removed" },
        { "tphere_success", "Dummy {0} teleported to you" },
        { "tphere_fail", "Dummy {0} not teleported to you" },
        { "button_success", "Dummy {0} clicked button {1}" },
        { "execute_success", "Dummy {0} successfully executed command: {1}" },
        { "execute_fail", "Dummy {0} failed to execute command: {1}" },
        { "face_success", "Dummy {0} changed face to {1}" },
        { "gesture_success", "Dummy {0} used gesture {1}" },
        { "inputfield_success", "Dummy {0} entered '{2}' into input field {1}" },
        { "stance_success", "Dummy {0} changed stance to {1}" },
        { "events_dead", "Dummy {0} died. Reason: {1}, killer = {2}. Respawning..." },
        { "events_revived", "Dummy {0} has been revived" },
        { "events_damaged", "Dummy {0} has been damaged by {1}" },
        { "events_chatted", "Dummy {0} got message: {1}" },
        { "contains", "Dummy with id {0} already created" },
        { "overflow", "Can't create a dummy. Max dummies reached: {0}/{1}" }
    };

    private IDummyProvider GetProvider()
    {
        return ProviderService;
    }

    private void OnServerSendingMessage(ref string text, ref Color color, SteamPlayer fromPlayer, SteamPlayer toPlayer,
        EChatMode mode, ref string iconUrl, ref bool useRichTextFormatting)
    {
        if (toPlayer == null || !Configuration.Instance.logs.enableChatReceiveLog)
        {
            return;
        }

        DummyUser dummy = ProviderService.FindDummyUser(toPlayer.playerID.steamID);
        if (dummy == null)
        {
            return;
        }

        foreach (CSteamID owner in dummy.Owners)
        {
            SteamPlayer ownerPlayer = PlayerTool.getSteamPlayer(owner);
            if (ownerPlayer == null)
            {
                continue;
            }

            ChatManager.serverSendMessage(
                Translate("events_chatted", dummy.Id, text),
                Color.green,
                toPlayer: ownerPlayer,
                mode: EChatMode.SAY,
                iconURL: iconUrl,
                useRichTextFormatting: useRichTextFormatting);
        }
    }

    private void OnPlayerDamaged(UnturnedPlayer player, ref EDeathCause cause, ref ELimb limb,
        ref UnturnedPlayer killer, ref Vector3 direction, ref float damage, ref float times, ref bool canDamage)
    {
        if (player == null)
        {
            return;
        }

        DummyUser dummy = ProviderService.FindDummyUser(player.CSteamID);
        if (dummy == null)
        {
            return;
        }

        canDamage = Configuration.Instance.events.allowDamage;

        if (!Configuration.Instance.logs.enableDamageLog || killer == null || killer.CSteamID == Provider.server)
        {
            return;
        }

        UnturnedChat.Say(killer, Translate("events_damaged", dummy.Id, damage.ToString("0.##")), Color.yellow);
    }

    private void OnPlayerDeath(UnturnedPlayer player, EDeathCause cause, ELimb limb, CSteamID instigator)
    {
        if (player == null)
        {
            return;
        }

        DummyUser dummy = ProviderService.FindDummyUser(player.CSteamID);
        if (dummy == null)
        {
            return;
        }

        if (Configuration.Instance.logs.enableDeathLog)
        {
            foreach (CSteamID owner in dummy.Owners)
            {
                UnturnedPlayer ownerPlayer = UnturnedPlayer.FromCSteamID(owner);
                if (ownerPlayer == null)
                {
                    continue;
                }

                UnturnedChat.Say(ownerPlayer,
                    Translate("events_dead", dummy.Id, cause.ToString().ToLowerInvariant(), instigator), Color.red);
            }
        }

        AsyncHelper.Run(() => ReviveDummyAsync(dummy));
    }

    private async Task ReviveDummyAsync(Users.DummyUser dummy)
    {
        await Task.Delay(1500);

        await MainThreadHelper.RunOnMainThreadAsync(() =>
        {
            Player player = dummy.Player.Player;
            if (player == null || !player.life.isDead)
            {
                return;
            }

            PlayerLife life = player.life;
            Transform transform = life.transform;
            life.sendRevive();

            SendRevive.InvokeAndLoopback(
                life.GetNetId(),
                ENetReliability.Reliable,
                Provider.GatherRemoteClientConnections(),
                transform.position,
                MeasurementTool.angleToByte(transform.rotation.eulerAngles.y));

            if (Configuration.Instance.logs.enableDeathLog)
            {
                foreach (CSteamID owner in dummy.Owners)
                {
                    UnturnedPlayer ownerPlayer = UnturnedPlayer.FromCSteamID(owner);
                    if (ownerPlayer == null)
                    {
                        continue;
                    }

                    UnturnedChat.Say(ownerPlayer, Translate("events_revived", dummy.Id), Color.green);
                }
            }
        });
    }
}

