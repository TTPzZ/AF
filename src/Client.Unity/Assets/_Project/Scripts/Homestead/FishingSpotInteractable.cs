using System.Collections.Generic;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.UI;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class FishingSpotInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string primaryFishId = "fish_river";
        [SerializeField] private string rareFishId = "fish_abyssal";

        private int _castCount;
        private int _catchStreak;

        public int CurrentCatchStreak => _catchStreak;
        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.fishing")} [E]";

        public void Interact(GameObject interactor)
        {
            if (FishingMinigameUI.Instance != null)
            {
                StartInteractiveSession();
            }
            else
            {
                _ = CatchFishAsync(0.5f);
            }
        }

        public void StartInteractiveSession()
        {
            if (FishingMinigameUI.Instance == null) return;
            var session = GameSessionState.Instance;
            var fp = session != null ? session.EnsureOfflineFishingProgress() : new FishingProgressDto();
            bool hasWhirlpool = FishingWorldVisualController.Instance != null && FishingWorldVisualController.Instance.HasActiveWhirlpool;
            HomesteadWeather weather = HomesteadWeatherController.Instance != null ? HomesteadWeatherController.Instance.CurrentWeather : HomesteadWeather.Sunny;
            bool isNight = HomesteadDayNightController.Instance != null && HomesteadDayNightController.Instance.IsNight;

            FishingMinigameUI.Instance.OpenV2WithStreak(
                fp.EquippedRodTier,
                fp.EquippedBaitId,
                hasWhirlpool,
                weather,
                isNight,
                _catchStreak,
                (req, interactiveReveal) => { _ = SubmitCatchV2Async(req, interactiveReveal); },
                onFailed: () => { _catchStreak = 0; },
                onRecastRequested: StartInteractiveSession);
        }

        public Task<bool> SubmitCatchV2Async(FishingCatchV2Request req) => SubmitCatchV2Async(req, interactiveReveal: false);

        public async Task<bool> SubmitCatchV2Async(FishingCatchV2Request req, bool interactiveReveal)
        {
            if (req == null) req = new FishingCatchV2Request();
            var session = GameSessionState.Instance;
            FishingCatchV2ResponseDto resultDto = null;

            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.CatchFishV2Async(req);
                if (res.Success && res.Data != null)
                {
                    resultDto = res.Data;
                    if (res.Data.Profile != null)
                    {
                        session.SetProfile(res.Data.Profile);
                    }
                }
                else
                {
                    _catchStreak = 0;
                    FishingWorldVisualController.Instance?.EndFishingVisuals();
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                    return false;
                }
            }
            else
            {
                resultDto = session.CatchFishV2Offline(req);
            }

            if (resultDto == null)
            {
                _catchStreak = 0;
                FishingWorldVisualController.Instance?.EndFishingVisuals();
                return false;
            }

            _catchStreak = Mathf.Min(10, _catchStreak + 1);

            if (interactiveReveal && FishingMinigameUI.Instance != null)
            {
                FishingMinigameUI.Instance.ShowCatchReveal(resultDto, _catchStreak, StartInteractiveSession);
            }
            else
            {
                FishingWorldVisualController.Instance?.EndFishingVisuals();
            }

            FishingWorldVisualController.Instance?.TriggerCaughtFishJump(resultDto.Rarity, resultDto.Mutations);

            string fishName = LocalizationManager.GetItemName(resultDto.SpeciesId);
            if (resultDto.Mutations != FishMutationFlags.None)
            {
                fishName = $"{fishName} [{FormatMutationShort(resultDto.Mutations)}]";
            }

            string catchMsg = resultDto.IsNewRecord
                ? LocalizationManager.Format("status.FISHING_V2_RECORD", fishName, $"{resultDto.LengthCm:0.0}", $"{resultDto.WeightKg:0.00}", resultDto.RecordBonusGold)
                : LocalizationManager.Format("status.FISHING_V2_CAUGHT", fishName, $"{resultDto.LengthCm:0.0}", $"{resultDto.WeightKg:0.00}", resultDto.XpGained);

            session.SetStatus(catchMsg);
            session.PushToast(catchMsg);

            if (resultDto.IsNewRecord || resultDto.Rarity == FishRarity.Legendary)
            {
                AudioSettingsManager.PlayRecordFanfare();
            }
            else
            {
                AudioSettingsManager.PlayFishCatch();
            }

            if (resultDto.TreasureRewardGold > 0 && !string.IsNullOrEmpty(resultDto.TreasureRewardItemId))
            {
                string tresMsg = LocalizationManager.Format(
                    "status.FISHING_V2_TREASURE",
                    resultDto.TreasureRewardGold,
                    $"{LocalizationManager.GetItemName(resultDto.TreasureRewardItemId)} x{resultDto.TreasureRewardQuantity}");
                session.PushToast(tresMsg);
            }

            return true;
        }

        private static string FormatMutationShort(FishMutationFlags m)
        {
            var parts = new List<string>();
            if ((m & FishMutationFlags.Giant) != 0) parts.Add(LocalizationManager.Get("fishmut.Giant"));
            if ((m & FishMutationFlags.Crystal) != 0) parts.Add(LocalizationManager.Get("fishmut.Crystal"));
            if ((m & FishMutationFlags.Moonlit) != 0) parts.Add(LocalizationManager.Get("fishmut.Moonlit"));
            if ((m & FishMutationFlags.Golden) != 0) parts.Add(LocalizationManager.Get("fishmut.Golden"));
            return string.Join("+", parts);
        }

        // Preserved deterministic Milestone 1 API for existing tests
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
                    session.SetStatus(LocalizationManager.Format("status.FISHING_GOOD", LocalizationManager.GetItemName(caughtId), 15));
                    AudioSettingsManager.PlayFishCatch();
                    return true;
                }

                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                return false;
            }

            session.AddLocalInventory(caughtId, 1);
            session.SetStatus(LocalizationManager.Format("status.FISHING_GOOD", LocalizationManager.GetItemName(caughtId), 15));
            AudioSettingsManager.PlayFishCatch();
            return true;
        }

        // Milestone 2 timing-bar fishing API
        public async Task<bool> CatchFishAsync(float timingAccuracy)
        {
            float clampedAcc = Mathf.Clamp01(float.IsNaN(timingAccuracy) ? 0f : timingAccuracy);
            var session = GameSessionState.Instance;

            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.FishAsync(clampedAcc);
                if (res.Success && res.Data != null)
                {
                    if (res.Data.Profile != null)
                    {
                        session.SetProfile(res.Data.Profile);
                    }

                    string fishName = LocalizationManager.GetItemName(res.Data.CaughtItemId);
                    string statusKey = res.Data.IsPerfectTiming
                        ? "status.FISHING_PERFECT"
                        : (res.Data.IsRareCatch ? "status.FISHING_RARE" : "status.FISHING_GOOD");
                    string msg = LocalizationManager.Format(statusKey, fishName, res.Data.XpGained);
                    session.SetStatus(msg);
                    session.PushToast(msg);
                    AudioSettingsManager.PlayFishCatch();
                    return true;
                }

                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                return false;
            }

            int fishingLevel = GetLocalFishingLevel(session);
            float rareChance = FishingMath.ComputeRareFishChance(fishingLevel, clampedAcc);
            bool isPerfect = FishingMath.IsPerfectTiming(clampedAcc);
            bool isRare = Random.value < rareChance;
            string caughtId = isRare ? (Random.value < 0.5f ? "fish_golden_koi" : rareFishId) : primaryFishId;
            int xpGained = FishingMath.ComputeFishingXp(isRare, clampedAcc);

            session.AddLocalInventory(caughtId, 1);
            AddLocalProfessionXp(session, ProfessionType.Fishing, xpGained);

            string itemName = LocalizationManager.GetItemName(caughtId);
            string key = isPerfect ? "status.FISHING_PERFECT" : (isRare ? "status.FISHING_RARE" : "status.FISHING_GOOD");
            string offlineMsg = LocalizationManager.Format(key, itemName, xpGained);
            session.SetStatus(offlineMsg);
            session.PushToast(offlineMsg);
            AudioSettingsManager.PlayFishCatch();
            return true;
        }

        private static int GetLocalFishingLevel(GameSessionState session)
        {
            var profs = session.Profile?.Professions;
            if (profs != null)
            {
                for (int i = 0; i < profs.Count; i++)
                {
                    if (profs[i].Profession == ProfessionType.Fishing)
                    {
                        return Mathf.Max(1, profs[i].Level);
                    }
                }
            }
            return 1;
        }

        private static void AddLocalProfessionXp(GameSessionState session, ProfessionType prof, int xp)
        {
            var profs = session.Profile?.Professions;
            if (profs == null || xp <= 0) return;

            for (int i = 0; i < profs.Count; i++)
            {
                if (profs[i].Profession == prof)
                {
                    profs[i].Xp += xp;
                    profs[i].Level = ProfessionMath.GetLevelFromXp(profs[i].Xp);
                    return;
                }
            }
        }
    }
}
