using Dummy.API;
using Dummy.Helpers;
using Dummy.Users;
using SDG.Unturned;
using System.Threading.Tasks;
using Dummy.Extensions;

namespace Dummy.Actions.Interaction.Actions.UI
{
    public class ClickButtonAction : IAction
    {
        public ClickButtonAction(string buttonName)
        {
            ButtonName = buttonName;
        }

        public string ButtonName { get; }

        public Task Do(DummyUser dummy)
        {
            return MainThreadHelper.RunOnMainThreadAsync(() =>
            {
                EffectManager.onEffectButtonClicked(dummy.Player.Player, ButtonName);
            });
        }
    }
}
