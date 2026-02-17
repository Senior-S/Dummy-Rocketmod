using System;
using Dummy.Helpers;
using Dummy.Internals;
using HarmonyLib;
using SDG.NetPak;
using SDG.NetTransport;
using SDG.NetTransport.Loopback;
using SDG.Unturned;

namespace Dummy.Patches;

[HarmonyPatch(typeof(TransportConnection_Loopback), nameof(TransportConnection_Loopback.Send))]
public static class Patch_TransportConnection_Loopback_Send
{
    [HarmonyPrefix]
    public static bool Prefix(TransportConnection_Loopback __instance, byte[] buffer, long size)
    {
        ITransportConnection connection = __instance;
        if (!DummyLoopbackRegistry.ShouldIntercept(connection))
        {
            return true;
        }

        if (DummyLoopbackRegistry.IsDispatching || buffer == null || size <= 0)
        {
            return false;
        }

        try
        {
            int payloadSize = (int)Math.Min(size, buffer.LongLength);
            if (payloadSize <= 0)
            {
                return false;
            }

            NetPakReader reader = UnturnedInternals.GetInvokableReader();
            if (reader == null)
            {
                return false;
            }

            reader.SetBufferSegment(buffer, payloadSize);
            reader.Reset();

            if (!reader.ReadEnum(out EClientMessage clientMessage) || clientMessage != EClientMessage.InvokeMethod)
            {
                return false;
            }

            if (!UnturnedInternals.ShouldDispatchLoopbackInvoke(reader))
            {
                return false;
            }

            reader.SetBufferSegment(buffer, payloadSize);
            reader.Reset();

            if (!reader.ReadEnum(out clientMessage) || clientMessage != EClientMessage.InvokeMethod)
            {
                return false;
            }

            using (DummyLoopbackRegistry.BeginDispatchScope())
            {
                UnturnedInternals.DispatchInvokeMethod(reader);
            }
        }
        catch (Exception ex)
        {
            MainThreadLogger.LogException(ex, "Dummy loopback send patch failed");
        }

        return false;
    }
}
