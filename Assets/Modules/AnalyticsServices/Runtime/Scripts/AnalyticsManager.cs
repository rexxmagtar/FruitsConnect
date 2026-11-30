using UnityEngine;
using System.Collections.Generic;
using System;
using Core;

namespace AnalyticsServices
{
    public class AnalyticsManager : MonoBehaviour
    {
        private static AnalyticsManager _instance;
        public static AnalyticsManager Instance => _instance;
        
        // Level time tracking
        private DateTime levelStartTime;
        private int currentLevelIndex = -1;
        
        // Registration date tracking key
        private const string REGISTRATION_DATE_KEY = "Analytics_RegistrationDate";
        
        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeRegistrationDate();
                SubscribeToEvents();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// Initialize or get registration date (first launch date)
        /// </summary>
        private void InitializeRegistrationDate()
        {
            if (!PlayerPrefs.HasKey(REGISTRATION_DATE_KEY))
            {
                // First launch - save current date
                string dateString = DateTime.Now.ToString("yyyy-MM-dd");
                PlayerPrefs.SetString(REGISTRATION_DATE_KEY, dateString);
                PlayerPrefs.Save();
            }
        }
        
        /// <summary>
        /// Get days since registration
        /// </summary>
        private int GetDaysSinceRegistration()
        {
            string dateString = PlayerPrefs.GetString(REGISTRATION_DATE_KEY, "");
            
            if (string.IsNullOrEmpty(dateString))
            {
                // Fallback - initialize if missing
                InitializeRegistrationDate();
                dateString = PlayerPrefs.GetString(REGISTRATION_DATE_KEY, "");
            }
            
            if (DateTime.TryParse(dateString, out DateTime regDate))
            {
                TimeSpan difference = DateTime.Now - regDate;
                return Mathf.Max(0, (int)difference.TotalDays);
            }
            
            // Fallback to 0 if parsing fails
            return 0;
        }
        
        private void SubscribeToEvents()
        {
            GameEvents.OnLevelStarted += OnLevelStarted;
            GameEvents.OnLevelCompleted += OnLevelCompleted;
            GameEvents.OnLevelFailed += OnLevelFailed;
            GameEvents.OnLevelRestarted += OnLevelRestarted;

        

            GameEvents.OnAdWatched += OnAdWatched;
            GameEvents.OnNoAdsPurchaseAttempted += OnNoAdsPurchaseAttempted;
            GameEvents.OnPurchaseCompleted += OnPurchaseCompleted;
            GameEvents.OnGameplayError += OnGameplayError;
        }
        
        private void UnsubscribeFromEvents()
        {
            GameEvents.OnLevelStarted -= OnLevelStarted;
            GameEvents.OnLevelCompleted -= OnLevelCompleted;
            GameEvents.OnLevelFailed -= OnLevelFailed;
            GameEvents.OnLevelRestarted -= OnLevelRestarted;


            GameEvents.OnAdWatched -= OnAdWatched;
            GameEvents.OnNoAdsPurchaseAttempted -= OnNoAdsPurchaseAttempted;
            GameEvents.OnPurchaseCompleted -= OnPurchaseCompleted;
            GameEvents.OnGameplayError -= OnGameplayError;
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }
        
        // Event handlers
        private void OnLevelStarted(int levelIndex, string levelName)
        {
            // Track level start time
            levelStartTime = DateTime.Now;
            currentLevelIndex = levelIndex;
            
            // Get level number (1-based for display)
            int levelNumber = levelIndex + 1;
            int daysSinceReg = GetDaysSinceRegistration();
            
            // Track with new method
            AnalyticsService.Instance.TrackLevelStart(levelNumber, daysSinceReg);
            Debug.Log($"Analytics: Level Started - {levelName} (Index: {levelIndex}, Level: {levelNumber})");
        }
        
        private void OnLevelCompleted(int levelIndex, string levelName, int score, int stars)
        {
            // Calculate time spent
            int timeSpent = CalculateTimeSpent();
            int levelNumber = levelIndex + 1;
            int daysSinceReg = GetDaysSinceRegistration();
            
            // Track with new method
            AnalyticsService.Instance.TrackLevelComplete(levelNumber, timeSpent, daysSinceReg);
            Debug.Log($"Analytics: Level Completed - {levelName} | Level: {levelNumber} | Score: {score} | Stars: {stars} | Time: {timeSpent}s");
        }
        
        private void OnLevelFailed(int levelIndex, string levelName, string failReason)
        {
            // Calculate time spent
            int timeSpent = CalculateTimeSpent();
            int levelNumber = levelIndex + 1;
            int daysSinceReg = GetDaysSinceRegistration();
            
            // Track with new method
            AnalyticsService.Instance.TrackLevelFail(levelNumber, failReason, timeSpent, daysSinceReg);
            Debug.Log($"Analytics: Level Failed - {levelName} | Level: {levelNumber} | Reason: {failReason} | Time: {timeSpent}s");
        }

        /// <summary>
        /// Calculate time spent on current level in seconds
        /// </summary>
        private int CalculateTimeSpent()
        {
            if (levelStartTime == default(DateTime))
                return 0;
            
            TimeSpan timeSpan = DateTime.Now - levelStartTime;
            return (int)timeSpan.TotalSeconds;
        }
        
        private void OnLevelRestarted(int levelIndex, string levelName, int attemptNumber)
        {
            Debug.Log($"Analytics: Level Restarted - {levelName} (Attempt: {attemptNumber})");
        }
        
        private void OnThrowTimingResult(float normalizedPower, bool inSweetSpot)
        {
            AnalyticsService.Instance.LogEvent(
                "throw_timing_result",
                new Dictionary<string, object>
                {
                    { "power", normalizedPower },
                    { "sweet_spot", inSweetSpot ? 1 : 0 }
                });
        }

        private void OnJavelinLaunched(float launchForce)
        {
            AnalyticsService.Instance.LogEvent("javelin_launched", new Dictionary<string, object> { { "launch_force", launchForce } });
        }

        private void OnFlightSteerUsed(float steerInput)
        {
            AnalyticsService.Instance.LogEvent("flight_steer_used", new Dictionary<string, object> { { "steer_input", steerInput } });
        }

        private void OnConsumableCollected(int coinValue, int totalConsumableCoins)
        {
            AnalyticsService.Instance.LogEvent(
                "consumable_collected",
                new Dictionary<string, object>
                {
                    { "coin_value", coinValue },
                    { "total_consumable_coins", totalConsumableCoins }
                });
        }

        private void OnRunEnded(float distance, int rewardCoins, string endReason)
        {
            AnalyticsService.Instance.LogEvent(
                "run_ended",
                new Dictionary<string, object>
                {
                    { "distance", distance },
                    { "reward_coins", rewardCoins },
                    { "end_reason", endReason ?? "unknown" }
                });
        }

        private void OnUpgradePurchased(string upgradeId, int newLevel, int cost)
        {
            AnalyticsService.Instance.LogEvent(
                "upgrade_purchased",
                new Dictionary<string, object>
                {
                    { "upgrade_id", upgradeId },
                    { "new_level", newLevel },
                    { "cost", cost }
                });
        }

        private void OnJavelinUnlocked(string javelinId)
        {
            AnalyticsService.Instance.LogEvent("javelin_unlocked", new Dictionary<string, object> { { "javelin_id", javelinId } });
        }
        
        private void OnAdWatched(string adType, string placement, int levelIndex)
        {
            AnalyticsService.Instance.LogEvent(
                "ad_watched",
                new Dictionary<string, object>
                {
                    { "ad_type", adType },
                    { "placement", placement },
                    { "level_index", levelIndex }
                });
        }
        
        private void OnNoAdsPurchaseAttempted(int levelIndex)
        {
            AnalyticsService.Instance.LogEvent("no_ads_purchase_attempted", new Dictionary<string, object> { { "level_index", levelIndex } });
        }
        
        private void OnPurchaseCompleted(string productId, string productName, double price, string currency)
        {
            // Track purchase analytics
            int daysSinceReg = GetDaysSinceRegistration();
            AnalyticsService.Instance.TrackPurchase(productId, productName, price, currency, daysSinceReg);
            Debug.Log($"Analytics: Purchase Completed - {productName} ({productId}) | Price: {price} {currency}");
        }
        
        private void OnGameplayError(string errorType, string errorMessage, int levelIndex)
        {
            AnalyticsService.Instance.LogEvent(
                "gameplay_error",
                new Dictionary<string, object>
                {
                    { "error_type", errorType },
                    { "error_message", errorMessage },
                    { "level_index", levelIndex }
                });
        }
    }
} 