using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.LevelPlay;
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
using YTGameSDK;
#endif

namespace AdsServices
{
    public class AdsManager : MonoBehaviour
    {
        private static AdsManager _instance;

        private LevelPlayBannerAd _bannerAd;
        private LevelPlayRewardedAd _rewardedAd;

        public string profileId = "226de93e5";
        public string rewardedAdUnitId = "p516a7qwetzb5pli";
        public string bannerAdUnitId = "p516a7qwetzb5pli";

        [Tooltip("Minimum minutes between interstitial ad requests.")]
        public float timeBetweenInterstitials = 1f;

        private float _lastInterstitialShownTime = float.NegativeInfinity;
        public static AdsManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<AdsManager>();
                    if (_instance != null)
                    {
                        DontDestroyOnLoad(_instance.gameObject);
                    }
                }
                return _instance;
            }
        }

        private TaskCompletionSource<bool> _rewardedAdCompletionSource;

        private const string YtDefaultRewardId = "ufo-reward";
        private const string YtReviveRewardId = "revive-reward";
        public const string YtDoubleRewardId = "double-reward";
        public const string YtUpgradeRewardId = "upgrade-reward";

        private void Awake()
        {
            _instance = this;
        }

        public async Task Initialize()
        {
            Debug.Log("Initializing AdsManager");

#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
            Debug.Log("AdsManager: YT_PLYABLE build — skipping LevelPlay init.");
            await Task.CompletedTask;
            return;
#else
                if(ComplianceService.GDPRManager.Instance.IsUserInEurope())
                {
                    bool gdprConsent = await ComplianceService.GDPRManager.Instance.CheckAndShowGDPRConsentAsync();
                    LevelPlay.SetConsent(gdprConsent);
                }

                if(ComplianceService.ChildAgeManager.Instance.IsUserInUSA())
                {
                    bool isChild = await ComplianceService.ChildAgeManager.Instance.CheckAndShowChildAgeDialogAsync();
                    LevelPlay.SetMetaData("is_child_directed", isChild ? "true" : "false");
                }

                LevelPlay.OnInitSuccess += SdkInitializationCompletedEvent;
                LevelPlay.OnInitFailed += SdkInitializationFailedEvent;

                Debug.Log("Initializing LevelPlay SDK");
                LevelPlay.Init(profileId, null);
#endif
        }

        private void SdkInitializationCompletedEvent(LevelPlayConfiguration config)
        {
            Debug.Log("LevelPlay SDK initialization completed");

           _rewardedAd = new LevelPlayRewardedAd(rewardedAdUnitId);
           _rewardedAd.OnAdDisplayed += RewardedVideoOnAdOpenedEvent;
           _rewardedAd.OnAdClosed += RewardedVideoOnAdClosedEvent;
           _rewardedAd.OnAdLoaded += RewardedVideoOnAdAvailable;
           _rewardedAd.OnAdLoadFailed += RewardedVideoOnAdUnavailable;
           _rewardedAd.OnAdDisplayFailed += RewardedVideoOnAdShowFailedEvent;
           _rewardedAd.OnAdRewarded += RewardedVideoOnAdRewardedEvent;
           _rewardedAd.OnAdClicked += RewardedVideoOnAdClickedEvent;
           _rewardedAd.LoadAd();
        }

        private void SdkInitializationFailedEvent(LevelPlayInitError error)
        {
            Debug.LogError($"LevelPlay SDK initialization failed: {error}");
        }

        public async Task<bool> ShowRewardedAdAsync(string rewardId = null)
        {
            string ytRewardId = string.IsNullOrEmpty(rewardId) ? YtDefaultRewardId : rewardId;
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
            return await RequestYtRewardedAdAsync(ytRewardId);
#else
            _rewardedAdCompletionSource = new TaskCompletionSource<bool>();

            #if UNITY_EDITOR
            await Task.Delay(2000);
            _rewardedAdCompletionSource.TrySetResult(true);
            #else
            _rewardedAd?.ShowAd();
            #endif

            return await _rewardedAdCompletionSource.Task;
#endif
        }

        public void ShowBannerAd()
        {
            _bannerAd.ShowAd();
        }

        public void HideBannerAd()
        {
            _bannerAd.HideAd();
        }

        public bool IsBannerReady()
        {
            return _bannerAd != null;
        }

        public async Task<bool> ShowRewardedAdForRevive()
        {
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
            Debug.Log("Showing YT rewarded ad for revive");
            return await RequestYtRewardedAdAsync(YtReviveRewardId);
#else
            _rewardedAdCompletionSource = new TaskCompletionSource<bool>();
            
            Debug.Log("Showing rewarded ad for revive");
            _rewardedAd?.ShowAd("revive_screen");
            
            try 
            {
                return await _rewardedAdCompletionSource.Task;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error showing rewarded ad: {e}");
                return false;
            }
#endif
        }

        private void RewardedVideoOnAdOpenedEvent(LevelPlayAdInfo adInfo)
        {
        }

        private void RewardedVideoOnAdClosedEvent(LevelPlayAdInfo adInfo)
        {
            _rewardedAd?.LoadAd();
        }

        private void RewardedVideoOnAdAvailable(LevelPlayAdInfo adInfo)
        {
        }

        private void RewardedVideoOnAdUnavailable(LevelPlayAdError error)
        {
        }

        private void RewardedVideoOnAdShowFailedEvent(LevelPlayAdInfo adInfo, LevelPlayAdError error)
        {
            Debug.LogError($"Rewarded video ad show failed: {error}");
            _rewardedAdCompletionSource?.TrySetResult(false);
            _rewardedAd?.LoadAd();
        }

        private void RewardedVideoOnAdRewardedEvent(LevelPlayAdInfo adInfo, LevelPlayReward reward)
        {
            _rewardedAdCompletionSource?.TrySetResult(true);
        }

        private void RewardedVideoOnAdClickedEvent(LevelPlayAdInfo adInfo)
        {
        }

        public bool IsRewardedAdReady()
        {
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
            return ResolveYTGameWrapper() != null;
#elif UNITY_EDITOR
            return true;
#else
            return _rewardedAd != null && _rewardedAd.IsAdReady();
#endif
        }

        /// <summary>
        /// Requests an interstitial if the cooldown has elapsed. Returns true when an ad was shown.
        /// </summary>
        public bool TryShowInterstitial()
        {
            float cooldownSeconds = timeBetweenInterstitials * 60f;
            float elapsedSinceLast = Time.unscaledTime - _lastInterstitialShownTime;
            if (elapsedSinceLast < cooldownSeconds)
            {
                Debug.Log($"Interstitial skipped: cooldown active ({elapsedSinceLast:F0}s / {cooldownSeconds:F0}s).");
                return false;
            }

#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
            YTGameWrapper ytGameWrapper = ResolveYTGameWrapper();
            if (ytGameWrapper == null)
            {
                Debug.LogWarning("AdsManager: YTGameWrapper not found; interstitial skipped.");
                return false;
            }

            int status = ytGameWrapper.RequestInterstitialAd();
            if (status == 0)
            {
                _lastInterstitialShownTime = Time.unscaledTime;
                return true;
            }

            Debug.Log($"AdsManager: interstitial not shown (YT status {status}).");
            return false;
#else
            return false;
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
        private async Task<bool> RequestYtRewardedAdAsync(string rewardId)
        {
            YTGameWrapper ytGameWrapper = ResolveYTGameWrapper();
            if (ytGameWrapper == null)
            {
                Debug.LogWarning("AdsManager: YTGameWrapper not found; rewarded ad skipped.");
                return false;
            }

            _rewardedAdCompletionSource = new TaskCompletionSource<bool>();
            ytGameWrapper.RequestRewardedAd(rewardId, rewardEarned =>
            {
                _rewardedAdCompletionSource?.TrySetResult(rewardEarned);
            });

            try
            {
                return await _rewardedAdCompletionSource.Task;
            }
            catch (Exception e)
            {
                Debug.LogError($"AdsManager: YT rewarded ad failed: {e}");
                return false;
            }
        }

        private static YTGameWrapper ResolveYTGameWrapper()
        {
            GameObject wrapperObject = GameObject.Find("YTGameWrapper");
            if (wrapperObject != null && wrapperObject.TryGetComponent(out YTGameWrapper wrapperByName))
            {
                return wrapperByName;
            }

            return FindFirstObjectByType<YTGameWrapper>(FindObjectsInactive.Include);
        }
#endif
    }
}
