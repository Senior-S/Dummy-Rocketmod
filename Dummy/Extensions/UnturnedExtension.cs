using Cysharp.Threading.Tasks;
using Dummy.Helpers;
using Dummy.Users;
using Rocket.Unturned.Player;
using SDG.Unturned;
using UnityEngine;

namespace Dummy.Extensions;

public static class UnturnedExtension
{
    public static async UniTask<bool> TeleportToLocationAsync(this DummyUser dummyUser, Vector3 position, float rotation)
    {
        await MainThreadHelper.RunOnMainThreadAsync(() =>
        {
            byte angle = MeasurementTool.angleToByte(rotation);
            dummyUser.Player.Player.ReceiveTeleport(position, angle);
        });
        return true;
    }

    public static async UniTask<bool> TeleportToPlayerAsync(this DummyUser from, UnturnedPlayer to)
    {
        Vector3 position = Vector3.zero;
        float rotation = 0f;
        await MainThreadHelper.RunOnMainThreadAsync(() =>
        {
            Transform transform = to.Player.transform;
            position = transform.position;
            rotation = transform.rotation.eulerAngles.y;
        });

        return await from.TeleportToLocationAsync(position, rotation);
    }
}
