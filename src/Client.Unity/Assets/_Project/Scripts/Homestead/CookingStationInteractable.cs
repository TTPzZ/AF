using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.UI;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class CookingStationInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string recipeId = "recipe_hearty_stew";

        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.cooking")} [E]";

        public void Interact(GameObject interactor)
        {
            AudioSettingsManager.PlayClick();
            if (CookingHubModalUI.Instance != null)
            {
                CookingHubModalUI.Instance.Open(CookingHubModalUI.CookingTab.Cooking);
            }
            else if (RpgMenuController.Instance != null)
            {
                RpgMenuController.Instance.OpenCrafting(focusBlacksmithing: false);
            }
            else
            {
                _ = CookAsync();
            }
        }

        public async Task<bool> CookAsync(string overrideRecipeId = null)
        {
            string targetRecipe = string.IsNullOrWhiteSpace(overrideRecipeId) ? recipeId : overrideRecipeId;
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                session.SetStatus(LocalizationManager.Get("ui.not_logged_in"));
                return false;
            }

            var client = new BackendRestClient(session.BackendBaseUrl);
            client.SetAuthToken(session.JwtToken);
            var res = await client.CookAsync(targetRecipe);
            if (res.Success && res.Data != null)
            {
                session.UpdateBuffAndInventory(res.Data);
                string msg = LocalizationManager.Format("status.COOKED", LocalizationManager.GetRecipeName(targetRecipe));
                session.SetStatus(msg);
                session.PushToast(msg);
                AudioSettingsManager.PlayCraftSuccess();
                return true;
            }

            session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
            return false;
        }
    }
}
