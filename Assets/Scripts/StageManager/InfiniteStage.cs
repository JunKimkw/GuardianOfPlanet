using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InfiniteStage : MonoBehaviour, IDataPersistence
{
    public static InfiniteStage Instance;
    public Enemy[] enemyPrefab;
    public Enemy[] bossPrefab;

    [Header("UI")]
    [Space(5)]
    public TextMeshProUGUI stageText;
    public TextMeshProUGUI HealthText;
    public TextMeshProUGUI RemainedMonsterText;

    [Header("#GameObject")]
    public GameObject WarningObject;

    [Header("#---Current Stage Info")]
    public List<int> CurrentEnemyIndex;
    int CurrentBossIndex;

    [Header("#----Stage Failed Tabs")]
    public GameObject ResultTab_Failed;
    public TextMeshProUGUI currentStageText_Failed;
    public Slider timeSlider_Failed;

    [Header("#----Result")]
    public GameObject ResultTab_Cleared;
    public Slider timeSlider_Cleared;

    //Prize
    public GameObject GoldReward_gameObject;
    public GameObject DiamondReward_gameObject;
    public GameObject NormalChestReward_gameObject;
    public GameObject SpecialChestReward_gameObject;
    public GameObject StoneChestReward_gameObject;
    public GameObject NormalStoneReward_gameObject;
    public GameObject RareStoneReward_gameObject;
    public GameObject EpicStoneReward_gameObject;
    public GameObject UniqueStoneReward_gameObject;
    public GameObject LegendaryStoneReward_gameObject;
    public GameObject AncientStoneReward_gameObject;

    [HideInInspector]
    public int playerHealth;

    public int CurrentStage;

    bool SpawningEnemy;
    bool InBattle;
    bool BossSpawned;
    int KilledEnemy;
    int SpawnedEnemy;

    public float EnemyScale;
    float SpawnSpeed;

    //Saved Killed Enemy and Health
    public int tempEnemy;
    public int tempHealth;

    private void Awake()
    {
        Instance = this;
    }

    // 리마스터: 원정(무한 스테이지)이 지금 진행 중인지
    public bool IsRunning => InBattle;

    // 시작 실드 = 최대 실드 (3 + 실드 +). 실드 고정(규칙 카드)이면 그 칸 그대로 — 실드 + 는 꺼져요
    int StartingShield()
    {
        var aug = AugmentManager.Instance;
        int fix = aug != null ? aug.ShieldFix : 0;
        if(fix > 0) return fix;
        int bonus = aug != null ? aug.ShieldBonus : 0;
        return Mathf.Max(1, 3 + bonus);
    }
    public int MaxShield => StartingShield();
    // 이번 스테이지에 남은 일반 적 (증강 v3 '사냥 본능'). 보스 차례면 0
    public int EnemiesLeft => Mathf.Max(0, setEnemyNumber() - KilledEnemy);
    // 증강 v3 2단계 (2026-12-01 사용자 결정 3): 1 = 실드 회복은 최대 실드까지 · 0 = 예전 (재생이 끝없이 쌓였어요)
    public static bool ShieldCapOn => Tuning.Get("aug_shield_max", 1f) > 0f;

    // 리마스터: 원정을 특정 스테이지에서 다시 시작 (환생, 기존 유저 보상 후 재시작)
    public void JumpToStage(int stage)
    {
        bool wasRunning = InBattle;
        PauseInfiniteStage();
        ResultTab_Cleared.SetActive(false);
        ResultTab_Failed.SetActive(false);
        WarningObject.SetActive(false);
        CurrentStage = Mathf.Max(1, stage);
        tempEnemy = 0;
        tempHealth = StartingShield();
        ApplyZoneVisuals();
        stageText.text = CurrentStage.ToString();
        if(wasRunning)
            SetStageBeforeEntering();
    }

    // 리마스터: 실드 수가 바뀌는 증강을 얻었을 때 현재 실드에도 바로 반영
    //  (최대 실드를 넘지 않아요 — 실드 + 증강은 최대가 먼저 늘어서 지금 실드도 +1 이 돼요)
    public void AddShieldNow(int delta)
    {
        if(delta > 0 && AugmentManager.Instance != null && AugmentManager.Instance.ShieldRestoreOff) return;   // 규칙 유리 대포 · 광전사: 실드 회복 꺼짐
        int v = playerHealth + delta;
        if(ShieldCapOn) v = Mathf.Min(v, StartingShield());
        playerHealth = Mathf.Max(1, v);
        HealthText.text = playerHealth.ToString();
    }

#if UNITY_EDITOR
    // [개발] tuning.txt 의 dev_hit_req 숫자를 올리면 진짜 피격 1번 (실드 -1 → 0 이면 다시 시작 · 추락). 플레이를 시작할 때 값은 기준으로만 써요 (shot_request 처럼)
    //  추락 · 실드 고정 시험용 (2026-12-01 증강 v3 2단계) — 센 계정은 적이 우주선에 잘 안 닿아서
    float devHitSeen = float.NaN;
    void DevHitRequest()
    {
        float v = Tuning.Get("dev_hit_req", 0f);
        if(float.IsNaN(devHitSeen)) { devHitSeen = v; return; }
        if(v == devHitSeen) return;
        devHitSeen = v;
        if(!InBattle) { Debug.Log("[개발] dev_hit_req: 원정 전투 중이 아니라서 건너뛰어요"); return; }
        int before = playerHealth;
        LoseShield(1);
        HealthText.text = playerHealth.ToString();
        Debug.Log($"[개발] dev_hit_req: 피격 1번 → 실드 {before} → {playerHealth} (최대 {StartingShield()})");
        CheckShieldZero();
    }
#endif

    private void Update()
    {
#if UNITY_EDITOR
        DevHitRequest();
#endif
        if(InBattle && !AugmentManager.DebugTestMode) {   // 테스트 모드: 스테이지가 넘어가지 않아요
            var augS = AugmentManager.Instance;
            // 규칙 마지막 별: 10초 안에 못 넘기면 추락 · 모래시계: 시간이 다 되면 이 스테이지 다시
            if(augS != null && (augS.LastStarExpired() || augS.HourglassOver)) { playerHealth = 0; HealthText.text = "0"; CheckShieldZero(); return; }
            if(KilledEnemy >= setEnemyNumber() && !BossSpawned) {
                if(CurrentStage % (augS != null ? augS.RuleBossEvery : 10) == 0) {   // 규칙 보스 러시: 5스테이지마다
                    BossSpawned = true;
                    if(augS != null) augS.HourglassBoss();   // 모래시계: 보스가 나오면 시간 새로
                    WarningObject.gameObject.SetActive(true);
                    EnemyManager.Instance.CreateInfiniteBoss(bossPrefab[CurrentBossIndex], KilledEnemy * 0.005f);
                } else {
                    CurrentStage++;
                    StartCoroutine(nextStage());
                }
            }
        }
    }

    // 개발용 (테스트 창 "보스 소환"): 지금 스테이지의 보스를 하나 더 불러요. 체력은 스테이지를 다 잡았을 때 나오는 보스와 같아요.
    // 테스트 모드가 꺼져 있으면 이 보스를 잡을 때 다음 스테이지로 넘어가요
    // index >= 0 = 그 보스 프리팹 (테스트실에서 고른 행성의 중간 · 관문 보스, 2026-11-30 사용자 "테스트에서 설정한 맵 누르고 보스 소환해도 원정 단계 보스가 나와")
    public bool DebugSpawnBoss(int index = -1)
    {
        if(!InBattle || bossPrefab == null || bossPrefab.Length == 0) return false;
        var prefab = bossPrefab[Mathf.Clamp(index >= 0 ? index : CurrentBossIndex, 0, bossPrefab.Length - 1)];
        EnemyManager.Instance.CreateInfiniteBoss(prefab, setEnemyNumber() * 0.005f);
        return true;
    }

    public void StartSpawningEnemy()
    {
        InBattle = true;
        SpawningEnemy = true;
        for(int i = 0; i < CurrentEnemyIndex.Count; i++) {
            StartCoroutine(spawnEnemy(enemyPrefab[CurrentEnemyIndex[i]]));
        }
    }


    IEnumerator spawnEnemy(Enemy e)
    {
        // (2026-11-25 사용자: "1스테이지에서 한 마리씩 나와서 보이기도 전에 죽고 느려")
        //  예전엔 시작하고 간격(약 3.6초)을 다 기다린 뒤 1마리씩 → 이제 spawn_first_delay(0.3초) 뒤 바로, 무리(2~4마리)로 나와요
        //  두 종류가 같은 순간에 겹치지 않게 두 번째 종류는 반 간격 늦게 시작해요
        bool first = true;
        while(SpawningEnemy) {
            // 처치가 늘수록 조금씩 빨라지지만 최소 30% 간격은 지켜요 (예전엔 0초·음수가 되어 막판에 한꺼번에 쏟아졌어요)
            float speedUp = 0.1f * (KilledEnemy / Mathf.Max(1f, setEnemyNumber() / 8f));
            float interval = SpawnSpeed * RemasterBalance.SpawnIntervalMul(CurrentStage) * Mathf.Max(0.3f, 1f - speedUp) / AugmentManager.DebugSpawnMul;
            if(AugmentManager.Instance != null) interval *= AugmentManager.Instance.RuleSpawnIntervalMul;   // 규칙 정예: 나오는 간격 ×1.7
            if(first) {
                first = false;
                int order = CurrentEnemyIndex.Count > 1 && enemyPrefab[CurrentEnemyIndex[1]] == e && CurrentEnemyIndex[0] != CurrentEnemyIndex[1] ? 1 : 0;
                yield return new WaitForSeconds(Tuning.Get("spawn_first_delay", 0.3f) + order * interval * 0.5f);
            } else {
                yield return new WaitForSeconds(interval);
            }
            // 테스트 모드: 끝없이 나와요 (화면에 너무 많으면 잠깐 쉬어요)
            if(AugmentManager.DebugTestMode && EnemyManager.Instance.enemyData.Count >= AugmentManager.DebugMaxEnemies) continue;
            if(AugmentManager.DebugArena) continue;   // 개발용 연습장: 새 적은 안 나와요
            int group = UnityEngine.Random.Range(RemasterBalance.SpawnGroupMin, RemasterBalance.SpawnGroupMax + 1);
            if(group > 1) EnemyManager.Instance.BeginSpawnGroup();
            for(int g = 0; g < group && SpawningEnemy; g++) {
                SpawnedEnemy++;
                EnemyManager.Instance.createInfiniteEnemy(e, EnemyScale);
                if(AugmentManager.DebugMortal) AugmentManager.DebugMortalSetup(EnemyManager.Instance.enemyData[EnemyManager.Instance.enemyData.Count - 1]);   // 측정: 죽는 적
                if(SpawnedEnemy >= setEnemyNumber() && !AugmentManager.DebugTestMode) {
                    if(AugmentManager.Instance != null) AugmentManager.Instance.HourglassArm();   // 모래시계: 적이 다 나온 뒤 15초
                    EnemyManager.Instance.EndSpawnGroup();
                    SpawningEnemy = false;
                    StopAllCoroutines();
                    yield break;
                }
            }
            EnemyManager.Instance.EndSpawnGroup();
        }
    }


    static long stageGold;   // 이 스테이지에서 번 골드 (행성 버프 트리 '스테이지 보너스')
    public static void EnemyDeadNormal(int exp, long gold)
    {
        // 행성 버프 트리 바깥 고리 (2026-11-30): 행운의 골드 · 행운의 경험치 (두 배 확률)
        if(PlanetBuffManager.Lucky("gold2x", 0.05f)) gold *= 2;
        if(PlanetBuffManager.Lucky("exp2x", 0.05f)) exp = (int)System.Math.Min(int.MaxValue, exp * 2L);
        gold = (long)System.Math.Min(long.MaxValue / 2, gold * (double)AugmentManager.AugGoldMul(false));   // 증강 v3 금맥 (합계 최대 +100%)
        stageGold += gold;
        GameManager.Enemy_Dead_Player_EXP_UP(exp);
        GameManager.Enemy_Dead_Money_UP(gold);
        Instance.KilledEnemy++;
        if(Instance.KilledEnemy <= Instance.setEnemyNumber())
            Instance.RemainedMonsterText.text = (Instance.setEnemyNumber() - Instance.KilledEnemy).ToString();
    }
    public static void EnemyDeadBoss(int exp, long gold)
    {
        // 신의 관문 보스를 이겼으면 첫 돌파 보상
        if(ExpeditionZones.IsGate(Instance.CurrentStage) && AugmentManager.Instance != null)
            AugmentManager.Instance.OnGateCleared(Instance.CurrentStage);
        Instance.WarningObject.gameObject.SetActive(false);
        // 행성 버프 트리 (2026-11-30): 보스 골드 · 관문 골드 · 보스 경험치 · 보스 먼지 · 관문 먼지
        bool gate = ExpeditionZones.IsGate(Instance.CurrentStage);
        gold = (long)System.Math.Min(long.MaxValue / 2, gold * (double)PlanetBuffManager.BossGoldMul * (gate ? PlanetBuffManager.GateGoldMul : 1f) * AugmentManager.AugGoldMul(true));   // 증강 v3 금맥 · 현상금
        exp = (int)System.Math.Min(int.MaxValue, exp * (double)PlanetBuffManager.BossExpMul);
        if(PlanetBuffManager.Lucky("gold2x", 0.05f)) gold *= 2;
        if(PlanetBuffManager.Lucky("exp2x", 0.05f)) exp = (int)System.Math.Min(int.MaxValue, exp * 2L);
        // 추락 뒤 다시 깬 보스 (증강 v3 2단계): 보스를 잡는 골드 · 경험치만, 스테이지 보너스 · 보스 강화석 · 먼지는 없어요
        bool replay = AugmentManager.Instance != null && AugmentManager.Instance.IsReplayStage(Instance.CurrentStage);
        if(!replay) gold += (long)(stageGold * (double)PlanetBuffManager.StageBonusPct);   // 스테이지 보너스
        stageGold = 0;
        int bs = replay ? 0 : PlanetBuffManager.BossStones();   // 보스 강화석
        if(bs > 0 && UpgradeStoneManager.instance != null) UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Normal, bs);
        int dust = replay ? 0 : PlanetBuffManager.BossDust() + (gate ? PlanetBuffManager.GateDust() : 0);
        if(dust > 0 && AugmentManager.Instance != null) AugmentManager.Instance.AddStardust(dust);
        GameManager.Enemy_Dead_Player_EXP_UP(exp);
        GameManager.Enemy_Dead_Money_UP(gold);
        Instance.CurrentStage++;
        Instance.StartCoroutine(Instance.nextStage());
    }

    // 실드 감소 (증강: 아이기스·무적이 막고, 방벽이 버티고, 반격·복수 등이 터져요)
    void LoseShield(int amount)
    {
        // 맞은 직후 짧은 무적 (2026-11-30 사용자 "연속으로 다 닳아서 죽어 — 시간을 벌게" · HitGuard.cs): 그동안 닿은 적은 실드를 안 깎아요
        if(HitGuard.Invulnerable) return;
        var aug = AugmentManager.Instance;
        if(aug != null && (aug.LastStarActive || aug.ShieldNeverLost)) return;   // 규칙 마지막 별 창 · 모래시계: 실드가 안 깎여요
        int asked = amount;
        if(aug != null) amount = aug.FilterShieldLoss(amount);
        // 아이기스 · 무적 등 증강이 막았어도 똑같이 충격파 + 짧은 무적 (2026-11-30 사용자 "아이기스가 막았어요 — 실드도 똑같이")
        if(amount <= 0) { if(asked > 0) HitGuard.Trigger(); return; }
        int before = playerHealth;
        playerHealth -= amount;
        if(playerHealth <= 0 && aug != null && aug.TrySurviveLethal()) playerHealth = 1;
        RemasterUI.OnLifeLost(before, playerHealth, Mathf.Max(StartingShield(), before));   //리마스터: 맞았을 때만 HP 막대 (HitHpBarUI.cs)
        if(playerHealth > 0 && playerHealth < before) HitGuard.Trigger();   // 충격파 (가까운 적 밀고 멈춤) + 짧은 무적
        if(aug != null) aug.OnShieldLost(amount);
    }

    public void enemyHit(Enemy data)
    {
        if(AugmentManager.DebugTestMode) return;   // 테스트 모드: 우주선에 닿은 적은 그냥 사라져요 (실드·처치 수 그대로)
        if(data._typeofEnemy == Enemy.typeofEnemy.InfiniteStageBoss) {
            // 보스가 우주선에 닿으면 실드 -2, 살아 있으면 보스가 처음부터 다시 나와요
            // (예전엔 보스 도착을 처리하지 않아서 스테이지가 멈췄어요)
            LoseShield(AugmentManager.Instance != null ? AugmentManager.Instance.BossContactLoss : 2);   // 증강 v3 강철 장갑 = -1
            BossSpawned = false;
            WarningObject.gameObject.SetActive(false);
        } else {
            KilledEnemy++;
            LoseShield(1);
            if(KilledEnemy <= setEnemyNumber())
                RemainedMonsterText.text = (setEnemyNumber() - KilledEnemy).ToString();
        }
        HealthText.text = playerHealth.ToString();
        CheckShieldZero();
    }

    // 실드 0 이면 적을 치우고 다시 시작 (보통 같은 스테이지, 추락이면 앞 스테이지)
    void CheckShieldZero()
    {
        // 규칙 마지막 별: 실드가 0 이 되면 10초간 무적 · 피해 ×2.5 (그 안에 넘기면 1칸으로 계속)
        if(playerHealth <= 0 && AugmentManager.Instance != null && AugmentManager.Instance.LastStarStart()) return;
        if(playerHealth <= 0) {
            SpawningEnemy = false;
            InBattle = false;
            EnemyManager.Instance.removeAllEnemies();
            StopAllCoroutines();

            //Auto Restart — 추락(증강 v3 2단계: 유리 대포 · 마지막 별의 대가)이면 앞 스테이지에서
            var aug = AugmentManager.Instance;
            if(aug != null) aug.NoteStageReached(CurrentStage);
            int to = aug != null && aug.FallOnZero ? AugmentManager.FallTarget(CurrentStage) : CurrentStage;
            StartCoroutine(restartStage(to));
        }
    }

    public void SetStageBeforeEntering()
    {
        //Sound
        SoundManager.Instance.playMusic(SoundManager.MusicType.MainTitle);
        GameManager.instance.loadGameSpeedandAuto();

        KilledEnemy = 0;
        SpawnedEnemy = 0;
        BossSpawned = false;
        playerHealth = StartingShield();
        setEnemyIndex();
        setSpawnSpeed();
        setEnemyScale();
        if(AugmentManager.Instance != null) AugmentManager.Instance.OnStageStart();   // 아이기스 다시 채우기 등 (실드 0 으로 다시 시작할 때도)
        StartSpawningEnemy();
        GridManager.instance.ToVillage();
        ApplyZoneVisuals();
        HealthText.text = playerHealth.ToString();
        RemainedMonsterText.text = (setEnemyNumber() - KilledEnemy).ToString();
        stageText.text = CurrentStage.ToString();
    }

    public IEnumerator nextStage()
    {
        SoundManager.Instance.playVictory();
        // 규칙 마지막 별: 10초 창 안에 스테이지를 넘겼으면 실드 1칸으로 계속 (2026-12-02 증강 v3 5단계)
        if(AugmentManager.Instance != null && AugmentManager.Instance.LastStarCleared()) { playerHealth = Mathf.Max(1, playerHealth); HealthText.text = playerHealth.ToString(); }

        ResultTab_Cleared.SetActive(true);
        RemasterUI.ShowExpResult(true, ResultTab_Cleared, timeSlider_Cleared, $"스테이지 {CurrentStage - 1} 클리어");   // 결과 창 A (12-02, ResultOverlayUI)

        // 추락 뒤 다시 깬 스테이지 (증강 v3 2단계): 스테이지 보상 · 증강 고르기 · 룰렛 · 퀘스트 횟수 없음
        bool replay = AugmentManager.Instance != null && AugmentManager.Instance.IsReplayStage(CurrentStage - 1);
        if(replay) Debug.Log($"[추락] {CurrentStage - 1}스테이지는 이번 원정에서 이미 넘은 곳 → 스테이지 보상 · 증강 고르기 · 룰렛 없음");

        //SetPrize
        setPrize(replay);

        //리마스터: 스테이지 클리어 → 증강 뽑기 등
        if(AugmentManager.Instance != null)
            AugmentManager.Instance.OnStageCleared(CurrentStage - 1);

        //Achievement
        if(!replay) {
            AchievementManager.instance.InfiniteStageDaily++;
            AchievementManager.instance.InfiniteStageWeekly++;
        }

        //LeaderBoard Update
        LeaderBoardManager.Instance.AddInfiniteStageScore();

        stageText.text = CurrentStage.ToString();

        //Default the values
        EnemyManager.Instance.removeAllEnemies();
        KilledEnemy = 0;
        SpawnedEnemy = 0;
        BossSpawned = false;

        //SetIndex
        setEnemyIndex();
        setSpawnSpeed();
        setEnemyScale();
        ApplyZoneVisuals();
        RemainedMonsterText.text = (setEnemyNumber() - KilledEnemy).ToString();
        AnnounceZone();
        // 스테이지 사이 쉬는 시간 (2026-11-25 사용자: 느려요): 결과창 stage_result_time(0.8초) + 대기 stage_wait_time(0.7초). 예전 1.5 + 1.5초
        float resultTime = Mathf.Max(0.1f, Tuning.Get("stage_result_time", 0.8f));
        timeSlider_Cleared.maxValue = resultTime;
        timeSlider_Cleared.value = resultTime;

        while(timeSlider_Cleared.value > 0) {
            timeSlider_Cleared.value -= Time.unscaledDeltaTime;
            yield return null;
        }
        ResultTab_Cleared.SetActive(false);

        yield return new WaitForSecondsRealtime(Mathf.Max(0f, Tuning.Get("stage_wait_time", 0.7f)));
        // 실드 고정이 그 사이 켜졌으면(규칙 카드) 최대 실드로 맞춰요
        if(ShieldCapOn && playerHealth > StartingShield()) { playerHealth = StartingShield(); HealthText.text = playerHealth.ToString(); }
        if(AugmentManager.Instance != null) AugmentManager.Instance.OnStageStart();
        StartSpawningEnemy();
    }

    // replay = 추락 뒤 다시 깬 스테이지: 보상 칸을 모두 숨기고 아무것도 안 줘요 (증강 v3 2단계)
    public void setPrize(bool replay = false)
    {
        if(replay) {
            foreach(var go in new[] { GoldReward_gameObject, DiamondReward_gameObject, NormalChestReward_gameObject, SpecialChestReward_gameObject, StoneChestReward_gameObject,
                                      NormalStoneReward_gameObject, RareStoneReward_gameObject, EpicStoneReward_gameObject, UniqueStoneReward_gameObject, LegendaryStoneReward_gameObject, AncientStoneReward_gameObject })
                if(go != null) go.SetActive(false);
            return;
        }
        //Gold
        GoldReward_gameObject.SetActive(true);
        GoldReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = GameManager.instance.MoneyStringForInfiniteStage(getPrizeMoney());
        GameManager.SetMoney(getPrizeMoney());

        //Diamond
        if((CurrentStage - 1) % 5 == 0) {
            DiamondReward_gameObject.SetActive(true);
            DiamondReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = 50.ToString();
            GameManager.SetDiamond(50);
        } else {
            DiamondReward_gameObject.SetActive(false);
        }

        NormalStoneReward_gameObject.SetActive(false);
        RareStoneReward_gameObject.SetActive(false);
        EpicStoneReward_gameObject.SetActive(false);
        UniqueStoneReward_gameObject.SetActive(false);
        LegendaryStoneReward_gameObject.SetActive(false);
        AncientStoneReward_gameObject.SetActive(false);
        float ran = 0;
        //Stone
        // 2026-11-30 사용자 "원정이나 행성 스테이지 전투에서는 강화석을 엄청 많이 주지 마" (강화석은 소행성대의 우주석으로) → 4스테이지마다 굴리던 걸 확률로 (exp_stone_chance)
        if((CurrentStage - 1) % 4 == 0 && UnityEngine.Random.value < Tuning.Get("exp_stone_chance", 0.15f)) {
            ran = UnityEngine.Random.Range(0f, 100f);
            if(ran <= 0.3f) {
                AncientStoneReward_gameObject.SetActive(true);
                AncientStoneReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = "1";
                UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Ancient, 1);
            } else if(ran <= 1.5f) {
                LegendaryStoneReward_gameObject.SetActive(true);
                LegendaryStoneReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = "2";
                UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Legendary, 2);
            } else if(ran <= 5) {
                UniqueStoneReward_gameObject.SetActive(true);
                UniqueStoneReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = "5";
                UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Unique, 5);
            } else if(ran <= 15) {
                EpicStoneReward_gameObject.SetActive(true);
                EpicStoneReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = "10";
                UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Epic, 10);
            } else if(ran <= 35) {
                RareStoneReward_gameObject.SetActive(true);
                RareStoneReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = "30";
                UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Rare, 30);
            } else if(ran <= 100) {
                NormalStoneReward_gameObject.SetActive(true);
                NormalStoneReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = "60";
                UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Normal, 60);
            }
        }
        //Ticket
        if((CurrentStage - 1) % 10 == 0) {
            if((CurrentStage - 1) % 20 == 0) {
                SpecialChestReward_gameObject.SetActive(true);
                NormalChestReward_gameObject.SetActive(false);
                SpecialChestReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = "x1";
                GachaManager.Instance.SpecialGachaTicket++;
            } else {
                SpecialChestReward_gameObject.SetActive(false);
                NormalChestReward_gameObject.SetActive(true);
                NormalChestReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = "x1";
                GachaManager.Instance.NormalGachaTicket++;
            }
        } else {
            SpecialChestReward_gameObject.SetActive(false);
            NormalChestReward_gameObject.SetActive(false);
        }

        //Stone
        // 강화석 뽑기권도 줄여요 (exp_stone_ticket_chance) · 보이는 장수 = 실제 장수 (예전엔 1~4장을 주면서 늘 'x1')
        if((CurrentStage - 1) % 5 == 0 && UnityEngine.Random.value < Tuning.Get("exp_stone_ticket_chance", 0.15f)) {
            int ranNum = UnityEngine.Random.Range(1, 5);
            GachaManager.Instance.addTicket(GachaData.GachaType.UpgradeStone, ranNum);
            StoneChestReward_gameObject.SetActive(true);
            StoneChestReward_gameObject.GetComponentInChildren<TextMeshProUGUI>().text = "x" + ranNum;
        } else {
            StoneChestReward_gameObject.SetActive(false);
        }
    }

    public long getPrizeMoney()
    {
        // 리마스터 원정: 클리어한 스테이지 처치 골드의 25%
        return System.Math.Max(1, (long)(RemasterBalance.StageClearGold(Mathf.Max(1, CurrentStage - 1)) * (double)AugmentManager.AugGoldMul(false)));   // 증강 v3 금맥 (클리어 골드)
    }

    // to = 다시 시작할 스테이지 (보통 지금 스테이지, 추락이면 앞 스테이지)
    IEnumerator restartStage(int to)
    {
        SoundManager.Instance.playDefeat();

        ResultTab_Failed.SetActive(true);
        RemasterUI.ShowExpResult(false, ResultTab_Failed, timeSlider_Failed, to == CurrentStage ? $"스테이지 {CurrentStage} 다시" : $"추락 · 스테이지 {CurrentStage} → {to}");   // 결과 창 A (12-02)
        currentStageText_Failed.text = to == CurrentStage ? "스테이지 " + CurrentStage : $"스테이지 {CurrentStage} → {to}";

        timeSlider_Failed.maxValue = 3;
        timeSlider_Failed.value = 3;

        while(timeSlider_Failed.value > 0) {
            timeSlider_Failed.value -= Time.unscaledDeltaTime;
            yield return null;
        }
        ResultTab_Failed.SetActive(false);
        CurrentStage = Mathf.Max(1, to);   // SetStageBeforeEntering 이 배경 · 적 종류 · 스테이지 글을 이 스테이지로 다시 맞춰요
        SetStageBeforeEntering();
    }

    public int setEnemyNumber()
    {
        // 리마스터 원정: 10 + 스테이지/5, 최대 30마리 (예전: 10 + 스테이지, 끝없이 늘어남)
        float rule = AugmentManager.Instance != null ? AugmentManager.Instance.RuleCountMul : 1f;   // 규칙: 혼돈 +50% · 정예 -40%
        return Mathf.CeilToInt(RemasterBalance.EnemyCount(CurrentStage) * ExpeditionZones.CountMul(CurrentStage) * rule * AugmentManager.DebugSpawnMul);
    }

    public void setEnemyScale()
    {
        // 구간 안에서 조금씩 빨라지고(최대 +2%) 스턴 저항이 올라가요 (예전 120스테이지 톱니 대신 구간 기준)
        EnemyScale = (ExpeditionZones.StageInZone(CurrentStage) - 1) * 0.02f;
    }

    // 구간(행성)마다 적 4종: 앞 25스테이지는 1·2번, 뒤 25스테이지는 3·4번. 보스는 10스테이지마다 중간 보스, 관문은 관문 보스
    public void setEnemyIndex()
    {
        int zone = ExpeditionZones.ArtZone(ExpeditionZones.Zone(CurrentStage));
        int half = ExpeditionZones.StageInZone(CurrentStage) > ExpeditionZones.ZoneLength / 2 ? 2 : 0;
        int first = zone * ExpeditionZones.EnemiesPerZone + half;
        CurrentEnemyIndex[0] = Mathf.Clamp(first, 0, enemyPrefab.Length - 1);
        CurrentEnemyIndex[1] = Mathf.Clamp(first + 1, 0, enemyPrefab.Length - 1);

        int boss = zone * ExpeditionZones.BossesPerZone + (ExpeditionZones.IsGate(CurrentStage) ? 1 : 0);
        CurrentBossIndex = Mathf.Clamp(boss, 0, bossPrefab.Length - 1);
    }

    // 구간 배경 + 차원 색조
    void ApplyZoneVisuals()
    {
        var gm = GridManager.instance;
        if(gm == null || gm.grids == null || gm.grids.Length == 0) return;
        int zone = Mathf.Min(ExpeditionZones.ArtZone(ExpeditionZones.Zone(CurrentStage)), gm.grids.Length - 1);
        gm.ActiveGrid(zone);
        ExpeditionZones.TintBackground(gm.grids[zone], ExpeditionZones.StageTint(CurrentStage));
    }

    // 새 구간·새 차원에 들어오면 알려 줘요
    void AnnounceZone()
    {
        if(AugmentManager.Instance == null || AugmentManager.Instance.UI == null) return;
        if(ExpeditionZones.StageInZone(CurrentStage) != 1) return;
        var ui = AugmentManager.Instance.UI;
        ui.Toast(ExpeditionZones.ZoneLabel(CurrentStage), new Color(0.75f, 0.9f, 1f), true, 2);
        if(ExpeditionZones.Zone(CurrentStage) == 0 && ExpeditionZones.Dimension(CurrentStage) >= 2)
            foreach(var r in ExpeditionZones.Rules(CurrentStage))
                ui.Toast(ExpeditionZones.RuleName(r), new Color(1f, 0.6f, 0.5f), false, 0);
    }

    public void setSpawnSpeed()
    {
        SpawnSpeed = RemasterBalance.SpawnSpeed(CurrentStage) * ExpeditionZones.SpawnMul(CurrentStage);
    }

    public void ResumeInfiniteStage()
    {
        SoundManager.Instance.playMusic(SoundManager.MusicType.MainTitle);
        GameManager.instance.loadGameSpeedandAuto();

        ResultTab_Cleared.SetActive(false);
        ResultTab_Failed.SetActive(false);


        KilledEnemy = tempEnemy;
        SpawnedEnemy = KilledEnemy;
        playerHealth = tempHealth;
        BossSpawned = false;
        setEnemyIndex();
        setSpawnSpeed();
        setEnemyScale();
        StartSpawningEnemy();

        HealthText.text = playerHealth.ToString();
        RemainedMonsterText.text = (setEnemyNumber() - KilledEnemy).ToString();
        stageText.text = CurrentStage.ToString();
    }

    public void PauseInfiniteStage()
    {
        tempEnemy = KilledEnemy;
        tempHealth = playerHealth;
        EnemyManager.Instance.removeAllEnemies();
        StopAllCoroutines();
        InBattle = false;
    }

    public void LoadData(GameData data)
    {
        CurrentStage = data.StageIndex;
    }

    public void SaveData(GameData data)
    {
        data.StageIndex = CurrentStage;
    }
}
