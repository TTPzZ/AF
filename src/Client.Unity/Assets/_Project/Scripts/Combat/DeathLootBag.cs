using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Shared.Dtos;
using Unity.Netcode;
using UnityEngine;

namespace AF.Client.Combat
{
    public class DeathLootBag : NetworkBehaviour, IInteractable
    {
        private readonly List<InventoryStackDto> _contents = new List<InventoryStackDto>();

        public IReadOnlyList<InventoryStackDto> Contents => _contents;
        public string InteractionPrompt => $"Recover Trip Loot ({_contents.Count} stacks) [E]";

        public void Initialize(IEnumerable<InventoryStackDto> stacks)
        {
            _contents.Clear();
            if (stacks == null) return;
            foreach (var s in stacks)
            {
                if (s != null && s.Quantity > 0)
                {
                    _contents.Add(new InventoryStackDto { ItemId = s.ItemId, Quantity = s.Quantity });
                }
            }
        }

        public void Interact(GameObject interactor)
        {
            if (_contents.Count == 0) return;

            GameSessionState.Instance.RestoreTripLoot(_contents);
            GameSessionState.Instance.SetStatus($"Recovered {_contents.Count} trip loot stack(s)!");
            _contents.Clear();

            var netObj = GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                netObj.Despawn(true);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other != null && other.CompareTag("Player"))
            {
                Interact(other.gameObject);
            }
        }
    }
}
