using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Shared.Dtos;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class FarmBedInteractable : MonoBehaviour, IInteractable
    {
        private void Awake()
        {
            if (GetComponent<HomesteadTierVisualController>() == null)
            {
                gameObject.AddComponent<HomesteadTierVisualController>();
            }
        }

        public string InteractionPrompt
        {
            get
            {
                string basePrompt = $"{LocalizationManager.Get("prompt.farm_bed")} [E]";
                if (!GameSessionState.HasInstance) return basePrompt;

                int tier = GameSessionState.Instance.HomesteadTier;
                if (tier < GameSessionState.MaxHomesteadTier)
                {
                    var cost = GameSessionState.Instance.GetHomesteadTierCost(tier + 1);
                    return $"{basePrompt}  |  [U] Nâng Cấp Cấp {cost.TargetTier} ({cost.GoldCost}G, {cost.WoodCost} Gỗ, {cost.StoneCost} Đá)";
                }
                return $"{basePrompt}  |  Trang Viên Cấp {tier} (Tối Đa)";
            }
        }

        public void Interact(GameObject interactor)
        {
            _ = SleepAsync();
        }

        public bool TryUpgradeHomesteadFromPlayer(GameObject interactor)
        {
            var session = GameSessionState.Instance;
            if (session.TryUpgradeHomesteadTier(out int newTier, out string errorCode))
            {
                string title = session.GetHomesteadTierPerks(newTier).Title;
                session.SetStatus($"Đã nâng cấp Căn Cứ lên Cấp {newTier}: {title}!");
                return true;
            }

            string errMsg = errorCode == "MAX_TIER_REACHED"
                ? "Căn Cứ đã đạt cấp tối đa (Cấp 3)!"
                : LocalizationManager.GetErrorMessage(errorCode);
            session.SetStatus(errMsg);
            session.PushToast(errMsg);
            return false;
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
