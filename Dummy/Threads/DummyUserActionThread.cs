using System.Threading.Tasks;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Dummy.API;
using Dummy.Helpers;
using Dummy.Users;

namespace Dummy.Threads;

public class DummyUserActionThread : IAsyncDisposable
{
    public DummyUserActionThread(DummyUser dummy)
    {
        Actions = new ConcurrentQueue<IAction>();
        ContinuousActions = new List<IAction>();
        m_Dummy = dummy;
    }

    public ConcurrentQueue<IAction> Actions { get; }

    public List<IAction> ContinuousActions { get; }

    private readonly DummyUser m_Dummy;

    public bool Enabled { get; set; }

    internal async UniTask ExecuteActions()
    {
        if (!Enabled)
        {
            return;
        }

        try
        {
            foreach (IAction action in ContinuousActions)
            {
                if (action == null)
                {
                    continue;
                }

                await action.Do(m_Dummy);
            }

            if (Actions.TryDequeue(out IAction queued) && queued != null)
            {
                await queued.Do(m_Dummy);
            }
        }
        catch (Exception ex)
        {
            MainThreadLogger.LogException(ex, "Exception in Dummy action thread");
        }
    }

    public ValueTask DisposeAsync()
    {
        Enabled = false;
        return new ValueTask();
    }
}
