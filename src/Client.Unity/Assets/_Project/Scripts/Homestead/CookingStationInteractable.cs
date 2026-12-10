using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class CookingStationInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string recipeId = "recipe_hearty_stew";

        public string InteractionPrompt => $"Cook {recipeId} [E]";

        public void Interact(GameObject interactor)
        {
            _ = CookAsync();
        }

        public async Task<bool> CookAsync(string overrideRecipeId = null)
        {
            string targetRecipe = string.IsNullOrWhiteSpace(overrideRecipeId) ? recipeId : overrideRecipeId;
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                session.SetStatus("Sign in via Backend Terminal [Tab] to cook with Backend inventory.");
                return false;
            }

            var client = new BackendRestClient(session.BackendBaseUrl);
            client.SetAuthToken(session.JwtToken);
            var res = await client.CookAsync(targetRecipe);
            if (res.Success && res.Data != null)
            {
                session.UpdateBuffAndInventory(res.Data);
                session.SetStatus($"Cooked {targetRecipe}! Buff active (+{res.Data.ActiveBuff?.MaxHpBonus ?? 0} HP / x{res.Data.ActiveBuff?.AttackDamageMultiplier ?? 1f:0.0} ATK).");
                return true;
            }

            session.SetStatus(res.Error?.Message ?? "Cooking failed (check ingredients).");
            return false;
        }
    }
}
