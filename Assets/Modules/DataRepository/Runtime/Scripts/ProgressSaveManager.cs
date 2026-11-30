using UnityEngine;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using YTGameSDK;
#if FIREBASE_DEPENDENCIES
using Firebase.Firestore;
using Firebase.Extensions;
using Firebase.Auth;
#endif

namespace DataRepository
{
    // Custom contract resolver to ensure properties are always serialized in alphabetical order
    public class OrderedContractResolver : DefaultContractResolver
    {
        protected override IList<JsonProperty> CreateProperties(Type type, MemberSerialization memberSerialization)
        {
            var properties = base.CreateProperties(type, memberSerialization);
            return properties.OrderBy(p => p.PropertyName).ToList();
        }
    }


public class ProgressSaveManager<T> : MonoBehaviour where T : new()
{
    private static ProgressSaveManager<T> _instance;
    public static ProgressSaveManager<T> Instance => _instance;

    private const string EncryptionKey = "YourSecretKey123!@#"; // This should be a secure key in production
    private const string EncryptionIV = "InitializationV"; // This should be a secure IV in production
    private T _gameData;
    private const string SAVE_FILE_NAME = "gameData.dat";

    private const string LAST_CLOUD_DATA_HASH_KEY = "lastCloudDataHash.dat";
    private const string TUTORIAL_COMPLETED_KEY = "TutorialCompleted";
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
    private YTGameWrapper _ytGameWrapper;
    private bool _usePlayablesCloudBackend;
    private bool _cloudLoadRequested;
    private bool _cloudLoadCompleted;
    private bool _cloudLoadFailed;
    private bool _pendingCloudSave;
    private TaskCompletionSource<bool> _cloudLoadCompletion;
#endif
#if FIREBASE_DEPENDENCIES
    private FirebaseFirestore _firestore;
#endif

    public T GetGameData() => _gameData;

    public bool HasData => _gameData != null;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void Initialize()
    {
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
        throw new InvalidOperationException("Use InitializeAsync() when YT_PLYABLE cloud save is enabled.");
#else
        LoadGameDataFromLocalFile();
#endif
    }

    public Task InitializeAsync()
    {
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
        return LoadGameDataFromPlayablesCloudAsync();
#else
        LoadGameDataFromLocalFile();
        return Task.CompletedTask;
#endif
    }

#if FIREBASE_DEPENDENCIES
    private void InitializeFirestore()
    {
        _firestore = FirebaseFirestore.DefaultInstance;
    }
#endif
    private string CalculateDataHash<T>(T data)
    {
        using (var sha256 = SHA256.Create())
        {
            // Create a copy of the data without the hash field for consistent hashing
            var dataForHash = data;


            var json = JsonConvert.SerializeObject(dataForHash);

            Debug.Log("json: " + json);
            var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(json));

            var result = Convert.ToBase64String(hashBytes);
            Debug.Log("result: " + result);
            return result;
        }
    }

    private string Encrypt(string plainText)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = Encoding.UTF8.GetBytes(EncryptionKey.PadRight(32).Substring(0, 32));
            aes.IV = Encoding.UTF8.GetBytes(EncryptionIV.PadRight(16).Substring(0, 16));

            ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

            using (MemoryStream msEncrypt = new MemoryStream())
            {
                using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                {
                    swEncrypt.Write(plainText);
                }

                return Convert.ToBase64String(msEncrypt.ToArray());
            }
        }
    }

    private string Decrypt(string cipherText)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = Encoding.UTF8.GetBytes(EncryptionKey.PadRight(32).Substring(0, 32));
            aes.IV = Encoding.UTF8.GetBytes(EncryptionIV.PadRight(16).Substring(0, 16));

            ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

            using (MemoryStream msDecrypt = new MemoryStream(Convert.FromBase64String(cipherText)))
            using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
            using (StreamReader srDecrypt = new StreamReader(csDecrypt))
            {
                return srDecrypt.ReadToEnd();
            }
        }
    }

    public void CreateNewSaveData()
    {
        _gameData = new T();
        SaveGameData();
    }

    private void LoadGameDataFromLocalFile()
    {
        string filePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
        
        if (File.Exists(filePath))
        {
            try
            {
                string encryptedData = File.ReadAllText(filePath);
                string decryptedData = Decrypt(encryptedData);
                _gameData = JsonConvert.DeserializeObject<T>(decryptedData);
                Debug.Log("Game data loaded: " + _gameData);
                Debug.Log("Game data loaded: " + _gameData.GetType());
                Debug.Log("Game data loaded: " + _gameData.ToString());
                Debug.Log("Game data loaded: " + _gameData.GetHashCode());
                Debug.Log("Game data loaded: " + _gameData.GetHashCode());
            }
            catch (Exception e)
            {
                Debug.LogError($"Error loading game data: {e.Message}");
            }
        }
        else
        {
            Debug.Log("No game data found");
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
    private async Task LoadGameDataFromPlayablesCloudAsync()
    {
        _cloudLoadCompletion = new TaskCompletionSource<bool>();
        _cloudLoadFailed = false;
        _cloudLoadRequested = true;
        _cloudLoadCompleted = false;
        _pendingCloudSave = false;
        _usePlayablesCloudBackend = true;

        _ytGameWrapper = ResolveYTGameWrapper();
        if (_ytGameWrapper == null)
        {
            FailPlayablesCloudLoad("YTGameWrapper not found; cloud save is required.");
            await _cloudLoadCompletion.Task;
            return;
        }

        if (!_ytGameWrapper.InPlayablesEnv())
        {
            FailPlayablesCloudLoad("Not running in YouTube Playables environment; cloud save is required.");
            await _cloudLoadCompletion.Task;
            return;
        }

        _ytGameWrapper.SetOnLoadSaveErrorCallback(OnPlayablesCloudLoadFailed);
        _ytGameWrapper.LoadGameSaveData(OnPlayablesCloudDataLoaded);
        Debug.Log("ProgressSaveManager: requested Playables cloud load.");

        await _cloudLoadCompletion.Task;
    }

    private void FailPlayablesCloudLoad(string message)
    {
        if (_cloudLoadFailed)
        {
            return;
        }

        _cloudLoadFailed = true;
        _ytGameWrapper?.SendYTGameError(message);
        Debug.LogError($"ProgressSaveManager: {message}");
        _cloudLoadCompletion?.TrySetException(new InvalidOperationException(message));
    }

    private void CompletePlayablesCloudLoad()
    {
        _cloudLoadCompleted = true;
        _cloudLoadCompletion?.TrySetResult(true);

        if (_pendingCloudSave)
        {
            _pendingCloudSave = false;
            SaveGameDataToPlayablesCloud();
        }
    }

    private void OnPlayablesCloudLoadFailed(string errorMessage)
    {
        FailPlayablesCloudLoad($"Playables cloud load failed: {errorMessage}");
    }
#endif


    public void SaveGameData()
    {
        if (ShouldUsePlayablesCloudBackend())
        {
            if (!CanSaveToPlayablesCloud())
            {
                return;
            }

            SaveGameDataToPlayablesCloud();
            return;
        }

        SaveGameDataToLocalFile();
    }

    private void SaveGameDataToLocalFile()
    {
        string filePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
        
        try
        {
            string serializedData = JsonConvert.SerializeObject(_gameData);
            string encryptedData = Encrypt(serializedData);
            File.WriteAllText(filePath, encryptedData);
        }
        catch (Exception e)
        {
            Debug.LogError($"Error saving game data: {e.Message}");
        }
    }

    private bool ShouldUsePlayablesCloudBackend()
    {
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
        return _usePlayablesCloudBackend;
#else
        return false;
#endif
    }

    private bool CanSaveToPlayablesCloud()
    {
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
        if (!_cloudLoadRequested || _cloudLoadCompleted)
        {
            return true;
        }

        // Prevent first save write from overwriting cloud before load callback completes.
        _pendingCloudSave = true;
        Debug.Log("ProgressSaveManager: delaying cloud save until cloud load finishes.");
        return false;
#else
        return false;
#endif
    }

    private void SaveGameDataToPlayablesCloud()
    {
#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
        if (_ytGameWrapper == null)
        {
            Debug.LogError("ProgressSaveManager: YTGameWrapper missing; cloud save failed.");
            return;
        }

        try
        {
            string serializedData = JsonConvert.SerializeObject(_gameData);
            int status = _ytGameWrapper.SendGameSaveData(serializedData);
            if (status > 0)
            {
                string message = $"Playables cloud save failed with status {status}.";
                _ytGameWrapper.SendYTGameError(message);
                Debug.LogError($"ProgressSaveManager: {message}");
            }
        }
        catch (Exception e)
        {
            string message = $"Error saving Playables cloud game data: {e.Message}";
            _ytGameWrapper.SendYTGameError(message);
            Debug.LogError($"ProgressSaveManager: {message}");
        }
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR && YT_PLYABLE
    private YTGameWrapper ResolveYTGameWrapper()
    {
        GameObject wrapperObject = GameObject.Find("YTGameWrapper");
        if (wrapperObject != null && wrapperObject.TryGetComponent(out YTGameWrapper wrapperByName))
        {
            return wrapperByName;
        }

        return FindFirstObjectByType<YTGameWrapper>(FindObjectsInactive.Include);
    }

    private void OnPlayablesCloudDataLoaded(string cloudData)
    {
        if (_cloudLoadFailed)
        {
            return;
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(cloudData) && !string.Equals(cloudData, "null", StringComparison.OrdinalIgnoreCase))
            {
                T loadedData = JsonConvert.DeserializeObject<T>(cloudData);
                if (loadedData != null)
                {
                    _gameData = loadedData;
                    Debug.Log("ProgressSaveManager: loaded save data from Playables cloud.");
                }
                else
                {
                    Debug.Log("ProgressSaveManager: Playables cloud payload was empty after deserialization.");
                }
            }
            else
            {
                Debug.Log("ProgressSaveManager: no Playables cloud save found (new player).");
            }

            CompletePlayablesCloudLoad();
        }
        catch (Exception e)
        {
            FailPlayablesCloudLoad($"Error loading Playables cloud game data: {e.Message}");
        }
    }
#endif

    public void ClearAllSavedData()
    {
        string filePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
        string lastCloudDataHashPath = Path.Combine(Application.persistentDataPath, LAST_CLOUD_DATA_HASH_KEY);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        if (File.Exists(lastCloudDataHashPath))
        {
            File.Delete(lastCloudDataHashPath);
        }

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Debug.Log("All saved data has been cleared");
    }

    public bool IsTutorialCompleted()
    {
        return PlayerPrefs.GetInt(TUTORIAL_COMPLETED_KEY, 0) == 1;
    }

    public void SaveTutorialCompleted(bool completed)
    {
        PlayerPrefs.SetInt(TUTORIAL_COMPLETED_KEY, completed ? 1 : 0);
        PlayerPrefs.Save();
    }

    private bool isInSync = false;

#if FIREBASE_DEPENDENCIES
    public async Task<bool> SyncWithCloud(bool forceSync = false)
    {
        if(isInSync)
        {
            return false;
        }
        isInSync = true;
        var authManager = AuthServices.FirebaseAuthManager.Instance;
        if (!authManager.IsAuthenticated)
        {
            await authManager.Auth();
            if (!authManager.IsAuthenticated)
            {
                Debug.LogWarning("Cannot sync: User is not authenticated");
                isInSync = false;
                return false;
            }
        }

        try
        {
            string userId = authManager.CurrentUser.UserId;
            Debug.Log("Syncing with cloud: " + userId);
            DocumentReference docRef = _firestore.Collection("user_data").Document(userId);

            string lastCloudDataHash = "";
            if (File.Exists(Path.Combine(Application.persistentDataPath, LAST_CLOUD_DATA_HASH_KEY)))
            {
                lastCloudDataHash = File.ReadAllText(Path.Combine(Application.persistentDataPath, LAST_CLOUD_DATA_HASH_KEY));
            }

            if (forceSync)
            {
                await docRef.SetAsync(_gameData);
                File.WriteAllText(Path.Combine(Application.persistentDataPath, LAST_CLOUD_DATA_HASH_KEY), CalculateDataHash(_gameData));

                Debug.Log("Force sync upload to cloud");
                return true;
            }

            // Get cloud data
            DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();
            
            if (snapshot.Exists)
            {
                // Cloud data exists, compare hashes
                var cloudData = snapshot.ConvertTo<T>();
                string cloudDataHash = CalculateDataHash(cloudData);
                string lastCloudHash = lastCloudDataHash;

                Debug.Log("lastCloudHash: " + lastCloudHash);
                Debug.Log("cloudDataHash: " + cloudDataHash);

                if (string.IsNullOrEmpty(lastCloudHash) || !cloudDataHash.Equals(lastCloudHash))
                {
                    // Cloud data has changed since our last sync, update local data
                    _gameData = cloudData;
                        File.WriteAllText(Path.Combine(Application.persistentDataPath, LAST_CLOUD_DATA_HASH_KEY), cloudDataHash);
                        SaveGameData();
                    Debug.Log("Local data updated from cloud new Hash: " + cloudDataHash);
                }
                else
                {
                    if (!cloudDataHash.Equals(CalculateDataHash(_gameData)))
                    {
                        var newHash = CalculateDataHash(_gameData);
                        // Cloud data hasn't changed, update cloud with our local data
                       
                        await docRef.SetAsync(_gameData);
                        File.WriteAllText(Path.Combine(Application.persistentDataPath, LAST_CLOUD_DATA_HASH_KEY), newHash);
                         
                         
    
                        Debug.Log("Cloud data updated from local.new Hash: " + newHash);
                    }
                    else
                    {
                        Debug.Log("Cloud data is up to date");
                    }
                }
            }
            else
            {
                var newHash = CalculateDataHash(_gameData);
               
                // No cloud data, upload local data
                await docRef.SetAsync(_gameData);
                File.WriteAllText(Path.Combine(Application.persistentDataPath, LAST_CLOUD_DATA_HASH_KEY), newHash);

                Debug.Log("Initial cloud data uploaded");
                Debug.Log("Initial cloud data uploaded new Hash: " + newHash);
            }

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error syncing with cloud: {e.Message}");
            return false;
        }
        finally
        {
            isInSync = false;
        }
    }
#endif
    private void OnApplicationQuit()
    {
        // Ensure data is saved to disk when application quits
        SaveGameData();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        // Save when application is paused (e.g., when user switches apps on mobile)
        if (pauseStatus)
        {
            SaveGameData();
        }
    }

}
}