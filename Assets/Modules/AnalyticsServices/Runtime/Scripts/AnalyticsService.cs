using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace AnalyticsServices
{
public class AnalyticsService : MonoBehaviour
{
    // Registration date tracking key (same as AnalyticsManager)
    private const string REGISTRATION_DATE_KEY = "Analytics_RegistrationDate";

    private readonly List<IAnalyticsProvider> _analyticsProviders = new List<IAnalyticsProvider>();

    private static AnalyticsService instance;
    public static AnalyticsService Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<AnalyticsService>();
            }
            return instance;
        }
    }

    /// <summary>
    /// Register an analytics provider to receive level events (event bus pattern).
    /// </summary>
    public void RegisterProvider(IAnalyticsProvider provider)
    {
        if (provider != null && !_analyticsProviders.Contains(provider))
        {
            _analyticsProviders.Add(provider);
        }
    }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            InitializeRegistrationDate();
            
        }
        else if (instance != this)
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
            string dateString = System.DateTime.Now.ToString("yyyy-MM-dd");
            PlayerPrefs.SetString(REGISTRATION_DATE_KEY, dateString);
            PlayerPrefs.Save();
        }
    }
    
    /// <summary>
    /// Get days since registration (for direct calls from other systems)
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
        
        if (System.DateTime.TryParse(dateString, out System.DateTime regDate))
        {
            System.TimeSpan difference = System.DateTime.Now - regDate;
            return Mathf.Max(0, (int)difference.TotalDays);
        }
        
        // Fallback to 0 if parsing fails
        return 0;
    }

    public async Task Initialize(){

        bool firebaseInitialized = false;   
        
        //  FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task => {
        //     var dependencyStatus = task.Result;
        //     try{
        //     if (dependencyStatus == DependencyStatus.Available)
        //     {
        //         FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
        //     }
        //     else
        //     {
        //         Debug.LogWarning($"Firebase initialization failed: {dependencyStatus}");
        //     }
        //     }
        //     catch (Exception e)
        //     {
        //         Debug.LogError($"Error during Firebase initialization: {e.Message} + {e.StackTrace}");
        //     }
        //     finally{
        //         firebaseInitialized = true;
        //     }
        // });

        // while(!firebaseInitialized){
        //     await Task.Delay(100);
        // }

    }

    public void TrackSessionStart()
    {
        // Parameter[] parameters = {
        //     new Parameter("game_name", "PuzzleTask"),
        //     new Parameter("game_version", Application.version)
        // };
        // FirebaseAnalytics.LogEvent("session_start", parameters);
    }

    /// <summary>
    /// Log a custom event with parameters (for game_paused, game_resumed, ad_watched, etc.)
    /// </summary>
    public void LogEvent(string eventName, Dictionary<string, object> parameters)
    {
        if (string.IsNullOrEmpty(eventName))
        {
            return;
        }

        if (parameters == null || parameters.Count == 0)
        {
            Debug.Log($"[AnalyticsService] {eventName}");
            return;
        }

        List<string> formatted = new List<string>();
        foreach (var kv in parameters)
        {
            formatted.Add($"{kv.Key}:{kv.Value}");
        }

        Debug.Log($"[AnalyticsService] {eventName} | {string.Join(", ", formatted)}");
    }


    /// <summary>
    /// Track level start event
    /// </summary>
    public void TrackLevelStart(int level, int daysSinceReg)
    {
        // Firebase Analytics
        // Parameter[] firebaseParams = {
        //     new Parameter("level", level),
        //     new Parameter("days_since_reg", daysSinceReg)
        // };
        // FirebaseAnalytics.LogEvent("level_start", firebaseParams);

        // AppMetrica Analytics
        AppMetricaAnalytics.Instance.ReportLevelStart(level, daysSinceReg);

        foreach (var provider in _analyticsProviders)
        {
            provider.OnLevelStart(level, daysSinceReg);
        }
    }

    /// <summary>
    /// Track level complete event
    /// </summary>
    public void TrackLevelComplete(int level, int timeSpent, int daysSinceReg)
    {
        // Firebase Analytics
        // Parameter[] firebaseParams = {
        //     new Parameter("level", level),
        //     new Parameter("time_spent", timeSpent),
        //     new Parameter("days_since_reg", daysSinceReg)
        // };
        // FirebaseAnalytics.LogEvent("level_complete", firebaseParams);

        // AppMetrica Analytics
        AppMetricaAnalytics.Instance.ReportLevelComplete(level, timeSpent, daysSinceReg);

        foreach (var provider in _analyticsProviders)
        {
            provider.OnLevelComplete(level, timeSpent, daysSinceReg);
        }
    }

    /// <summary>
    /// Track level fail event
    /// </summary>
    public void TrackLevelFail(int level, string reason, int timeSpent, int daysSinceReg)
    {
        // Firebase Analytics
        // Parameter[] firebaseParams = {
        //     new Parameter("level", level),
        //     new Parameter("reason", reason ?? "unknown"),
        //     new Parameter("time_spent", timeSpent),
        //     new Parameter("days_since_reg", daysSinceReg)
        // };
        // FirebaseAnalytics.LogEvent("level_fail", firebaseParams);

        // AppMetrica Analytics
        AppMetricaAnalytics.Instance.ReportLevelFail(level, reason, timeSpent, daysSinceReg);

        foreach (var provider in _analyticsProviders)
        {
            provider.OnLevelFailed(level, reason, timeSpent, daysSinceReg);
        }
    }

    // Legacy methods for backward compatibility
    public void TrackLevelStart(string missionId)
    {
        int level = GetLevelNumberFromMissionId(missionId);
        int daysSinceReg = GetDaysSinceRegistration();
        TrackLevelStart(level, daysSinceReg);
    }

    public void TrackLevelComplete(string missionId)
    {
        int level = GetLevelNumberFromMissionId(missionId);
        int daysSinceReg = GetDaysSinceRegistration();
        // Note: time_spent is 0 for legacy calls - should be tracked separately
        TrackLevelComplete(level, 0, daysSinceReg);
    }

    private int GetLevelNumberFromMissionId(string missionId)
    {
        // Try to extract level number from mission ID (e.g., "Level_01" -> 1)
        if (string.IsNullOrEmpty(missionId))
            return 0;

        // Try to find number in the string
        string numberPart = System.Text.RegularExpressions.Regex.Match(missionId, @"\d+").Value;
        if (int.TryParse(numberPart, out int level))
            return level;

        return 0;
    }

    /// <summary>
    /// Track tutorial start event
    /// </summary>
    public void TrackTutorialStart(string tutorialName, int daysSinceReg)
    {
        // Firebase Analytics
        // Parameter[] firebaseParams = {
        //     new Parameter("tutorial_name", tutorialName),
        //     new Parameter("days_since_reg", daysSinceReg)
        // };
        // FirebaseAnalytics.LogEvent("tutorial_start", firebaseParams);

        // AppMetrica Analytics
        AppMetricaAnalytics.Instance.ReportTutorialStart(tutorialName, daysSinceReg);
    }

    /// <summary>
    /// Track tutorial complete event
    /// </summary>
    public void TrackTutorialComplete(string tutorialName, int daysSinceReg)
    {
        // Firebase Analytics
        // Parameter[] firebaseParams = {
        //     new Parameter("tutorial_name", tutorialName),
        //     new Parameter("days_since_reg", daysSinceReg)
        // };
        // FirebaseAnalytics.LogEvent("tutorial_complete", firebaseParams);

        // AppMetrica Analytics
        AppMetricaAnalytics.Instance.ReportTutorialComplete(tutorialName, daysSinceReg);
    }

    public void TrackTutorialStep(string stepName)
    {
        // Parameter[] parameters = {
        //     new Parameter("tutorial_step", stepName)
        // };
        // FirebaseAnalytics.LogEvent("tutorial_step", parameters);
    }

    // Legacy methods for backward compatibility
    public void TrackTutorialStart()
    {
        TrackTutorialStart("unknown", GetDaysSinceRegistration());
    }

    public void TrackTutorialComplete()
    {
        TrackTutorialComplete("unknown", GetDaysSinceRegistration());
    }
    
    // Overloads for convenience (calculate days_since_reg automatically)
    public void TrackTutorialStart(string tutorialName)
    {
        TrackTutorialStart(tutorialName, GetDaysSinceRegistration());
    }

    public void TrackTutorialComplete(string tutorialName)
    {
        TrackTutorialComplete(tutorialName, GetDaysSinceRegistration());
    }
    
    public void TrackPurchase(string productId, string productName, double price, string currency)
    {
        TrackPurchase(productId, productName, price, currency, GetDaysSinceRegistration());
    }
    

    /// <summary>
    /// Track purchase event
    /// </summary>
    public void TrackPuzzleComplete(string puzzleId)
    {
        LogEvent("puzzle_complete", new Dictionary<string, object>
        {
            { "puzzle_id", puzzleId }
        });
    }

    public void TrackBaseBuildingNewLevel(int newLevel)
    {
        LogEvent("base_building_level", new Dictionary<string, object>
        {
            { "level", newLevel }
        });
    }

    public void TrackPurchase(string productId, string productName, double price, string currency, int daysSinceReg)
    {
        // Firebase Analytics
        // Parameter[] firebaseParams = {
        //     new Parameter("product_id", productId),
        //     new Parameter("product_name", productName),
        //     new Parameter("price", price),
        //     new Parameter("currency", currency),
        //     new Parameter("days_since_reg", daysSinceReg)
        // };
        // FirebaseAnalytics.LogEvent("purchase", firebaseParams);

        // AppMetrica Analytics
        AppMetricaAnalytics.Instance.ReportPurchase(productId, productName, price, currency, daysSinceReg);
    }


} 
}
