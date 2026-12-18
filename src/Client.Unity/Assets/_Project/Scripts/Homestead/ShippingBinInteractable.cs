using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.UI;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class ShippingBinInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.shipping_bin")} [E]";

        public void Interact(GameObject interactor)
        {
            AudioSettingsManager.PlayClick();
            interactor?.GetComponent<PlayerAnimationDriver>()?.TriggerFarmAction(5);
            if (FarmHubModalUI.Instance != null)
            {
                FarmHubModalUI.Instance.OpenTab(FarmHubTab.ShippingBin);
            }
            else
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("prompt.shipping_bin"));
            }
        }
    }
}
