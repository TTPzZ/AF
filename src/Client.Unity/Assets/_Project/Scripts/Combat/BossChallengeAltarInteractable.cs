using AF.Client.Core;
using AF.Client.Homestead;
using UnityEngine;

namespace AF.Client.Combat
{
    public class BossChallengeAltarInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt
        {
            get
            {
                var boss = FindFirstObjectByType<BossTelegraphAI>();
                bool currentlyNightmare = boss != null && boss.Model != null && boss.Model.IsNightmareMode;
                string nextMode = LocalizationManager.Get(currentlyNightmare ? "ui.difficulty_hardcore" : "ui.difficulty_nightmare");
                return LocalizationManager.Format("prompt.boss_altar", nextMode);
            }
        }

        public void Interact(GameObject interactor)
        {
            var boss = FindFirstObjectByType<BossTelegraphAI>();
            if (boss != null)
            {
                bool nextNightmare = boss.Model == null ? false : !boss.Model.IsNightmareMode;
                boss.ResetEncounter(nextNightmare);
            }

            var guards = FindObjectsByType<ArenaGuardAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < guards.Length; i++)
            {
                if (guards[i] != null) guards[i].ResetGuard();
            }

            if (interactor != null && interactor.TryGetComponent<PlayerCombatController>(out var player))
            {
                player.CombatModel.ReviveFull();
                player.RefreshStatsFromSession(resetVitals: true);
            }
            else
            {
                var localPlayer = FindFirstObjectByType<PlayerCombatController>();
                if (localPlayer != null && localPlayer.IsLocalControlActive)
                {
                    localPlayer.CombatModel.ReviveFull();
                    localPlayer.RefreshStatsFromSession(resetVitals: true);
                }
            }
        }
    }
}
