using System;
using Rocket.Core.Logging;
using Rocket.Core.Utils;

namespace Dummy.Helpers;

public static class MainThreadLogger
{
    public static void Log(string message)
    {
        TaskDispatcher.QueueOnMainThread(() => Logger.Log(message));
    }

    public static void LogException(Exception exception, string message)
    {
        TaskDispatcher.QueueOnMainThread(() => Logger.LogException(exception, message));
    }
}
