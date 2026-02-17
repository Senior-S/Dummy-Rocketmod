using System;
using System.Net;
using Dummy.Internals;
using Dummy.Models;
using SDG.NetPak;
using SDG.NetTransport;
using SDG.Unturned;

namespace Dummy.NetTransports;

public class DummyTransportConnection : ITransportConnection
{
    private readonly string m_Ip;
    private readonly ushort m_Port;
    private readonly IPAddress m_Address;

    public DummyTransportConnection(Configuration configuration)
    {
        Random random = new Random();
        ConfigurationSettings defaults = configuration.@default;

        m_Ip = configuration.connection.randomIp || string.IsNullOrWhiteSpace(defaults.ip)
            ? $"{random.Next(1, 256)}.{random.Next(0, 256)}.{random.Next(0, 256)}.{random.Next(0, 256)}"
            : defaults.ip;

        m_Address = IPAddress.TryParse(m_Ip, out IPAddress parsed) ? parsed : IPAddress.Loopback;

        m_Port = configuration.connection.randomPort
            ? (ushort)random.Next(IPEndPoint.MinPort + 1, IPEndPoint.MaxPort + 1)
            : defaults.port;
    }

    public void CloseConnection()
    {
    }

    public bool Equals(ITransportConnection other)
    {
        return ReferenceEquals(this, other);
    }

    public bool TryGetIPv4Address(out uint address)
    {
        address = Parser.getUInt32FromIP(m_Ip);
        return true;
    }

    public bool TryGetPort(out ushort port)
    {
        port = m_Port;
        return true;
    }

    public IPAddress GetAddress()
    {
        return m_Address;
    }

    public string GetAddressString(bool withPort)
    {
        return m_Ip + (withPort ? ":" + m_Port : string.Empty);
    }

    public void Send(byte[] buffer, long size, ENetReliability sendType)
    {
        NetPakReader reader = UnturnedInternals.GetInvokableReader();
        if (reader == null)
        {
            return;
        }

        reader.SetBufferSegment(buffer, (int)size);
        reader.Reset();

        if (!reader.ReadEnum(out EClientMessage clientMessage) || clientMessage != EClientMessage.InvokeMethod)
        {
            return;
        }

        UnturnedInternals.DispatchInvokeMethod(reader);
    }

    public bool TryGetSteamId(out ulong steamId)
    {
        steamId = 0;
        return false;
    }
}
