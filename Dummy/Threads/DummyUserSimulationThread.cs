using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dummy.Actions.Interaction;
using Dummy.Helpers;
using Dummy.Internals;
using Dummy.Users;
using SDG.NetPak;
using SDG.Unturned;
using UnityEngine;

namespace Dummy.Threads;

public partial class DummyUserSimulationThread : IAsyncDisposable
{
    private const float Swim = 3f;
    private const float JumpVelocity = 7f;
    private const float MinAngleSit = 60f;
    private const float MaxAngleSit = 120f;
    private const float MinAngleClimb = 45f;
    private const float MaxAngleClimb = 100f;
    private const float MinAngleSwim = 45f;
    private const float MaxAngleSwim = 135f;
    private const float MinAngleStand = 0f;
    private const float MaxAngleStand = 180f;
    private const float MinAngleCrouch = 20f;
    private const float MaxAngleCrouch = 160f;
    private const float MinAngleProne = 60f;
    private const float MaxAngleProne = 120f;

    private readonly bool[] m_Keys;
    private readonly DummyUser m_PlayerDummy;

    private PlayerInputPacket m_Packet;
    private uint m_Count;
    private uint m_Buffer;
    private uint m_Consumed;
    private uint m_Simulation;
    private float m_Yaw;
    private float m_Pitch;
    private float m_TimeLerp;
    private bool m_IsInitialized;
    private Queue<PlayerInputPacket> m_ServerPackets;

    private Player Player => m_PlayerDummy.Player.Player;

    public bool Enabled { get; set; }

    public Vector3 Move { get; set; }

    public bool Jump
    {
        get => m_Keys[0];
        set => m_Keys[0] = value;
    }

    public MouseState MouseState
    {
        get
        {
            int left = m_Keys[1] ? 1 : 0;
            int right = m_Keys[2] ? 2 : 0;
            return (MouseState)(left + right);
        }
        set
        {
            if (value is > MouseState.LeftRight or < MouseState.None)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            m_Keys[1] = (value & MouseState.Left) != 0;
            m_Keys[2] = (value & MouseState.Right) != 0;
        }
    }

    public bool Crouch
    {
        get => m_Keys[3];
        set => m_Keys[3] = value;
    }

    public bool Prone
    {
        get => m_Keys[4];
        set => m_Keys[4] = value;
    }

    public bool Sprint
    {
        get => m_Keys[5];
        set => m_Keys[5] = value;
    }

    public bool LeanLeft
    {
        get => m_Keys[6];
        set => m_Keys[6] = value;
    }

    public bool LeanRight
    {
        get => m_Keys[7];
        set => m_Keys[7] = value;
    }

    public bool PluginKey1
    {
        get => m_Keys[10];
        set => m_Keys[10] = value;
    }

    public bool PluginKey2
    {
        get => m_Keys[11];
        set => m_Keys[11] = value;
    }

    public bool PluginKey3
    {
        get => m_Keys[12];
        set => m_Keys[12] = value;
    }

    public bool PluginKey4
    {
        get => m_Keys[13];
        set => m_Keys[13] = value;
    }

    public bool PluginKey5
    {
        get => m_Keys[14];
        set => m_Keys[14] = value;
    }

    public DummyUserSimulationThread(DummyUser playerDummy)
    {
        m_PlayerDummy = playerDummy;

        m_Count = 0;
        m_Buffer = 0;
        m_Consumed = 0;
        m_Pitch = 90f;
        Move = Vector3.zero;
        m_Packet = new PlayerInputPacket();

        int countKeys = 10 + ControlsSettings.NUM_PLUGIN_KEYS;
        m_Keys = new bool[countKeys];

        Player.onPlayerTeleported += OnPlayerTeleported;
    }

    private void OnPlayerTeleported(Player player, Vector3 point)
    {
        m_OldPosition = point;
    }

    public void SetRotation(float yaw, float pitch, float time)
    {
        if (!yaw.IsFinite())
        {
            yaw = 0f;
        }

        if (!pitch.IsFinite())
        {
            pitch = 0f;
        }

        if (!time.IsFinite() || time <= 0f)
        {
            time = 1f;
        }

        m_Yaw = yaw;
        m_Pitch = pitch;
        m_TimeLerp = time;

        ClampPitch();
        ClampYaw();
    }

    public async Task StartAsync()
    {
        await Task.Delay(20);

        while (Enabled)
        {
            try
            {
                bool shouldSimulate = false;

                await MainThreadHelper.RunOnMainThreadAsync(() =>
                {
                    if (!EnsureInitialized())
                    {
                        Enabled = false;
                        return;
                    }

                    shouldSimulate = !Player.life.isDead && m_Count % PlayerInput.SAMPLES == 0;
                });

                if (!Enabled)
                {
                    return;
                }

                if (shouldSimulate)
                {
                    await m_PlayerDummy.Actions.ExecuteActions();

                    await MainThreadHelper.RunOnMainThreadAsync(() =>
                    {
                        if (!Enabled || Player == null || Player.life.isDead)
                        {
                            return;
                        }

                        SimulateAsClient();
                        SimulateEquipment();
                    });
                }

                await MainThreadHelper.RunOnMainThreadAsync(() =>
                {
                    if (!Enabled || !m_IsInitialized || Player == null)
                    {
                        return;
                    }

                    if (m_Consumed < m_Buffer)
                    {
                        m_Consumed++;
                    }

                    if (m_Consumed == m_Buffer)
                    {
                        ushort compressedKeys = 0;
                        ushort[] flags = UnturnedInternals.GetInputFlags(Player.input);
                        for (int b = 0; b < m_Keys.Length && b < flags.Length; b++)
                        {
                            if (m_Keys[b])
                            {
                                compressedKeys |= flags[b];
                            }
                        }

                        m_Packet.keys = compressedKeys;

                        NetPakWriter netWriter = UnturnedInternals.GetInvokableWriter();
                        NetPakReader netReader = UnturnedInternals.GetInvokableReader();
                        if (netWriter != null && netReader != null)
                        {
                            netWriter.Reset();
                            m_Packet.write(netWriter);
                            netWriter.Flush();

                            netReader.SetBufferSegment(netWriter.buffer, netWriter.writeByteIndex);
                            netReader.Reset();

                            m_Packet.read(Player.channel, netReader);
                        }

                        m_ServerPackets?.Enqueue(m_Packet);
                    }

                    if (m_Count % 50 == 0)
                    {
                        Player.channel?.owner?.lag(1000f / Provider.debugUPS / 1000f);
                    }

                    m_Count++;
                });
            }
            catch (Exception ex)
            {
                MainThreadLogger.LogException(ex, "Dummy simulation tick failed");
            }

            int tickDelayMs = Math.Max(1, (int)Math.Floor(1000f / Math.Max(1f, Provider.debugUPS)));
            await Task.Delay(tickDelayMs);
        }
    }

    private bool EnsureInitialized()
    {
        if (m_IsInitialized)
        {
            return true;
        }

        if (Player == null || Player.input == null)
        {
            return false;
        }

        Rigidbody rigidbody = Player.transform.GetComponent<Rigidbody>();
        if (rigidbody != null)
        {
            UnityEngine.Object.Destroy(rigidbody);
        }

        if (!UnturnedInternals.TryGetServerSidePackets(Player.input, out Queue<PlayerInputPacket> queue))
        {
            return false;
        }

        m_ServerPackets = queue;
        m_IsInitialized = true;
        return true;
    }

    private void ClampPitch()
    {
        Passenger vehicleSeat = Player.movement.getVehicleSeat();
        float min = 0f;
        float max = 180f;

        if (vehicleSeat != null)
        {
            if (vehicleSeat.turret != null)
            {
                min = vehicleSeat.turret.pitchMin;
                max = vehicleSeat.turret.pitchMax;
            }
            else
            {
                min = MinAngleSit;
                max = MaxAngleSit;
            }
        }
        else
        {
            switch (Player.stance.stance)
            {
                case EPlayerStance.STAND:
                case EPlayerStance.SPRINT:
                    min = MinAngleStand;
                    max = MaxAngleStand;
                    break;
                case EPlayerStance.CLIMB:
                    min = MinAngleClimb;
                    max = MaxAngleClimb;
                    break;
                case EPlayerStance.SWIM:
                    min = MinAngleSwim;
                    max = MaxAngleSwim;
                    break;
                case EPlayerStance.CROUCH:
                    min = MinAngleCrouch;
                    max = MaxAngleCrouch;
                    break;
                case EPlayerStance.PRONE:
                    min = MinAngleProne;
                    max = MaxAngleProne;
                    break;
            }
        }

        m_Pitch = Mathf.Clamp(m_Pitch, min, max);
    }

    private void ClampYaw()
    {
        m_Yaw %= 360f;
        Passenger vehicleSeat = Player.movement.getVehicleSeat();
        if (vehicleSeat == null)
        {
            return;
        }

        float min = -90f;
        float max = 90f;
        if (vehicleSeat.turret != null)
        {
            min = vehicleSeat.turret.yawMin;
            max = vehicleSeat.turret.yawMax;
        }
        else if (Player.stance.stance == EPlayerStance.DRIVING)
        {
            min = -160f;
            max = 160f;
        }

        m_Yaw = Mathf.Clamp(m_Yaw, min, max);
    }

    public ValueTask DisposeAsync()
    {
        Enabled = false;
        Player.onPlayerTeleported -= OnPlayerTeleported;
        return new ValueTask();
    }
}
