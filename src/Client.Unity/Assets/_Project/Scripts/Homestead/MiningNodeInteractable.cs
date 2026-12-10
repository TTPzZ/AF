using AF.Client.Core;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class MiningNodeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string oreItemId = "ore_iron";
        [SerializeField] private int quantityPerStrike = 2;
        [SerializeField] private int remainingCharges = 3;

        public string OreItemId
        {
            get => oreItemId;
            set => oreItemId = value;
        }

        public string InteractionPrompt => remainingCharges > 0
            ? $"Mine {oreItemId} ({remainingCharges} left) [E]"
            : $"{oreItemId} Node Depleted";

        public void Interact(GameObject interactor)
        {
            if (remainingCharges <= 0)
            {
                GameSessionState.Instance.SetStatus($"{oreItemId} node is depleted.");
                return;
            }

            remainingCharges--;
            GameSessionState.Instance.AddTripLoot(oreItemId, quantityPerStrike);
            GameSessionState.Instance.SetStatus($"Mined {oreItemId} x{quantityPerStrike} into Trip Loot! Return via Portal to bank safely.");

            if (remainingCharges <= 0)
            {
                var r = GetComponent<Renderer>();
                if (r != null) r.material.color = new Color(0.25f, 0.25f, 0.25f);
            }
        }
    }
}
