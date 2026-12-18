using System;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.UI;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class ChestInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.chest")} [E]";

        public void Interact(GameObject interactor)
        {
            var session = GameSessionState.Instance;
            Guid myId = session.Profile != null ? session.Profile.Id : Guid.Empty;
            bool isVisitor = session.VisitedHomestead != null && session.VisitedHomestead.OwnerPlayerId != myId;

            if (isVisitor)
            {
                string msg = LocalizationManager.Get("status.VISITOR_READONLY");
                session.SetStatus(msg);
                session.PushToast(msg);
                AudioSettingsManager.PlayAlert();
                return;
            }

            AudioSettingsManager.PlayChestOpen();
            interactor?.GetComponent<PlayerAnimationDriver>()?.TriggerFarmAction(5);
            if (RpgMenuController.Instance != null)
            {
                RpgMenuController.Instance.OpenTab(RpgTab.Inventory);
            }
        }
    }
}
