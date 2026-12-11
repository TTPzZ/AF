using AF.Client.Core;
using AF.Client.UI;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class ForgeStationInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.forge")} [E]";

        public void Interact(GameObject interactor)
        {
            AudioSettingsManager.PlayClick();
            if (ForgeHubModalUI.Instance != null)
            {
                ForgeHubModalUI.Instance.Open(ForgeHubTab.BlankForge);
            }
            else if (RpgMenuController.Instance != null)
            {
                RpgMenuController.Instance.OpenCrafting(focusBlacksmithing: true);
            }
            else
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("prompt.forge"));
            }
        }
    }
}
