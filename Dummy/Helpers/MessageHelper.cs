using Rocket.API;
using Rocket.Core.Utils;
using Rocket.Unturned.Chat;
using UnityEngine;

namespace Dummy.Helpers;

public static class MessageHelper
{
    private static readonly Color DefaultColor = new(0.17f, 0.77f, 0.08f);
    private static readonly Color ErrorColor = new(0.97f, 0.14f, 0.01f);

    public static void Say(IRocketPlayer caller, string translationKey, bool error = false, params object[] values)
    {
        DummyPlugin plugin = DummyPlugin.Instance;
        if (plugin == null)
        {
            return;
        }

        string message = plugin.Translate(translationKey, values);
        SayRaw(caller, message, error);
    }

    public static void SayRaw(IRocketPlayer caller, string message, bool error = false)
    {
        TaskDispatcher.QueueOnMainThread(() =>
        {
            UnturnedChat.Say(caller, message, error ? ErrorColor : DefaultColor, true);
        });
    }

    public static void SayRaw(IRocketPlayer caller, string message, Color color)
    {
        TaskDispatcher.QueueOnMainThread(() =>
        {
            UnturnedChat.Say(caller, message, color, true);
        });
    }
}
