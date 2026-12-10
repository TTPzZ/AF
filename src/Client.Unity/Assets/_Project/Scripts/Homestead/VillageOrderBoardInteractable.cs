using AF.Client.Core;
using AF.Client.UI;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class VillageOrderBoardInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.order_board")} [E]";

        public void Interact(GameObject interactor)
        {
            AudioSettingsManager.PlayClick();
            if (FarmHubModalUI.Instance != null)
            {
                FarmHubModalUI.Instance.OpenTab(FarmHubTab.Orders);
            }
            else
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("prompt.order_board"));
            }
        }
    }
}
