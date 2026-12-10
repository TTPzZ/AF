using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Shared.Dtos;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class FarmBedInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.farm_bed")} [E]";

        public void Interact(GameObject interactor)
        {
            _ = SleepAsync();
        }

        public async Task<bool> SleepAsync()
        {
            var session = GameSessionState.Instance;
            SleepDayResponseDto resDto;

            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var apiRes = await client.SleepHomesteadDayAsync();
                if (!apiRes.Success || apiRes.Data == null)
                {
                    session.SetStatus(apiRes.Error?.Message ?? LocalizationManager.GetErrorMessage(apiRes.Error?.Code));
                    return false;
                }
                resDto = apiRes.Data;
                session.SetMyHomestead(resDto.Homestead);
                session.SetProfile(resDto.Profile);
            }
            else
            {
                resDto = session.SleepDayOffline();
            }

            if (HomesteadDayNightController.Instance != null)
            {
                HomesteadDayNightController.Instance.AdvanceToNextMorning();
            }

            AudioSettingsManager.PlayMorningChime();
            string msg = LocalizationManager.Format(
                "status.SLEPT_NEW_DAY",
                resDto.NewFarmDay,
                resDto.ShipmentGoldEarned,
                resDto.CropsRipenedCount,
                resDto.PlotsAutoWateredCount);
            session.SetStatus(msg);
            session.PushToast(msg);
            return true;
        }
    }
}
