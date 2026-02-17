using Dummy.API;
using Dummy.Helpers;
using Dummy.Users;
using SDG.Unturned;
using System.Threading.Tasks;

namespace Dummy.Actions.Interaction.Actions
{
    public class GestureAction : IAction
    {
        public GestureAction(EPlayerGesture ePlayerGesture)
        {
            Gesture = ePlayerGesture;
        }

        public EPlayerGesture Gesture { get; }

        public Task Do(DummyUser dummy)
        {
            return MainThreadHelper.RunOnMainThreadAsync(() =>
            {
                dummy.Player.Player.animator.ReceiveGestureRequest(Gesture);
            });
        }
    }
}
