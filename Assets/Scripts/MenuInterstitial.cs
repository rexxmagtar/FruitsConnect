using AdsServices;
using Managers;

/// <summary>
/// Interstitial requests for main-menu buttons and the screens those buttons open.
/// Skipped during tutorials. Do not call this from a button that already shows a rewarded ad.
/// </summary>
public static class MenuInterstitial
{
    public static void TryShow()
    {
        if (TutorialController.Instance != null && TutorialController.Instance.IsTutorialActive)
        {
            return;
        }

        if (AdsManager.Instance == null)
        {
            return;
        }

        AdsManager.Instance.TryShowInterstitial();
    }
}
