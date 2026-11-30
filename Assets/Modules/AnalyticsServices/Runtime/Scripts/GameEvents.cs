using UnityEngine;
using System;
using System.Collections.Generic;

namespace Core
{
    public static class GameEvents
    {
        // Session Events
        public static event Action<int, string> OnLevelStarted;
        public static event Action<int, string, int, int> OnLevelCompleted;
        public static event Action<int, string, string> OnLevelFailed;
        public static event Action<int, string, int> OnLevelRestarted;

        // Javelin Rush Gameplay Events
        public static event Action<float, bool> OnThrowTimingResult;
        public static event Action<float> OnJavelinLaunched;
        public static event Action<float> OnFlightSteerUsed;
        public static event Action<float> OnFlightGlideUsed;
        public static event Action<int, int> OnConsumableCollected;
        public static event Action<float, int, string> OnRunEnded;
        public static event Action<string, int, int> OnUpgradePurchased;
        public static event Action<string> OnJavelinUnlocked;

        // UI Events
        public static event Action<int> OnGamePaused;
        public static event Action<int> OnGameResumed;
        
        // Monetization Events
        public static event Action<string, string, int> OnAdWatched;
        public static event Action<int> OnNoAdsPurchaseAttempted;
        public static event Action<string, string, double, string> OnPurchaseCompleted; // productId, productName, price, currency
        
        // Error Events
        public static event Action<string, string, int> OnGameplayError;
        
        // Trigger methods
        public static void LevelStarted(int levelIndex, string levelName)
        {
            OnLevelStarted?.Invoke(levelIndex, levelName);
        }
        
        public static void LevelCompleted(int levelIndex, string levelName, int score, int stars)
        {
            OnLevelCompleted?.Invoke(levelIndex, levelName, score, stars);
        }
        
        public static void LevelFailed(int levelIndex, string levelName, string failReason)
        {
            OnLevelFailed?.Invoke(levelIndex, levelName, failReason);
        }
        
        public static void LevelRestarted(int levelIndex, string levelName, int attemptNumber)
        {
            OnLevelRestarted?.Invoke(levelIndex, levelName, attemptNumber);
        }
        
        public static void ThrowTimingResult(float normalizedPower, bool inSweetSpot)
        {
            OnThrowTimingResult?.Invoke(normalizedPower, inSweetSpot);
        }

        public static void JavelinLaunched(float launchForce)
        {
            OnJavelinLaunched?.Invoke(launchForce);
        }

        public static void FlightSteerUsed(float steerInput)
        {
            OnFlightSteerUsed?.Invoke(steerInput);
        }

        public static void FlightGlideUsed(float glideInput)
        {
            OnFlightGlideUsed?.Invoke(glideInput);
        }

        public static void ConsumableCollected(int coinValue, int totalConsumableCoins)
        {
            OnConsumableCollected?.Invoke(coinValue, totalConsumableCoins);
        }

        public static void RunEnded(float distance, int rewardCoins, string endReason)
        {
            OnRunEnded?.Invoke(distance, rewardCoins, endReason);
        }

        public static void UpgradePurchased(string upgradeId, int newLevel, int cost)
        {
            OnUpgradePurchased?.Invoke(upgradeId, newLevel, cost);
        }

        public static void JavelinUnlocked(string javelinId)
        {
            OnJavelinUnlocked?.Invoke(javelinId);
        }
        
        // UI Events
        public static void GamePaused(int levelIndex)
        {
            OnGamePaused?.Invoke(levelIndex);
        }
        
        public static void GameResumed(int levelIndex)
        {
            OnGameResumed?.Invoke(levelIndex);
        }
        
        // Monetization Events
        public static void AdWatched(string adType, string placement, int levelIndex)
        {
            OnAdWatched?.Invoke(adType, placement, levelIndex);
        }
        
        public static void NoAdsPurchaseAttempted(int levelIndex)
        {
            OnNoAdsPurchaseAttempted?.Invoke(levelIndex);
        }
        
        public static void PurchaseCompleted(string productId, string productName, double price, string currency)
        {
            OnPurchaseCompleted?.Invoke(productId, productName, price, currency);
        }
        
        // Error Events
        public static void GameplayError(string errorType, string errorMessage, int levelIndex)
        {
            OnGameplayError?.Invoke(errorType, errorMessage, levelIndex);
        }
    }
} 