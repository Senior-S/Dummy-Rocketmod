using Dummy.Actions.Interaction;
using SDG.Unturned;
using UnityEngine;

namespace Dummy.Threads;

public partial class DummyUserSimulationThread
{
    private bool m_LastPrimary;
    private bool m_LastSecondary;
    private uint m_LastPunch;

    private void SimulateEquipment()
    {
        if (Player.equipment.HasValidUseable)
        {
            return;
        }

        SimulatePunch();
    }

    private void SimulatePunch()
    {
        Punch(MouseState.Left, ref m_LastPrimary);
        Punch(MouseState.Right, ref m_LastSecondary);
    }

    private void Punch(MouseState punch, ref bool lastPunch)
    {
        MouseState state = MouseState;
        bool isBusy = Player.equipment.isBusy;

        if (state.HasFlag(punch) == lastPunch)
        {
            return;
        }

        lastPunch = state.HasFlag(punch);
        if (isBusy || Player.stance.stance == EPlayerStance.PRONE || !lastPunch || m_Simulation - m_LastPunch <= 5)
        {
            return;
        }

        m_LastPunch = m_Simulation;
        SendPunch();
    }

    private void SendPunch()
    {
        RaycastInfo raycastInfo = DamageTool.raycast(new Ray(Player.look.aim.position, Player.look.aim.forward),
            1.75f, RayMasks.DAMAGE_CLIENT, Player);

        (m_Packet.clientsideInputs ??= new()).Add(new PlayerInputPacket.ClientRaycast(raycastInfo, ERaycastInfoUsage.Punch));
    }
}
