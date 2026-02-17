using System;
using System.Threading.Tasks;
using Rocket.Core.Utils;

namespace Dummy.Helpers;

public static class AsyncHelper
{
    public static void Run(Func<Task> action)
    {
        UniTaskBootstrapper.EnsureInitialized();

        TaskDispatcher.QueueOnMainThread(async () =>
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                MainThreadLogger.LogException(ex, "Dummy async task failed");
            }
        });
    }
}
