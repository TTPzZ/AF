using AF.Client.Core;
using AF.Client.Homestead;
using UnityEngine;

namespace AF.Client.UI
{
    public class BackendTerminalKioskInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => LocalizationManager.Get("prompt.terminal");

        public void Interact(GameObject interactor)
        {
            var ui = FindFirstObjectByType<BackendTerminalUI>();
            if (ui != null)
            {
                ui.ToggleVisible();
                return;
            }

            BackendTerminalUI.EnsureUiBootstrapped();
            RpgMenuController.Instance?.Toggle();
        }
    }
}
