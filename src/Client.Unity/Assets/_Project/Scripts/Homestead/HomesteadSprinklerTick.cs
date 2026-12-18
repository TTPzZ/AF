using System;
using AF.Client.Core;
using AF.Client.Visuals;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class HomesteadSprinklerTick : MonoBehaviour
    {
        private float _tickTimer = 2.0f;

        private void OnEnable()
        {
            if (HomesteadDayNightController.Instance != null)
            {
                HomesteadDayNightController.Instance.DayAdvanced += OnDayAdvanced;
            }
        }

        private void OnDisable()
        {
            if (HomesteadDayNightController.Instance != null)
            {
                HomesteadDayNightController.Instance.DayAdvanced -= OnDayAdvanced;
            }
        }

        private void Update()
        {
            transform.Rotate(0f, 38f * Time.deltaTime, 0f);
            _tickTimer -= Time.deltaTime;
            if (_tickTimer <= 0f)
            {
                _tickTimer = 8.0f;
                TryAutoWaterNearbyOffline();
            }
        }

        private void OnDayAdvanced()
        {
            TryAutoWaterNearbyOffline();
        }

        private void TryAutoWaterNearbyOffline()
        {
            var session = GameSessionState.Instance;
            if (session == null || session.IsAuthenticated) return;
            var hs = session.MyHomestead;
            if (hs == null) return;

            int watered = session.WaterPlotsUnderSprinklersOffline(hs, DateTime.UtcNow);
            if (watered > 0)
            {
                session.SetMyHomestead(hs);
                FarmFeedbackVfx.SpawnSprinklerSpray(transform.position);
                AudioSettingsManager.PlayWaterSplash();
                session.SetStatus(LocalizationManager.Format("status.SPRINKLER_WATERED", watered));
            }
        }
    }
}
