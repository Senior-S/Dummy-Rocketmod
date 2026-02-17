using System;

namespace Dummy.API.Exceptions;

[Serializable]
public class DummyContainsException : Exception
{
    public ulong Id { get; }

    public DummyContainsException(ulong id)
        : base($"Dummy with id {id} already created")
    {
        Id = id;
    }
}
