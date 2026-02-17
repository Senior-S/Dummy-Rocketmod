using System;
using System.Collections.Generic;
using SDG.NetTransport;

namespace Dummy.Helpers;

public static class DummyLoopbackRegistry
{
    [ThreadStatic]
    private static int s_AcceptScopeDepth;
    [ThreadStatic]
    private static int s_DispatchScopeDepth;

    private static readonly object s_Sync = new();
    private static readonly HashSet<int> s_ConnectionHashes = new();

    public static IDisposable BeginAcceptScope()
    {
        s_AcceptScopeDepth++;
        return new AcceptScope();
    }

    public static bool IsAcceptingDummy => s_AcceptScopeDepth > 0;
    public static bool IsDispatching => s_DispatchScopeDepth > 0;

    public static void Register(ITransportConnection connection)
    {
        if (connection == null)
        {
            return;
        }

        lock (s_Sync)
        {
            s_ConnectionHashes.Add(connection.GetHashCode());
        }
    }

    public static void Unregister(ITransportConnection connection)
    {
        if (connection == null)
        {
            return;
        }

        lock (s_Sync)
        {
            s_ConnectionHashes.Remove(connection.GetHashCode());
        }
    }

    public static bool ShouldIntercept(ITransportConnection connection)
    {
        if (IsAcceptingDummy)
        {
            return true;
        }

        if (connection == null)
        {
            return false;
        }

        lock (s_Sync)
        {
            return s_ConnectionHashes.Contains(connection.GetHashCode());
        }
    }

    public static IDisposable BeginDispatchScope()
    {
        s_DispatchScopeDepth++;
        return new DispatchScope();
    }

    private sealed class AcceptScope : IDisposable
    {
        private bool m_Disposed;

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            if (s_AcceptScopeDepth > 0)
            {
                s_AcceptScopeDepth--;
            }
        }
    }

    private sealed class DispatchScope : IDisposable
    {
        private bool m_Disposed;

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            if (s_DispatchScopeDepth > 0)
            {
                s_DispatchScopeDepth--;
            }
        }
    }
}
