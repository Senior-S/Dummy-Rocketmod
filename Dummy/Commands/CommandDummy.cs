using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Dummy.Actions;
using Dummy.Actions.Interaction;
using Dummy.Actions.Interaction.Actions;
using Dummy.Actions.Interaction.Actions.UI;
using Dummy.Actions.Interaction.Actions.Vehicle;
using Dummy.Actions.Movement.Actions;
using Dummy.Extensions;
using Dummy.Helpers;
using Dummy.Models;
using Dummy.Users;
using Rocket.API;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace Dummy.Commands;

public class CommandDummy : IRocketCommand
{
    public AllowedCaller AllowedCaller => AllowedCaller.Both;

    public string Name => "dummy";

    public string Help => "Manage and control dummy players";

    public string Syntax =>
        "<copy|create|spawn|remove|clear|tphere|button|execute|face|gesture|inputfield|jump|look|mouse|move|ride|stance>";

    public List<string> Aliases => new();

    public List<string> Permissions => new() { "dummy" };

    public void Execute(IRocketPlayer caller, string[] command)
    {
        AsyncHelper.Run(() => ExecuteAsync(caller, command));
    }

    private async Task ExecuteAsync(IRocketPlayer caller, string[] command)
    {
        DummyPlugin plugin = DummyPlugin.Instance;
        if (plugin == null || plugin.ProviderService == null)
        {
            MessageHelper.Say(caller, "remove_fail", true, "plugin");
            return;
        }

        if (command.Length == 0)
        {
            MessageHelper.Say(caller, "dummy_not_found", true, "usage: /dummy " + Syntax);
            return;
        }

        try
        {
            switch (command[0].ToLowerInvariant())
            {
                case "create":
                    await HandleCreateAsync(caller, plugin, command);
                    return;
                case "copy":
                    await HandleCopyAsync(caller, plugin, command);
                    return;
                case "spawn":
                    await HandleSpawnAsync(caller, plugin, command);
                    return;
                case "remove":
                case "kick":
                case "delete":
                    await HandleRemoveAsync(caller, plugin, command);
                    return;
                case "clear":
                    await plugin.ProviderService.ClearDummiesAsync();
                    MessageHelper.Say(caller, "clear_success");
                    return;
                case "tphere":
                    await HandleTphereAsync(caller, plugin, command);
                    return;
                case "button":
                    await HandleButtonAsync(caller, plugin, command);
                    return;
                case "execute":
                    await HandleExecuteAsync(caller, plugin, command);
                    return;
                case "face":
                    await HandleFaceAsync(caller, plugin, command);
                    return;
                case "gesture":
                    await HandleGestureAsync(caller, plugin, command);
                    return;
                case "inputfield":
                case "if":
                    await HandleInputFieldAsync(caller, plugin, command);
                    return;
                case "jump":
                    await HandleJumpAsync(caller, plugin, command);
                    return;
                case "look":
                    await HandleLookAsync(caller, plugin, command);
                    return;
                case "mouse":
                    await HandleMouseAsync(caller, plugin, command);
                    return;
                case "move":
                    await HandleMoveAsync(caller, plugin, command);
                    return;
                case "ride":
                    await HandleRideAsync(caller, plugin, command);
                    return;
                case "stance":
                    await HandleStanceAsync(caller, plugin, command);
                    return;
                default:
                    MessageHelper.Say(caller, "dummy_not_found", true, command[0]);
                    return;
            }
        }
        catch (Exception ex)
        {
            MainThreadLogger.LogException(ex, "Dummy command failed");
            MessageHelper.SayRaw(caller, $"{ex.GetType().Name}: {ex.Message}", Color.red);
        }
    }

    private static async Task HandleCreateAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (!TryGetPlayer(caller, out UnturnedPlayer user))
        {
            return;
        }

        ConfigurationSettings settings = BuildSettingsWithOptionalName(plugin.Configuration.Instance?.@default, command);
        DummyUser dummy = await plugin.ProviderService.AddDummyByParameters(null, new HashSet<CSteamID> { user.CSteamID }, settings);
        await dummy.TeleportToPlayerAsync(user);

        MessageHelper.Say(caller, "create_success", false, dummy.Id);
    }

    private static async Task HandleCopyAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (!TryGetPlayer(caller, out UnturnedPlayer user))
        {
            return;
        }

        ConfigurationSettings settings = BuildSettingsWithOptionalName(plugin.Configuration.Instance?.@default, command);
        DummyUser dummy = await plugin.ProviderService.AddDummyAsync(null, new HashSet<CSteamID> { user.CSteamID }, user, settings);
        await dummy.TeleportToPlayerAsync(user);

        MessageHelper.Say(caller, "copy_success", false, dummy.Id);
    }

    private static async Task HandleSpawnAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        ConfigurationSettings settings = BuildSettingsWithOptionalName(plugin.Configuration.Instance?.@default, command);
        await plugin.ProviderService.AddDummyByParameters(null, new HashSet<CSteamID>(), settings);
        MessageHelper.SayRaw(caller, "Dummy spawned.", Color.green);
    }

    private static async Task HandleRemoveAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length < 2 || !ulong.TryParse(command[1], out ulong id))
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy remove <id>", Color.red);
            return;
        }

        if (await plugin.ProviderService.RemoveDummyAsync((CSteamID)id))
        {
            MessageHelper.Say(caller, "remove_success", false, id);
            return;
        }

        MessageHelper.Say(caller, "remove_fail", true, id);
    }

    private static async Task HandleTphereAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (!TryGetPlayer(caller, out UnturnedPlayer user))
        {
            return;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return;
        }

        foreach (DummyUser dummy in targets)
        {
            bool ok = await dummy.TeleportToPlayerAsync(user);
            MessageHelper.Say(caller, ok ? "tphere_success" : "tphere_fail", !ok, dummy.Id);
        }
    }

    private static Task HandleButtonAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length != 3)
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy button <id|all> <buttonName>", Color.red);
            return Task.CompletedTask;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        string buttonName = command[2];
        foreach (DummyUser dummy in targets)
        {
            dummy.Actions.Actions.Enqueue(new ClickButtonAction(buttonName));
            MessageHelper.Say(caller, "button_success", false, dummy.Id, buttonName);
        }

        return Task.CompletedTask;
    }

    private static async Task HandleExecuteAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length < 3)
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy execute <id|all> <command>", Color.red);
            return;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return;
        }

        string[] cmdArgs = command.Skip(2).ToArray();
        string commandText = string.Join(" ", cmdArgs);

        foreach (DummyUser dummy in targets)
        {
            TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();
            dummy.Actions.Actions.Enqueue(new ExecuteCommandAction(cmdArgs, success => tcs.TrySetResult(success)));

            Task completed = await Task.WhenAny(tcs.Task, Task.Delay(3000));
            bool success = completed == tcs.Task && tcs.Task.Result;

            MessageHelper.Say(caller, success ? "execute_success" : "execute_fail", !success, dummy.Id, commandText);
        }
    }

    private static Task HandleFaceAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length != 3 || !byte.TryParse(command[2], out byte faceId))
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy face <id|all> <face>", Color.red);
            return Task.CompletedTask;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        foreach (DummyUser dummy in targets)
        {
            dummy.Actions.Actions.Enqueue(new FaceAction(faceId));
            MessageHelper.Say(caller, "face_success", false, dummy.Id, faceId);
        }

        return Task.CompletedTask;
    }

    private static Task HandleGestureAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length != 3)
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy gesture <id|all> <gesture>", Color.red);
            return Task.CompletedTask;
        }

        if (!Enum.TryParse<EPlayerGesture>(command[2], true, out EPlayerGesture gesture))
        {
            MessageHelper.SayRaw(caller,
                $"Unknown gesture. Options: {string.Join(", ", Enum.GetNames(typeof(EPlayerGesture)))}", Color.red);
            return Task.CompletedTask;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        foreach (DummyUser dummy in targets)
        {
            dummy.Actions.Actions.Enqueue(new GestureAction(gesture));
            MessageHelper.Say(caller, "gesture_success", false, dummy.Id, gesture);
        }

        return Task.CompletedTask;
    }

    private static Task HandleInputFieldAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length < 4)
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy inputfield <id|all> <inputFieldName> <text>", Color.red);
            return Task.CompletedTask;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        string inputFieldName = command[2];
        string text = string.Join(" ", command.Skip(3));

        foreach (DummyUser dummy in targets)
        {
            dummy.Actions.Actions.Enqueue(new InputTextAction(inputFieldName, text));
            MessageHelper.Say(caller, "inputfield_success", false, dummy.Id, inputFieldName, text);
        }

        return Task.CompletedTask;
    }

    private static Task HandleJumpAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        foreach (DummyUser dummy in targets)
        {
            dummy.Jump();
        }

        return Task.CompletedTask;
    }

    private static Task HandleLookAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length != 4
            || !float.TryParse(command[2], out float yaw)
            || !float.TryParse(command[3], out float pitch))
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy look <id|all> <yaw> <pitch>", Color.red);
            return Task.CompletedTask;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        foreach (DummyUser dummy in targets)
        {
            dummy.Actions.Actions.Enqueue(new RotateAction(yaw, pitch));
        }

        return Task.CompletedTask;
    }

    private static Task HandleMouseAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length != 3)
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy mouse <id|all> <mouseState>", Color.red);
            return Task.CompletedTask;
        }

        if (!Enum.TryParse<MouseState>(command[2], true, out MouseState state))
        {
            MessageHelper.SayRaw(caller,
                $"Unknown mouse state. Options: {string.Join(", ", Enum.GetNames(typeof(MouseState)))}", Color.red);
            return Task.CompletedTask;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        foreach (DummyUser dummy in targets)
        {
            dummy.Punch(state);
        }

        return Task.CompletedTask;
    }

    private static Task HandleMoveAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length != 3 && command.Length != 4)
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy move <id|all> <direction|x y>", Color.red);
            return Task.CompletedTask;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        StrafeAction action;
        if (command.Length == 3)
        {
            if (!Enum.TryParse<StrafeDirection>(command[2], true, out StrafeDirection direction))
            {
                MessageHelper.SayRaw(caller,
                    $"Unknown direction. Options: {string.Join(", ", Enum.GetNames(typeof(StrafeDirection)))}",
                    Color.red);
                return Task.CompletedTask;
            }

            action = new StrafeAction(direction);
        }
        else
        {
            if (!int.TryParse(command[2], out int x) || !int.TryParse(command[3], out int z))
            {
                MessageHelper.SayRaw(caller, "Usage: /dummy move <id|all> <direction|x y>", Color.red);
                return Task.CompletedTask;
            }

            action = new StrafeAction(Mathf.Clamp(x, -1, 1), Mathf.Clamp(z, -1, 1));
        }

        foreach (DummyUser dummy in targets)
        {
            dummy.Actions.Actions.Enqueue(action);
        }

        return Task.CompletedTask;
    }

    private static Task HandleRideAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length < 2)
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy ride <id|all> [--exit]", Color.red);
            return Task.CompletedTask;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        bool isExit = command.Length >= 3 && command[2].Equals("--exit", StringComparison.OrdinalIgnoreCase);
        if (isExit)
        {
            foreach (DummyUser dummy in targets)
            {
                dummy.Actions.Actions.Enqueue(new ExitVehicleAction());
            }

            return Task.CompletedTask;
        }

        InteractableVehicle vehicle = null;
        if (caller is UnturnedPlayer player)
        {
            vehicle = player.Player.movement.getVehicle();
            if (vehicle == null)
            {
                Transform aim = player.Player.look.aim;
                Physics.Raycast(new Ray(aim.position, aim.forward), out RaycastHit hit, 8f, RayMasks.VEHICLE);
                if (hit.transform != null)
                {
                    vehicle = DamageTool.getVehicle(hit.transform);
                }
            }
        }

        if (vehicle == null)
        {
            MessageHelper.SayRaw(caller, "You are not in a vehicle and not looking at one.", Color.red);
            return Task.CompletedTask;
        }

        foreach (DummyUser dummy in targets)
        {
            dummy.Actions.Actions.Enqueue(new EnterVehicleAction(vehicle));
        }

        return Task.CompletedTask;
    }

    private static Task HandleStanceAsync(IRocketPlayer caller, DummyPlugin plugin, string[] command)
    {
        if (command.Length != 3)
        {
            MessageHelper.SayRaw(caller, "Usage: /dummy stance <id|all> <stance>", Color.red);
            return Task.CompletedTask;
        }

        if (!Enum.TryParse<EPlayerStance>(command[2], true, out EPlayerStance stance))
        {
            MessageHelper.SayRaw(caller,
                $"Unknown stance. Options: {string.Join(", ", Enum.GetNames(typeof(EPlayerStance)))}", Color.red);
            return Task.CompletedTask;
        }

        if (!TryGetTargets(caller, plugin, command, 1, out List<DummyUser> targets))
        {
            return Task.CompletedTask;
        }

        foreach (DummyUser dummy in targets)
        {
            dummy.Actions.Actions.Enqueue(new StanceAction(stance));
            MessageHelper.Say(caller, "stance_success", false, dummy.Id, stance);
        }

        return Task.CompletedTask;
    }

    private static bool TryGetTargets(IRocketPlayer caller, DummyPlugin plugin, string[] command, int index,
        out List<DummyUser> targets)
    {
        targets = new List<DummyUser>();
        if (command.Length <= index)
        {
            MessageHelper.SayRaw(caller, "Missing dummy id.", Color.red);
            return false;
        }

        string token = command[index];
        if (token.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            targets = plugin.ProviderService.Dummies.ToList();
            return true;
        }

        if (!ulong.TryParse(token, out ulong id))
        {
            MessageHelper.SayRaw(caller, "Invalid dummy id.", Color.red);
            return false;
        }

        DummyUser dummy = plugin.ProviderService.FindDummyUser((CSteamID)id);
        if (dummy == null)
        {
            MessageHelper.Say(caller, "dummy_not_found", true, id);
            return false;
        }

        targets.Add(dummy);
        return true;
    }

    private static bool TryGetPlayer(IRocketPlayer caller, out UnturnedPlayer player)
    {
        if (caller is UnturnedPlayer unturnedPlayer)
        {
            player = unturnedPlayer;
            return true;
        }

        player = null;
        return false;
    }

    private static ConfigurationSettings BuildSettingsWithOptionalName(ConfigurationSettings? defaults, string[] command)
    {
        string name = GetArgument(command, "--name", "-n");
        return DummySettingsFactory.CreateWithOptionalName(defaults, name);
    }

    private static string? GetArgument(string[] command, string longName, string shortName)
    {
        for (int i = 1; i < command.Length - 1; i++)
        {
            if (command[i].Equals(longName, StringComparison.OrdinalIgnoreCase)
                || command[i].Equals(shortName, StringComparison.OrdinalIgnoreCase))
            {
                return command[i + 1];
            }
        }

        return null;
    }

}

