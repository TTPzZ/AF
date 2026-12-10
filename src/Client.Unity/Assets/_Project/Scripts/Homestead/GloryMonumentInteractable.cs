using AF.Client.Core;
using AF.Client.UI;
using AF.Client.Visuals;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class GloryMonumentInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.glory_monument")} [E]";

        public void Interact(GameObject interactor)
        {
            var session = GameSessionState.Instance;
            if (session.MyHomestead?.FarmProgress != null && session.MyHomestead.FarmProgress.FarmEndingCompleted)
            {
                FarmFeedbackVfx.SpawnFireworks(transform.position);
                AudioSettingsManager.PlayEndingFanfare();
                if (FarmHubModalUI.Instance != null)
                {
                    FarmHubModalUI.Instance.ShowEndingCelebration();
                }
                return;
            }

            AudioSettingsManager.PlayClick();
            if (FarmHubModalUI.Instance != null)
            {
                FarmHubModalUI.Instance.OpenTab(FarmHubTab.MilestonesAndSkins);
            }
        }
    }
}
