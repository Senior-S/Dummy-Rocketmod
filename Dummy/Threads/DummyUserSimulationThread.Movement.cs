using Dummy.Internals;
using SDG.Framework.Water;
using SDG.Unturned;
using UnityEngine;

namespace Dummy.Threads;

public partial class DummyUserSimulationThread
{
    private Vector3 m_Velocity;
    private Vector3 m_OldPosition;

    private float Fall => m_Velocity.y;

    private void SimulateAsClient()
    {
        PlayerMovement movement = Player.movement;
        Transform transform = Player.transform;
        Vector3 normalizedMove = Move.normalized;
        float speed = movement.speed;
        float deltaTime = PlayerInput.RATE;
        EPlayerStance stance = Player.stance.stance;
        CharacterController controller = movement.controller;
        Transform aim = Player.look.aim;

        if (UnturnedInternals.HasPendingResimulation(Player.input))
        {
            UnturnedInternals.SetPendingResimulation(Player.input, false);

            controller.enabled = false;
            transform.position = UnturnedInternals.GetResimulationPosition(Player.input);
            controller.enabled = true;

            m_Velocity = UnturnedInternals.GetResimulationVelocity(Player.input);

            m_OldPosition = transform.position;
            goto ForceCreatePacket;
        }

        m_OldPosition = transform.position;

        switch (stance)
        {
            case EPlayerStance.SITTING:
                break;

            case EPlayerStance.CLIMB:
                m_Velocity = new Vector3(0f, Move.z * speed * 0.5f, 0f);
                controller.CheckedMove(m_Velocity * deltaTime);
                break;

            case EPlayerStance.SWIM:
                if (Player.stance.isSubmerged || (Player.look.pitch > 110f && Move.z > 0.1f))
                {
                    m_Velocity = aim.rotation * normalizedMove * speed * 1.5f;

                    if (Jump)
                    {
                        m_Velocity.y = Swim * movement.pluginJumpMultiplier;
                    }

                    controller.CheckedMove(m_Velocity * deltaTime);
                    break;
                }

                WaterUtility.getUnderwaterInfo(transform.position, out _, out float surfaceElevation);
                m_Velocity = transform.rotation * normalizedMove * speed * 1.5f;
                m_Velocity.y = (surfaceElevation - 1.275f - transform.position.y) / 8f;
                controller.CheckedMove(m_Velocity * deltaTime);
                break;

            default:
                bool isMovementBlocked = false;
                bool shouldUpdateVelocity = false;

                UnturnedInternals.CheckGround(movement, transform.position);

                if (movement.isGrounded && movement.ground.normal.y > 0f)
                {
                    float slopeAngle = Vector3.Angle(Vector3.up, movement.ground.normal);
                    float maxWalkableSlope = 59f;
                    if (Level.info?.configData?.Max_Walkable_Slope > -0.5f)
                    {
                        maxWalkableSlope = Level.info.configData.Max_Walkable_Slope;
                    }

                    if (slopeAngle > maxWalkableSlope)
                    {
                        isMovementBlocked = true;
                        Vector3 push = Vector3.Cross(Vector3.Cross(Vector3.up, movement.ground.normal), movement.ground.normal);
                        m_Velocity += push * 16f * deltaTime;
                        shouldUpdateVelocity = true;
                    }
                }

                if (!isMovementBlocked)
                {
                    Vector3 moveVector = transform.rotation * (normalizedMove * speed);

                    if (movement.isGrounded)
                    {
                        CharacterFrictionData friction = UnturnedInternals.GetCharacterFrictionProperties(
                            UnturnedInternals.GetMovementMaterialName(movement));

                        if (friction.Mode == EPhysicsMaterialCharacterFrictionMode.ImmediatelyResponsive)
                        {
                            moveVector = Vector3.Cross(Vector3.Cross(Vector3.up, moveVector), movement.ground.normal);
                            moveVector.y = Mathf.Min(moveVector.y, 0f);
                            m_Velocity = moveVector;
                        }
                        else
                        {
                            Vector3 planarVelocity = Vector3.ProjectOnPlane(m_Velocity, movement.ground.normal);
                            float planarMagnitude = planarVelocity.magnitude;

                            Vector3 targetPlanar = Vector3.Cross(Vector3.Cross(Vector3.up, moveVector), movement.ground.normal);
                            targetPlanar *= friction.MaxSpeedMultiplier;

                            float targetMagnitude = targetPlanar.magnitude;
                            float maxMagnitude;
                            if (planarMagnitude > targetMagnitude)
                            {
                                float decel = -2f * friction.DecelerationMultiplier;
                                maxMagnitude = Mathf.Max(targetMagnitude, planarMagnitude + decel * deltaTime);
                            }
                            else
                            {
                                maxMagnitude = targetMagnitude;
                            }

                            Vector3 accelVector = targetPlanar * friction.AccelerationMultiplier;
                            Vector3 nextPlanar = planarVelocity + accelVector * deltaTime;
                            m_Velocity = nextPlanar.ClampMagnitude(maxMagnitude);
                            shouldUpdateVelocity = true;
                        }
                    }
                    else
                    {
                        m_Velocity.y += Physics.gravity.y * ((Fall <= 0f) ? movement.totalGravityMultiplier : 1f) *
                                        deltaTime * 3f;

                        float maxFall = movement.totalGravityMultiplier < 0.99f
                            ? Physics.gravity.y * 2f * movement.totalGravityMultiplier
                            : -100f;
                        m_Velocity.y = Mathf.Max(maxFall, m_Velocity.y);

                        float moveHorizontalMagnitude = moveVector.GetHorizontalMagnitude();
                        Vector3 horizontalVelocity = m_Velocity.GetHorizontal();
                        float currentHorizontalMagnitude = m_Velocity.GetHorizontalMagnitude();

                        float maxHorizontalMagnitude;
                        if (currentHorizontalMagnitude > moveHorizontalMagnitude)
                        {
                            float decel = 2f * Provider.modeConfigData.Gameplay.AirStrafing_Deceleration_Multiplier;
                            maxHorizontalMagnitude = Mathf.Max(moveHorizontalMagnitude,
                                currentHorizontalMagnitude - decel * deltaTime);
                        }
                        else
                        {
                            maxHorizontalMagnitude = moveHorizontalMagnitude;
                        }

                        Vector3 accel = moveVector * (4f * Provider.modeConfigData.Gameplay.AirStrafing_Acceleration_Multiplier);
                        Vector3 nextHorizontal = horizontalVelocity + accel * deltaTime;
                        nextHorizontal = nextHorizontal.ClampHorizontalMagnitude(maxHorizontalMagnitude);

                        m_Velocity.x = nextHorizontal.x;
                        m_Velocity.z = nextHorizontal.z;
                        shouldUpdateVelocity = true;
                    }
                }

                float jumpMastery = Player.skills.mastery(0, 6);
                if (Jump
                    && movement.isGrounded
                    && !Player.life.isBroken
                    && Player.life.stamina >= 10f * (1f - jumpMastery * 0.5f)
                    && stance is EPlayerStance.STAND or EPlayerStance.SPRINT
                    && !MathfEx.IsNearlyZero(movement.pluginJumpMultiplier, 0.001f))
                {
                    m_Velocity.y = JumpVelocity * (1f + jumpMastery * 0.25f) * movement.pluginJumpMultiplier;
                }

                m_Velocity += movement.pendingLaunchVelocity;
                movement.pendingLaunchVelocity = Vector3.zero;

                Vector3 previousPosition = movement.transform.position;
                controller.CheckedMove(m_Velocity * deltaTime);

                if (shouldUpdateVelocity)
                {
                    m_Velocity = (transform.position - previousPosition) / deltaTime;
                }

                break;
        }

        ForceCreatePacket:
        int x = (int)Move.x;
        int z = (int)Move.z;

        byte horizontal = (byte)(x + 1);
        byte vertical = (byte)(z + 1);

        m_Packet = new WalkingPlayerInputPacket
        {
            analog = (byte)((horizontal << 4) | vertical),
            clientPosition = transform.position,
            pitch = m_Pitch,
            yaw = m_Yaw
        };

        m_Packet.clientSimulationFrameNumber = m_Simulation;
        m_Packet.recov = Player.input.recov;

        m_Simulation++;
        m_Buffer += PlayerInput.SAMPLES;

        transform.position = m_OldPosition;
    }
}
