using System;
using System.Threading.Tasks;
using Dummy.API;
using Dummy.Helpers;
using Dummy.Users;
using UnityEngine;

namespace Dummy.Actions.Movement.Actions;

public class LookAtAction : IAction
{
    private readonly Vector3 m_Position;

    public LookAtAction(Vector3 position)
    {
        m_Position = position;
    }

    public Task Do(DummyUser dummy)
    {
        return MainThreadHelper.RunOnMainThreadAsync(() =>
        {
            Vector3 origin = dummy.Player.Player.transform.position;
            Vector3 direction = (m_Position - origin).normalized;
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(-direction.y) * Mathf.Rad2Deg + 90f;

            RotateAction rotation = new RotateAction(yaw, pitch);
            rotation.Do(dummy).GetAwaiter().GetResult();
        });
    }
}
