using System.Threading.Tasks;
using Dummy.API;
using Dummy.Users;

namespace Dummy.Actions.Movement.Actions
{
    public class SprintAction : IAction
    {
        public bool IsSprinting { get; }

        public SprintAction(bool isSprinting)
        {
            IsSprinting = isSprinting;
        }

        public Task Do(DummyUser dummy)
        {
            dummy.Simulation.Sprint = IsSprinting;
            return Task.CompletedTask;
        }
    }
}
