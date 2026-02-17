using Dummy.API;
using Dummy.Helpers;
using Dummy.Users;
using SDG.Unturned;
using System;
using System.Threading.Tasks;
using Dummy.Extensions;

namespace Dummy.Actions.Interaction.Actions.Vehicle
{
    public class EnterVehicleAction : IAction
    {
        public InteractableVehicle InteractableVehicle { get; }

        public EnterVehicleAction(InteractableVehicle interactableVehicle)
        {
            InteractableVehicle = interactableVehicle;
        }

        public EnterVehicleAction(uint instanceId)
        {
            InteractableVehicle = VehicleManager.findVehicleByNetInstanceID(instanceId);
        }

        public Task Do(DummyUser dummy)
        {
            if (InteractableVehicle is null)
            {
                throw new NullReferenceException(nameof(InteractableVehicle));
            }

            return MainThreadHelper.RunOnMainThreadAsync(() =>
            {
                VehicleManager.ServerForcePassengerIntoVehicle(dummy.Player.Player, InteractableVehicle);
            });
        }
    }
}
