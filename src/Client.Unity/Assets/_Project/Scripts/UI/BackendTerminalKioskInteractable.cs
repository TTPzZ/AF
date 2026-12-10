using AF.Client.Homestead;
using UnityEngine;

namespace AF.Client.UI
{
    public class BackendTerminalKioskInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "Open Backend & Social Terminal [E / Tab]";

        public void Interact(GameObject interactor)
        {
            var ui = FindFirstObjectByType<BackendTerminalUI>();
            if (ui != null)
            {
                ui.ToggleVisible();
            }
        }
    }
}
