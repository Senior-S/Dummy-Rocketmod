using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SDG.NetPak;
using SDG.Unturned;
using UnityEngine;

namespace Dummy.Internals;

internal readonly struct CharacterFrictionData
{
    public CharacterFrictionData(EPhysicsMaterialCharacterFrictionMode mode, float acceleration, float deceleration,
        float maxSpeed)
    {
        Mode = mode;
        AccelerationMultiplier = acceleration;
        DecelerationMultiplier = deceleration;
        MaxSpeedMultiplier = maxSpeed;
    }

    public EPhysicsMaterialCharacterFrictionMode Mode { get; }
    public float AccelerationMultiplier { get; }
    public float DecelerationMultiplier { get; }
    public float MaxSpeedMultiplier { get; }
}

internal static class UnturnedInternals
{
    private static readonly FieldInfo InputServerSidePacketsField = AccessTools.Field(typeof(PlayerInput), "serversidePackets");
    private static readonly FieldInfo InputFlagsField = AccessTools.Field(typeof(PlayerInput), "flags");
    private static readonly FieldInfo InputClientHasPendingResimulationField = AccessTools.Field(typeof(PlayerInput), "clientHasPendingResimulation");
    private static readonly FieldInfo InputClientResimulationPositionField = AccessTools.Field(typeof(PlayerInput), "clientResimulationPosition");
    private static readonly FieldInfo InputClientResimulationVelocityField = AccessTools.Field(typeof(PlayerInput), "clientResimulationVelocity");

    private static readonly MethodInfo MovementCheckGroundMethod = AccessTools.Method(typeof(PlayerMovement), "checkGround");
    private static readonly FieldInfo MovementMaterialNameField = AccessTools.Field(typeof(PlayerMovement), "materialName");

    private static readonly Type PhysicMaterialCustomDataType = AccessTools.TypeByName("SDG.Unturned.PhysicMaterialCustomData");
    private static readonly MethodInfo GetCharacterFrictionPropertiesMethod = AccessTools.Method(PhysicMaterialCustomDataType, "GetCharacterFrictionProperties", new[] { typeof(string) });

    private static readonly Type CharacterFrictionPropertiesType = AccessTools.TypeByName("SDG.Unturned.PhysicsMaterialCharacterFrictionProperties");
    private static readonly FieldInfo CharacterFrictionModeField = AccessTools.Field(CharacterFrictionPropertiesType, "mode");
    private static readonly FieldInfo CharacterFrictionAccelerationField = AccessTools.Field(CharacterFrictionPropertiesType, "accelerationMultiplier");
    private static readonly FieldInfo CharacterFrictionDecelerationField = AccessTools.Field(CharacterFrictionPropertiesType, "decelerationMultiplier");
    private static readonly FieldInfo CharacterFrictionMaxSpeedField = AccessTools.Field(CharacterFrictionPropertiesType, "maxSpeedMultiplier");

    private static readonly Type NetMessagesType = AccessTools.TypeByName("SDG.Unturned.NetMessages");
    private static readonly MethodInfo GetInvokableReaderMethod = AccessTools.Method(NetMessagesType, "GetInvokableReader");
    private static readonly MethodInfo GetInvokableWriterMethod = AccessTools.Method(NetMessagesType, "GetInvokableWriter");

    private static readonly Type ClientInvokeMessageHandlerType = AccessTools.TypeByName("SDG.Unturned.ClientMessageHandler_InvokeMethod");
    private static readonly MethodInfo ClientInvokeReadMessageMethod = AccessTools.Method(ClientInvokeMessageHandlerType, "ReadMessage", new[] { typeof(NetPakReader) });
    private static readonly Type NetReflectionType = AccessTools.TypeByName("SDG.Unturned.NetReflection");
    private static readonly FieldInfo ClientMethodsField = AccessTools.Field(NetReflectionType, "clientMethods");
    private static readonly FieldInfo ClientMethodsLengthField = AccessTools.Field(NetReflectionType, "clientMethodsLength");
    private static readonly FieldInfo ClientMethodsBitCountField = AccessTools.Field(NetReflectionType, "clientMethodsBitCount");
    private static readonly FieldInfo ClientMethodDeclaringTypeField = AccessTools.Field(typeof(ClientMethodInfo), "declaringType");
    private static readonly FieldInfo ClientMethodDebugNameField = AccessTools.Field(typeof(ClientMethodInfo), "debugName");

    public static bool TryGetServerSidePackets(PlayerInput input, out Queue<PlayerInputPacket> packets)
    {
        packets = InputServerSidePacketsField?.GetValue(input) as Queue<PlayerInputPacket>;
        return packets != null;
    }

    public static ushort[] GetInputFlags(PlayerInput input)
    {
        ushort[] flags = InputFlagsField?.GetValue(input) as ushort[];
        if (flags != null)
        {
            return flags;
        }

        int count = input.keys?.Length ?? 0;
        if (count <= 0)
        {
            return Array.Empty<ushort>();
        }

        flags = new ushort[count];
        for (byte b = 0; b < count; b++)
        {
            flags[b] = (ushort)(1 << b);
        }

        return flags;
    }

    public static bool HasPendingResimulation(PlayerInput input)
    {
        return InputClientHasPendingResimulationField != null
            && InputClientHasPendingResimulationField.GetValue(input) is bool pending
            && pending;
    }

    public static void SetPendingResimulation(PlayerInput input, bool value)
    {
        InputClientHasPendingResimulationField?.SetValue(input, value);
    }

    public static Vector3 GetResimulationPosition(PlayerInput input)
    {
        if (InputClientResimulationPositionField?.GetValue(input) is Vector3 position)
        {
            return position;
        }

        return Vector3.zero;
    }

    public static Vector3 GetResimulationVelocity(PlayerInput input)
    {
        if (InputClientResimulationVelocityField?.GetValue(input) is Vector3 velocity)
        {
            return velocity;
        }

        return Vector3.zero;
    }

    public static void CheckGround(PlayerMovement movement, Vector3 position)
    {
        MovementCheckGroundMethod?.Invoke(movement, new object[] { position });
    }

    public static string GetMovementMaterialName(PlayerMovement movement)
    {
        return MovementMaterialNameField?.GetValue(movement) as string;
    }

    public static CharacterFrictionData GetCharacterFrictionProperties(string materialName)
    {
        if (GetCharacterFrictionPropertiesMethod == null)
        {
            return new CharacterFrictionData(EPhysicsMaterialCharacterFrictionMode.ImmediatelyResponsive, 1f, 1f, 1f);
        }

        object rawData = GetCharacterFrictionPropertiesMethod.Invoke(null, new object[] { materialName });
        if (rawData == null)
        {
            return new CharacterFrictionData(EPhysicsMaterialCharacterFrictionMode.ImmediatelyResponsive, 1f, 1f, 1f);
        }

        EPhysicsMaterialCharacterFrictionMode mode = CharacterFrictionModeField?.GetValue(rawData) is EPhysicsMaterialCharacterFrictionMode modeValue
            ? modeValue
            : EPhysicsMaterialCharacterFrictionMode.ImmediatelyResponsive;

        float acceleration = CharacterFrictionAccelerationField?.GetValue(rawData) is float accelerationValue
            ? accelerationValue
            : 1f;

        float deceleration = CharacterFrictionDecelerationField?.GetValue(rawData) is float decelerationValue
            ? decelerationValue
            : 1f;

        float maxSpeed = CharacterFrictionMaxSpeedField?.GetValue(rawData) is float maxSpeedValue
            ? maxSpeedValue
            : 1f;

        return new CharacterFrictionData(mode, acceleration, deceleration, maxSpeed);
    }

    public static NetPakReader GetInvokableReader()
    {
        return GetInvokableReaderMethod?.Invoke(null, null) as NetPakReader;
    }

    public static NetPakWriter GetInvokableWriter()
    {
        return GetInvokableWriterMethod?.Invoke(null, null) as NetPakWriter;
    }

    public static void DispatchInvokeMethod(NetPakReader reader)
    {
        ClientInvokeReadMessageMethod?.Invoke(null, new object[] { reader });
    }

    public static bool ShouldDispatchLoopbackInvoke(NetPakReader reader)
    {
        if (reader == null
            || ClientMethodsField == null
            || ClientMethodsLengthField == null
            || ClientMethodsBitCountField == null)
        {
            return false;
        }

        if (ClientMethodsBitCountField.GetValue(null) is not int bitCount || bitCount <= 0)
        {
            return false;
        }

        if (ClientMethodsLengthField.GetValue(null) is not uint methodsLength || methodsLength == 0)
        {
            return false;
        }

        if (!reader.ReadBits(bitCount, out uint methodIndex))
        {
            return false;
        }

        if (methodIndex >= methodsLength)
        {
            return false;
        }

        if (ClientMethodsField.GetValue(null) is not IList methods || methodIndex >= methods.Count)
        {
            return false;
        }

        object methodInfo = methods[(int)methodIndex];
        if (methodInfo == null)
        {
            return false;
        }

        Type declaringType = ClientMethodDeclaringTypeField?.GetValue(methodInfo) as Type;
        string debugName = ClientMethodDebugNameField?.GetValue(methodInfo) as string;
        if (declaringType != typeof(PlayerInput) || string.IsNullOrEmpty(debugName))
        {
            return false;
        }

        return debugName.IndexOf("ReceiveSimulateMispredictedInputs", StringComparison.Ordinal) >= 0;
    }
}
