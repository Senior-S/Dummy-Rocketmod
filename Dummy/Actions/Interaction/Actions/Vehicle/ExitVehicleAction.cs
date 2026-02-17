using Dummy.API;
using Dummy.Helpers;
using Dummy.Users;
using SDG.Unturned;
using System.Threading.Tasks;
using Dummy.Extensions;
using UnityEngine;

namespace Dummy.Actions.Interaction.Actions.Vehicle
{
    public class ExitVehicleAction : IAction
    {
        public Task Do(DummyUser dummy)
        {
            return MainThreadHelper.RunOnMainThreadAsync(() =>
            {
                VehicleManager.forceRemovePlayer(dummy.Player.SteamId);
            });
        }
    }
}
