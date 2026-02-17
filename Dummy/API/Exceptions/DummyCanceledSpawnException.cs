using System;

namespace Dummy.API.Exceptions;

[Serializable]
public class DummyCanceledSpawnException : Exception
{
    public DummyCanceledSpawnException(string message) : base(message)
    {
    }
}
