using System.Collections.Generic;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// 저장 관리 (2026-11-28 점검·수정, 사용자: "저장 문제가 좀 많았어, 저장 코드 다 보고 고쳐 줘")
// - 클라우드(Unity Cloud Save) + 기기 안 파일 두 곳에 저장해요
//   · 기기 파일: 저장할 때마다 바로 써요 (임시 파일에 쓰고 바꿔치기 + 직전 파일 .bak). 앱이 꺼지거나 백그라운드로 가도 남아요
//   · 클라우드: save_cloud_interval(30초)마다 + 앱이 백그라운드로 갈 때·끌 때. 예전엔 5초마다 올려서 요청이 많고, 끌 때 다 못 올리면 마지막 진행이 사라졌어요
// - 불러올 때: 클라우드와 기기 파일 중 더 최근 것을 써요 (savedAtUtcTicks). 클라우드를 못 읽으면 기기 파일로 이어서 하고,
//   그 판에선 클라우드에 올리지 않아요 (다른 기기의 더 최근 진행을 덮지 않게) → 다음에 켜서 클라우드를 읽으면 더 최근 쪽으로 맞춰요
// - 한 매니저의 Load/Save 에서 오류가 나도 나머지는 계속해요 (예전엔 하나가 터지면 저장 전체가 멈췄어요)
// - 자동 저장 시간은 게임 속도와 상관없이 실제 시간 (예전엔 Time.deltaTime 이라 일시정지 땐 저장이 멈추고, 빠르게 돌리면 너무 자주 저장했어요)
public class DataPersistenceManager : MonoBehaviour
{
    [Header("File Storage Config")]
    [SerializeField] private string fileName;
    [SerializeField] private bool useEncryption;

    public GameData gameData;
    private List<IDataPersistence> dataPersistenceObjects;

    public static DataPersistenceManager instance { get; private set; }

    private bool isReset = false;
    private bool isDataLoaded = false;
    private bool isLoadFailed = false;
    private bool isLoading = false;
    private bool cloudSaving = false, cloudPending = false;
    private bool cloudBlocked = false;   // 이번 판은 클라우드를 못 읽었어요 → 올리지 않아요 (기기 파일만)
    private bool isDeleting = false;     // 초기화 중 (지우는 동안 저장이 끼어들어 다시 올리지 않게)
    private string loadedPlayerId;       // 불러온 계정 (2026-11-28 점검: 로그아웃 → 다른 계정 로그인 사이에 앞 계정 진행이 새 계정 파일·클라우드에 저장될 수 있었어요)
    // 불러오다 오류 난 매니저: 저장도 건너뛰어요 (기본값으로 좋은 저장을 덮지 않게)
    private readonly HashSet<IDataPersistence> loadFailed = new HashSet<IDataPersistence>();

    private float autoSaveTimer = 0f, cloudTimer = 0f;
    private const float AUTO_SAVE_INTERVAL = 5f;

    private void Awake()
    {
        if(instance != null && instance != this) {
            Debug.LogError("Found more than one Data Persistence Manager in the scene.");
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    // 런타임에 만들어지는 매니저(리마스터 시스템)는 여기로 등록해요. 항상 목록 맨 뒤에서 불러오고 저장해요.
    private static readonly List<IDataPersistence> lateRegistered = new List<IDataPersistence>();

    public static void Register(IDataPersistence obj)
    {
        if(obj == null || lateRegistered.Contains(obj))
            return;
        lateRegistered.Add(obj);
        if(instance != null && instance.dataPersistenceObjects != null) {
            instance.dataPersistenceObjects.Remove(obj);
            instance.dataPersistenceObjects.Add(obj);
            if(instance.isDataLoaded && instance.gameData != null)
                if(!SafeLoad(obj, instance.gameData)) instance.loadFailed.Add(obj); else instance.loadFailed.Remove(obj);
        }
    }

    public bool IsDataLoaded => isDataLoaded && !isLoadFailed;
    public bool IsLoading => isLoading;   // 시작 로딩 화면이 저장 불러오기를 기다릴 때 (2026-12-01)

    private void Start()
    {
        dataPersistenceObjects = FindAllDataPersistenceObjects();
        ReorderPersistenceObjects();
        foreach(IDataPersistence obj in lateRegistered) {
            dataPersistenceObjects.Remove(obj);
            dataPersistenceObjects.Add(obj);
        }
    }

    // ---- 한 매니저씩 (오류가 나도 다음 매니저로)
    static bool SafeLoad(IDataPersistence obj, GameData data)
    {
        try { obj.LoadData(data); return true; } catch(System.Exception e) { Debug.LogError($"[DataPersistence] LoadData 오류 ({obj}): {e} — 이 매니저는 이번 판 저장하지 않아요"); return false; }
    }
    static void SafeSave(IDataPersistence obj, GameData data)
    {
        try { obj.SaveData(data); } catch(System.Exception e) { Debug.LogError($"[DataPersistence] SaveData 오류 ({obj}): {e}"); }
    }

    public async void LoadGame()
    {
        if(isLoading) {
            Debug.LogWarning("[DataPersistence] Load skipped: already loading.");
            return;
        }

        isLoading = true;
        isDataLoaded = false;
        isLoadFailed = false;
        cloudBlocked = false;

        try {
            // 네트워크가 잠깐 끊겨도 바로 포기하지 않게 3번까지 시도
            var loadResult = await CloudSaveManager.LoadDataOnCloud("GameData");
            for(int attempt = 1; attempt < 3 && !loadResult.Success; attempt++) {
                Debug.LogWarning($"[DataPersistence] Cloud load retry {attempt}");
                await System.Threading.Tasks.Task.Delay(1500 * attempt);
                loadResult = await CloudSaveManager.LoadDataOnCloud("GameData");
            }

            GameData local = ReadLocal();
            if(!loadResult.Success) {
                if(local == null) {
                    Debug.LogError("[DataPersistence] Cloud load failed and no local save. Save will be blocked to prevent overwrite.");
                    isLoadFailed = true;
                    return;
                }
                // 클라우드를 못 읽었어요 → 기기 파일로 이어서 해요. 이번 판은 클라우드에 안 올려요 (다른 기기의 진행을 덮지 않게)
                Debug.LogWarning("[DataPersistence] Cloud load failed → 기기 파일로 이어서 해요 (이번 판은 클라우드에 안 올려요)");
                gameData = local;
                cloudBlocked = true;
            } else if(!loadResult.HasData) {
                if(local != null) { Debug.Log("[DataPersistence] 클라우드에 저장이 없어 기기 파일을 써요"); gameData = local; cloudPending = true; }
                else { Debug.Log("[DataPersistence] No cloud save found. Creating new game data."); NewGame(); }
            } else {
                gameData = loadResult.Data;
                // 기기 파일이 더 최근이면 (지난번에 끌 때 클라우드에 다 못 올렸어요) 기기 파일을 쓰고 바로 올려요
                if(local != null && local.savedAtUtcTicks > gameData.savedAtUtcTicks + System.TimeSpan.TicksPerSecond) {
                    Debug.Log($"[DataPersistence] 기기 파일이 더 최근이에요 ({new System.DateTime(local.savedAtUtcTicks, System.DateTimeKind.Utc):u} > {new System.DateTime(System.Math.Max(0, gameData.savedAtUtcTicks), System.DateTimeKind.Utc):u}) → 기기 파일로 이어서 해요");
                    gameData = local;
                    cloudPending = true;
                }
            }
            EnsureGameDataValid();

            loadFailed.Clear();
            foreach(IDataPersistence dataPersistenceObj in dataPersistenceObjects) if(!SafeLoad(dataPersistenceObj, gameData)) loadFailed.Add(dataPersistenceObj);
            loadedPlayerId = CurrentPlayerId();

            isDataLoaded = true;
            Debug.Log("[DataPersistence] Load complete.");
        } finally {
            isLoading = false;
        }
    }

    public void NewGame()
    {
        gameData = new GameData();
        EnsureGameDataValid();
    }

    // 모든 매니저에서 모아 기기 파일에 바로 써요 (await 없이 끝나요 → 앱이 멈춰도 남아요). cloud = 클라우드에도 올릴지
    void CollectAndWriteLocal()
    {
        foreach(IDataPersistence dataPersistenceObj in dataPersistenceObjects) if(!loadFailed.Contains(dataPersistenceObj)) SafeSave(dataPersistenceObj, gameData);
        EnsureGameDataValid();
        gameData.savedAtUtcTicks = System.DateTime.UtcNow.Ticks;
        WriteLocal(gameData);
    }

    public async Task<bool> SaveGame() => await SaveGame(true);

    public async Task<bool> SaveGame(bool cloud)
    {
        if(!isDataLoaded) {
            Debug.LogWarning("[DataPersistence] Save blocked: data not loaded yet.");
            return false;
        }
        if(isLoadFailed) {
            Debug.LogWarning("[DataPersistence] Save blocked: previous load failed.");
            return false;
        }
        if(gameData == null) {
            Debug.LogWarning("[DataPersistence] Save blocked: gameData is null.");
            return false;
        }
        if(isDeleting || isReset) return false;
        string pid = CurrentPlayerId();
        if(pid != loadedPlayerId) {
            Debug.LogWarning("[DataPersistence] Save blocked: 불러온 계정과 지금 계정이 달라요 (다시 불러올 때까지 저장 안 해요)");
            return false;
        }

        CollectAndWriteLocal();
        if(!cloud || cloudBlocked) return true;
        cloudTimer = 0f;
        return await UploadCloud();
    }

    // 클라우드 올리기: 올리는 중에 또 부르면 끝난 뒤 한 번 더 (예전엔 그냥 건너뛰어서 백그라운드 저장이 빠졌어요)
    async Task<bool> UploadCloud()
    {
        if(cloudSaving) { cloudPending = true; return false; }
        cloudSaving = true;
        bool success = false;
        try {
            do {
                cloudPending = false;
                success = await CloudSaveManager.SaveDataOnCloud("GameData", gameData);
                if(!success) Debug.LogError("[DataPersistence] Cloud save failed. (기기 파일에는 저장돼 있어요)");
            } while(cloudPending && success);
        } finally {
            cloudSaving = false;
        }
        return success;
    }

    public async void SaveGameNow()
    {
        await SaveGame(true);
    }

    public async void DeleteGame()
    {
        isDeleting = true;   // 2026-11-28 점검: 지우는 동안 자동 저장이 다시 올리면 초기화가 되돌아갔어요
        for(int i = 0; i < 50 && cloudSaving; i++) await Task.Delay(100);   // 올리는 중이면 끝날 때까지 (최대 5초)
        bool deleted = await CloudSaveManager.DeleteSomeData("GameData");

        if(!deleted) {
            Debug.LogError("[DataPersistence] Delete failed.");
            isDeleting = false;
            return;
        }

        DeleteLocal();
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        isReset = true;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private async void Update()
    {
        if(!isDataLoaded || isLoadFailed || isReset)
            return;

        autoSaveTimer += Time.unscaledDeltaTime;
        cloudTimer += Time.unscaledDeltaTime;

        if(autoSaveTimer >= AUTO_SAVE_INTERVAL) {
            autoSaveTimer = 0f;
            bool cloudDue = cloudPending || cloudTimer >= Mathf.Max(10f, Tuning.Get("save_cloud_interval", 30f));
            await SaveGame(cloudDue);
        }
    }

    private async void OnApplicationPause(bool pauseStatus)
    {
        if(pauseStatus && !isReset) {
            await SaveGame(true);   // 기기 파일은 바로 써져요 (클라우드는 시간이 되면)
        }
    }

    private async void OnApplicationQuit()
    {
        if(!isReset) {
            await SaveGame(true);
        }
    }

    // ---- 기기 파일 (계정마다 따로)
    static string CurrentPlayerId()
    {
        try { if(Unity.Services.Authentication.AuthenticationService.Instance != null && Unity.Services.Authentication.AuthenticationService.Instance.IsSignedIn) return Unity.Services.Authentication.AuthenticationService.Instance.PlayerId ?? ""; } catch { }
        return "";
    }
    static string LocalPath()
    {
        string id = CurrentPlayerId();
        if(string.IsNullOrEmpty(id)) return null;   // 로그인 전엔 쓰지 않아요 (다른 계정과 섞이지 않게)
        foreach(var c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_');
        return Path.Combine(Application.persistentDataPath, $"gop_save_{id}.json");
    }

    static void WriteLocal(GameData data)
    {
        string path = LocalPath();
        if(path == null || data == null) return;
        try {
            string json = JsonUtility.ToJson(data);
            string tmp = path + ".tmp", bak = path + ".bak";
            File.WriteAllText(tmp, json);
            if(File.Exists(path)) {
                if(File.Exists(bak)) File.Delete(bak);
                File.Move(path, bak);
            }
            File.Move(tmp, path);
        } catch(System.Exception e) {
            Debug.LogError($"[DataPersistence] 기기 파일 저장 실패: {e.Message}");
        }
    }

    static GameData ReadLocal()
    {
        string path = LocalPath();
        if(path == null) return null;
        foreach(var p in new[] { path, path + ".bak" }) {   // 본 파일이 깨졌으면 직전 파일
            try {
                if(!File.Exists(p)) continue;
                var d = JsonUtility.FromJson<GameData>(File.ReadAllText(p));
                if(d != null) return d;
            } catch(System.Exception e) {
                Debug.LogWarning($"[DataPersistence] 기기 파일 읽기 실패 ({Path.GetFileName(p)}): {e.Message}");
            }
        }
        return null;
    }

    static void DeleteLocal()
    {
        string path = LocalPath();
        if(path == null) return;
        foreach(var p in new[] { path, path + ".bak", path + ".tmp" }) { try { if(File.Exists(p)) File.Delete(p); } catch { } }
    }

    private List<IDataPersistence> FindAllDataPersistenceObjects()
    {
        IEnumerable<IDataPersistence> persistenceObjects =
            FindObjectsOfType<MonoBehaviour>(true).OfType<IDataPersistence>();

        return new List<IDataPersistence>(persistenceObjects);
    }

    private void ReorderPersistenceObjects()
    {
        if(dataPersistenceObjects == null || dataPersistenceObjects.Count == 0)
            return;

        IDataPersistence weapons = dataPersistenceObjects
            .FirstOrDefault(x => x != null && x.ToString() == "Weapons (WeaponManager)");

        IDataPersistence player = dataPersistenceObjects
            .FirstOrDefault(x => x != null && x.ToString() == "Player (Player)");

        if(weapons != null) {
            dataPersistenceObjects.Remove(weapons);
            dataPersistenceObjects.Insert(0, weapons);
        }

        if(player != null) {
            dataPersistenceObjects.Remove(player);

            int insertIndex = Mathf.Min(1, dataPersistenceObjects.Count);
            dataPersistenceObjects.Insert(insertIndex, player);
        }
    }

    private void EnsureGameDataValid()
    {
        if(gameData == null) {
            gameData = new GameData();
        }

        gameData.UpgradeLevel_Weapon ??= new SerializableDictionary<string, int>();
        gameData.Stats_Level ??= new SerializableDictionary<string, int>();
        gameData.bossKilled_Number ??= new SerializableDictionary<string, int>();
        gameData.Stage_Cleared ??= new SerializableDictionary<string, bool>();
        gameData.Planet_Cleared ??= new SerializableDictionary<string, bool>();
        gameData.Equip_Amount ??= new SerializableDictionary<string, int>();
        gameData.Equip_Level ??= new SerializableDictionary<string, int>();
        gameData.Equip_IsEquiped ??= new SerializableDictionary<string, bool>();
        gameData.Equip_SetData ??= new SerializableDictionary<string, string>();
        gameData.Equip_UpgradeIndex ??= new SerializableDictionary<string, string>();
        gameData.UpgradeStone_Amount ??= new SerializableDictionary<string, int>();
        gameData.Loot_Amount ??= new SerializableDictionary<string, int>();
        gameData.Collection_KilledAmount ??= new SerializableDictionary<string, int>();
        gameData.Collection_Grade ??= new SerializableDictionary<string, int>();
        gameData.Collection_EarnDiamond ??= new SerializableDictionary<string, int>();
        gameData.currentQuest ??= new SerializableDictionary<string, int>();
        gameData.AchieveCondition ??= new SerializableDictionary<string, bool>();
        gameData.CompletedTab ??= new SerializableDictionary<string, bool>();
        gameData.DrillLevel ??= new SerializableDictionary<string, int>();
        gameData.DrillDamage ??= new SerializableDictionary<string, int>();
        gameData.TraitLevel ??= new SerializableDictionary<string, int>();
        gameData.MinerLevel ??= new SerializableDictionary<string, int>();
        gameData.railShopLevel ??= new SerializableDictionary<string, int>();
        gameData.minedStoneAmount ??= new SerializableDictionary<string, long>();
        gameData.possessedOre ??= new SerializableDictionary<string, long>();
        gameData.unminedOre ??= new SerializableDictionary<string, long>();
        gameData.railDrill_DamageLevel ??= new SerializableDictionary<string, int>();
        gameData.railDrill_AttackSpeedLevel ??= new SerializableDictionary<string, int>();
        gameData.railDrill_luckLevel ??= new SerializableDictionary<string, int>();
        gameData.buffLevel ??= new SerializableDictionary<string, int>();
        gameData.isUnlocked_Icon ??= new SerializableDictionary<string, bool>();
        gameData.isSelected_Icon ??= new SerializableDictionary<string, bool>();
        gameData.Shop_isBought ??= new SerializableDictionary<string, bool>();
        gameData.Shop_isActivate ??= new SerializableDictionary<string, bool>();
        gameData.Shop_leftTime ??= new SerializableDictionary<string, string>();
        gameData.notification_Bool ??= new SerializableDictionary<string, bool>();
        gameData.autoSelectedRailBool ??= new SerializableDictionary<string, bool>();
        gameData.augIds ??= new List<string>();
        gameData.augLevels ??= new List<int>();
        gameData.rebirthTree ??= new List<int>();
        gameData.freeRerollDate ??= "";

        if(gameData.lvl <= 0) gameData.lvl = 1;
        if(gameData.maxMoney <= 0) gameData.maxMoney = 500;
        if(gameData.Clicklevel <= 0) gameData.Clicklevel = 1;
        if(gameData.StageIndex <= 0) gameData.StageIndex = 1;
        if(gameData.DungeonTicket < 0) gameData.DungeonTicket = 0;
    }
}

// 날짜를 글로 저장·읽기 (2026-11-28 점검): 예전엔 DateTime.ToString()/Parse 로 기기 언어 형식(예: "2026-11-28 오후 3:21:05")을 썼어요.
//  기기 언어·지역이 바뀌거나 다른 기기에서 읽으면 Parse 가 실패해서 불러오기가 멈추거나(탐험) 매 프레임 오류가 났어요(기간 한정 상품)
//  → 새로 저장하는 건 언어와 상관없는 형식("o"), 읽을 땐 그 형식 → 지금 기기 형식 → 언어 무관 형식 순서로 시도하고, 다 실패하면 false
public static class SaveTime
{
    // 언어 정보가 없는 기기(invariant globalization)면 new CultureInfo 가 예외 → false
    static bool TryCulture(string s, string name, out System.DateTime t)
    {
        t = default;
        try { return System.DateTime.TryParse(s, new CultureInfo(name), DateTimeStyles.None, out t); } catch { return false; }
    }
    public static string Format(System.DateTime t) => t.ToString("o", CultureInfo.InvariantCulture);
    public static bool TryParse(string s, System.DateTimeKind assume, out System.DateTime t)
    {
        t = default;
        if(string.IsNullOrEmpty(s)) return false;
        if(System.DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out t) && s.Length >= 19 && s[10] == 'T') return true;   // "o" 형식
        if(System.DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out t) ||
           System.DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out t) ||
           TryCulture(s, "ko-KR", out t) || TryCulture(s, "en-US", out t)) {
            t = System.DateTime.SpecifyKind(t, assume);
            return true;
        }
        return false;
    }
}
