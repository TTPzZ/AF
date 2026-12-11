using AF.Client.Core;
using AF.Client.UI;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class AlchemyCauldronInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => LocalizationManager.Get("prompt.alchemy_cauldron");

        public void Interact(GameObject interactor)
        {
            AudioSettingsManager.PlayClick();
            if (CookingHubModalUI.Instance != null)
            {
                CookingHubModalUI.Instance.Open(CookingHubModalUI.CookingTab.Alchemy);
            }
            else if (RpgMenuController.Instance != null)
            {
                RpgMenuController.Instance.OpenCrafting(focusBlacksmithing: false);
            }
        }
    }
}
