namespace AnalyticsServices
{
    /// <summary>
    /// Interface for analytics providers in the event bus pattern.
    /// Implement this to receive level-related analytics events from AnalyticsService.
    /// </summary>
    public interface IAnalyticsProvider
    {
        void OnLevelStart(int level, int daysSinceReg);
        void OnLevelComplete(int level, int timeSpent, int daysSinceReg);
        void OnLevelFailed(int level, string reason, int timeSpent, int daysSinceReg);
    }
}
