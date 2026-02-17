using System;
using System.Reflection;

namespace Dummy.Helpers;

public static class UniTaskBootstrapper
{
    private static bool s_IsInitialized;

    public static void EnsureInitialized()
    {
        if (s_IsInitialized)
        {
            return;
        }

        try
        {
            Type helperType = Type.GetType("Cysharp.Threading.Tasks.PlayerLoopHelper, UniTask");
            if (helperType == null)
            {
                return;
            }

            MethodInfo isInjectedMethod = helperType.GetMethod("IsInjectedUniTaskPlayerLoop",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            MethodInfo initializeMethod = helperType.GetMethod("Initialize",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);

            bool isInjected = false;
            if (isInjectedMethod?.ReturnType == typeof(bool))
            {
                isInjected = (bool)isInjectedMethod.Invoke(null, null);
            }

            if (!isInjected)
            {
                initializeMethod?.Invoke(null, null);
            }

            s_IsInitialized = true;
        }
        catch (Exception ex)
        {
            MainThreadLogger.LogException(ex, "Dummy: failed to initialize UniTask player loop");
        }
    }
}
