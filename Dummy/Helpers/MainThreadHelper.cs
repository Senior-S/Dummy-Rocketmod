using System;
using System.Threading.Tasks;
using Rocket.Core.Utils;
using SDG.Unturned;

namespace Dummy.Helpers;

public static class MainThreadHelper
{
    public static Task SwitchToMainThreadAsync()
    {
        if (IsOnGameThread())
        {
            return Task.CompletedTask;
        }

        TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskDispatcher.QueueOnMainThread(() => tcs.TrySetResult(true));
        return tcs.Task;
    }

    public static Task RunOnMainThreadAsync(System.Action action)
    {
        if (IsOnGameThread())
        {
            action();
            return Task.CompletedTask;
        }

        TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskDispatcher.QueueOnMainThread(() =>
        {
            try
            {
                action();
                tcs.TrySetResult(true);
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        });
        return tcs.Task;
    }

    private static bool IsOnGameThread()
    {
        try
        {
            ThreadUtil.assertIsGameThread();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
