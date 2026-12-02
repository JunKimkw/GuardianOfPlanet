using System;
using UnityEngine;

// 오프라인 진행 (설계서 v3 9장, C안 2026-11-16)
// ★ 2026-12-02 사용자 "보상만으로 가자": 기본은 스테이지를 안 넘고 골드 · 경험치만 (ApplyRewardOnly). 아래는 offline_stage 1 (예전) 일 때.
// - 꺼져 있던 시간(최대 10시간) 동안 원정을 자동으로 진행한 것으로 계산해요. 실제 전투는 돌리지 않아요.
// - 다음 신의 관문(50의 배수) 앞, 또는 적이 새기 시작하는 벽에서 멈춰요.
// - 넘은 스테이지의 골드·경험치를 주고, 증강 선택권 · 기본총 룰렛은 창 없이 자동으로 받아요 (가장 좋은 카드, 2026-12-02 — 예전: 들어왔을 때 직접 골랐어요).
// - 계산에 쓰는 "내 초당 피해"는 실제 원정 전투에서 잰 값이에요(적이 있을 때만, 넘친 피해 제외).
public class OfflineProgress : MonoBehaviour
{
    const string KeyLastSeen = "Offline_LastSeenUtc";
    const string KeyDps = "Offline_Dps";
    const float MinAwaySeconds = 60f;      // 1분 안쪽 자리 비움은 무시
    const float BossDpsShare = 0.6f;       // 보스 한 마리에는 전체 피해의 일부만 들어간다고 봐요
    const float StampInterval = 15f;

    public static OfflineProgress Instance { get; private set; }

    // ---- 초당 피해 측정
    static double windowDamage;
    static float windowTime;
    double dpsEstimate;
    float stampTimer;
    bool checkPending = true;   // 켜졌을 때 / 돌아왔을 때 한 번 계산

    void Awake()
    {
        Instance = this;
        windowDamage = 0;
        windowTime = 0;
        double.TryParse(PlayerPrefs.GetString(KeyDps, "0"), out dpsEstimate);
    }

    // Enemy.OnHit 에서 불러요 (실제로 깎인 체력만)
    public static void RecordDamage(double dealt)
    {
        if(dealt > 0) windowDamage += dealt;
    }

    static bool ExpeditionRunning =>
        InfiniteStage.Instance != null && InfiniteStage.Instance.IsRunning &&
        AugmentManager.Instance != null && AugmentManager.Instance.IsLoaded;

#if UNITY_EDITOR
    // [개발] tuning.txt 의 dev_offline_req 숫자를 올리면 지금 dev_offline_minutes(30)분 자리를 비웠다 온 것처럼 계산해요
    //  (오프라인 자동 받기 시험, 2026-12-02 — 플레이를 멈추고 기다리지 않아도) · 플레이를 시작할 때 값은 기준으로만 써요 (dev_hit_req 처럼)
    float devOffSeen = float.NaN;
    void DevOfflineRequest()
    {
        float v = Tuning.Get("dev_offline_req", 0f);
        if(float.IsNaN(devOffSeen)) { devOffSeen = v; return; }
        if(v == devOffSeen) return;
        devOffSeen = v;
        double min = Mathf.Max(2f, Tuning.Get("dev_offline_minutes", 30f));
        PlayerPrefs.SetString(KeyLastSeen, DateTime.UtcNow.AddMinutes(-min).Ticks.ToString());
        checkPending = true;
        Debug.Log($"[개발] dev_offline_req: {min}분 자리를 비운 것처럼 오프라인 진행 계산 (초당 피해 {dpsEstimate:0})");
    }
#endif

    void Update()
    {
        if(!ExpeditionRunning) return;
#if UNITY_EDITOR
        DevOfflineRequest();
#endif

        // 적이 필드에 있을 때만 시간 측정 (결과 화면·대기 시간은 빼요)
        var em = EnemyManager.Instance;
        if(em != null && Time.timeScale > 0.01f && em.enemyData.Count + em.bossData.Count > 0)
            windowTime += Time.deltaTime;
        if(windowTime >= 10f) {
            double w = windowDamage / windowTime;
            dpsEstimate = dpsEstimate <= 0 ? w : dpsEstimate * 0.8 + w * 0.2;
            windowDamage = 0;
            windowTime = 0;
            PlayerPrefs.SetString(KeyDps, dpsEstimate.ToString("R"));
        }

        if(checkPending) {
            checkPending = false;
            Apply();
        }

        // 갑자기 꺼져도 마지막 시각이 남게 주기적으로 기록
        stampTimer += Time.unscaledDeltaTime;
        if(stampTimer >= StampInterval) {
            stampTimer = 0;
            Stamp();
        }
    }

    void OnApplicationPause(bool paused)
    {
        if(paused) Stamp();
        else checkPending = true;
    }

    void OnApplicationQuit() => Stamp();

    static void Stamp()
    {
        if(!ExpeditionRunning) return;
        PlayerPrefs.SetString(KeyLastSeen, DateTime.UtcNow.Ticks.ToString());
        PlayerPrefs.Save();
    }

    void Apply()
    {
        if(!long.TryParse(PlayerPrefs.GetString(KeyLastSeen, ""), out long ticks)) { Stamp(); return; }
        double away = (DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalSeconds;
        Stamp();
        if(away < MinAwaySeconds) return;
        if(!StageOn) { ApplyRewardOnly(away); return; }
        if(dpsEstimate <= 0) return;

        var result = Simulate(InfiniteStage.Instance.CurrentStage, Math.Min(away, (RemasterBalance.OfflineCapHours + PlanetBuffManager.OfflineExtraHours) * 3600.0) * GameManager.SpeedBase, dpsEstimate, InfiniteStage.Instance.playerHealth);
        if(result.cleared <= 0) {
            AugmentManager.Instance.UI.Toast($"자리를 비운 동안 {StopReason(result)}", new Color(0.8f, 0.85f, 1f));
            return;
        }

        // 행성 버프 '오프라인 보상' (2026-11-25)
        double ob = 1.0 + PlanetBuffManager.OfflineBonus;
        result.gold = (long)Math.Min(long.MaxValue / 2, result.gold * ob);
        result.exp = (long)Math.Min(long.MaxValue / 2, result.exp * ob * PlanetBuffManager.OfflineExpMul);   // + 행성 버프 트리 '쉬는 동안 경험치' (2026-11-30)
        // 행성 버프 트리 '쉬는 동안 강화석' · '돌아오면 선물' (2026-11-30)
        int offStones = PlanetBuffManager.OfflineStones(away / 3600.0);
        if(offStones > 0 && UpgradeStoneManager.instance != null) UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Normal, offStones);
        int gift = away >= 8 * 3600.0 ? PlanetBuffManager.ReturnGift() : 0;
        if(gift > 0 && GachaManager.Instance != null) GachaManager.Instance.NormalGachaTicket += gift;
        GameManager.Enemy_Dead_Money_UP(result.gold);
        Player.instance.PlayerEXPUP(result.exp);
        AugmentManager.Instance.AddOfflineKills(result.kills, result.bosses);

        int from = InfiniteStage.Instance.CurrentStage;
        int to = from + result.cleared;
        // 넘은 스테이지마다 클리어 처리 (증강 선택권 · 룰렛은 대기열로)
        //  2026-12-02 사용자 "자동으로 받기로 해 줘 · 룰렛도 자동으로 다": 넘는 동안엔 고르기 창을 띄우지 않고 (HoldPopups),
        //  다 넘은 뒤 한꺼번에 가장 좋은 카드로 받아요 (AutoResolvePending → '자동으로 받은 증강' 요약 카드) · offline_auto 0 = 예전 (돌아와서 하나씩 직접)
        var am = AugmentManager.Instance;
        bool auto = AugmentManager.OfflineAutoOn;
        bool hold = AugmentManager.HoldPopups;
        if(auto) AugmentManager.HoldPopups = true;
        try {
            for(int s = from; s < to; s++) am.OnStageCleared(s);
        } finally {
            AugmentManager.HoldPopups = hold;
        }
        InfiniteStage.Instance.JumpToStage(to);
        string rl = auto ? am.AutoResolvePending() : "";   // 룰렛 결과 한 줄 (없으면 "")

        // 여러 줄 알림 (ToastA 가 줄을 살려요): 스테이지 · 보상 / 룰렛
        var ui = am.UI;
        ui.Toast($"자리를 비운 동안 {from} → {to}스테이지!\n골드 +{GameManager.MoneyString(result.gold)} · 경험치 +{GameManager.MoneyString(result.exp)}{(offStones > 0 ? $" · 강화석 +{offStones}" : "")}{(gift > 0 ? $" · 뽑기권 +{gift}" : "")}{(rl.Length > 0 ? "\n" + rl : "")}",
            new Color(1f, 0.85f, 0.4f), true);
        string reason = StopReason(result);
        if(reason.Length > 0) ui.Toast(reason, new Color(0.8f, 0.85f, 1f));
    }

    // ---- 보상만 (2026-12-02 사용자 "오프라인 중에는 원정 스테이지는 안 가게 · 보상만으로 가자")
    //  스테이지는 그대로 · 증강 고르기 · 룰렛 · 처치 수 (영혼 누적) 없음 — 고르기는 전부 직접 해요
    //  골드 · 경험치 = 지금 스테이지 적 골드 · 경험치 (클리어 보너스 · 보스 없이) × 시간당 offline_stages_per_hour(3)판어치
    //   × 꺼 둔 시간 (최대 10시간 + 행성 버프 = 30판어치) × 행성 버프 '오프라인 보상' · '쉬는 동안 경험치'
    //   (3 = 예전 오프라인이 한 번에 평균 26~29스테이지를 넘던 것과 비슷하게, sim/sim.js 로 잰 값 — 작업 폴더 scratchpad off_ratio.js)
    //  강화석 · 뽑기권 (행성 버프 트리)은 예전 그대로 · offline_stage 1 = 예전 (스테이지를 넘어가요, 아래 Simulate)
    static bool StageOn => Tuning.Get("offline_stage", 0f) > 0f;

    void ApplyRewardOnly(double away)
    {
        double capS = (RemasterBalance.OfflineCapHours + PlanetBuffManager.OfflineExtraHours) * 3600.0;
        double hours = Math.Min(away, capS) / 3600.0;
        double worth = hours * Math.Max(0f, Tuning.Get("offline_stages_per_hour", 3f));
        int stage = InfiniteStage.Instance.CurrentStage;
        var one = StageReward(stage);
        double ob = 1.0 + PlanetBuffManager.OfflineBonus;   // 행성 버프 '오프라인 보상'
        long gold = (long)Math.Min(long.MaxValue / 2, one.gold * worth * ob);
        long exp = (long)Math.Min(long.MaxValue / 2, one.exp * worth * ob * PlanetBuffManager.OfflineExpMul);   // + '쉬는 동안 경험치'
        int offStones = PlanetBuffManager.OfflineStones(away / 3600.0);
        if(offStones > 0 && UpgradeStoneManager.instance != null) UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Normal, offStones);
        int gift = away >= 8 * 3600.0 ? PlanetBuffManager.ReturnGift() : 0;
        if(gift > 0 && GachaManager.Instance != null) GachaManager.Instance.NormalGachaTicket += gift;
        if(gold > 0) GameManager.Enemy_Dead_Money_UP(gold);
        if(exp > 0) Player.instance.PlayerEXPUP(exp);
        Debug.Log($"[오프라인] 보상만: {hours:0.##}시간 × {Tuning.Get("offline_stages_per_hour", 3f)}판 = {worth:0.#}판어치 ({stage}스테이지) → 골드 {gold} · 경험치 {exp} · 강화석 {offStones} · 뽑기권 {gift}");

        string len = hours < 1.0 ? $"{Math.Max(1, (int)(hours * 60.0))}분" : $"{hours:0.#}시간";
        AugmentManager.Instance.UI.Toast($"자리를 비운 동안 ({len})\n골드 +{GameManager.MoneyString(gold)} · 경험치 +{GameManager.MoneyString(exp)}{(offStones > 0 ? $" · 강화석 +{offStones}" : "")}{(gift > 0 ? $" · 뽑기권 +{gift}" : "")}",
            new Color(1f, 0.85f, 0.4f), true);
    }

    // 한 스테이지 적 골드 · 경험치 (클리어 보너스 · 보스 없이) — Simulate 와 같은 식
    public static (double gold, double exp) StageReward(int s)
    {
        float goldMul = 1f + Player.GetStatsByType(Upgrade_StatsPrefab.StatsType.ExtraMoney);
        float expMul = 1f + Player.GetStatsByType(Upgrade_StatsPrefab.StatsType.ExtraEXP);
        long goldFlat = EquipingManager.Instance != null ? (long)EquipingManager.Instance.ExtraGoldByNumber_Equip : 0;
        long expFlat = EquipingManager.Instance != null ? (long)EquipingManager.Instance.ExtraEXPByNumber_Equip : 0;
        int n = Mathf.CeilToInt(RemasterBalance.EnemyCount(s) * ExpeditionZones.CountMul(s));
        double unit = RemasterBalance.EnemyUnitMul(s);
        double g = n * (RemasterBalance.EnemyGold(s) * unit * ExpeditionZones.GoldMul(s) + goldFlat) * goldMul;
        double x = n * (RemasterBalance.EnemyExp(s) * unit + expFlat) * expMul;
        return (g, x);
    }

    static string StopReason(Result r) =>
        r.stop == Stop.Gate ? $"{r.stopStage}스테이지 신의 관문은 직접 도전하세요!"
        : r.stop == Stop.Wall ? "더 강해져야 다음 스테이지를 넘을 수 있어요"
        : "";

    public enum Stop { Time, Gate, Wall }

    public struct Result
    {
        public int cleared;
        public long gold, exp, kills;
        public int bosses;
        public Stop stop;
        public int stopStage;
    }

    // 지금 스테이지부터 시간이 허락하는 만큼 진행. 시뮬레이터(sim.js)와 같은 규칙이에요.
    public static Result Simulate(int startStage, double seconds, double dps, int shield)
    {
        var r = new Result { stop = Stop.Time };
        float goldMul = 1f + Player.GetStatsByType(Upgrade_StatsPrefab.StatsType.ExtraMoney);
        float expMul = 1f + Player.GetStatsByType(Upgrade_StatsPrefab.StatsType.ExtraEXP);
        long goldFlat = EquipingManager.Instance != null ? (long)EquipingManager.Instance.ExtraGoldByNumber_Equip : 0;
        long expFlat = EquipingManager.Instance != null ? (long)EquipingManager.Instance.ExtraEXPByNumber_Equip : 0;
        int leakLimit = Mathf.Max(1, shield);

        for(int s = startStage; ; s++) {
            if(RemasterBalance.IsGateStage(s)) { r.stop = Stop.Gate; r.stopStage = s; break; }

            // 차원 규칙(강철·무리·광란)까지 게임과 똑같이
            int n = Mathf.CeilToInt(RemasterBalance.EnemyCount(s) * ExpeditionZones.CountMul(s));
            double unit = RemasterBalance.EnemyUnitMul(s);   // 초반은 적이 많은 만큼 1마리 몫을 나눠요 (2026-11-25, 게임과 같게)
            double hp = RemasterBalance.EnemyHp(s) * unit * ExpeditionZones.HpMul(s);
            double spawn = n * RemasterBalance.SpawnSpeed(s) * ExpeditionZones.SpawnMul(s) / 2.0 / RemasterBalance.SpawnRate(s);   // 적 종류 2개가 번갈아 나와요 · 무리로 나오는 만큼 빨라요 (2026-11-25)
            double canKill = dps / hp * (spawn + RemasterBalance.EnemyTravelSeconds);
            if(n - canKill >= leakLimit) { r.stop = Stop.Wall; r.stopStage = s; break; }

            double t = Math.Max(spawn * 0.6, n * hp / dps);
            bool boss = s % 10 == 0;
            if(boss) {
                double bt = RemasterBalance.BossHp(s) * ExpeditionZones.HpMul(s) / (dps * BossDpsShare);
                if(bt > 30) { r.stop = Stop.Wall; r.stopStage = s; break; }
                t += bt;
            }
            if(t > seconds) break;
            seconds -= t;

            double zoneGold = ExpeditionZones.GoldMul(s);
            // 클리어 골드는 스테이지 보상이라, 추락 뒤 다시 깨는 스테이지(이번 원정에서 이미 넘은 곳)엔 없어요 (증강 v3 2단계)
            bool replay = AugmentManager.Instance != null && AugmentManager.Instance.IsReplayStage(s);
            double g = n * (RemasterBalance.EnemyGold(s) * unit * zoneGold + goldFlat) * goldMul + (replay ? 0 : RemasterBalance.StageClearGold(s));
            double x = n * (RemasterBalance.EnemyExp(s) * unit + expFlat) * expMul;
            if(boss) {
                g += (RemasterBalance.EnemyGold(s) * 20 * zoneGold + goldFlat) * goldMul;
                x += (RemasterBalance.EnemyExp(s) * 20 + expFlat) * expMul;
                r.bosses++;
            }
            r.gold = (long)Math.Min(long.MaxValue / 2, r.gold + g);
            r.exp = (long)Math.Min(long.MaxValue / 2, r.exp + x);
            r.kills += n + (boss ? 1 : 0);
            r.cleared++;
        }
        return r;
    }
}
