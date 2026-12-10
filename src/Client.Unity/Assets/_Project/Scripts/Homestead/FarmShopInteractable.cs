using AF.Client.Core;
using AF.Client.UI;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class FarmShopInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.farm_shop")} [E]";

        public void Interact(GameObject interactor)
        {
            AudioSettingsManager.PlayClick();
            if (FarmHubModalUI.Instance != null)
            {
                FarmHubModalUI.Instance.OpenTab(FarmHubTab.Shop);
            }
            else
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("prompt.farm_shop"));
            }
        }
    }
}
