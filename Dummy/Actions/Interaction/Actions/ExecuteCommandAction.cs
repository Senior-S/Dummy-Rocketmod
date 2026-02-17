using System;
using System.Threading.Tasks;
using Dummy.API;
using Dummy.Players;
using Dummy.Users;
using Rocket.Core;
using Rocket.Core.Utils;

namespace Dummy.Actions.Interaction.Actions;

public class ExecuteCommandAction : IAction
{
    private readonly string[] m_Arguments;
    private readonly Action<bool>? m_CommandExecutedHandler;

    public ExecuteCommandAction(string[] args, Action<bool>? commandExecutedHandler)
    {
        m_Arguments = args;
        m_CommandExecutedHandler = commandExecutedHandler;
    }

    public Task Do(DummyUser dummy)
    {
        TaskDispatcher.QueueOnMainThread(() =>
        {
            DummyPlugin plugin = DummyPlugin.Instance;
            bool canExecuteAny = plugin?.Configuration.Instance.options.canExecuteCommands == true;
            DummyCommandActor actor = new DummyCommandActor(dummy.SteamID, dummy.Id, canExecuteAny || dummy.SteamPlayer.isAdmin);
            string commandLine = string.Join(" ", m_Arguments);

            bool executed = R.Commands.Execute(actor, commandLine);
            m_CommandExecutedHandler?.Invoke(executed);
        });

        return Task.CompletedTask;
    }
}
