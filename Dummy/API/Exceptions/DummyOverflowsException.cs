using System;

namespace Dummy.API.Exceptions;

[Serializable]
public class DummyOverflowsException : Exception
{
    public byte DummiesCount { get; }
    public byte MaxDummies { get; }

    public DummyOverflowsException(byte dummiesCount, byte maxDummies)
        : base($"Can't create a dummy. Max dummies reach limit: {dummiesCount}/{maxDummies}")
    {
        DummiesCount = dummiesCount;
        MaxDummies = maxDummies;
    }
}
