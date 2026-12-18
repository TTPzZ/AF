using System.Collections.Generic;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Shared.Dtos;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AF.Client.Homestead
{
    public class TeleportPortal : MonoBehaviour, IInteractable
    {
        [SerializeField] private string targetSceneName = AFSceneNames.BossArenaScene;
        [SerializeField] private bool extractTripLootOnUse;

        public string TargetSceneName
        {
            get => targetSceneName;
            set => targetSceneName = value;
        }

        public bool ExtractTripLootOnUse
        {
            get => extractTripLootOnUse;
            set => extractTripLootOnUse = value;
        }

        public string InteractionPrompt => BuildPrompt();

        private string BuildPrompt()
        {
            if (targetSceneName == AFSceneNames.BossArenaScene)
            {
                return $"{LocalizationManager.Get("prompt.portal_boss")} [E]";
            }
            if (targetSceneName == AFSceneNames.HomesteadScene)
            {
                return $"{LocalizationManager.Get("prompt.portal_homestead")} [E]";
            }
            return $"Teleport -> {targetSceneName} [E]";
        }

        public void Interact(GameObject interactor)
        {
            _ = TeleportAsync();
        }

        public async Task TeleportAsync()
        {
            var session = GameSessionState.Instance;
            if (extractTripLootOnUse && session.TripLoot.Count > 0)
            {
                await ExtractTripLootAsync();
            }

            if (string.IsNullOrWhiteSpace(targetSceneName))
            {
                return;
            }

            AudioSettingsManager.PlayTeleport();

            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening)
            {
                if (nm.IsServer)
                {
                    nm.SceneManager.LoadScene(targetSceneName, LoadSceneMode.Single);
                }
                else
                {
                    session.SetStatus("Only the Co-op Host can trigger networked scene transitions.");
                }
            }
            else
            {
                SceneManager.LoadScene(targetSceneName);
            }
        }

        public static async Task ExtractTripLootAsync()
        {
            var session = GameSessionState.Instance;
            if (session.TripLoot.Count == 0) return;

            var snapshot = new List<InventoryStackDto>(session.TripLoot);
            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    var stack = snapshot[i];
                    var prof = GameSessionState.GetProfessionForItem(stack.ItemId);
                    var res = await client.GatherAsync(stack.ItemId, stack.Quantity, prof);
                    if (res.Success && res.Data != null)
                    {
                        session.SetProfile(res.Data);
                    }
                }
            }
            else
            {
                for (int i = 0; i < snapshot.Count; i++)
                {
                    session.AddLocalInventory(snapshot[i].ItemId, snapshot[i].Quantity);
                }
            }

            session.ClearTripLoot();
            session.SetStatus($"Extracted {snapshot.Count} trip loot stack(s) safely to Homestead!");
        }
    }
}
