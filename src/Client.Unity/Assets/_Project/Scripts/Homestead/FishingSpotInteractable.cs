using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class FishingSpotInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string primaryFishId = "fish_river";
        [SerializeField] private string rareFishId = "fish_abyssal";

        private int _castCount;

        public string InteractionPrompt => "Fish at River Spot [E]";

        public void Interact(GameObject interactor)
        {
            _ = CatchFishAsync();
        }

        public async Task<bool> CatchFishAsync()
        {
            _castCount++;
            string caughtId = (_castCount % 3 == 0) ? rareFishId : primaryFishId;

            var session = GameSessionState.Instance;
            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.GatherAsync(caughtId, 1, ProfessionType.Fishing);
                if (res.Success && res.Data != null)
                {
                    session.SetProfile(res.Data);
                    session.SetStatus($"Caught {caughtId} (+Fishing XP)!");
                    return true;
                }

                session.SetStatus(res.Error?.Message ?? "Fishing gather failed.");
                return false;
            }

            session.AddLocalInventory(caughtId, 1);
            session.SetStatus($"Caught {caughtId} (offline session).");
            return true;
        }
    }
}
