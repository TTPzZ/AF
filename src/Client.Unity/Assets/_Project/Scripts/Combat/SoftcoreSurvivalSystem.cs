using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Shared.Dtos;
using AF.Shared.Math;
using Unity.Netcode;
using UnityEngine;

namespace AF.Client.Combat
{
    public class SoftcoreSurvivalSystem : MonoBehaviour
    {
        [SerializeField] private GameObject lootBagPrefab;
        [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 1f, -8f);

        public event Action<SoftcoreDeathResult> PlayerDiedSoftcore;

        public SoftcoreDeathResult HandleLocalPlayerDeath(Vector3 deathPosition, GameObject playerObject = null)
        {
            var session = GameSessionState.Instance;
            var equipped = new List<EquipmentInstanceDto>();
            if (session.Profile?.Equipment != null)
            {
                for (int i = 0; i < session.Profile.Equipment.Count; i++)
                {
                    if (session.Profile.Equipment[i].IsEquipped)
                    {
                        equipped.Add(session.Profile.Equipment[i]);
                    }
                }
            }

            var result = CombatMath.ApplySoftcoreDeath(equipped, session.TripLoot, session.Profile?.ActiveBuff);
            if (session.Profile != null)
            {
                session.Profile.ActiveBuff = null;
            }

            SpawnLootBag(deathPosition, result.DroppedLootBag);
            session.ClearTripLoot();
            session.SetStatus($"Defeated! Buff cleared, gear durability -{CombatMath.SoftcoreDurabilityLoss}, dropped {result.DroppedLootBag.Count} loot stacks.");

            if (playerObject != null)
            {
                var cc = playerObject.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                playerObject.transform.position = respawnPosition;
                Physics.SyncTransforms();
                if (cc != null) cc.enabled = true;
            }

            if (session.IsAuthenticated)
            {
                _ = SyncDeathPenaltyToBackendAsync(result.DroppedLootBag.Count);
            }

            PlayerDiedSoftcore?.Invoke(result);
            return result;
        }

        private void SpawnLootBag(Vector3 position, List<InventoryStackDto> droppedStacks)
        {
            if (droppedStacks == null || droppedStacks.Count == 0)
            {
                return;
            }

            GameObject bagObj;
            if (lootBagPrefab != null)
            {
                bagObj = Instantiate(lootBagPrefab, position + Vector3.up * 0.4f, Quaternion.identity);
            }
            else
            {
                bagObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bagObj.name = "DeathLootBag";
                bagObj.tag = "LootBag";
                bagObj.transform.position = position + Vector3.up * 0.4f;
                bagObj.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
                var col = bagObj.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;
                bagObj.AddComponent<DeathLootBag>();
            }

            var bag = bagObj.GetComponent<DeathLootBag>() ?? bagObj.AddComponent<DeathLootBag>();
            bag.Initialize(droppedStacks);

            var netObj = bagObj.GetComponent<NetworkObject>();
            if (netObj != null && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && !netObj.IsSpawned)
            {
                netObj.Spawn(true);
            }
        }

        private static async Task SyncDeathPenaltyToBackendAsync(int droppedCount)
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated) return;

            var client = new BackendRestClient(session.BackendBaseUrl);
            client.SetAuthToken(session.JwtToken);
            var res = await client.ApplyDeathPenaltyAsync(droppedCount);
            if (res.Success && res.Data?.Profile != null)
            {
                session.SetProfile(res.Data.Profile);
            }
        }
    }
}
