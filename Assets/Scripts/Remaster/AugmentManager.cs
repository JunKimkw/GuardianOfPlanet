using System;
using System.Collections.Generic;
using UnityEngine;

// 리마스터 핵심: 원정(무한 스테이지) 증강 / 축복 / 리롤 / 출격 무기 / 환생 / 기존 유저 보상
// 씬을 건드리지 않도록 게임 시작 시 코드로 생성돼요(Boot).
public partial class AugmentManager : MonoBehaviour, IDataPersistence
{
    public static AugmentManager Instance { get; private set; }

    public const int PullInterval = 5;
    public const int FreeRerollsPerDay = 3;
    public const int AdRerollsPerDay = 5;
    public const int DiamondRerollCost = 30;
    // 리롤 = 카드 자리마다 공짜 1번 + 광고 1번 = 최대 2번 (2026-12-02 사용자 "광고 한 번 + 무료 리롤 한 번 해서 총 두 번")
    //  두 번째는 광고 또는 다이아 30 중 하나 (사용자 12-02). 하루 무료 · 하루 광고 제한은 안 써요. 두 번째 자리는 리롤 주머니(환생 트리 · 기본총 전직) · 이번 창 공짜(넓은 시야 · 신의 하사품)가 있으면 그걸로 대신해요
    //  → 같은 날 사용자 "고르기 창마다 한 번씩으로 할까?" → 공짜는 고르기 창마다 1번 (아무 카드나) · 카드마다 최대 2번은 그대로
    //  → 다시 '카드마다 공짜 1' (사용자 12-02: 내 키워드 칸을 없애면서, 시뮬레이션 tools/reroll_mode_sim.js)
    static int RerollFreePerCard => Mathf.Max(0, Tuning.GetInt("reroll_free_per_card", 1));
    static int RerollFreePerPick => Mathf.Max(0, Tuning.GetInt("reroll_free_per_pick", 0));
    static int RerollMaxPerCard => Mathf.Max(1, Tuning.GetInt("reroll_max_per_card", 2));
    const float TreasureShare = 0.15f;
    const int PityLimit = 8;

    // 환생 트리: 0 행운, 1 출발 가속, 2 첫 선물
    // 환생 트리 (설계서 3-2): 4갈래 11칸. 번호는 저장 데이터 순서라 바꾸지 말고 뒤에만 추가해요.
    public static readonly string[] TreeNames = { "행운", "출발 가속", "첫 선물", "별의 가호", "리롤 주머니", "원정 수확", "관문의 선물", "강화석 수집", "먼지 수집", "천장 단축", "보스 사냥꾼" };
    // 5 = 원정 수확 (2026-11-28 사용자: 예비 실드 → 원정 골드·경험치, 최대 2 → 5, 가격 60 → 20 × 레벨)
    //  7 = 강화석 수집 (예전 먼지 수집) · 8 = 먼지 수집 (예전 가벼운 환생, 2026-11-28 사용자 "가벼운 환생 없애고, 먼지 수집 → 강화석 수집, 가벼운 환생 자리 → 먼지 더 주기 (먼지가 더 좋으니 뒤로)")
    public static readonly int[] TreeMax = { 10, 5, 3, 99, 3, 5, 1, 5, 4, 2, 5 };
    static readonly int[] TreeBaseCost = { 5, 20, 40, 0, 30, 20, 80, 25, 50, 60, 15 };
    // 원정 수확: 원정(행성 한 판 빼고)에서 적을 잡아 얻는 골드·경험치 × (1 + tree_loot_per × Lv)
    public static float TreeLootMul => Instance != null && Instance.loaded && !Instance.InPlanetRun ? 1f + Tuning.Get("tree_loot_per", 0.1f) * Instance.T(5) : 1f;
    // 갈래: 0 증강, 1 출발, 2 전투, 3 보상 (2026-11-28 사용자 "원정 피해 증가는 보상이 아니고, 골드·경험치가 보상")
    //  전투 = 별의 가호 → 보스 사냥꾼 → 관문의 선물 · 보상 = 원정 수확 → 먼지 수집 → 가벼운 환생
    public static readonly int[] TreeBranch = { 0, 1, 1, 2, 0, 3, 2, 3, 3, 0, 2 };
    public static readonly string[] BranchNames = { "증강", "출발", "전투", "보상" };
    // 먼저 찍어야 하는 칸 (-1 = 없음)
    public static readonly int[] TreeRequires = { -1, -1, 1, -1, 0, -1, 10, 5, 7, 4, 3 };   // 관문의 선물 ← 보스 사냥꾼 ← 별의 가호 · 먼지 수집 ← 원정 수확 (2026-11-28 갈래 바꿈)
    public const int StarPowerNode = 3;
    int T(int node) => node < tree.Length ? tree[node] : 0;
    public bool TreeUnlocked(int node) => TreeRequires[node] < 0 || T(TreeRequires[node]) > 0;
    public float BossDamageMul => 1f + 0.1f * T(10);
    // 별의 가호: 원정 피해 ×1.15 / 레벨 (환생할수록 확실히 강해지는 축)
    // 최대 레벨을 넘게 찍어 둔 예전 저장은 효과만 최대까지 (레벨은 그대로 둬요)
    public float StarPowerMultiplier => Mathf.Pow(RemasterBalance.StarPowerPerLevel, Mathf.Min(RemasterBalance.StarPowerMax, tree.Length > StarPowerNode ? tree[StarPowerNode] : 0));
    public static int TreeMaxOf(int node) => node == StarPowerNode ? Mathf.Min(TreeMax[node], RemasterBalance.StarPowerMax) : TreeMax[node];

    RemasterUI ui;
    bool loaded;
    bool pendingMigrationJump;
    long migrationGift;
    bool pendingRebirthStart;
    int rebirthStartStage;
    int expStartStage = 1;   // 이번 원정을 출발한 스테이지 (환생 조건에 써요, 2026-12-01)
    int expRunTop;           // 이번 원정에서 올라간 가장 높은 스테이지 (추락 뒤 다시 깬 스테이지 = 보상 없음, 2026-12-01 증강 v3 2단계)
    bool debugAllBlessings;

    // ---- 원정 상태 (저장)
    readonly Dictionary<string, int> levels = new Dictionary<string, int>();
    readonly List<string> order = new List<string>();
    long expKills;
    int expBossKills;
    float soulStack, slaughterStack, wraithStack, stardustSizeStack;
    int blessing = -1;
    int rerollBag;
    int pity;
    SideWeapon extraWeapon = SideWeapon.None;
    // 합체로 흡수된 B 무기 → 그 칸에 새로 고른 무기 (None = 아직 안 고름 / 고를 무기 없음). 원정마다 초기화 (WeaponAugments.cs AbsorbFusionB)
    readonly Dictionary<SideWeapon, SideWeapon> fusionSlots = new Dictionary<SideWeapon, SideWeapon>();
    bool loadoutSet;
    SideWeapon loadoutLeft = SideWeapon.None, loadoutRight = SideWeapon.None;
    bool pendingSetup;
    string freeRerollDate = "";
    int freeRerollsUsed, adRerollsUsed;

    // ---- 영구 상태 (저장)
    long stardust;
    int[] tree = new int[TreeNames.Length];
    int bestStage;
    int rebirthCount;

    // ---- 뽑기 진행
    int pendingPulls;
    bool pullShowing;
    readonly List<AugmentDef> shownAugs = new List<AugmentDef>();   // 고를 수 있는 카드 (2026-11-25: 3장 중 하나)
    readonly List<int> shownRerolls = new List<int>();             // 카드 자리마다 리롤한 수 (2026-12-02: 공짜 1 + 광고 1 = 최대 2)


    // ---- 화면 일시정지 (UI용)
    int pauseCount;
    float pausedScale = 1f;

    #region 생성 / 등록
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(Instance != null)
            return;
        if(FindAnyObjectByType<DataPersistenceManager>() == null)
            return; // 게임 씬이 아니면 만들지 않음
        var go = new GameObject("RemasterSystems");
        go.AddComponent<AugmentManager>();
    }

    void Awake()
    {
        if(Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        HoldPopups = false;   // 에디터에서 플레이를 다시 시작해도 남지 않게 (소행성대)
#if UNITY_EDITOR
        // 플레이를 시작할 때 테스트 모드(적 무적 · 스테이지 멈춤) · 적 3배 · 연습장 적 무적은 꺼진 채로 (dev_test_start 1 = 예전처럼 켜고 시작)
        //  Reload Domain 을 꺼 둬서 static 값이 지난 플레이 것으로 남아요 → 여기서 매번 맞춰요
        DebugTestMode = DebugManyEnemies = Tuning.Get("dev_test_start", 0f) > 0f;
        DebugArenaInvincible = false;
#endif
        ui = gameObject.AddComponent<RemasterUI>();
        gameObject.AddComponent<OfflineProgress>();
        gameObject.AddComponent<AsteroidZone>();   // 소행성대 (강화석 부가 요소, 2026-11-30)
        DataPersistenceManager.Register(this);
    }
    #endregion

    #region 조회용 값
    public bool Loaded => loaded;
    public long Stardust => stardust;
    public void AddStardust(long n) { if(n > 0) stardust += n; }   // 행성 버프 트리 '보스 먼지' · '관문 먼지' (2026-11-30)
    public int BestStage => bestStage;
    public int RebirthCount => rebirthCount;
    public readonly HashSet<int> RankRewardClaimed = new HashSet<int>();   // 랭킹 등급 첫 도달 보상 (RankingTierUI.cs, 저장됨)
    public int Blessing => blessing;
    public SideWeapon LoadoutLeft => loadoutLeft;
    public SideWeapon LoadoutRight => loadoutRight;
    public SideWeapon ExtraWeapon => extraWeapon;
    public long ExpeditionKills => expKills;

    // 오프라인 진행으로 넘은 스테이지의 처치·보스 수 (누적 증강에 반영)
    public void AddOfflineKills(long kills, int bosses)
    {
        expKills += kills;
        expBossKills += bosses;
    }

    public bool IsLoaded => loaded;

    // ---- 신의 관문 (처음 이긴 관문 번호 = 스테이지/50)
    readonly HashSet<int> clearedGates = new HashSet<int>();
    public bool IsGateCleared(int gateNumber) => clearedGates.Contains(gateNumber);
    public static long GateDiamondReward(int gateNumber) => 100 + 20L * (gateNumber - 1);

    public void OnGateCleared(int stage)
    {
        int gate = ExpeditionZones.GateNumber(stage);
        if(AugmentDefs.V3) { OnGateClearedV3(); BuildRuleOffer(); }   // 신의 하사품 + 규칙 카드 2장 중 1장 (5단계)
        if(T(6) > 0) QueuePull(1);   // 환생 트리 "관문의 선물": 관문을 이길 때마다 증강 1개
        string god = ExpeditionZones.PlanetName(ExpeditionZones.Zone(stage)) + "의 신";
        var unlockBefore = UnlockSnapshot();   // 증강 v3: 관문 첫 돌파로 새로 열린 증강 한 줄
        if(!clearedGates.Add(gate)) {
            ui.Toast($"{god} 처치!", new Color(1f, 0.85f, 0.4f));
            return;
        }
        long dia = GateDiamondReward(gate);
        GameManager.SetDiamond((int)Mathf.Min(int.MaxValue, dia));
        ui.Toast($"신의 관문 첫 돌파! {god} 처치\n다이아 +{dia}" + NewUnlockLine(unlockBefore), new Color(1f, 0.85f, 0.4f), true);
    }

    // 예전 세이브: 깬 행성은 그 구간의 관문도 깬 것으로 (설계서 2-2)
    void MigrateGatesFromPlanets()
    {
        var sm = StageManager.instance;
        if(sm == null || sm.planets == null) return;
        for(int z = 0; z < ExpeditionZones.ArtZoneCount && z < sm.planets.Count; z++)   // 예전 행성 14개만
            if(sm.planets[z] != null && sm.planets[z].PlanetCleared) clearedGates.Add(z + 1);
    }
    public RemasterUI UI => ui;
    // 화면에 보여 줄 가진 증강 = 지금 판(aug_v3)에 있는 것만. 다른 판 증강은 order · levels 에 보관만 해요 (저장도 그대로)
    readonly List<string> activeOrder = new List<string>();
    int activeOrderFrame = -1;
    public IReadOnlyList<string> OwnedOrder {
        get {
            if(activeOrderFrame != Time.frameCount) {
                activeOrderFrame = Time.frameCount;
                activeOrder.Clear();
                foreach(var id in order) if(AugmentDefs.Get(id) != null) activeOrder.Add(id);
            }
            return activeOrder;
        }
    }
    public int TreeLevel(int node) => tree[node];

    // 지금 판(aug_v3)에 없는 증강은 0 (판을 바꾼 채로 이어 해도 다른 판 카드 효과가 안 섞이게)
    //  같은 id 인데 최대 레벨이 달라졌으면 (예: 정조준 예전 ★5 → v3 ★3) 쓸 때만 잘라요 — 저장된 레벨은 그대로라 판을 되돌리면 원래대로
    public int Level(string id)
    {
        if(!levels.TryGetValue(id, out int l)) return 0;
        var d = AugmentDefs.Get(id);
        return d == null ? 0 : Mathf.Min(l, MaxLv(d));   // 금지된 지식 = 키워드 카드 최대 +1
    }
    int RawLevel(string id) => levels.TryGetValue(id, out int l) ? l : 0;   // 저장용 (다른 판 증강 · 잘리기 전 레벨 그대로)

    int CurrentStage => InfiniteStage.Instance != null ? InfiniteStage.Instance.CurrentStage : 1;

    public bool EffectsActive {
        get {
            if(!loaded) return false;
            if(StageManager.instance != null && StageManager.instance.isInStage)
                return planetSnap != null;   // 행성: 한 판(PlanetRun.cs) 중에만 증강이 켜져요 (2026-11-25)
            if(InfiniteStage.Instance == null || !InfiniteStage.Instance.IsRunning)
                return false;
            return true;
        }
    }

    #endregion

    #region 무기 / 출격
    WeaponBase SideWeaponOf(SideWeapon w) => WeaponManager.instance != null ? WeaponManager.instance.GetSideWeapon(w) : null;

    public int WeaponLevel(SideWeapon w)
    {
        var weapon = SideWeaponOf(w);
        return weapon != null ? weapon.UpgradeLevel : 0;
    }

    GameObject WeaponObject(SideWeapon w)
    {
        var weapon = SideWeaponOf(w);
        return weapon != null ? weapon.gameObject : null;
    }

    public bool Owned(SideWeapon w) => w != SideWeapon.None && WeaponLevel(w) > 0;

    // 출격 중인지 (합체 교체 포함): B 무기로 합체했고 A 가 출격 칸에 없으면, B 대신 A 가 출격해요 (WeaponAugments.cs 양쪽 합체)
    public bool IsEquipped(SideWeapon w)
    {
        if(w == SideWeapon.None) return false;
        foreach(var f in AugmentDefs.Fusions) {
            if(!SwappedIn(f)) continue;
            if(f.b == w) return false;   // 합체 재료로 들어간 B
            if(f.a == w) return Owned(w);   // B 자리에 들어온 A
        }
        return RawEquipped(w);
    }

    // 우주선 그림에 붙일 무기 (PixelShip.cs, 2026-12-04 사용자 "원정 · 행성에서도 우주선에 장착되게")
    //  m[0] = 왼쪽 칸 (우주선 코 옆 양쪽) · m[1] = 오른쪽 칸 (날개 뒤쪽 양쪽) · m[2] = 추가 무기 (등 가운데). 실제로 켜지는 무기(Owned && IsEquipped)만,
    //  합체 교체 · 개발용 출격처럼 칸에 없는 무기는 빈 자리에 차례로 (넘치면 안 그려요)
    public void ShipMounts(SideWeapon[] m)
    {
        m[0] = m[1] = m[2] = SideWeapon.None;
        if(!loaded) return;
        SideWeapon[] raw = { loadoutLeft, loadoutRight, extraWeapon };
        for(int i = 0; i < 3; i++) if(Owned(raw[i]) && IsEquipped(raw[i]) && Array.IndexOf(m, raw[i]) < 0) m[i] = raw[i];
        foreach(SideWeapon w in Enum.GetValues(typeof(SideWeapon))) {
            if(w == SideWeapon.None || !Owned(w) || !IsEquipped(w) || Array.IndexOf(m, w) >= 0) continue;
            for(int i = 0; i < 3; i++) if(m[i] == SideWeapon.None) { m[i] = w; break; }
        }
    }

    // 출격 칸 기준 (합체 교체 전)
    bool RawEquipped(SideWeapon w)
    {
        if(w == SideWeapon.None) return false;
        if(fusionSlots.ContainsKey(w)) return false;            // 합체로 흡수된 B
        if(fusionSlots.ContainsValue(w)) return Owned(w);       // 그 칸에 새로 고른 무기
        if(debugPickMode) return Owned(w) && debugPicked.Contains(w);   // 개발용: 테스트 창에서 고른 무기만
        if(debugEquipAll && Owned(w)) return true;   // 개발용: 가진 무기 전부 출격
        return w == loadoutLeft || w == loadoutRight || w == extraWeapon;
    }

    public List<SideWeapon> OwnedWeapons()
    {
        var list = new List<SideWeapon>();
        foreach(SideWeapon w in Enum.GetValues(typeof(SideWeapon)))
            if(Owned(w)) list.Add(w);
        list.Sort((a, b) => WeaponLevel(b).CompareTo(WeaponLevel(a)));
        return list;
    }

    // 출격 칸 정리: 안 가진 무기·같은 무기는 빼요.
    //  (2026-11-25 사용자: 기본총 하나로 출발 → 정한 스테이지에 무기) 예전엔 빈 칸을 가진 무기로 자동으로 채웠는데,
    //  이제 빈 칸은 TryWeaponSlotPick 에서 스테이지가 되면 카드로 골라요
    void EnsureLoadout()
    {
        if(planetSnap != null) return;   // 행성 한 판: 행성 무기는 원정에서 못 쓰는 무기여도 그대로 (2026-11-25 버그: 쌍발총이 바로 빠졌어요)
        // 행성을 안 깬 무기는 원정에서 빼요 (2026-11-25). 빠질 때 콘솔에 남겨요 (2026-12-04 사용자 "무기 고르기가 계속 떠요" 추적용)
        if(loadoutLeft != SideWeapon.None && !ExpeditionUsable(loadoutLeft)) { Debug.Log($"[무기 칸] 왼쪽 {loadoutLeft} 빠짐 (Lv.{WeaponLevel(loadoutLeft)}, 원정에서 못 씀)"); loadoutLeft = SideWeapon.None; }
        if(loadoutRight != SideWeapon.None && !ExpeditionUsable(loadoutRight)) { Debug.Log($"[무기 칸] 오른쪽 {loadoutRight} 빠짐 (Lv.{WeaponLevel(loadoutRight)}, 원정에서 못 씀)"); loadoutRight = SideWeapon.None; }
        if(loadoutLeft == loadoutRight) loadoutRight = SideWeapon.None;
        loadoutSet = true;
    }

    // 행성 능력치 카드 (WeaponBase.HitDamage · RollCrit)
    public static float PlanetCardDamage { get { var m = Instance; return m == null || m.planetSnap == null ? 1f : 1f + AugmentDefs.PlPower(m.Level("pl_power")); } }
    public static float PlanetCardCrit { get { var m = Instance; return m == null || m.planetSnap == null ? 0f : AugmentDefs.PlCrit(m.Level("pl_crit")); } }

    // ---- 무기 칸 열기 (2026-11-25 사용자 결정)
    //  기본총 하나로 출발 → weapon_slot1_stage(10)·weapon_slot2_stage(25)스테이지가 되면 가진 무기 중 무작위 weapon_choice_count(3)장에서 하나를 골라요.
    //  환생 출발 가속으로 그 뒤 스테이지에서 출발하면 출발하자마자 칸 수만큼 차례로 골라요
    public static int WeaponSlotStage(int i) => i == 0 ? Tuning.GetInt("weapon_slot1_stage", 10) : Tuning.GetInt("weapon_slot2_stage", 25);
    public int OpenWeaponSlots => (CurrentStage >= WeaponSlotStage(0) ? 1 : 0) + (CurrentStage >= WeaponSlotStage(1) ? 1 : 0);
    bool weaponPickShowing;
    string weaponPickWhy;   // 칸이 열렸는데 못 띄운 까닭 (바뀔 때만 콘솔에 남겨요, 2026-11-25 "10스테이지에서 무기 카드가 안 떠요" 추적용)
    void WeaponPickSkip(string why)
    {
        if(why == weaponPickWhy) return;
        weaponPickWhy = why;
        if(why != null) Debug.Log($"[무기 칸] {CurrentStage}스테이지: 무기 카드를 못 띄웠어요 — {why} (왼쪽 {loadoutLeft}, 오른쪽 {loadoutRight}, 추가 {extraWeapon})");
    }
    void TryWeaponSlotPick()
    {
        // (2026-11-25) 룰렛은 뜨는데 무기 카드는 안 떠서, 룰렛에 없는 조건(시작 화면·개발용 무기 고르기·전부 출격)을 뺐어요.
        //  이 함수는 LateUpdate 에서 EffectsActive(원정 전투 중, 스테이지 모드 아님)일 때만 불려요
        if(weaponPickShowing || ui.Busy) return;
        if(DebugArena || MeasureScene != null) return;   // 연습장·측정 중엔 안 물어봐요
        int filled = (loadoutLeft != SideWeapon.None ? 1 : 0) + (loadoutRight != SideWeapon.None ? 1 : 0);
        int open = OpenWeaponSlots;
        if(filled >= open) {
            // 10스테이지에 들어왔는데 이미 칸이 다 차 있으면 (예전 규칙으로 시작한 원정) 한 번 남겨요
            if(CurrentStage == WeaponSlotStage(0) && filled > 0) WeaponPickSkip("10스테이지 전에 이미 무기가 장착돼 있어요 (End 로 새 원정을 시작했나요?)");
            return;
        }
        var pool = FreeWeaponsForExtra();   // 가진 무기 중 출격·합체 재료가 아닌 것
        if(pool.Count == 0) { WeaponPickSkip($"고를 무기가 없어요 (산 무기 {OwnedWeapons().Count}개, 그중 행성을 깬 무기만 원정에서 써요)"); return; }
        WeaponPickSkip(null);
        for(int i = pool.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
        int n = Mathf.Max(1, Tuning.GetInt("weapon_choice_count", 3));
        if(pool.Count > n) pool.RemoveRange(n, pool.Count - n);
        weaponPickShowing = true;
        PauseForUI();
        Debug.Log($"[무기 칸] {CurrentStage}스테이지: 무기 카드 띄움 (칸 {filled}/{open} · 왼쪽 {loadoutLeft} · 오른쪽 {loadoutRight} · 후보 {string.Join(",", pool)})");
        ui.ShowWeaponChoice("새 무기", pool, w => {
            if(w != SideWeapon.None) {
                if(loadoutLeft == SideWeapon.None) loadoutLeft = w;
                else if(loadoutRight == SideWeapon.None) loadoutRight = w;
            }
            Debug.Log($"[무기 칸] 고름 {w} → 왼쪽 {loadoutLeft} · 오른쪽 {loadoutRight}");
            loadoutSet = true;
            weaponPickShowing = false;
            ResumeFromUI();
            ui.RefreshHUD();
        }, filled, $"{WeaponSlotStage(filled)}스테이지");
    }

    public void SetLoadout(SideWeapon left, SideWeapon right)
    {
        loadoutLeft = left;
        loadoutRight = right == left ? SideWeapon.None : right;
        loadoutSet = true;
    }

    // 화면 줌 (2026-11-25 사용자: "줌 아웃, 적이 이동하는 거리가 짧아 보여서"): 씬의 카메라 크기 7 → camera_size.
    //  적이 나오는 자리·화면 밖 판정은 모두 카메라 크기를 따라가서 같이 넓어져요
    void ApplyCameraSize()
    {
        var gm = GameManager.instance;
        var cam = gm != null ? gm.mainCamera : null;
        if(cam == null || !cam.orthographic) return;
        float want = Mathf.Clamp(Tuning.Get("camera_size", 9.5f), 4f, 20f);
        if(!Mathf.Approximately(cam.orthographicSize, want)) cam.orthographicSize = want;
    }

    float loadoutCheckTimer;
    void LateUpdate()
    {
        ApplyCameraSize();
        if(!loaded || WeaponManager.instance == null)
            return;
        loadoutCheckTimer -= Time.unscaledDeltaTime;
        if(loadoutCheckTimer <= 0f) {
            loadoutCheckTimer = 0.5f;
            EnsureLoadout();
            if(EffectsActive && pauseCount == 0) ApplyJobStart();   // 전직 '시작 증강' (무기가 판에 들어오면)
            if(EffectsActive && pauseCount == 0 && !pullShowing && planetSnap != null) TryPlanetLevelUp();   // 행성 한 판 (PlanetRun.cs)
            else if(EffectsActive && pauseCount == 0 && !pullShowing && !HoldPopups && !ui.WindowOpen) {   // 소행성대에 있거나 위쪽 창(공지 · 출석 등)이 열려 있으면 기다려요 — 한 번에 한 창씩 (PopupQueueUI.cs)
                ResumeEmptyFusionSlot();   // 흡수된 B 칸이 비어 있으면 다시 고르게
                TryWeaponSlotPick();       // 무기 칸이 열렸으면 고르게 (증강 뽑기보다 먼저 나오면 새 무기 증강도 그 뽑기에 나와요)
                // 쌓아 둔 증강 뽑기 (소행성대에서 돌아왔을 때 · 저장에서 불러왔을 때) — 하나 고르면 AcceptShown 이 다음 것을 이어서 띄워요
                if(pendingPulls > 0 && !weaponPickShowing && pauseCount == 0 && !ui.Busy) ShowNextPull();
                if(!pullShowing && !weaponPickShowing && pauseCount == 0) TryShowRuleOffer();   // 규칙 카드 (신의 관문 보상, 5단계)
                if(!pullShowing && !weaponPickShowing && pauseCount == 0) TryShowRewrite();   // 다시 쓰기 (12-02)
                if(!pullShowing && !weaponPickShowing && pauseCount == 0) TryShowRoulette();   // 기본총 룰렛
            }
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugArenaTick();   // 연습장: 죽은 적 다시 채우기
#endif
        foreach(SideWeapon w in Enum.GetValues(typeof(SideWeapon))) {
            if(w == SideWeapon.None) continue;
            var go = WeaponObject(w);
            if(go == null) continue;
            bool active = Owned(w) && IsEquipped(w);
            if(go.activeSelf != active)
                go.SetActive(active);
        }
    }
    #endregion

    #region 축복
    // 축복 · 원정 준비 창 없앰 (2026-12-02 사용자 "가 — 축복이랑 원정 준비 창 없애 줘"): 환생하면 바로 출발 · 키워드 카드 2배 없음
    //  주 키워드 (출발 증강 · 첫 선물) = 지난 원정에서 가장 많이 가진 키워드 (StartKeywordV3) · 신은 관문에서 전설 증강을 여는 걸로 남아요
    //  aug_blessing 1 = 예전처럼 (원정 준비 창 · 축복 ×2 · 데메테르 풍요 30%)
    public static bool BlessingsOn => Tuning.Get("aug_blessing", 0f) > 0f;
    // 계열마다 정해진 신의 관문을 처음 이기면 그 신의 축복이 열려요 (예전 행성 클리어는 관문으로 옮겨져 있어요)
    public static string BlessingPlanetName(AugTag t)
    {
        int gate = AugmentDefs.BlessingGate(t);
        return gate > 0 ? $"{gate}번째 관문 ({ExpeditionZones.PlanetName(gate - 1)})" : "";
    }

    public bool BlessingUnlocked(AugTag t)
    {
        if(debugAllBlessings) return true;
        int gate = AugmentDefs.BlessingGate(t);
        return gate > 0 && IsGateCleared(gate);
    }

    public void SetBlessing(int tagIndex) => blessing = tagIndex;
    #endregion

    #region 일시정지 (팝업용)
    public bool UIPaused => pauseCount > 0;
    public float PausedScale { get => pausedScale; set => pausedScale = value; }

    public void PauseForUI()
    {
        if(pauseCount == 0) {
            pausedScale = Time.timeScale > 0.01f ? Time.timeScale : GameManager.SpeedBase;
            Time.timeScale = 0.0000001f;
        }
        pauseCount++;
    }

    // 창을 한꺼번에 닫을 때: 멈춤을 전부 풀어요
    public void ResumeAllUI()
    {
        if(pauseCount <= 0) return;
        pauseCount = 0;
        Time.timeScale = pausedScale;
    }

    public void ResumeFromUI()
    {
        if(pauseCount <= 0) return;
        pauseCount--;
        if(pauseCount == 0)
            Time.timeScale = pausedScale;
    }
    #endregion


    #region 뽑기
    public void QueuePull(int n)
    {
        pendingPulls += n;
        if(!pullShowing && !HoldPopups && !ui.WindowOpen) ShowNextPull();   // 소행성대에 있거나 다른 창이 열려 있으면 쌓아만 둬요 (LateUpdate 가 이어서 띄워요)
    }

    // 오프라인 (앱을 껐다 켰을 때) 쌓인 고르기 · 룰렛을 창 없이 바로 받아요 (2026-12-02 사용자 "자동으로 받기로 해 줘 그리고 룰렛도 자동으로 다 되게")
    //  고르기 = 굴려서 가장 좋은 카드 (BestChoice — 켜 둔 채 자리 비움 30초 자동 받기와 같은 규칙) → '자동으로 받은 증강' 요약 카드 (돌아와서 처음 누를 때)
    //  룰렛 = 결과만 (GrantSkippedRoulettes 처럼) → 돌려주는 한 줄을 '자리를 비운 동안' 알림에 붙여요 (OfflineProgress)
    //  무기 칸 고르기 = 무작위 (12-04) · 규칙 카드 · 다시 쓰기는 그대로 창으로 · offline_auto 0 = 예전 (돌아와서 하나씩 직접)
    public static bool OfflineAutoOn => Tuning.Get("offline_auto", 1f) > 0f;
    public string AutoResolvePending()
    {
        if(!OfflineAutoOn || planetSnap != null || !loaded) return "";
        int guard = 0, auto = 0;
        while(pendingPulls > 0 && guard++ < 300) {   // 풍년으로 늘어난 고르기도 이 고리에서
            if(AugmentDefs.V3) BeginPullV3(); else pullFreeRerolls = RerollFreePerPick;
            var choices = RollChoices(null);
            if(choices.Count == 0) { pendingPulls = 0; stardust += 5; break; }   // 다 최대 레벨 = ShowNextPull 과 같게 (별의 먼지 +5)
            pendingPulls--;
            var def = choices[Mathf.Clamp(BestChoice(choices), 0, choices.Count - 1)];
            int from = Level(def.id);
            Apply(def, true);
            if(AugmentDefs.V3) AfterAcceptV3(def);
            ui.AwayAddAuto(def, from);
            auto++;
        }
        pullFreeRerolls = 0;
        if(auto > 0) { Debug.Log($"[증강] 자리 비운 동안 자동으로 {auto}개 받음 (가장 좋은 카드)"); ui.AwRefreshIfOpen(); }
        var got = new List<string>();
        while(pendingRoulettes > 0) {
            pendingRoulettes--;
            string id = SpinRoulette();
            rouletteResults.Add(id);
            got.Add(id);
        }
        // 무기 칸 고르기 = 가진 무기 중 무작위 (2026-12-04 사용자 "오프라인 중에는 그냥 랜덤 무기 선택해줘")
        var newW = new List<string>();
        if(!DebugArena && MeasureScene == null) {
            int open = OpenWeaponSlots;
            for(int g = 0; g < 2; g++) {
                int filled = (loadoutLeft != SideWeapon.None ? 1 : 0) + (loadoutRight != SideWeapon.None ? 1 : 0);
                if(filled >= open) break;
                var pool = FreeWeaponsForExtra();
                if(pool.Count == 0) break;
                var w = pool[UnityEngine.Random.Range(0, pool.Count)];
                if(loadoutLeft == SideWeapon.None) loadoutLeft = w; else loadoutRight = w;
                loadoutSet = true;
                newW.Add(AugmentDefs.WeaponName(w));
                Debug.Log($"[무기 칸] 자리 비운 동안 무작위로 {w} → 왼쪽 {loadoutLeft} · 오른쪽 {loadoutRight}");
            }
        }
        ui.RefreshHUD();
        var lines = new List<string>();
        if(got.Count > 0) lines.Add($"기본총 룰렛 {got.Count}번 · {ui.RlSummary(got)}");
        if(newW.Count > 0) lines.Add("새 무기 " + string.Join(" · ", newW));
        return string.Join("\n", lines);
    }

    // 원정 위를 덮는 화면(소행성대)에 있는 동안: 증강 뽑기 · 기본총 룰렛 · 무기 칸 고르기를 띄우지 않고 쌓아 둬요. 원정은 계속 돌아요.
    //  전투로 돌아오면(false) LateUpdate 가 쌓인 것을 하나씩 이어서 띄워요 (2026-11-30 사용자 "원정을 멈추지는 말고, 다시 전투로 돌아가면 밀렸던 증강 뽑기 · 룰렛을 한번에")
    public static bool HoldPopups;

    void ShowNextPull()
    {
        if(pendingPulls <= 0) return;
        if(AugmentDefs.V3 && planetSnap == null) BeginPullV3();   // 증강 v3: 몇 번째 고르기 · 공짜 리롤 · 신의 하사품 (카드를 굴리기 전에)
        else pullFreeRerolls = RerollFreePerPick;   // 예전 판 · 행성 한 판도 창마다 공짜 1번
        var choices = RollChoices(null);
        if(choices.Count == 0) {
            // 모든 증강이 최대 레벨이면 별의 먼지로 대신 지급
            pendingPulls = 0;
            stardust += 5;
            ui.Toast("모든 증강이 최대 레벨이에요! 별의 먼지 +5", AugmentDefs.TagColor(AugTag.Treasure), false, 1);
            return;
        }
        pendingPulls--;
        pullShowing = true;
        shownAugs.Clear();
        shownAugs.AddRange(choices);
        Debug.Log($"[증강] 고르기 창: {CurrentStage}스테이지 · {string.Join(" · ", choices.ConvertAll(d => d.name))} (남은 고르기 {pendingPulls})");   // 자리에 없어도 떴는지 알 수 있게 (2026-12-01)
        shownRerolls.Clear();
        foreach(var _ in choices) shownRerolls.Add(0);
        PauseForUI();
        ShowChoices();
    }

    void ShowChoices()
    {
        var lv = new List<int>();
        foreach(var d in shownAugs) lv.Add(Level(d.id) + 1);
        var done = new List<bool>();
        for(int i = 0; i < shownAugs.Count; i++) done.Add(RerollCostAt(i) < 0);   // 더 못 하는 자리 = 회색
        ui.ClearRuleMode();   // 규칙 카드 창(임시)이 남긴 표시 지우기
        ui.ShowPull(new List<AugmentDef>(shownAugs), lv, done, RerollLabelShort(), AcceptShown, RequestReroll);
    }

    // 서로 다른 증강 aug_choices(3)장. 등급은 장마다 따로 굴려요. 금 보장(pity)은 한 번 뽑기에 한 번만 세요
    List<AugmentDef> RollChoices(List<string> exclude)
    {
        if(AugmentDefs.V3 && planetSnap == null) return RollChoicesV3(exclude);   // 증강 v3 원정: 내 키워드 칸 (AugmentEffectsV3.cs)
        var list = new List<AugmentDef>();
        rollExcludes.Clear();
        if(exclude != null) foreach(var id in exclude) rollExcludes.Add(id);
        int pityBefore = pity;
        bool goldOrBetter = false;
        int n = Mathf.Max(1, Tuning.GetInt("aug_choices", 3));
        for(int i = 0; i < n; i++) {
            pity = pityBefore;
            var d = Roll(out AugGrade g, -1);
            if(d == null) break;
            list.Add(d);
            rollExcludes.Add(d.id);
            if(g >= AugGrade.Gold) goldOrBetter = true;
        }
        pity = list.Count == 0 ? pityBefore : goldOrBetter ? 0 : pityBefore + 1;
        rollExcludes.Clear();
        if(list.Count == 0 && exclude != null && exclude.Count > 0) return RollChoices(null);   // 뺄 게 다라서 하나도 없으면 빼지 않고
        return list;
    }

    void AcceptShown(int index)
    {
        var def = index >= 0 && index < shownAugs.Count ? shownAugs[index] : null;
        shownAugs.Clear();
        pullShowing = false;
        pullFreeRerolls = 0;   // 공짜 리롤은 그 고르기 창에서만 (증강 v3)
        ResumeFromUI();
        if(def != null) {
            Apply(def, true);
            Debug.Log($"[증강] 받음: {def.name} Lv{Level(def.id)}");
            ui.AwRefreshIfOpen();   // 증강 창이 열려 있으면 새 증강이 바로 보이게 (12-02: 고르기가 증강 창 위에 떠요)
            // 보물 "풍년": 확률로 한 번 더
            int hv = Level("harvest");
            if(AugmentDefs.V3 && planetSnap == null) AfterAcceptV3(def);   // 증강 v3: 풍년(더 받은 고르기에선 안 터짐 · 알림 없음) · 공명
            else if(hv > 0 && def.id != "harvest" && UnityEngine.Random.value < AugmentDefs.HarvestChance(hv)) {
                pendingPulls++;
                ui.Toast("풍년! 증강을 하나 더 뽑아요", AugmentDefs.TagColor(AugTag.Treasure), true);
            }
        }
        if(pendingPulls > 0) ShowNextPull();
        ui.RefreshHUD();
    }

    // minGrade: -1 이면 일반 뽑기, 0~2 이면 그 등급 이상
    AugmentDef Roll(out AugGrade grade, int minGrade)
    {
        // 증강 v3 원정: 출발 보너스(건너뛴 고르기 · 첫 선물)도 v3 규칙으로 — 규칙 카드 · 효과가 아직 없는 카드는 안 들어와요 (주 키워드는 6단계)
        if(AugmentDefs.V3 && planetSnap == null) return RollV3(out grade, minGrade, null);
        float luck = tree[0];
        float prism = 0.03f + luck * 0.004f;
        float gold = 0.22f + luck * 0.02f;
        float r = UnityEngine.Random.value;
        grade = r < prism ? AugGrade.Prism : r < prism + gold ? AugGrade.Gold : AugGrade.Silver;
        if(minGrade < 0) {
            if(grade == AugGrade.Silver && pity >= PityLimit - 2 * T(9)) grade = AugGrade.Gold;
            pity = grade == AugGrade.Silver ? pity + 1 : 0;
        } else if((int)grade < minGrade) {
            grade = (AugGrade)minGrade;
        }

        bool treasure = UnityEngine.Random.value < TreasureShare;
        if(planetSnap != null) {   // 행성: 추가 무기 카드(두 번째 칸이 비었을 때 25%) → 무기 증강 60% · 능력치 카드 40%
            treasure = false;
            // 받을 무기가 없으면 안 나와요. 자유 선택 행성에서 아직 무기가 없으면 카드 3장 모두 무기 카드 (첫 레벨업)
            //  (2026-11-25 사용자: 처음 레벨업은 한두 마리만 잡아도 바로, 새 무기를 얻게) 그 행성의 첫 레벨업(Lv.1)도 카드 3장 모두 새 무기
            bool firstLevel = planetLevel <= 1 && Tuning.Get("planet_first_weapon_card", 1f) > 0f;
            planetWantExtra = AnyExtraWeapon() && (loadoutLeft == SideWeapon.None || firstLevel || UnityEngine.Random.value < Tuning.Get("planet_extra_weapon_chance", 0.25f));
            planetWantWeapon = UnityEngine.Random.value < Tuning.Get("planet_weapon_card_chance", 0.6f);
        }
        var def = Pick(treasure, grade);
        if(def == null) def = Pick(treasure, null);
        if(def == null) def = Pick(!treasure, grade);
        if(def == null) def = Pick(!treasure, null);
        if(def == null && planetSnap != null && planetWantExtra) { planetWantExtra = false; def = Pick(false, grade) ?? Pick(false, null); }   // 추가 무기를 줄 게 없으면 보통 카드
        if(def == null && planetSnap != null) { planetWantWeapon = !planetWantWeapon; def = Pick(false, grade) ?? Pick(false, null); }   // 한쪽이 다 떨어졌으면 다른 쪽
        if(def != null) grade = def.grade;
        return def;
    }

    AugmentDef Pick(bool treasure, AugGrade? grade)
    {
        var cands = new List<AugmentDef>();
        var weights = new List<float>();
        float total = 0;
        foreach(var d in AugmentDefs.All) {
            if((d.tag == AugTag.Treasure) != treasure) continue;
            if(grade.HasValue && d.grade != grade.Value) continue;
            if(Level(d.id) >= d.maxLevel) continue;
            if(rollExcludes.Contains(d.id)) continue;
            if(AugmentDefs.Cut(d.id)) continue;   // 무기처럼 공격하는 일반 증강은 빼요 (AugmentDefs.CutIds, 2026-12-01)   // 같은 뽑기의 다른 카드 · 리롤 전에 본 카드는 빼요 (2026-11-25 사용자)
            if(planetSnap == null ? d.planetOnly : !PlanetCardFits(d)) continue;   // 행성: 무기 증강 또는 능력치 카드만 (PlanetRun.cs)
            if(!AugPrereqMet(d)) continue;   // 키울 효과가 아직 없으면 안 나와요 (예: 번개가 없는데 '과부하')
            if(d.requiredWeapon != SideWeapon.None && !d.fusionCard && !IsEquipped(d.requiredWeapon)) continue;   // 합체 카드는 B 로도 나와요 (FusionCardAvailable)
            if(!WeaponAugAllowed(d)) continue;   // 무기 합체 조건 (WeaponAugments.cs)
            if(d.id == "extraarms" && FreeWeaponsForExtra().Count == 0) continue;
            float w = 1f;
            if(BlessingsOn && blessing >= 0 && (int)d.tag == blessing) w = 2f;   // (예전 판) 축복 2배 — 축복을 없애면 안 해요
            if(planetSnap != null && d.fusionCard) w *= Tuning.Get("planet_fusion_weight", 1f);   // 행성: 합체 카드가 열리면 잘 나오게
            cands.Add(d); weights.Add(w); total += w;
        }
        if(cands.Count == 0) return null;
        float x = UnityEngine.Random.value * total;
        for(int i = 0; i < cands.Count; i++) {
            x -= weights[i];
            if(x <= 0) return cands[i];
        }
        return cands[cands.Count - 1];
    }

    // 원정에서 쓸 수 있는 무기: 산 무기 + 그 무기의 행성을 클리어 (2026-11-25 사용자 결정)
    public bool ExpeditionUsable(SideWeapon w)
    {
        if(!Owned(w)) return false;
        var wm = WeaponManager.instance;
        var shop = wm != null ? wm.ShopOf(SideWeaponOf(w)) : null;
        return shop == null || shop.ExpeditionUnlocked;
    }

    // ---- 앞선 증강 (2026-11-25 사용자: "번개가 있지도 않은데 '과부하'(번개 피해 +30%)가 떠요")
    //  효과를 키우기만 하는 증강은 그 효과를 만드는 증강(또는 무기)이 있어야 나와요.
    //  번개: 정전기탄·뇌운 / 폭발: 점화탄·폭발 탄두류 / 독: 감염탄·독 비행기 / 둔화·빙결: 서리탄·눈송이 → 빙결 / 블랙홀: 중력 우물 / 파편: 분열 / 레이저: 레이저 무기
    bool HasLightning => Level("static") > 0 || Level("storm") > 0 || Synergy(AugTag.Thunder, 8);
    bool HasExplosion => Level("ignite") > 0 || Synergy(AugTag.Chain, 6) || Level("tk_warhead") > 0 || Level("rg_blast") > 0 || Level("lk_blast") > 0;
    bool HasPoison => Level("infect") > 0 || IsEquipped(SideWeapon.Poison) || Fused(AugmentDefs.FzPlague) || Fused(AugmentDefs.FzToxSat);
    bool HasSlow => Level("frostshot") > 0 || Level("snowflake") > 0;
    bool HasFreeze => Level("freeze") > 0 || Level("northwind") > 0;
    bool HasLaser => IsEquipped(SideWeapon.Lazer) || IsEquipped(SideWeapon.Orbital) || IsEquipped(SideWeapon.StrLaser);
    // 탄 크기가 폭발 범위로 이어지는 무기 (폭격기 폭탄·운석). 다른 무기는 탄 크기가 거의 의미 없어요 (자동 조준이라 원래 다 맞아요)
    bool HasBlastWeapon => IsEquipped(SideWeapon.Bomber) || IsEquipped(SideWeapon.Meteor)
        || Fused(AugmentDefs.FzGuided) || Fused(AugmentDefs.FzGravBomb) || Fused(AugmentDefs.FzBrand) || Fused(AugmentDefs.FzImpact);

    bool AugPrereqMet(AugmentDef d)
    {
        switch(d.id) {
            // 번개
            case "conduct": case "overload": case "rod": case "chainlight": case "capacitor": return HasLightning;
            case "judgment": return Level("storm") > 0 || Level("capacitor") > 0;   // 낙뢰가 있어야
            // 폭발
            case "gunpowder": return HasExplosion || IsEquipped(SideWeapon.Bomber);   // 폭격기 폭탄 범위에도 들어가요
            case "embers": case "chain": case "furnace": case "shrapnel": case "heatwave": return HasExplosion;
            case "hammer": return Level("chain") > 0 && AugmentDefs.ChainDepth(Level("chain")) + (TagCount(AugTag.Chain) >= 4 ? 2 : 0) >= 10;   // 10단에 닿을 수 있을 때만 (2026-11-28 사용자: 연쇄 폭발 + 연쇄 4세트)
            // 독
            case "venom": case "corrode": case "contagion": case "toxburst": case "nemesis": return HasPoison;
            case "cloud": return IsEquipped(SideWeapon.Poison) || Fused(AugmentDefs.FzPlague);   // 독 지대는 독 비행기에서만
            case "mutate": return Level("contagion") > 0;   // 독이 옮아야 쌓여요
            // 냉기
            case "chill": case "freeze": return HasSlow;
            case "shatter": case "permafrost": case "glacier": return HasFreeze;
            // 중력
            case "collapse": return Level("horizon") > 0;
            // 증식
            case "starswarm": return Level("split") > 0;
            case "refract": return HasLaser;
            case "bigshot": case "stardustshot": return HasBlastWeapon;   // (2026-11-25 사용자: 탄 크기가 큰 의미가 있나 → 폭격기·운석이 있을 때만)
            // 저주: 다른 저주 증강이 있어야
            case "abyss": return TagCount(AugTag.Curse) > 0;
        }
        return true;
    }

    List<SideWeapon> FreeWeaponsForExtra()
    {
        var list = new List<SideWeapon>();
        if(planetSnap != null) return list;   // 행성 한 판: 무기는 행성 무기 + 두 번째 칸 카드로만 (2026-11-25)
        foreach(var w in OwnedWeapons())
            if(ExpeditionUsable(w) && !IsEquipped(w) && !RawEquipped(w) && !fusionSlots.ContainsKey(w)   // 합체 재료로 들어간 무기(교체·흡수)는 빼요
               && w != loadoutLeft && w != loadoutRight && w != extraWeapon) list.Add(w);
            // ↑ 출격 칸에 이미 있는 무기도 빼요 (2026-12-04 사용자 "계속 선택하라고 떠요": 개발용 무기 고르기 모드(연습장)가 켜져 있으면
            //   RawEquipped 가 칸을 안 봐서 쌍발총이 왼쪽 칸에 있는데도 또 후보 → 오른쪽에 같은 무기 → EnsureLoadout 이 빼고 → 또 물어보는 고리)
        return list;
    }

    // ── 무기 전직 '시작 증강' (2026-11-26, WeaponJob) ──
    //  무기가 이번 판에 들어오면 고른 전용 증강을 그 레벨까지 (이미 더 높으면 그대로). 기본총은 시작 뽑기 +N / 리롤 +2N (판이 비어 있을 때만)
    readonly HashSet<int> jobGranted = new HashSet<int>();
    void ApplyJobStart()
    {
        for(int i = 0; i < WeaponJob.WeaponCount; i++) {
            if(jobGranted.Contains(i)) continue;
            var w = (TraitsData.WeaponType)i;
            int pick = WeaponJob.Active(w, 1);
            if(pick < 0) continue;
            int n = WeaponJob.StartCount(WeaponJob.Level(w));
            if(w == TraitsData.WeaponType.MainWeapon) {
                jobGranted.Add(i);
                if(order.Count > 0) continue;   // 이어 하는 판(행성 다음 맵 등)엔 다시 안 줘요
                if(pick == 0) QueuePull(n); else rerollBag += n * 2;
                continue;
            }
            var side = AugmentDefs.SideOf(w);
            if(!IsEquipped(side)) continue;
            jobGranted.Add(i);
            var def = AugmentDefs.Get(WeaponJob.StartAugId(w, pick));
            if(def == null) continue;
            while(Level(def.id) < Mathf.Min(n, def.maxLevel)) Apply(def, false);
        }
    }

    void Apply(AugmentDef def, bool announce)
    {
        int before = Level(def.id);
        var tagTierBefore = SynergyTier(def.tag);
        int guardTierBefore = SynergyTier(AugTag.Guard);   // 두 번째 키워드로 수호가 켜져도 실드 +1 (증강 v3)
        var comboBefore = new int[AugmentDefs.Combos.Length];
        for(int i = 0; i < comboBefore.Length; i++) comboBefore[i] = ComboTier(i);
        levels[def.id] = before + 1;
        int twin = TwinExtra(def);   // 쌍둥이 별: 고른 키워드 증강 레벨 +2 (★ 최대까지)
        if(twin > 0) levels[def.id] = Mathf.Min(MaxLv(def), before + 1 + twin);
        if(before == 0) order.Add(def.id);
        if(before == 0) DexMark(def);   // 증강 도감 (AugDexSheetUI.cs)
        OnAugmentsChanged();

        if(def.fusionCard) DoFuse(def, announce);
        if(def.grantWeapon != SideWeapon.None && planetSnap != null) {   // 행성 추가 무기 카드 (두 번째 칸 또는 합체로 빈 칸)
            GiveExtraWeapon(def.grantWeapon, announce);
            levels.Remove(def.id);   // 같은 무기 카드가 나중에 또 나올 수 있게 (예: 합체 재료로 들어간 뒤에는 ExtraWeaponOk 가 막아요)
            order.Remove(def.id);
            OnAugmentsChanged();
        }

        switch(def.id) {
            case "armor":
                if(InfiniteStage.Instance != null) InfiniteStage.Instance.AddShieldNow(1);
                break;
            case "aegis":
                aegisLeft = AugmentDefs.AegisBlocks(Level("aegis")) + (KwOn(Kw.Guard, 4) ? 1 : 0);
                aegisMax = aegisLeft;
                break;
            case "bloodprice":
                if(before == 0 && InfiniteStage.Instance != null) InfiniteStage.Instance.AddShieldNow(-1);
                break;
            case "spareshield":
                if(InfiniteStage.Instance != null) InfiniteStage.Instance.AddShieldNow(1);
                break;
            case "rewrite":   // 다시 쓰기: 창이 다 닫히면 버릴 증강 고르기 (AugSelectUI.cs TryShowRewrite)
                if(announce && AugmentDefs.V3) rewritePending = true;
                break;
            case "rerollbag":
                rerollBag += 3;
                break;
            case "extraarms":
                var free = FreeWeaponsForExtra();
                if(free.Count == 1 || !announce) {
                    if(free.Count > 0) extraWeapon = free[0];
                } else if(free.Count > 1) {
                    PauseForUI();
                    ui.ShowWeaponChoice("추가 무장", free, w => {
                        extraWeapon = w;
                        ResumeFromUI();
                        ui.RefreshHUD();
                    }, 2, null);
                }
                break;
        }

        int tierAfter = SynergyTier(def.tag);
        // 수호 세트 2: 실드 +1 (지금 실드에도 바로)
        if(guardTierBefore < 2 && SynergyTier(AugTag.Guard) >= 2 && InfiniteStage.Instance != null)
            InfiniteStage.Instance.AddShieldNow(1);
        // (증강 v3: '세트 완성' 알림 없음 — 고르기 카드의 시너지 줄이 이미 보여 줘요, 사용자 '토스트 최소')
        if(announce && !AugmentDefs.V3 && AugmentDefs.IsMain(def.tag) && tierAfter > tagTierBefore)
            ui.Toast($"세트 완성! {AugmentDefs.TagName(def.tag)} {tierAfter}단계: {AugmentDefs.SynergyText(def.tag, tierAfter)}", AugmentDefs.TagColor(def.tag), true);
        if(announce) {
            for(int i = 0; i < comboBefore.Length; i++) {
                int t = ComboTier(i);
                if(t <= comboBefore[i]) continue;
                var c = AugmentDefs.Combos[i];
                ui.Toast($"조합 계열! {c.god} · {c.name}{(t == 2 ? " 2단계" : "")}\n{(t == 2 ? c.tier2 : c.tier1)}", Color.Lerp(AugmentDefs.TagColor(c.a), AugmentDefs.TagColor(c.b), 0.5f), true);
            }
        }
        ui.RefreshHUD();
    }

    void RefreshRerollDay()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        if(freeRerollDate != today) {
            freeRerollDate = today;
            freeRerollsUsed = 0;
            adRerollsUsed = 0;
        }
    }

    // 그 자리의 다음 리롤 값: 0 = 공짜 (카드마다 공짜 · 이번 창 공짜 · 리롤 주머니) · 1 = 광고 · -1 = 더 못 해요 — 고르기 카드 리롤 버튼에 표시
    public int RerollCostAt(int index)
    {
        if(index < 0 || index >= shownRerolls.Count) return -1;
        if(RerollBlocked) return -1;   // 쌍둥이 별 · 금지된 지식: 리롤 불가
        int n = shownRerolls[index];
        if(n >= RerollMaxPerCard) return -1;
        if(n < RerollFreePerCard) return 0;
        if(pullFreeRerolls > 0 || rerollBag > 0) return 0;   // 이번 창 공짜 (창마다 1 · 넓은 시야 · 신의 하사품) → 리롤 주머니
        return 1;
    }
    public string RerollLabelShort()
    {
        string extra = (pullFreeRerolls > 0 ? $" · 공짜 +{pullFreeRerolls}" : "") + (rerollBag > 0 ? $" · 주머니 {rerollBag}" : "");
        if(RerollFreePerCard > 0) return $"카드마다 공짜 리롤 {RerollFreePerCard}번" + extra;
        return pullFreeRerolls > 0 ? $"리롤 공짜 {pullFreeRerolls}번" : rerollBag > 0 ? $"리롤 주머니 {rerollBag}번" : "리롤 = 광고 또는 다이아";
    }
    public string RerollLabel() => RerollLabelShort();

    // 카드 한 장 다시 뽑기 (2026-11-25 사용자: "A 리롤, B 리롤, C 리롤처럼 카드마다 오른쪽 버튼")
    //  2026-12-02: 자리마다 공짜 1 + 광고 1. 광고는 확인 창부터 (사용자 "확인 버튼도 만들어 줘야지")
    int devAwayN;
    int devWpSlot = -1;   // [개발] W 키 새 무기 창 칸
    int devRlSet = -1;   // [개발] Shift+R 룰렛 예시 묶음 (0 → 1 → 2)   // [개발] Q 자리 비운 사이 카드 개수 (3 → 7 → 12)
    void RequestReroll(int index)
    {
        int cost = RerollCostAt(index);
        if(cost < 0) return;   // 이 자리는 다 했어요
        if(cost == 0) {
            if(shownRerolls[index] >= RerollFreePerCard) {   // 이번 창 공짜 → 리롤 주머니 순서로 써요
                if(pullFreeRerolls > 0) pullFreeRerolls--; else rerollBag--;
            }
            DoReroll(index);
            return;
        }
        // 두 번째 = 광고 또는 다이아 중 하나 (2026-12-02 사용자 "둘 중 하나 고르는 걸로 하자") — 리롤 수는 그대로 2번
        ui.ShowCostConfirm("다시 뽑기", null, "광고를 보거나 다이아로 이 카드를 다시 뽑아요", $"가진 다이아 {GameManager.GetDiamond():N0}", true, "광고 보고 다시 뽑기", () => {
            if(AdmobManager.Instance == null) { ui.Toast("광고를 불러올 수 없어요", Color.white); return; }
            AdmobManager.Instance.ShowRewardedAdGeneric(() => { DoReroll(index); ui.Toast("광고 보상! 카드를 다시 뽑았어요", new Color(1f, 0.85f, 0.4f)); });   // 2026-12-02 사용자 "광고 봐서 리롤 얻으면 토스트로"
        }, $"{DiamondRerollCost}", "ItemIcon_Gem_Diamond_Purple", () => {
            if(GameManager.GetDiamond() < DiamondRerollCost) { ui.Toast("다이아가 부족해요", Color.white); return; }
            GameManager.SetDiamond(-DiamondRerollCost);
            DoReroll(index);
        });
    }

    readonly HashSet<string> rollExcludes = new HashSet<string>();
    // 그 카드만 새로 (화면의 다른 카드·방금 그 카드와 겹치지 않게, 2026-11-25 사용자: 같은 증강이 연달아 안 나오게)
    void DoReroll(int index)
    {
        if(index < 0 || index >= shownAugs.Count) return;
        rollExcludes.Clear();
        foreach(var d in shownAugs) rollExcludes.Add(d.id);
        AugmentDef def;
        if(AugmentDefs.V3 && planetSnap == null) def = RollV3(out AugGrade _, v3PullMinGrade, index < shownKw.Count ? shownKw[index] : null);   // 증강 v3: 같은 칸 종류로 (내 키워드 칸이면 그 키워드)
        else def = Roll(out AugGrade _, -1);
        rollExcludes.Clear();
        if(def == null) { ui.Toast("다른 증강이 더 없어요", Color.white); ShowChoices(); return; }
        shownAugs[index] = def;
        if(index < shownRerolls.Count) shownRerolls[index]++;
        ShowChoices();
    }
    #endregion

    #region 원정 시작 / 환생
    // 강화석 수집(7) · 먼지 수집(8) 레벨당 (2026-11-28)
    public static float TreeStonePer => Tuning.Get("tree_stone_per", 0.1f);
    static float TreeDustPer => Tuning.Get("tree_dust_per", 0.1f);
    // 강화석 얻을 때 배율 (UpgradeStoneManager.addStone)
    public static float TreeStoneMul => Instance != null && Instance.loaded ? 1f + TreeStonePer * Instance.T(7) : 1f;
    // 환생 조건 = 최고 × 0.5 와 '출발 스테이지 + 최고 × 0.25' 중 큰 값 (2026-12-01 사용자 결정).
    // 예전엔 출발 가속 5레벨이면 출발(최고 300 → 151)이 조건(150) 이상이라 출발하자마자 다시 환생 → 별의 먼지가 끝없이 나왔어요
    static float RebirthAfterStart => Tuning.Get("rebirth_after_start", 0.25f);
    public int RebirthThreshold => rebirthCount == 0 ? RemasterBalance.FirstRebirthStage
        : Mathf.Max(40, Mathf.FloorToInt(bestStage * 0.5f), expStartStage + Mathf.FloorToInt(bestStage * RebirthAfterStart));   // 가벼운 환생은 없앴어요 (2026-11-28)
    public bool CanRebirth => loaded && CurrentStage >= RebirthThreshold;

    public static long StardustFor(int stage)
    {
        if(stage < 10) return 0;
        return (long)Mathf.Floor(RemasterBalance.StardustMul * Mathf.Pow(stage / 10f, 1.5f));
    }

    public long RebirthGain {
        get {
            long g = StardustFor(CurrentStage);
            int c = Level("collector");
            // 환생 보상 보너스: 별의 먼지 수집가 + 보스 러시 (v3: 합계 최대 +60%)
            float rb = (c > 0 ? AugmentDefs.CollectorBonus(c) : 0f) + RushRebirthBonus;
            if(AugmentDefs.V3) rb = Mathf.Min(Tuning.Get("a3_rebirth_bonus_cap", 0.6f), rb);
            if(rb > 0f) g = (long)(g * (1f + rb));
            if(T(8) > 0) g = (long)(g * (1f + TreeDustPer * T(8)));   // 환생 트리 "먼지 수집" (8번 칸, 2026-11-28)
            g = (long)(g * (1.0 + PlanetBuffManager.DustBonus));   // 행성 버프 '별의 먼지' (2026-11-25)
            return g;
        }
    }

    public int TreeCost(int node) => node == StarPowerNode ? RemasterBalance.StarPowerCost(tree[node]) : TreeBaseCost[node] * (tree[node] + 1);

    public bool UpgradeTree(int node)
    {
        if(!TreeUnlocked(node)) return false;
        if(tree[node] >= TreeMaxOf(node)) return false;
        int cost = TreeCost(node);
        if(stardust < cost) return false;
        stardust -= cost;
        tree[node]++;
        ui.RefreshHUD();
        return true;
    }

    // 영원한 힘(환생 트리) 화면용 (2026-11-28 사용자 "별의 먼지로 업그레이드하면 올라가는 수치를 더 정확하게"):
    //  TreeWhat = 한 줄 쉬운 설명 · TreeValue(node, l) = 레벨 l 일 때 정확한 값 → 화면에 "지금 → 강화하면" 으로
    public static string TreeWhat(int node)
    {
        switch(node) {
            case 0: return "골드·프리즘 증강이 더 잘 나와요";
            case 1: return "다음 원정을 무한 스테이지 앞쪽에서 시작";   // 미리보기 B 와 같게 짧게 (길면 글이 작아졌어요, shot_req_58)
            case 2: return "원정을 증강 1개 들고 시작";
            case 3: return "모든 원정에서 주는 피해가 세져요";
            case 4: return "원정을 리롤을 들고 시작";
            case 5: return "원정에서 얻는 골드·경험치가 늘어요";
            case 6: return "신의 관문을 이길 때마다 증강 추가";
            case 7: return "강화석을 얻을 때 더 많이 받아요";
            case 8: return "환생할 때 받는 별의 먼지가 늘어요";
            case 9: return "실버만 계속 나올 때 골드가 더 빨리 확정";
            case 10: return "보스·관문 보스에게 주는 피해가 세져요";
        }
        return "";
    }
    public static string TreeValue(int node, int l)
    {
        switch(node) {
            case 0: return $"골드 +{l * 2} · 프리즘 +{l * 0.4f:0.#}%p";
            case 1: return l == 0 ? "무한 스테이지 1부터" : $"최고 기록의 {l * 10}%부터";
            case 2: return l == 0 ? "없음" : $"{(l == 1 ? "실버" : l == 2 ? "골드" : "프리즘")} 이상 1개";
            case 3: return $"피해 ×{Mathf.Pow(RemasterBalance.StarPowerPerLevel, Mathf.Min(RemasterBalance.StarPowerMax, l)):0.##}";
            case 4: return $"리롤 +{l}회";
            case 5: return $"골드·경험치 +{l * Tuning.Get("tree_loot_per", 0.1f) * 100f:0.#}%";
            case 6: return l == 0 ? "없음" : $"관문마다 증강 +{l}";
            case 7: return $"강화석 +{l * TreeStonePer * 100f:0.#}%";
            case 8: return $"별의 먼지 +{l * TreeDustPer * 100f:0.#}%";
            case 9: return $"실버 {PityLimit - 2 * l}번 연속이면 골드 이상";
            case 10: return $"보스 피해 +{l * 10}%";
        }
        return "";
    }

    public string TreeDesc(int node)
    {
        int l = tree[node];
        switch(node) {
            case 0: return $"골드 확률 +{l * 2}%p, 프리즘 확률 +{l * 0.4f:0.#}%p";
            case 1: return l == 0 ? "원정 시작 시 최고 기록의 일부 건너뛰기" : $"최고 기록의 {l * 10}%부터 출발 (건너뛴 만큼 증강 지급)";
            case 2: return l == 0 ? "원정 시작 시 증강 1개를 들고 출발" : $"{(l == 1 ? "실버" : l == 2 ? "골드" : "프리즘")} 이상 증강 1개를 들고 출발";
            case 3: return $"원정 피해 ×{StarPowerMultiplier:0.##} (레벨마다 ×{RemasterBalance.StarPowerPerLevel:0.##})";
            case 4: return $"원정마다 리롤 +{Mathf.Max(1, l)}회로 출발";
            case 5: return $"원정 골드·경험치 +{Mathf.Max(1, l) * Tuning.Get("tree_loot_per", 0.1f) * 100f:0.#}%";
            case 6: return "신의 관문을 이길 때마다 증강 1개 추가";
            case 7: return $"강화석을 얻을 때 +{Mathf.Max(1, l) * TreeStonePer * 100f:0.#}%";
            case 8: return $"환생할 때 별의 먼지 +{Mathf.Max(1, l) * TreeDustPer * 100f:0.#}%";
            case 9: return $"실버 연속 {PityLimit - 2 * Mathf.Max(1, l)}번이면 다음은 골드 이상 (기본 {PityLimit}번)";
            case 10: return $"보스·관문 보스에게 주는 피해 +{Mathf.Max(1, l) * 10}%";
        }
        return "";
    }

    void ResetExpeditionState()
    {
        levels.Clear();
        order.Clear();
        expKills = 0;
        expBossKills = 0;
        soulStack = slaughterStack = wraithStack = stardustSizeStack = 0;
        rerollBag = T(4);   // 환생 트리 "리롤 주머니"
        pity = 0;
        extraWeapon = SideWeapon.None;
        fusionSlots.Clear();
        loadoutLeft = loadoutRight = SideWeapon.None;   // 기본총 하나로 출발 (2026-11-25), 무기는 정한 스테이지에 골라요
        ResetRoulette();
        ResetEffectState();
        jobGranted.Clear();   // 전직 시작 증강 (새 원정)
        expStartStage = 1;
        expRunTop = 0;
        OnAugmentsChanged();
    }

    // 환생하면 시작할 스테이지 (환생 창 A 에 보여 줘요 — DoRebirth 와 같은 계산)
    public int RebirthStartPreview { get { int best = Mathf.Max(bestStage, CurrentStage); if(tree[1] <= 0) return 1; return Mathf.Max(1, Mathf.FloorToInt(best * 0.1f * tree[1] / PullInterval) * PullInterval + 1); } }

    public void DoRebirth()
    {
        if(!CanRebirth) return;
        if(TryDemeterBeforeRebirth()) return;   // 데메테르의 씨앗: 가져갈 증강을 고른 뒤 환생 (AugSelectUI.cs)
        DoRebirthCore();
    }

    void DoRebirthCore()
    {
        if(!CanRebirth) return;
        long gain = RebirthGain;
        if(PlanetBuffManager.Lucky("dust2x", 0.05f)) gain *= 2;   // 행성 버프 트리 '행운의 먼지' (2026-11-30)
        if(CurrentStage > bestStage) gain += PlanetBuffManager.RecordDust();   // '기록 보너스': 최고 기록을 넘기고 환생
        stardust += gain;
        var unlockBefore = UnlockSnapshot();   // 증강 v3: 새로 열린 증강 한 줄
        NoteRebirthV3();                       // 인정 환생 · 지난 키워드 (rebirthCount · bestStage 를 올리기 전에)
        rebirthCount++;
        if(CurrentStage > bestStage) bestStage = CurrentStage;
        ResetExpeditionState();

        int start = 1;
        if(tree[1] > 0) {
            start = Mathf.FloorToInt(bestStage * 0.1f * tree[1] / PullInterval) * PullInterval + 1;
            start = Mathf.Max(1, start);
        }
        rebirthStartStage = start;
        expStartStage = start;
        pendingRebirthStart = true;
        pendingSetup = true;
        if(InfiniteStage.Instance != null) InfiniteStage.Instance.JumpToStage(1);
        ui.Toast($"환생! 별의 먼지 +{gain:N0}" + NewUnlockLine(unlockBefore), AugmentDefs.TagColor(AugTag.Treasure), true);
        TryShowSetup();
    }

    void TryShowSetup()
    {
        if(!pendingSetup || ui.Busy) return;
        if(InfiniteStage.Instance == null || !InfiniteStage.Instance.IsRunning) return;
        if(StartScreenScript.Instance != null && StartScreenScript.Instance.gameObject.activeInHierarchy) return;
        if(StageManager.instance != null && StageManager.instance.isInStage) return;

        if(migrationGift > 0) {
            long gift = migrationGift;
            migrationGift = 0;
            PauseForUI();
            ui.ShowNotice("무한 스테이지가 '원정'으로 바뀌었어요",
                $"5스테이지마다 증강을 뽑아 강해지고,\n벽에 막히면 환생해서 더 강하게 출발해요.\n\n지금까지의 기록 (최고 {bestStage:N0}스테이지)에 대한\n보상으로 별의 먼지 {gift:N0}개를 드려요.\n\n원정은 1스테이지부터 새로 시작해요.",
                () => { ResumeFromUI(); });
            return;
        }

        pendingSetup = false;
        EnsureLoadout();
        if(!BlessingsOn) {
            // 원정 준비 창 없이 바로 출발 (2026-12-02 사용자 "가") — 고른 신이 남아 있으면 지워요 (주 키워드 = 지난 원정 키워드로)
            if(blessing >= 0) SetBlessing(-1);
            StartExpeditionAfterSetup();
            return;
        }
        PauseForUI();
        ui.ShowSetup(() => {
            ResumeFromUI();
            StartExpeditionAfterSetup();
        });
    }

    void StartExpeditionAfterSetup()
    {
        var got = new List<string>();
        if(pendingRebirthStart) {
            pendingRebirthStart = false;
            bool v3s = AugmentDefs.V3 && planetSnap == null;   // 증강 v3 6단계: 첫 선물 · 건너뛴 고르기는 주 키워드에서
            if(tree[2] > 0) {
                if(v3s) GrantFirstGiftV3(tree[2], got);
                else {
                    var def = Roll(out _, tree[2] - 1);
                    if(def != null) { Apply(def, false); got.Add(def.name); }
                }
            }
            if(v3s) GrantSeedV3(got);   // 데메테르의 씨앗 (12-02)
            GrantSkippedRoulettes(rebirthStartStage, got);   // 건너뛴 기본총 룰렛
            int skippedPulls = RemasterBalance.AugmentStagesBefore(rebirthStartStage);
            var startKw = v3s ? StartKeywordV3() : null;
            for(int i = 0; i < skippedPulls; i++) {
                var def = v3s ? RollStartV3(startKw, -1) : Roll(out _, -1);
                if(def == null) break;
                Apply(def, false);
                got.Add(def.name);
            }
            if(InfiniteStage.Instance != null && rebirthStartStage > 1) {
                // 건너뛴 스테이지의 처치·보스 수를 인정 (누적 증강이 손해 보지 않게)
                expKills += RemasterBalance.KillsBefore(rebirthStartStage);
                expBossKills += (rebirthStartStage - 1) / 10;
                InfiniteStage.Instance.JumpToStage(rebirthStartStage);
            }
        }
        if(got.Count > 0) {
            PauseForUI();
            ui.ShowNotice("출발 보너스", $"증강 {got.Count}개를 얻었어요!\n\n{string.Join(", ", got)}", () => ResumeFromUI());
        }
        ui.RefreshHUD();
    }
    #endregion

    #region 저장
    public void LoadData(GameData data)
    {
        WeaponJob.Load(data);   // 무기 전직 (2026-11-26). 특성(TraitsManager)보다 늦게 불러와요 → 예전 특성 광석 돌려주기
        if(data.expeditionVersion < 1) {
            // 예전 세이브(또는 새 게임): 원정 상태를 깨끗하게 초기화
            ResetExpeditionState();
            blessing = -1;
            loadoutSet = false;
            loadoutLeft = loadoutRight = SideWeapon.None;
            freeRerollDate = "";
            freeRerollsUsed = adRerollsUsed = 0;
            stardust = 0;
            tree = new int[TreeNames.Length];
            rebirthCount = 0;
            int oldStage = data.StageIndex;
            bestStage = Mathf.Max(1, oldStage);
            pendingSetup = false;
            migrationGift = 0;
            if(oldStage > 1) {
                migrationGift = StardustFor(oldStage);
                stardust = migrationGift;
                pendingSetup = true;
                pendingMigrationJump = true;
                data.StageIndex = 1;
                if(InfiniteStage.Instance != null) InfiniteStage.Instance.CurrentStage = 1;
            }
            data.expeditionVersion = 1;
        } else {
            LoadExpeditionFields(data);
            freeRerollDate = data.freeRerollDate ?? "";
            freeRerollsUsed = data.freeRerollsUsed;
            adRerollsUsed = data.adRerollsUsed;
            stardust = data.stardust;
            tree = new int[TreeNames.Length];
            if(data.rebirthTree != null)
                for(int i = 0; i < tree.Length && i < data.rebirthTree.Count; i++) tree[i] = Mathf.Clamp(data.rebirthTree[i], 0, TreeMax[i]);
            bestStage = Mathf.Max(1, data.bestExpeditionStage);
            rebirthCount = data.rebirthCount;
            // 증강 v3 6단계: 인정 환생 (예전 저장 = 지금까지 환생 수로 시작) · 지난 키워드 · 본 증강
            aug3Rebirths = data.aug3Rebirths > 0 ? data.aug3Rebirths : rebirthCount;
            aug3LastTopKw = data.aug3LastTopKw;
            aug3Seen.Clear(); if(data.aug3Seen != null) foreach(var id in data.aug3Seen) aug3Seen.Add(id);
            aug3Seed = data.aug3Seed ?? "";
        }
        RankRewardClaimed.Clear();   // 랭킹 등급 보상 받은 것 (RankingTierUI.cs)
        if(data.rankRewardClaimed != null) foreach(var k in data.rankRewardClaimed) RankRewardClaimed.Add(k);
        LoadPlanetRuns(data);   // 행성마다 모은 증강 (PlanetRun.cs)
        LoadDimensionData(data);   // 심연 클리어·정복, 평행 첫 완주 (PlanetRun.cs)
        DexLoad(data);   // 증강 도감 (AugDexSheetUI.cs)
        clearedGates.Clear();
        if(data.clearedGates != null) foreach(var g in data.clearedGates) clearedGates.Add(g);
        else MigrateGatesFromPlanets();
        if(!loadoutSet) EnsureLoadout();
        loaded = true;
        ui.RefreshHUD();
    }

    public void SaveData(GameData data)
    {
        WeaponJob.Save(data);
        if(!loaded) return;
        data.expeditionVersion = 1;
        if(planetSnap != null) CopyExpeditionFields(planetSnap, data);   // 행성 한 판 중: 원정 상태는 들어갈 때 보관한 그대로 (PlanetRun.cs)
        else SaveExpeditionFields(data);
        data.freeRerollDate = freeRerollDate;
        data.freeRerollsUsed = freeRerollsUsed;
        data.adRerollsUsed = adRerollsUsed;
        data.stardust = stardust;
        data.rebirthTree = new List<int>(tree);
        data.bestExpeditionStage = bestStage;
        data.rebirthCount = rebirthCount;
        data.aug3Rebirths = aug3Rebirths;
        data.aug3LastTopKw = aug3LastTopKw;
        data.aug3Seen = new List<string>(aug3Seen);
        data.aug3Seed = aug3Seed ?? "";
        DexSave(data);   // 증강 도감 (AugDexSheetUI.cs)
        data.rankRewardClaimed = new List<int>(RankRewardClaimed);
        data.clearedGates = new List<int>(clearedGates);   // 처음 이긴 신의 관문 (2026-12-01 고침: 예전엔 저장하는 줄이 LoadData 에 잘못 들어가 있어서 앱을 다시 켜면 사라졌어요)
        SavePlanetRuns(data);   // 행성마다 모은 증강 (PlanetRun.cs)
    }

    // ---- 원정 상태 (증강·누적·무기 칸·룰렛·환생 출발 대기). 행성 한 판은 이걸 보관했다가 나올 때 되돌려요 (2026-11-25)
    void SaveExpeditionFields(GameData data)
    {
        data.augIds = new List<string>(order);
        data.augLevels = new List<int>();
        foreach(var id in order) data.augLevels.Add(RawLevel(id));   // 다른 판 증강도 그대로 저장 (판을 되돌리면 다시 켜져요)
        data.expKills = expKills;
        data.expBossKills = expBossKills;
        data.expSoulStack = soulStack;
        data.expSlaughterStack = slaughterStack;
        data.expWraithStack = wraithStack;
        SaveStacks(data);
        data.expBlessing = blessing;
        data.expRerollBag = rerollBag;
        data.expPity = pity;
        data.expExtraWeapon = (int)extraWeapon;
        data.expFusionSlots = SaveFusionSlots();
        data.expRoulette = SaveRoulette();
        data.expLoadoutSet = loadoutSet;
        data.expLoadoutLeft = (int)loadoutLeft;
        data.expLoadoutRight = (int)loadoutRight;
        data.expPendingSetup = pendingSetup || migrationGift > 0;
        data.expPendingStartStage = pendingRebirthStart ? rebirthStartStage : 0;
        data.expStartStage = expStartStage;
        data.expRunTop = expRunTop;
        data.expPendingPulls = pendingPulls;         // 소행성대에서 쌓아 둔 것 (앱을 꺼도 남게)
        data.expPendingRoulettes = pendingRoulettes;
    }

    static void CopyExpeditionFields(GameData from, GameData to)
    {
        to.augIds = from.augIds != null ? new List<string>(from.augIds) : new List<string>();
        to.augLevels = from.augLevels != null ? new List<int>(from.augLevels) : new List<int>();
        to.expKills = from.expKills;
        to.expBossKills = from.expBossKills;
        to.expSoulStack = from.expSoulStack;
        to.expSlaughterStack = from.expSlaughterStack;
        to.expWraithStack = from.expWraithStack;
        to.expStackKeys = from.expStackKeys != null ? new List<string>(from.expStackKeys) : new List<string>();
        to.expStackVals = from.expStackVals != null ? new List<float>(from.expStackVals) : new List<float>();
        to.expBlessing = from.expBlessing;
        to.expRerollBag = from.expRerollBag;
        to.expPity = from.expPity;
        to.expExtraWeapon = from.expExtraWeapon;
        to.expFusionSlots = from.expFusionSlots;
        to.expRoulette = from.expRoulette;
        to.expLoadoutSet = from.expLoadoutSet;
        to.expLoadoutLeft = from.expLoadoutLeft;
        to.expLoadoutRight = from.expLoadoutRight;
        to.expPendingSetup = from.expPendingSetup;
        to.expPendingStartStage = from.expPendingStartStage;
        to.expStartStage = from.expStartStage;
        to.expRunTop = from.expRunTop;
        to.expPendingPulls = from.expPendingPulls;
        to.expPendingRoulettes = from.expPendingRoulettes;
    }

    void LoadExpeditionFields(GameData data)
    {
        levels.Clear();
        order.Clear();
        var dropped = new List<string>();
        if(data.augIds != null && data.augLevels != null) {
            for(int i = 0; i < data.augIds.Count && i < data.augLevels.Count; i++) {
                var def = AugmentDefs.Get(data.augIds[i]);
                // 지금 판에 없는 증강은 버려요 (2026-12-02 사용자 "예전 증강 어차피 절대 안 써" — 보관 · 먼지 돌려주기 없음)
                if(def == null) { dropped.Add($"{data.augIds[i]} Lv{data.augLevels[i]}"); continue; }
                levels[data.augIds[i]] = Mathf.Min(data.augLevels[i], def.maxLevel);   // 같은 id 인데 최대 레벨이 줄었으면 잘라요 (예: 정조준 ★5 → v3 ★3)
                order.Add(data.augIds[i]);
            }
        }
        if(dropped.Count > 0) Debug.Log($"[증강 v3] 지금 판에 없는 증강 {dropped.Count}개를 버렸어요: {string.Join(", ", dropped)}");
        expKills = data.expKills;
        expBossKills = data.expBossKills;
        soulStack = data.expSoulStack;
        slaughterStack = data.expSlaughterStack;
        wraithStack = data.expWraithStack;
        LoadStacks(data);
        OnAugmentsChanged();
        stardustSizeStack = Level("stardustshot") > 0 ? Mathf.Min(2f, (expKills / 100) * AugmentDefs.StardustShotPer100(Level("stardustshot"))) : 0f;
        blessing = data.expBlessing;
        rerollBag = data.expRerollBag;
        pity = data.expPity;
        extraWeapon = (SideWeapon)data.expExtraWeapon;
        LoadFusionSlots(data.expFusionSlots);
        LoadRoulette(data.expRoulette);
        pendingPulls = Mathf.Max(0, data.expPendingPulls);           // 안 띄운 증강 뽑기 · 룰렛 → LateUpdate 가 띄워요
        pendingRoulettes = Mathf.Max(0, data.expPendingRoulettes);
        loadoutSet = data.expLoadoutSet;
        loadoutLeft = (SideWeapon)data.expLoadoutLeft;
        loadoutRight = (SideWeapon)data.expLoadoutRight;
        pendingSetup = data.expPendingSetup;
        // 환생 직후 출발 전에 저장된 경우: 원정 준비 화면과 출발 보너스를 다시 이어서 진행
        pendingRebirthStart = data.expPendingStartStage > 0;
        rebirthStartStage = Mathf.Max(1, data.expPendingStartStage);
        expStartStage = Mathf.Max(1, data.expStartStage);   // 예전 저장(0) = 1
        expRunTop = Mathf.Max(0, data.expRunTop);
        if(pendingRebirthStart) pendingSetup = true;
    }
    #endregion

    #region 개발용 키 (에디터 / 개발 빌드 전용)
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // [개발] 피해 주머니(증강 v3 1단계) 시험용: 다섯 주머니에 하나 이상 들어가는 증강을 1레벨씩 줘요 (누를 때마다 +1, 최대 레벨까지)
    //  ① 피해 = 피의 대가 · 방패 연마 · 질량 증폭  ② 누적 = 영혼 수확(처치할수록)  ④ 치명 = 정조준 · 급소  ⑤ 공속 = 시간 가속
    //  ③ 받는 피해(얼음 깨기 · 부식)는 적이 얼거나 독에 걸려야 해서 뺐어요
    static readonly string[] PoolTestAugs = { "bloodprice", "polish", "mass", "soul", "aim", "vital", "haste" };
    void DebugGivePoolTestAugs()
    {
        var got = new List<string>();
        foreach(var id in PoolTestAugs) {
            var d = AugmentDefs.Get(id);
            if(d == null || Level(id) >= d.maxLevel) continue;
            Apply(d, false);
            got.Add($"{d.name} Lv{Level(id)}");
        }
        ui.Toast(got.Count > 0 ? "[개발] 피해 시험 증강: " + string.Join(" · ", got) : "[개발] 피해 시험 증강이 모두 최대예요", Color.white);
        Debug.Log("[개발] 피해 시험 증강 (Shift+F1): " + string.Join(" · ", got));
        ui.RefreshHUD();
    }
#endif

    void DebugKeys()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(!loaded) return;
        if(Input.GetKeyDown(KeyCode.F1)) {
            // Shift+F1 = 피해 계산 시험 세트 (2026-12-01 사용자 "F1 로는 넣은 증강을 찾기 힘들어")
            if(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) DebugGivePoolTestAugs();
            else QueuePull(1);
        }
        if(Input.GetKeyDown(KeyCode.W) && !ui.Busy) {   // [개발] 새 무기 창 B 보기만 (2026-12-04): 가진 무기 3개 · 칸은 누를 때마다 코 옆 → 날개 뒤 → 등 · 골라도 무기는 안 바뀌어요
            devWpSlot = (devWpSlot + 1) % 3;
            var pool = OwnedWeapons();
            if(pool.Count > 3) pool.RemoveRange(3, pool.Count - 3);
            if(pool.Count > 0) {
                PauseForUI();
                ui.ShowWeaponChoice("새 무기", pool, w => { Debug.Log($"[무기 칸] (시험 W) 고름 {w} — 무기는 안 바뀌어요"); ResumeFromUI(); }, devWpSlot, $"{WeaponSlotStage(Mathf.Min(devWpSlot, 1))}스테이지");
            }
        }
        if(Input.GetKeyDown(KeyCode.Z) && AugmentDefs.V3) {   // [개발] 규칙 카드 창 바로 (관문 보상과 같은 2장, 잠긴 규칙도) — 2026-12-02 5단계 시험
            DevRuleOffer();
        }
        if(Input.GetKeyDown(KeyCode.X) && AugmentDefs.V3) {   // [개발] 12-02 사용자 "증강 찾기가 너무 힘들어": X = 다시 쓰기 창 · Shift+X = 데메테르 창 (AugSelectUI.cs)
            if(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) DevDemeter();
            else DevRewrite();
        }
        if(Input.GetKeyDown(KeyCode.Q)) {   // [개발] 자리 비운 사이 받은 증강 카드 (2026-12-02 사용자 "여러 개 떴을 때 어떻게 나오는지 보게"): 누를 때마다 3 → 7 → 12개, 보여 주기만 (증강은 안 줘요)
            devAwayN = devAwayN == 3 ? 7 : devAwayN == 7 ? 12 : 3;
            ui.DevAwayCard(devAwayN);
        }
        if(Input.GetKeyDown(KeyCode.R)) {
            // Shift+R = 아래 '기본총 능력치' 판 예시 (2종 → 4종 → 5종, 2026-12-02 사용자 "테스트 키 넣어 주고") — 판에만 보여요, 돌린 결과는 진짜로 받아요
            if(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) { devRlSet = (devRlSet + 1) % 3; ui.DevRouletteSample(devRlSet); }
            pendingRoulettes++;
        }   // [개발] 기본총 룰렛 바로 (2026-11-28, F10 은 녹화 키와 겹쳐서 R)
        if(Input.GetKeyDown(KeyCode.I)) {   // [개발] 접속 몰림 시험 (2026-12-01): 공지 창 3개 + 증강 2 + 룰렛 1 을 한꺼번에 → 한 번에 한 창씩 나오는지 (PopupQueueUI.cs)
            var nt = GameObject.Find("Canvas/Tabs Above Buttons/Notification");
            if(nt != null) foreach(Transform t in nt.transform) t.gameObject.SetActive(true);   // 보상은 안 줘요 (창만 켜요)
            pendingPulls += 2;     // QueuePull 은 바로 띄울 수 있어서, 쌓아만 두고 LateUpdate 가 창이 다 닫힌 뒤 띄워요
            pendingRoulettes++;
            Debug.Log("[창 줄 시험] 공지 창 3개 + 증강 뽑기 2 + 룰렛 1 을 한꺼번에 쌓았어요");
        }
        if(Input.GetKeyDown(KeyCode.F2) && InfiniteStage.Instance != null) {
            InfiniteStage.Instance.JumpToStage(InfiniteStage.Instance.CurrentStage + 20);
            ui.Toast($"[개발] {InfiniteStage.Instance.CurrentStage}스테이지로 이동", Color.white);
        }
        if(Input.GetKeyDown(KeyCode.F3)) {
            debugAllBlessings = !debugAllBlessings;
            ui.Toast("[개발] 모든 축복 해금: " + (debugAllBlessings ? "켜짐" : "꺼짐"), Color.white);
        }
        if(Input.GetKeyDown(KeyCode.F4)) { stardust += 100; ui.Toast("[개발] 별의 먼지 +100", Color.white); ui.RefreshHUD(); }
        if(Input.GetKeyDown(KeyCode.F5)) { pendingSetup = true; ui.Toast("[개발] 원정 준비 화면", Color.white); }
        if(Input.GetKeyDown(KeyCode.F6)) ui.ShowRebirth();
        // F7: 게임 속도 x1 → x2 → x4 → x5 → x10 → x20 → x1 (표시 배속, 실제는 × 1.5)
        if(Input.GetKeyDown(KeyCode.F7)) ui.Toast($"[개발] 게임 속도 x{DevTools.CycleSpeed()}", Color.white);
        // F12: 스크린샷 → 작업 폴더 previews/shots/ (Claude 가 직접 볼 수 있어요)
        if(Input.GetKeyDown(KeyCode.F12)) ui.Toast($"[개발] 스크린샷 저장: {DevTools.Screenshot()}", Color.white);
        // P: 연습장 (멈춘 적 + 무기 하나씩 바꾸기). F11 은 에디터에서 안 먹어서 바꿨어요
        if(Input.GetKeyDown(KeyCode.P)) ui.ShowDebugArena();
        // O: 테스트실 (배경 14개 · 우주선 단계 · 행성 적 · 무기는 연습장으로) — 2026-11-30 사용자 "테스트실 만들어줘"
        if(Input.GetKeyDown(KeyCode.O)) ui.ShowTestRoom();
        // U: 지금 합체 무기의 종결 바로 발동
        if(Input.GetKeyDown(KeyCode.U)) DebugTriggerCurrentUlt();
        // E: 우주선 진화 시험 — 1 → 2 → 3 → 4 → 1 단계 (오를 때 진화 연출, PixelShip.cs). 2026-11-30 사용자 "진화 테스트키"
        if(Input.GetKeyDown(KeyCode.E)) ui.Toast("[개발] " + PixelShip.DevNextStage(), Color.white);
        // M: 맞았을 때 HP 막대 시험 (목숨은 그대로, 연출만) — 2026-11-30 HitHpBarUI.cs. Shift+M = 남은 목숨 1 로 보이기
        if(Input.GetKeyDown(KeyCode.M)) {
            var st = InfiniteStage.Instance;
            int cur = st != null ? Mathf.Max(1, st.playerHealth) : 3, max = Mathf.Max(3 + ShieldBonus, cur);
            if(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) cur = 2;
            RemasterUI.OnLifeLost(cur, cur - 1, max);
        }
        // B: 가방 비우기 (2026-11-27 사용자 "가방 비워 줘") — 묻는 창에서 '비우기'를 눌러야 지워요. 낀 장비는 남겨요
        if(Input.GetKeyDown(KeyCode.B)) ui.DebugEmptyBag();
        if(Input.GetKeyDown(KeyCode.K)) ui.DebugFillCollection();   // [개발] 도감 무작위로 채우기 (CollectionSheetUI)
        if(Input.GetKeyDown(KeyCode.L)) ui.DebugCollectionStep();   // [개발] 도감 모두 +1 등급
        // G = 전설 · H = 고대 뽑기 연출 시험 (Shift = 1회, 아니면 10회). 실제로 뽑지 않아요 (2026-11-27 사용자 "레전더리랑 고대도 테스트하게")
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if(Input.GetKeyDown(KeyCode.G)) ui.DebugGachaFx(4, shift ? 1 : 10);
        if(Input.GetKeyDown(KeyCode.H)) ui.DebugGachaFx(5, shift ? 1 : 10);
        if(Input.GetKeyDown(KeyCode.J)) ui.DebugGachaFx(3, shift ? 1 : 10);   // J = 유니크 (금빛 강림까지는 전설·고대와 같아요)
        DevTools.Tick();
        // F8: 1000스테이지 앞으로 (차원 확인용)
        if(Input.GetKeyDown(KeyCode.F8) && InfiniteStage.Instance != null) {
            InfiniteStage.Instance.JumpToStage(InfiniteStage.Instance.CurrentStage + 1000);
            ui.Toast($"[개발] {InfiniteStage.Instance.CurrentStage}스테이지로 이동", Color.white);
        }
        // Home: 1스테이지로 (2026-11-22 사용자: 높은 스테이지 적은 너무 빠르고 세고 커서 DPS 재기 어려워요). F2(+20)로 다시 올라갈 수 있어요
        if(Input.GetKeyDown(KeyCode.Home) && InfiniteStage.Instance != null) {
            InfiniteStage.Instance.JumpToStage(1);
            ui.Toast("[개발] 1스테이지로 이동", Color.white);
        }
        // F9: 골드 많이 (무기 강화 확인용)
        if(Input.GetKeyDown(KeyCode.F9)) {
            GameManager.Enemy_Dead_Money_UP(1000000000L);
            ui.Toast("[개발] 골드 +10억", Color.white);
        }
        // Insert: 부품(우주석) +100 (행성 버프 확인용, 2026-11-25)
        if(Input.GetKeyDown(KeyCode.Insert)) {
            GameManager.SetParts(100);
            ui.Toast("[개발] 부품 +100", Color.white);
        }
        // ` 키(숫자 1 왼쪽): 증강 테스트 창. F10은 녹화 프로그램 단축키와 겹쳐서 바꿨어요. 화면의 [테스트] 버튼도 같아요
        if(Input.GetKeyDown(KeyCode.BackQuote)) ui.ShowDebugAugments();
        // End: 실제 한 판 (테스트 설정을 다 끄고 1스테이지부터 원정 준비 화면)
        if(Input.GetKeyDown(KeyCode.End)) DebugRealRun();
#endif
    }

    // ---- 개발용: 증강 테스트 창에서 불러요 (에디터 / 개발 빌드에서만 동작)
    public void DebugAddAugment(AugmentDef def, bool toMax)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(def == null) return;
        if(def.fusionCard) { DebugFuse(def.fusion); return; }   // 합체 카드: 조건 없이 바로 합체
        do {
            if(Level(def.id) >= def.maxLevel) break;
            Apply(def, true);
        } while(toMax);
#endif
    }

    bool debugEquipAll;
    bool debugPickMode;
    readonly HashSet<SideWeapon> debugPicked = new HashSet<SideWeapon>();

    // 개발용 (에디터에서만, 처음부터 켜져 있어요)
    // 테스트 모드: 적이 죽지 않고(체력이 다시 차요), 우주선에 닿으면 사라져요. 실드 안 깎임, 스테이지 멈춤, 적이 끝없이 나와요
    // 적 3배: 나오는 속도 3배
#if UNITY_EDITOR
    // 2026-12-01 사용자 "게임 시작하면 항상 적 3배랑 무적이 켜지던데 꺼 줘" → 처음엔 꺼짐 (Awake 에서 dev_test_start 로 다시 맞춰요)
    public static bool DebugTestMode = false;
    public static bool DebugManyEnemies = false;
#else
    public static bool DebugTestMode = false;
    public static bool DebugManyEnemies = false;
#endif
    public void DebugSpawnBoss()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool ok = InfiniteStage.Instance != null && InfiniteStage.Instance.DebugSpawnBoss();
        ui.Toast(ok ? "[개발] 보스 소환" : "[개발] 원정 전투 중에만 부를 수 있어요", Color.white);
#endif
    }

    // 실제 한 판 (2026-11-25 사용자: "이 설정들을 한번에"): 에디터 테스트 설정을 다 끄고, 원정을 1스테이지부터 새로 (원정 준비 화면부터)
    //  테스트 모드·적 3배·연습장·적 무적·무기 고르기·전부 출격·게임 속도를 끄고, 증강을 비워요. 환생 횟수·별의 먼지·환생 트리는 그대로
    public void DebugRealRun()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(InfiniteStage.Instance == null || !InfiniteStage.Instance.IsRunning) { ui.Toast("[개발] 원정 전투 중에만 쓸 수 있어요", Color.white); return; }
        if(DebugArena) DebugArenaStop();
        DebugTestMode = false;
        DebugManyEnemies = false;
        DebugMortal = false;
        DebugArenaInvincible = false;
        debugEquipAll = false;
        DebugPickClear(true);
        GameManager.SetDisplaySpeed(1f);   // 표시 x1 (실제 바탕 1.5)
        int shieldDiff = ShieldBonus;
        ResetExpeditionState();
        shieldDiff -= ShieldBonus;
        if(shieldDiff != 0) InfiniteStage.Instance.AddShieldNow(-shieldDiff);   // 증강 실드 보너스만큼 빼요 (모두 지우기와 같아요)
        if(EnemyManager.Instance != null) EnemyManager.Instance.removeAllEnemies();
        InfiniteStage.Instance.JumpToStage(1);
        pendingSetup = true;
        TryShowSetup();
        ui.Toast("[개발] 실제 한 판: 테스트 설정을 다 끄고 1스테이지부터 (게임 속도 x1)", Color.white);
        ui.RefreshHUD();
#endif
    }

    public void DebugToggleTestMode()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugTestMode = !DebugTestMode;
        if(InfiniteStage.Instance != null) InfiniteStage.Instance.JumpToStage(InfiniteStage.Instance.CurrentStage);   // 생성을 다시 시작
        ui.Toast("[개발] 테스트 모드: " + (DebugTestMode ? "켜짐 (적이 안 죽고 끝없이 나와요)" : "꺼짐 (스테이지 다시 시작)"), Color.white);
#endif
    }
    public static float DebugSpawnMul => MeasuringMoving ? Tuning.Get("measure_spawn_mul", 10f) : DebugManyEnemies ? Tuning.Get("test_spawn_mul", 3f) : 1f;
    // 테스트 모드에서 화면에 있을 수 있는 최대 적 수 (측정 "움직이는 적" 중엔 더 많이, 2026-11-22)
    public static int DebugMaxEnemies => MeasuringMoving ? Tuning.GetInt("measure_max_enemies", 120) : Tuning.GetInt("test_max_enemies", 80);
    public bool DebugEquipAll => debugEquipAll;

    // 무기 상점 잠금을 풀고, 아직 없는 무기는 Lv.1 로 줘요 (Lv.1은 저장돼요)
    public void DebugUnlockAllWeapons()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        WeaponShopBase.DebugUnlockAll = true;
        int given = 0;
        if(WeaponManager.instance != null)
            foreach(var w in WeaponManager.instance.Weapons)
                if(w.UpgradeLevel <= 0) { w.UpgradeLevel = 1; w.SetDamage(); given++; }
        foreach(var s in FindObjectsByType<WeaponShopBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if(s.LockCover != null) s.LockCover.SetActive(false);
        ui.Toast($"[개발] 무기 전부 열기 (새로 받은 무기 {given}개)", Color.white);
        ui.RefreshHUD();
#endif
    }

    public void DebugToggleEquipAll()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        debugEquipAll = !debugEquipAll;
        ui.Toast("[개발] 가진 무기 전부 출격: " + (debugEquipAll ? "켜짐" : "꺼짐"), Color.white);
        ui.RefreshHUD();
#endif
    }

    public void DebugClearAugments()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        int shieldDiff = ShieldBonus;
        levels.Clear();
        order.Clear();
        ResetEffectState();
        OnAugmentsChanged();
        extraWeapon = SideWeapon.None;
        fusionSlots.Clear();
        ResetRoulette();   // 기본총 룰렛도 (2026-11-25)
        shieldDiff -= ShieldBonus;
        if(shieldDiff != 0 && InfiniteStage.Instance != null) InfiniteStage.Instance.AddShieldNow(-shieldDiff);
        ui.Toast("[개발] 증강을 모두 지웠어요", Color.white);
        ui.RefreshHUD();
#endif
    }
    #endregion
}
