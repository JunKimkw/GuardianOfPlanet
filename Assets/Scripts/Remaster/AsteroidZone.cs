using System;
using System.Collections.Generic;
using UnityEngine;

// 소행성대 — 데이터 · 시간 계산 · 저장 (화면은 AsteroidUI.cs)
//  2026-11-30 사용자 흐름 (미리보기 previews/new/asteroid_ui_abc.png 의 C 안, "C 좋다, 그 흐름 맞아 적용해줘"):
//   1. 소행성을 깨면 강화석 (+ 가끔 광석 · 가끔 노랑 우주석). 강화석 양은 상점 '채광량'으로 늘어요
//   2. 희귀 소행성: 이 화면을 볼 때만 · 한 번 눌러(조준) 깨면 좋은 광석 (+ 성운 광석 확률)
//   3. 광석: 실제 우주 광석 28종 (2026-12-01 14 → 28) ("더 다양하게 실제로 우주에 있는 광석들로"). 얻을 때 배율 x1.00 ~ x2.00 (상점 '광석 운'으로 좋아져요)
//   4. 진열대: 진열한 광석마다 초당 우주석 (= 회색 보석 Ore · 우주선 강화에도 씀). 처음 3칸, 상점에서 6칸까지
//   5. 상점: 우주석으로 채광 속도 · 채광량 · 광석 운 · 희귀 소행성 · 진열대 칸 · 쉬는 동안 채광
//   6. 쉬는 동안(이 화면을 안 볼 때 · 게임이 꺼져 있을 때): 진열대 우주석 + 느린 채광 강화석이 쌓여요 (최대 ast_cap_hours)
//      → 들어오면 '자리를 비운 동안' 창에서 받아요. 이 화면을 보는 동안엔 진열대 우주석이 바로 들어와요
//   7. 성운 광석: 전설 · 고대 장비를 강화할 때마다 1개 (EquipUpgradeManager)
//  재화 이름 (사용자): 회색 보석(Ore) = 우주석 · 노란 보석(Parts) = 노랑 우주석
//  숫자는 Tuning 'ast_*' — 기본값은 시뮬레이션 전 임시값이에요
public class AsteroidZone : MonoBehaviour, IDataPersistence
{
    public static AsteroidZone Instance { get; private set; }

    #region 표 (광석 · 등급 · 업그레이드)
    public const int G = 6;          // 등급: 0 일반 · 1 레어 · 2 에픽 · 3 유니크 · 4 전설 · 5 고대 (장비 · 강화석 등급과 같아요)
    public const int MaxSlots = 20;   // 진열대 최대 20칸 (2026-12-01 사용자, 처음 3칸 + 상점 '진열대 칸' 17단계)
    public static readonly string[] GradeName = { "일반", "레어", "에픽", "유니크", "전설", "고대" };
    public static readonly string[] GradeHex = { "#9fb4c0", "#3ab8ff", "#c48cff", "#ffd23f", "#ff5a64", "#ff9a2e" };

    public static readonly string[] OreName = { "철니켈 운석", "레골리스", "혜성 얼음", "감람석", "트로일라이트", "테크타이트", "팔라사이트", "몰다바이트", "백금", "이리듐", "아르말콜라이트", "모이사나이트", "헬륨-3 결정", "론스달라이트",
        // 2026-12-01 사용자 "각 등급에서 더 다양한 광석" → 14종 추가 (뒤에 붙여서 저장 번호는 그대로): 등급마다 5종 · 고대 3종
        "콘드라이트", "흑연", "휘석", "슈라이버사이트", "리비아 사막 유리", "오스뮴", "트랭퀼리티아이트", "팔라듐", "스티쇼바이트", "햅카이트", "나노다이아몬드", "테트라테나이트", "프리솔라 입자", "금속 수소" };
    public static readonly int[] OreGrade = { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 4, 4, 5, 0, 0, 1, 1, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5 };
    static readonly float[] OreRateDef = { 0.08f, 0.10f, 0.13f, 0.35f, 0.45f, 0.6f, 1.2f, 1.6f, 2.0f, 4f, 6f, 10f, 15f, 30f,
        0.09f, 0.115f, 0.4f, 0.52f, 1.4f, 1.8f, 4.5f, 5f, 5.5f, 11f, 12.5f, 13.5f, 26f, 34f };   // 새 광석: 같은 등급 사이 값 (등급 평균은 거의 그대로)   // 초당 우주석 (기본, 임시)
    public static readonly string[] OreDesc = {
        "운석의 대부분을 이루는 철 · 니켈 합금이에요",
        "달과 소행성 겉을 덮은 부서진 돌가루예요",
        "물과 이산화탄소가 얼어붙은 혜성의 얼음이에요",
        "운석에 흔한 초록 광물, 보석 이름은 페리도트예요",
        "지구엔 드물고 운석에서 주로 나오는 황화철이에요",
        "운석 충돌의 열로 녹았다 굳은 검은 천연 유리예요",
        "철니켈 속에 감람석 결정이 박힌 아름다운 운석이에요",
        "약 1,500만 년 전 운석 충돌로 생긴 초록 유리예요",
        "소행성에 많을 것으로 보는 귀한 금속이에요",
        "운석에 많은 금속 — 공룡이 사라진 지층의 증거예요",
        "아폴로 11호가 달에서 처음 가져온 광물이에요",
        "운석 충돌구에서 처음 발견된 반짝이는 탄화규소예요",
        "달 흙에 있는 핵융합 연료 헬륨-3 을 모은 결정이에요",
        "운석 충돌로 생기는 육각 다이아몬드예요",
        "작고 둥근 콘드룰 알갱이가 박힌 가장 흔한 돌 운석이에요",
        "탄소가 얇은 판으로 겹겹이 쌓인 광물이에요",
        "달과 화성 돌에 흔한 짙은 초록 기둥 결정이에요",
        "운석에서만 나오는 철 · 니켈 인화물 바늘 결정이에요",
        "사하라 사막에서 발견된 노란 천연 유리예요",
        "가장 무거운 원소 중 하나인 푸른 은빛 금속이에요",
        "아폴로 11호가 가져온 달 돌에서 찾은 붉은 광물이에요",
        "소행성에 많을 것으로 보는 은빛 백금족 금속이에요",
        "운석 충돌의 엄청난 압력으로 생기는 단단한 결정이에요",
        "달 운석에서 처음 발견된 규소 · 철 광물이에요",
        "운석 속에 숨은 아주 작은 다이아몬드 알갱이예요",
        "운석에서 나오는 강한 자석 성질의 철 · 니켈 결정이에요",
        "태양계가 생기기 전 다른 별에서 온 먼지 알갱이예요",
        "목성 깊은 곳에 있을 것으로 보는 전설의 금속 상태 수소예요",
    };
    public static int OreCount => OreName.Length;
    // 광석 등급 비율 (%): 일반 소행성 · 희귀 소행성 (임시)
    // 2026-12-01 사용자 "광석이 너무 쉽게 캐져 — 처음엔 힘들고 강해지면서 더 좋은 소행성을 깨고 더 좋은 광석을"
    //  → 일반 소행성은 일반 · 레어 광석만. 좋은 광석은 등급 소행성(체력이 커서 채굴선을 키워야 깨요)에서
    static readonly float[] DropGradeW = { 88f, 12f, 0f, 0f, 0f, 0f };
    static readonly float[] RareGradeW = { 0f, 24f, 30f, 24f, 16f, 6f };
    // 강화석 등급 비율 (%) — 일반 소행성 (임시)
    static readonly float[] StoneGradeW = { 80f, 15f, 4f, 0.8f, 0.18f, 0.02f };

    // 업그레이드 (저장 번호 = 배열 자리, 바꾸지 않아요). 어느 창에 나오는지는 ShipUps · ShopGroups
    //  2026-12-01 사용자: 채굴선 = 총알 수 · 공격력 · 공격 속도 · 채광 효율 / 상점 = 더 많은 능력 · 최대 레벨을 노가다 게임처럼 훨씬 높게
    //  가격 = 처음 값 × 오름^단계 (오름을 작게 · 최대를 크게) — 숫자는 시뮬레이션 전 임시값
    public static readonly string[] UpName = { "공격 속도", "채광량", "광석 운", "등급 소행성", "진열대 칸", "쉬는 동안 채광", "총알 수", "채굴력",
        "채광 효율", "진열 효율", "보관 시간", "가방 칸", "운석 탐지", "강화석 등급", "노랑 우주석 탐지", "소행성 유인", "성운 광석 탐지",
        "소행성 강화" };   // 17: 2026-12-01 사용자 "강화하면 소행성이 더 강해지고 보상은 좋아지게" (일반 소행성만 · 등급 소행성은 그대로)
    // 2026-12-01 사용자 "끝없이 강화되게 (전투 우주선 강화처럼)": 진열대 칸(6칸이라 3단계) · 총알 수(최대 10발 = 9단계, 사용자)만 끝이 있어요
    //  같은 날 사용자 "우주석 가격을 비싸게" → 처음 값 ×2 · 오름 ×1.08~1.15 · 나머지는 끝없이 (가격만 계속 올라요)
    const int Endless = int.MaxValue;
    public static readonly int[] UpMax = { Endless, Endless, Endless, Endless, 17, Endless, 9, Endless, Endless, Endless, Endless, Endless, Endless, Endless, Endless, Endless, Endless, Endless };
    public static bool IsEndless(int i) => UpMax[i] == Endless;
    static readonly float[] UpCostDef = { 600f, 600f, 1000f, 2000f, 10000f, 800f, 10000f, 500f, 800f, 1000f, 4000f, 2000f, 1600f, 2000f, 1600f, 600f, 1500f, 5000f };
    static readonly float[] UpGrowDef = { 1.12f, 1.08f, 1.1f, 1.11f, 2.2f, 1.09f, 8f, 1.12f, 1.12f, 1.09f, 1.15f, 1.13f, 1.1f, 1.1f, 1.1f, 1.1f, 1.11f, 1.15f };
    static readonly float[] UpPerDef = { 0.02f, 0.01f, 0.01f, 0.006f, 1f, 0.05f, 1f, 0.10f, 0.02f, 0.02f, 0.5f, 5f, 0.01f, 0.004f, 0.02f, 0.02f, 0.02f, 0f };   // 단계마다 효과 (17 소행성 강화는 ast_hard_hp · ast_hard_rew)
    public static readonly int[] ShipUps = { 6, 7, 0, 8 };   // 채굴선: 총알 수 · 공격력 · 공격 속도 · 채광 효율
    public static readonly (string name, int[] ids)[] ShopGroups = {
        ("채굴", new[] { 15, 1, 13, 14 }), ("광석", new[] { 2, 3, 16, 12 }), ("진열대 · 가방", new[] { 4, 9, 5, 10, 11 }) };
    public static float UpPer(int i) => Tuning.Get("ast_up" + i + "_per", UpPerDef[i]);
    #endregion

    #region 저장 값
    readonly int[] slots = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Repeat(-1, MaxSlots));   // 진열대 (광석 코드, -1 = 빈 칸)
    readonly List<int> inv = new List<int>();            // 보관함 (광석 코드)
    readonly int[] up = new int[18];                     // 업그레이드 단계 (UpName 자리)
    double pendOre;                                      // 받을 우주석 (쉬는 동안 진열대)
    readonly double[] pendStone = new double[G];         // 받을 강화석 (쉬는 동안 채광, 등급별)
    readonly int[] specialG = new int[G];                // 등급별 성운 광석 (1 레어 ~ 5 고대) — 2026-12-01 사용자 "강화는 각 등급에 맞는 광석"
    int meteors;                                         // 운석 (가방에서 깨면 우주석 · 광석 · 노랑 우주석 중 하나)
    long lastUtc, broken, rareBroken;
    #endregion
    bool loaded;
    float tickT;
    double liveCarry;                                    // 화면을 볼 때 바로 받는 우주석의 소수 몫

    // 화면을 보고 있나 (AsteroidUI 가 알려 줘요)
    public static bool ScreenOpen;

    void Awake()
    {
        if(Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        ScreenOpen = false;   // 에디터에서 플레이를 다시 시작해도 남지 않게
        DataPersistenceManager.Register(this);
    }

    void Update()
    {
        if(!loaded) return;
        float dt = Time.unscaledDeltaTime;
        if(ScreenOpen) {
            // 보는 동안: 진열대 우주석이 바로 들어와요 (초당)
            liveCarry += IncomeRate() * dt;
            if(liveCarry >= 1.0) { long n = (long)Math.Floor(liveCarry); liveCarry -= n; GiveOre(n); }
            lastUtc = DateTime.UtcNow.Ticks;
            return;
        }
        tickT += dt;
        if(tickT < 1f) return;
        tickT = 0f;
        Accrue();
    }

    // 앱을 내렸다 올리면: 보는 중이었어도 그 사이는 '쉬는 동안'으로 쌓여요 (화면에 돌아오면 바로 받아요)
    void OnApplicationPause(bool paused)
    {
        if(!loaded) return;
        if(paused) { if(ScreenOpen) lastUtc = DateTime.UtcNow.Ticks; else Accrue(); }
        else Accrue(true);
    }

    #region 광석 코드 (종류 × 1000 + 배율 × 100)
    public static int Enc(int id, float mult) => Mathf.Clamp(id, 0, OreCount - 1) * 1000 + Mathf.Clamp(Mathf.RoundToInt(mult * 100f), 100, 500);   // 배율 x1 ~ x5 (2026-12-01, 예전 x2 까지 · 저장 번호는 그대로 맞아요)
    public static int OreId(int code) => Mathf.Clamp(code / 1000, 0, OreCount - 1);
    public static float OreMul(int code) => Mathf.Clamp(code % 1000, 100, 500) / 100f;
    public static int OreGradeOf(int code) => OreGrade[OreId(code)];
    public static float OreBase(int id) => Mathf.Max(0f, Tuning.Get("ast_ore_rate" + id, OreRateDef[Mathf.Clamp(id, 0, OreCount - 1)]));
    public static float OreRate(int code) => OreBase(OreId(code)) * OreMul(code);          // 초당 우주석
    public static long SellPrice(int code) => (long)Math.Max(1, Math.Round(OreRate(code) * 3600.0 * Tuning.Get("ast_sell_hours", 0.5f)));
    #endregion

    #region 숫자
    public int UpLevel(int i) => i >= 0 && i < up.Length ? up[i] : 0;
    public int SlotCount => Mathf.Clamp(Mathf.RoundToInt(Tuning.Get("ast_slots_start", 3f)) + up[4], 1, MaxSlots);
    public float CapHours => Mathf.Max(0.1f, Tuning.Get("ast_cap_hours", 10f) + UpPer(10) * up[10]);   // 보관 시간
    public float FireMul => 1f + UpPer(0) * up[0];            // 공격 속도 (자동 사격 빨라짐)
    public float AmountMul => 1f + UpPer(1) * up[1];          // 채광량 (강화석)
    public float Luck => UpPer(2) * up[2];                     // 광석 운
    public float RareMul => 1f / (1f + UpPer(3) * up[3]);   // 등급 소행성 간격 (끝없이 줄지만 0 은 안 돼요)
    public float IdleMul => 1f + UpPer(5) * up[5];            // 쉬는 동안 채광
    public int BulletCount => 1 + up[6];                       // 채굴선: 한 번에 쏘는 총알 수
    public float DamageMul => 1f + UpPer(7) * up[7];          // 채굴선: 채굴력 (총알 피해, 2026-12-01 사용자 "공격력이 아니라 다른 용어" → 채굴력)
    public float OreDropMul => 1f + UpPer(8) * up[8];         // 채굴선: 채광 효율 (광석이 더 자주)
    public float DisplayMul => 1f + UpPer(9) * up[9];         // 진열 효율 (진열대 우주석)
    public int InvCap => Mathf.Max(6, Mathf.RoundToInt(Tuning.Get("ast_inv_cap", 60f) + UpPer(11) * up[11]));   // 가방 칸
    public float MeteorMul => 1f + UpPer(12) * up[12];        // 운석 탐지
    public float StoneGradeBoost => UpPer(13) * up[13];       // 강화석 등급 (높은 등급 비율 ↑)
    public float PartsMul => 1f + UpPer(14) * up[14];         // 노랑 우주석 탐지
    public float SpecialMul => 1f + UpPer(16) * up[16];       // 성운 광석 탐지 (등급 소행성에서 성운 광석이 나올 확률 ↑) — 2026-12-01 사용자 "무조건 말고 확률, 상점에서 올리게"
    // ---- 소행성 강화 (17) — 2026-12-01 사용자 "상점에 소행성 강화 · 강화하면 소행성이 더 강해지고 보상은 좋아지게"
    //  일반 소행성만 강해져요: 체력 × ast_hard_hp^단계 · 보상(강화석 · 노랑 우주석) × ast_hard_rew^단계 (sim/asteroid_hard_sim.py — 등급 소행성까지 강해지면 레어에 갇혀요)
    //  쓰는 단계 = 산 단계 안에서 ◀ ▶ (공짜) — 안 깨지면 낮춰요
    int hardUse;
    public int HardOwned => up[17];
    public int HardLv => Mathf.Clamp(hardUse, 0, up[17]);
    public void SetHardLv(int lv) => hardUse = Mathf.Clamp(lv, 0, up[17]);
    // 배율 글 (2026-12-01 사용자 "509.71 · 23.97 이상해 — 숫자가 붙어"): 10 아래 ×1.47 · 100 아래 ×24.0 · 100 넘으면 ×510 (자릿수를 줄여요)
    public static string MulStr(float x) => x < 10f ? x.ToString("0.00") : x < 100f ? x.ToString("0.0") : x.ToString("N0");
    public static float HardHpAt(int lv) => Mathf.Pow(Mathf.Max(1f, Tuning.Get("ast_hard_hp", 1.08f)), Mathf.Max(0, lv));
    public static float HardRewAt(int lv) => Mathf.Pow(Mathf.Max(1f, Tuning.Get("ast_hard_rew", 1.04f)), Mathf.Max(0, lv));
    public float HardHpMul => HardHpAt(HardLv);
    public float HardRewMul => HardRewAt(HardLv);
    // 보상 배율만큼 개수 (평균 = n × 배율, 소수는 확률로)
    public int HardCount(int n) { float f = n * HardRewMul; int k = Mathf.FloorToInt(f); if(UnityEngine.Random.value < f - k) k++; return k; }
    public float SpawnMul => 1f + UpPer(15) * up[15];
    // 소행성 강화 단계 lv 의 권장 초당 피해 (2026-12-01 사용자 "각 레벨마다 권장 채굴력 표시")
    //  = 일반 소행성 평균 체력(31) × 체력 배율 ÷ 나오는 간격(ast_spawn ÷ 소행성 유인) ÷ 여유(ast_hard_rec_eff 0.6, 총알이 날아가는 시간 · 남는 피해)
    //  이만큼이면 나오는 소행성을 거의 다 깨요 (sim/asteroid_zone_sim.py 와 같은 생각)
    public float HardRecDps(int lv)
    {
        float iv = Mathf.Max(0.2f, Tuning.Get("ast_spawn", 4f) / Mathf.Max(0.1f, SpawnMul));
        return 31.25f * Mathf.Max(0.1f, Tuning.Get("ast_hp_mul", 1f)) * HardHpAt(lv) / iv / Mathf.Max(0.1f, Tuning.Get("ast_hard_rec_eff", 0.6f));
    }         // 소행성 유인 (소행성이 더 자주) — 2026-12-01 사용자 "처음엔 별로 안 떨어지게, 업그레이드하면 점점 빨라지게"
    public long UpCost(int i)
    {
        if(i < 0 || i >= up.Length || up[i] >= UpMax[i]) return -1;
        double c = Tuning.Get("ast_up" + i + "_cost", UpCostDef[i]) * Math.Pow(Tuning.Get("ast_up" + i + "_grow", UpGrowDef[i]), up[i]);
        return (long)Math.Min(9e17, Math.Round(c));
    }
    // 업그레이드 설명 (지금 → 다음)
    public string UpEffect(int i, int n = 1)   // n = 한 번에 올릴 단계 (+1 · +5 · +10)
    {
        int l = up[i]; bool max = l >= UpMax[i];
        n = Mathf.Clamp(n, 1, Mathf.Max(1, UpMax[i] - l));
        float p = UpPer(i);
        // 소수 첫째 자리까지 (2026-12-01 강화석 등급 +0.4%/단계 가 '+0% → +0%' 로 보였어요)
        string Pct(int lv) => "+" + (p * lv * 100f).ToString("#,0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
        string Two(string a, string b) => max ? a : a + " → " + b;
        switch(i) {
            case 0: return Two("공격 속도 " + Pct(l), Pct(l + n));
            case 1: return Two("강화석 " + Pct(l), Pct(l + n));
            case 2: return Two("좋은 광석 · 높은 배율 " + Pct(l), Pct(l + n));
            case 3: return Two("나오는 빠르기 " + Pct(l), Pct(l + n));
            case 4: return Two(SlotCount + "칸", (SlotCount + n) + "칸");
            case 5: return Two("쉬는 동안 " + Pct(l), Pct(l + n));
            case 6: return Two("한 번에 " + (1 + l) + "발", (1 + l + n) + "발");
            case 7: return Two("채굴력 " + Pct(l), Pct(l + n));
            case 8: return Two("광석이 나올 확률 " + Pct(l), Pct(l + n));
            case 9: return Two("진열대 우주석 " + Pct(l), Pct(l + n));
            case 10: return Two("쉬는 동안 쌓임 " + CapHours.ToString("0.#") + "시간", (CapHours + p * n).ToString("0.#") + "시간");
            case 11: return Two("가방 " + InvCap + "칸", (InvCap + Mathf.RoundToInt(p * n)) + "칸");
            case 12: return Two("운석 확률 " + Pct(l), Pct(l + n));
            case 13: return Two("높은 등급 강화석 " + Pct(l), Pct(l + n));
            case 14: return Two("노랑 우주석 확률 " + Pct(l), Pct(l + n));
            case 15: return Two("소행성이 나오는 빠르기 " + Pct(l), Pct(l + n));
            case 17: return Two("체력 ×" + MulStr(HardHpAt(l)) + " · 보상 ×" + MulStr(HardRewAt(l)), "×" + MulStr(HardHpAt(l + n)) + " · ×" + MulStr(HardRewAt(l + n)));
            default: return Two("성운 광석 확률 " + Pct(l), Pct(l + n));
        }
    }
    // 진열대가 받는 우주석 (초당) = 광석 합 × 행성 버프 '우주석 획득' — 화면에 보이는 숫자 = 받는 숫자
    public float IncomeRate() => DisplayRate() * DisplayMul * (1f + Mathf.Max(0f, PlanetBuffManager.OreBonus));   // × 진열 효율 × 행성 버프
    // 진열한 광석 합 (초당, 버프 전)
    public float DisplayRate()
    {
        float r = 0f; int n = SlotCount;
        for(int i = 0; i < n; i++) if(slots[i] >= 0) r += OreRate(slots[i]);
        return r;
    }
    // 쉬는 동안 채광 (시간당 강화석, 등급별)
    float IdleStonePerHour(int g)
    {
        float kills = Tuning.Get("ast_idle_kills", 80f) * IdleMul;
        float p = Mathf.Max(0f, Tuning.Get("ast_stone_drop", 0.09f) * AmountMul);
        float sum = 0f; for(int k = 0; k < G; k++) sum += StoneW(k);
        return sum > 0f ? kills * p * StoneW(g) / sum : 0f;
    }
    float StoneW(int g) => Mathf.Max(0f, Tuning.Get("ast_stone_w" + g, StoneGradeW[g])) * (1f + StoneGradeBoost * g);   // 강화석 등급 업그레이드: 높은 등급일수록 더
    #endregion

    #region 조회
    public bool Loaded => loaded;
    public int Slot(int i) => i >= 0 && i < MaxSlots ? slots[i] : -1;
    public IReadOnlyList<int> Inventory => inv;
    public int Special(int g) => g >= 0 && g < G ? specialG[g] : 0;
    public int SpecialTotal { get { int n = 0; for(int g = SpecialFrom; g < G; g++) n += specialG[g]; return n; } }   // 쓰는 등급만
    public int Meteors => meteors;
    // 운석 '최근 얻은 것' (최대 10, 저장돼요) — kind 0 우주석 · 1 광석 · 2 노랑 우주석 · 3 성운 광석
    public readonly List<int> MetLogKind = new List<int>(), MetLogCode = new List<int>();
    public readonly List<long> MetLogAmt = new List<long>();
    public long Broken => broken;
    public long RareBroken => rareBroken;
    public long PendingOre => (long)Math.Floor(pendOre);
    public long PendingStones() { long n = 0; for(int g = 0; g < G; g++) n += (long)Math.Floor(pendStone[g]); return n; }
    public long PendingStone(int g) => g >= 0 && g < G ? (long)Math.Floor(pendStone[g]) : 0;
    public int Displayed() { int c = 0, n = SlotCount; for(int i = 0; i < n; i++) if(slots[i] >= 0) c++; return c; }
    // 쌓인 게 보관 한도에 거의 찼나 (서랍 빨간 점)
    public bool NearlyFull()
    {
        double capOre = IncomeRate() * 3600.0 * CapHours;
        if(capOre > 0 && pendOre >= capOre * 0.95) return true;
        for(int g = 0; g < G; g++) { double c = IdleStonePerHour(g) * CapHours; if(c >= 1 && pendStone[g] >= c * 0.95) return true; }
        return false;
    }
    #endregion

    #region 시간 계산 · 받기
    // 화면을 안 볼 때 지난 시간만큼 쌓아요 (진열대 우주석 + 느린 채광 강화석), 보관 한도 = 시간당 × ast_cap_hours
    //  force: 보는 중이어도 (앱을 내렸던 동안)
    public void Accrue(bool force = false)
    {
        long now = DateTime.UtcNow.Ticks;
        if(lastUtc <= 0 || now < lastUtc) { lastUtc = now; return; }
        double h = (now - lastUtc) / (double)TimeSpan.TicksPerHour;
        lastUtc = now;
        if(h <= 0 || (ScreenOpen && !force)) return;
        double cap = CapHours, ore = IncomeRate() * 3600.0;
        if(ore > 0) pendOre = Math.Min(ore * cap, pendOre + ore * h);
        for(int g = 0; g < G; g++) {
            double r = IdleStonePerHour(g);
            if(r > 0 && pendStone[g] < r * cap) pendStone[g] = Math.Min(r * cap, pendStone[g] + r * h);
        }
    }

    // '자리를 비운 동안' 받기 → 우주석 · 강화석 (받은 양을 돌려줘요)
    public long Collect(long[] stones)
    {
        Accrue();
        long ore = (long)Math.Floor(pendOre);
        pendOre -= ore;
        GiveOre(ore);
        var sm = UpgradeStoneManager.instance;
        for(int g = 0; g < G; g++) {
            long n = (long)Math.Floor(pendStone[g]);
            if(stones != null && g < stones.Length) stones[g] = n;
            if(n <= 0) continue;
            pendStone[g] -= n;
            if(sm != null) sm.addStone(TypeOf(g), (int)Math.Min(int.MaxValue, n));
        }
        return ore;
    }

    public static UpgradeStone.TypeOfStone TypeOf(int g) => (UpgradeStone.TypeOfStone)(5 - Mathf.Clamp(g, 0, G - 1));
    // 우주석 (회색 보석 Ore). 버프는 IncomeRate 에 이미 들어 있어요 (보이는 숫자 = 받는 숫자) · 판 값엔 안 붙어요
    static void GiveOre(long n) { if(n > 0 && GameManager.instance != null) GameManager.SetOre(n); }
    #endregion

    #region 화면에서 (보는 동안)
    // 일반 소행성을 깨면: 강화석 몇 개 (평균 = ast_stone_drop × 채광량 × 큰 돌 1.6) · 등급은 한 번 뽑아요
    public int RollStones(bool big, out int grade)
    {
        broken++;
        grade = 0;
        float p = Mathf.Max(0f, Tuning.Get("ast_stone_drop", 0.09f) * AmountMul * (big ? Tuning.Get("ast_big_mul", 1.6f) : 1f) * HardRewMul);   // × 소행성 강화 보상
        // 2026-12-01 사용자 "강화석이 너무 자주 나와" → 나오는 횟수만 줄이고 (최대 ast_stone_freq = 깬 소행성의 15%) 한 번에 더 많이 — 평균 양(p)은 그대로
        float q = Mathf.Min(p, Mathf.Clamp(Tuning.Get("ast_stone_freq", 0.15f), 0.01f, 1f));
        if(q <= 0f || UnityEngine.Random.value >= q) return 0;
        float per = p / q;   // 한 번 나올 때 개수 (평균)
        int n = Mathf.FloorToInt(per); if(UnityEngine.Random.value < per - n) n++;
        if(n <= 0) return 0;
        float sum = 0f; for(int g = 0; g < G; g++) sum += StoneW(g);
        float r = UnityEngine.Random.value * sum;
        for(int g = 0; g < G; g++) { r -= StoneW(g); if(r < 0f) { grade = g; break; } }
        return n;
    }
    // 일반 소행성을 깨면 우주석 (2026-12-01 사용자 "깰 때 우주석도 주게") = max(최소, 진열대 수입 몇 초 치) × 큰 돌 × 소행성 강화 보상
    //  진열대 수입에 맞춰 늘어서 처음부터 끝까지 '조금 · 자주' (평균은 보는 동안 수입을 조금 올려요, sim/asteroid_zone_sim.py)
    public long KillOre(bool big)
    {
        double b = Math.Max(Tuning.Get("ast_kill_ore_min", 3f), BestIncomeRate() * Tuning.Get("ast_kill_ore_sec", 2f));
        b *= (big ? Tuning.Get("ast_big_mul", 1.6f) : 1f) * HardRewMul * UnityEngine.Random.Range(0.8f, 1.2f);
        long n = (long)Math.Round(b);
        if(n > 0) GiveOre(n);
        return n;
    }
    public void GiveStone(int g, int n) { var sm = UpgradeStoneManager.instance; if(sm != null && n > 0) sm.addStone(TypeOf(g), n); }
    public void GiveParts(int n) { if(n > 0 && GameManager.instance != null) GameManager.SetParts(n); }   // 노랑 우주석

    // 광석 하나 뽑기: 등급(희귀 소행성이면 좋은 쪽) → 그 등급 안에서 종류 → 배율 x1~x2 (운이 좋으면 높게)
    public int RollOre(bool rare)
    {
        float luck = Luck;
        var w = new float[G]; float sum = 0f;
        for(int g = 0; g < G; g++) {
            float b = Tuning.Get((rare ? "ast_rare_g" : "ast_ore_g") + g, (rare ? RareGradeW : DropGradeW)[g]);
            w[g] = Mathf.Max(0f, b) * (1f + luck * g * 1.5f);
            sum += w[g];
        }
        int grade = 0;
        float r = UnityEngine.Random.value * sum;
        for(int g = 0; g < G; g++) { r -= w[g]; if(r < 0f) { grade = g; break; } }
        return RollOreOfGrade(grade);
    }
    // 그 등급 광석 하나 (등급 소행성 = 그 등급 광석)
    // span: 배율 폭 (1 = x1 ~ x2 · 4 = x1 ~ x5). 2026-12-01 사용자 "x1 ~ x5 · 대부분 x1 ~ x2 · 광석(소행성)이 커지면 x5 까지"
    public int RollOreOfGrade(int grade, float luckAdd = 0f, float span = 1f, float minMul = 1f)   // luckAdd: 큰 희귀 소행성이 배율을 더 높게 (2026-12-01)
    {
        float luck = Luck + Mathf.Max(0f, luckAdd);
        grade = Mathf.Clamp(grade, 0, G - 1);
        var ids = new List<int>();
        for(int i = 0; i < OreCount; i++) if(OreGrade[i] == grade) ids.Add(i);
        int id = ids.Count > 0 ? ids[UnityEngine.Random.Range(0, ids.Count)] : 0;
        // 배율: 1 + u^k (k 가 클수록 낮은 배율이 많아요 · 운이 k 를 낮춰요)
        float k = Mathf.Max(0.3f, Tuning.Get("ast_mult_k", 2.2f) / (1f + luck * 2f));
        // 배율 = 최소 + 무작위^k × 폭 (2026-12-01 사용자 "큼은 x2 이상 무조건 · 거대는 x3 이상 무조건"): 작음 · 보통 x1 ~ x2 · 큼 x2 ~ x3 · 거대 x3 ~ x5
        span = Mathf.Clamp(span, 0f, 4f);
        k *= Mathf.Pow(Mathf.Max(1f, span), Tuning.Get("ast_mult_span_pow", 1f));   // 폭이 넓을수록 높은 배율은 드물게
        float m = Mathf.Clamp(minMul, 1f, 5f) + Mathf.Pow(UnityEngine.Random.value, k) * span;
        return Enc(id, m);
    }
    // 희귀 소행성 크기 (2026-12-01 사용자 "크기에 따라 더 좋은 걸 · 같은 등급 안에서 크기 랜덤"): 0 작음 · 1 보통 · 2 큼 · 3 거대
    //  크기 ast_rsize_s{n} (0.8 · 1 · 1.25 · 1.5) · 비율 ast_rsize_w{n} (40 · 35 · 18 · 7) · 체력 × 크기^ast_rsize_hp_pow(2)
    //  보상: 광석 배율 운 + ast_rsize_luck × (크기 − 1) · 성운 광석 확률 × 크기 · 거대(3)는 광석 2개
    static readonly float[] RSizeS = { 0.8f, 1f, 1.25f, 1.5f }, RSizeW = { 50f, 40f, 8f, 2f };   // 2026-12-01 "큼 · 거대 확률 줄여" 40 · 35 · 18 · 7 → 50 · 40 · 8 · 2
    public static float RSize(int n) => Tuning.Get("ast_rsize_s" + n, RSizeS[Mathf.Clamp(n, 0, 3)]);
    public int RollRockSize()
    {
        float sum = 0f; for(int n = 0; n < 4; n++) sum += Mathf.Max(0f, Tuning.Get("ast_rsize_w" + n, RSizeW[n]));
        float r = UnityEngine.Random.value * sum;
        for(int n = 0; n < 4; n++) { r -= Mathf.Max(0f, Tuning.Get("ast_rsize_w" + n, RSizeW[n])); if(r < 0f) return n; }
        return 1;
    }
    // 크기마다 배율 (최소 ~ 최대): 작음 · 보통 x1 ~ x2 · 큼 x2 ~ x3 · 거대 x3 ~ x5 (ast_rsize_min{n} · ast_rsize_max{n})
    static readonly float[] RSizeMin = { 1f, 1f, 2f, 3f }, RSizeMax = { 2f, 2f, 3f, 5f };
    public static float RMin(int n) => Tuning.Get("ast_rsize_min" + n, RSizeMin[Mathf.Clamp(n, 0, 3)]);
    public static float RSpan(int n) => Mathf.Max(0f, Tuning.Get("ast_rsize_max" + n, RSizeMax[Mathf.Clamp(n, 0, 3)]) - RMin(n));
    public static string RSizeName(int n) => n == 0 ? "작은" : n == 2 ? "큰" : n == 3 ? "거대한" : "";
    // 등급 소행성 등급 (1 레어 ~ 5 고대): ast_rg_w1~5 (광석 운이 높은 등급을 조금 올려요)
    static readonly float[] RockGradeW = { 0f, 50f, 28f, 14f, 6f, 2f };
    public int RollRockGrade()
    {
        float luck = Luck, sum = 0f; var w = new float[G];
        for(int g = 1; g < G; g++) { w[g] = Mathf.Max(0f, Tuning.Get("ast_rg_w" + g, RockGradeW[g])) * (1f + luck * (g - 1) * 1.5f); sum += w[g]; }
        float r = UnityEngine.Random.value * sum;
        for(int g = 1; g < G; g++) { r -= w[g]; if(r < 0f) return g; }
        return 1;
    }
    public bool RollOreDrop() => UnityEngine.Random.value < Mathf.Clamp01(Tuning.Get("ast_ore_drop", 0.03f) * (1f + Luck) * OreDropMul);
    public bool RollPartsDrop() => UnityEngine.Random.value < Mathf.Clamp01(Tuning.Get("ast_parts_drop", 0.0005f) * PartsMul);
    public void RareBroke() => rareBroken++;

    // ---- 운석 (2026-12-01 사용자 "일정 확률로 운석이 소행성 안에서 — 깨면 랜덤으로 우주석 · 광석 · 노랑 우주석")
    public bool RollMeteorDrop(float mul = 1f) => UnityEngine.Random.value < Mathf.Clamp01(Tuning.Get("ast_meteor_drop", 0.01f) * mul * MeteorMul);
    public void AddMeteor(int n) { if(n > 0) meteors += n; }
    static readonly float[] MeteorOreW = { 55f, 30f, 12f, 3f, 0f, 0f };   // 운석 광석 등급 (좋은 건 드물게)
    // 채굴선으로 화면을 지나가는 동안 깰 수 있는 가장 높은 등급 소행성 (0 = 없음) — 채굴선 창 '깰 수 있는 소행성' 과 같은 계산
    public float Dps => BulletCount * 10f * DamageMul * FireMul / Mathf.Max(0.05f, Tuning.Get("ast_fire", 0.9f));
    public static float PassTime => Tuning.Get("ast_lane_px", 520f) / Mathf.Max(1f, Tuning.Get("ast_rare_speed", 42f)) * 0.85f;
    public static float RockHp(int g) { float[] d = { 0f, 300f, 1200f, 4000f, 12000f, 20000f }; return Tuning.Get("ast_rhp_g" + g, d[Mathf.Clamp(g, 1, 5)]); }
    public int MaxBreakableGrade() { float can = Dps * PassTime; int m = 0; for(int g = 1; g < G; g++) if(can >= RockHp(g)) m = g; return m; }
    // 운석 하나 깨기: kind 0 = 우주석 (amount) · 1 = 광석 (code, 가방에 넣어요 — 가득이면 sold) · 2 = 노랑 우주석 (amount)
    //  · 3 = 성운 광석 (code = 등급) — 깰 수 있는 등급 안에서만 (2026-12-01 사용자 "운석에서도 일정 확률로 성운 광석, 대신 깰 수 있는 광석 안에서만"), 낮은 등급일수록 잘 나와요
    public bool OpenMeteor(out int kind, out long amount, out int code, out bool kept, out long sold)
    {
        kind = 0; amount = 0; code = -1; kept = false; sold = 0;
        if(meteors <= 0) return false;
        meteors--;
        float w0 = Tuning.Get("ast_met_w_ore", 65f), w1 = Tuning.Get("ast_met_w_rock", 20f), w2 = Tuning.Get("ast_met_w_parts", 4f);
        int maxG = MaxBreakableGrade();
        int sf = SpecialFrom;
        float w3 = maxG >= sf ? Tuning.Get("ast_met_w_special", 5f) : 0f;   // 쓰는 등급(에픽~)을 깰 수 있을 때만
        float r = UnityEngine.Random.value * (w0 + w1 + w2 + w3);
        if(r >= w0 + w1 + w2) {
            // 성운 광석: 1 ~ maxG 중 (무게 = 1 / 등급)
            // 등급 비율 (2026-12-01 사용자 "유니크 · 전설 · 고대 확률이 이상해" — 예전 1/등급이라 고대가 16%): ast_met_sg2 ~ 5 (에픽 70 · 유니크 22 · 전설 6.5 · 고대 1.5)
            float[] sgw = { 0f, 0f, 70f, 22f, 6.5f, 1.5f };
            float sum = 0f; for(int g = sf; g <= maxG; g++) sum += Mathf.Max(0f, Tuning.Get("ast_met_sg" + g, sgw[g]));
            float x = UnityEngine.Random.value * sum; int pick = sf;
            for(int g = sf; g <= maxG; g++) { x -= Mathf.Max(0f, Tuning.Get("ast_met_sg" + g, sgw[g])); if(x < 0f) { pick = g; break; } }
            kind = 3; code = pick; amount = 1;
            AddSpecial(pick, 1);
            return true;
        }
        if(r < w0) {
            // 우주석: 진열대 수입 몇 분 치 (처음엔 최소값) × 0.6 ~ 1.6
            double baseAmt = Math.Max(Tuning.Get("ast_met_ore_min", 80f), BestIncomeRate() * Tuning.Get("ast_met_ore_sec", 600f));
            amount = (long)Math.Round(baseAmt * UnityEngine.Random.Range(0.6f, 1.6f));
            GiveOre(amount);
        } else if(r < w0 + w1) {
            kind = 1;
            float sum = 0f; for(int g = 0; g < G; g++) sum += Mathf.Max(0f, Tuning.Get("ast_met_g" + g, MeteorOreW[g]));
            float x = UnityEngine.Random.value * sum; int grade = 0;
            for(int g = 0; g < G; g++) { x -= Mathf.Max(0f, Tuning.Get("ast_met_g" + g, MeteorOreW[g])); if(x < 0f) { grade = g; break; } }
            code = RollOreOfGrade(grade);
            kept = AddOre(code, out sold);
        } else {
            kind = 2;
            amount = UnityEngine.Random.Range(Mathf.RoundToInt(Tuning.Get("ast_met_parts_min", 1f)), Mathf.RoundToInt(Tuning.Get("ast_met_parts_max", 2f)) + 1);
            GiveParts((int)amount);
        }
        return true;
    }
    public void AddSpecial(int g, int n) { if(n > 0 && g >= 1 && g < G) specialG[g] += n; }
    public bool UseSpecial(int g) { if(g < 1 || g >= G || specialG[g] <= 0) return false; specialG[g]--; return true; }
    // 장비 강화: 에픽 ~ 고대 장비는 강화할 때마다 같은 등급 성운 광석 1개 (일반 · 레어는 필요 없음 · ast_special_need 0 이면 모두 필요 없음)
    //  2026-12-01 사용자 "성운 광석은 에픽부터 필요하게" → ast_special_from = 2 (레어 성운 광석은 더 안 나와요)
    //  장비 등급 번호(Equips.MaterialClass 0 일반 ~ 5 고대) = 소행성 등급 번호
    public static int SpecialFrom => Mathf.Clamp(Mathf.RoundToInt(Tuning.Get("ast_special_from", 2f)), 1, G - 1);
    public static bool NeedsSpecial(Equips.MaterialClass g) => (int)g >= SpecialFrom && Tuning.Get("ast_special_need", 1f) > 0f;
    // 등급 소행성을 깨면 그 등급 성운 광석이 나올 확률 = ast_special_g{g} × 성운 광석 탐지 (최대 100%)
    static readonly float[] SpecialChanceDef = { 0f, 0.3f, 0.25f, 0.2f, 0.15f, 0.1f };
    public float SpecialChance(int g) => g < SpecialFrom ? 0f : Mathf.Clamp01(Tuning.Get("ast_special_g" + g, SpecialChanceDef[Mathf.Clamp(g, 0, G - 1)]) * SpecialMul);
    public static string SpecialName(int g) => GradeName[Mathf.Clamp(g, 0, G - 1)] + " 성운 광석";

    // 보관함에 넣기. 가득 차면 보관함에서 가장 낮은 광석과 비교해 더 낮은 쪽을 팔아 우주석으로 (sold = 판 값, 0 이면 안 팔았어요)
    //  돌려주는 값: 새 광석이 보관함에 남았나
    public bool AddOre(int code, out long sold)
    {
        sold = 0;
        if(inv.Count < InvCap) { inv.Add(code); SortInv(); return true; }
        int low = inv.Count - 1;   // 높은 순으로 정렬돼 있어요
        if(OreRate(inv[low]) < OreRate(code)) { sold = SellPrice(inv[low]); inv.RemoveAt(low); GiveOre(sold); inv.Add(code); SortInv(); return true; }
        sold = SellPrice(code); GiveOre(sold); return false;
    }
    // 보관함에서 이 광석 코드의 자리 (없으면 -1)
    public int InvIndexOf(int code) => inv.IndexOf(code);
    void SortInv() => inv.Sort((a, b) => OreRate(b).CompareTo(OreRate(a)));
    // 이 광석을 진열하면 좋아지나 (빈 칸이 있거나 더 낮은 광석이 있으면)
    public bool CanImprove(int code)
    {
        int n = SlotCount; float r = OreRate(code);
        for(int i = 0; i < n; i++) if(slots[i] < 0 || OreRate(slots[i]) < r) return true;
        return false;
    }
    // 보관함 index 의 광석을 진열: 빈 칸 → 아니면 가장 낮은 칸과 바꿔요 (내린 광석은 보관함으로)
    public bool PlaceFromInv(int index)
    {
        if(index < 0 || index >= inv.Count) return false;
        int code = inv[index], n = SlotCount, at = -1;
        for(int i = 0; i < n; i++) if(slots[i] < 0) { at = i; break; }
        if(at < 0) { float low = float.MaxValue; for(int i = 0; i < n; i++) { float r = OreRate(slots[i]); if(r < low) { low = r; at = i; } } }
        if(at < 0) return false;
        if(!ScreenOpen) Accrue();
        inv.RemoveAt(index);
        if(slots[at] >= 0) inv.Add(slots[at]);
        slots[at] = code;
        SortInv();
        return true;
    }
    // 최고 조합 (2026-12-01 사용자 "진열대에 제일 좋은 조합으로 설정해 주는 버튼"): 진열 중 + 보관함을 모아 초당 높은 순으로 열린 칸을 채워요
    // 최고 조합 수입 (초당): 진열 중 + 가방 광석으로 열린 칸을 가장 좋게 채웠을 때 × 진열 효율 × 행성 버프
    //  2026-12-01 사용자 "깰 때 · 운석 우주석은 최고 조합 기준으로" — 진열을 안 해도 손해 없게 · 0.5초마다 한 번만 다시 계산
    float bestIncCache = -1f, bestIncT = -99f;
    public float BestIncomeRate()
    {
        if(Time.unscaledTime - bestIncT > 0.5f || bestIncCache < 0f) {
            bestIncT = Time.unscaledTime;
            bestIncCache = BestRate() * DisplayMul * (1f + Mathf.Max(0f, PlanetBuffManager.OreBonus));
        }
        return bestIncCache;
    }
    float BestRate()
    {
        var all = new List<int>(inv); int n = SlotCount;
        for(int i = 0; i < n; i++) if(slots[i] >= 0) all.Add(slots[i]);
        all.Sort((a, b) => OreRate(b).CompareTo(OreRate(a)));
        float r = 0f; for(int i = 0; i < n && i < all.Count; i++) r += OreRate(all[i]);
        return r;
    }
    public bool IsBestArranged() => DisplayRate() >= BestRate() - 1e-4f;
    public bool AutoArrange()
    {
        if(IsBestArranged()) return false;
        if(!ScreenOpen) Accrue();
        int n = SlotCount;
        var all = new List<int>(inv);
        for(int i = 0; i < n; i++) if(slots[i] >= 0) { all.Add(slots[i]); slots[i] = -1; }
        all.Sort((a, b) => OreRate(b).CompareTo(OreRate(a)));
        int k = 0;
        for(; k < n && k < all.Count; k++) slots[k] = all[k];
        inv.Clear(); for(; k < all.Count; k++) inv.Add(all[k]);
        SortInv();
        return true;
    }
    // 진열대 i 칸 → 보관함
    public void Unslot(int i)
    {
        if(i < 0 || i >= MaxSlots || slots[i] < 0) return;
        if(!ScreenOpen) Accrue();
        inv.Add(slots[i]); slots[i] = -1; SortInv();
    }
    // 보관함 index 의 광석 팔기 → 우주석
    public long Sell(int index)
    {
        if(index < 0 || index >= inv.Count) return 0;
        long p = SellPrice(inv[index]);
        inv.RemoveAt(index);
        GiveOre(p);
        return p;
    }
    // 상점 업그레이드 (우주석으로)
    // 한 번에 n 단계 (2026-12-01 사용자 "+1 +5 +10"): 남은 단계까지만 · 값 = 다음 n 단계 값의 합
    public int UpStepsLeft(int i, int n) => i < 0 || i >= up.Length ? 0 : (int)Math.Min((long)n, (long)UpMax[i] - up[i]);
    public long UpCostN(int i, int n)
    {
        int k = UpStepsLeft(i, n); if(k <= 0) return -1;
        double sum = 0, b = Tuning.Get("ast_up" + i + "_cost", UpCostDef[i]), g = Tuning.Get("ast_up" + i + "_grow", UpGrowDef[i]);
        for(int s = 0; s < k; s++) sum += Math.Round(b * Math.Pow(g, up[i] + s));
        return (long)Math.Min(9e17, sum);
    }
    public bool UpgradeN(int i, int n)
    {
        long c = UpCostN(i, n);
        if(c < 0 || GameManager.instance == null || GameManager.GetOre() < c) return false;
        int k = UpStepsLeft(i, n);
        GameManager.SetOre(-c);
        bool hardTop = i == 17 && hardUse >= up[17];
        up[i] += k;
        if(hardTop) hardUse = up[17];
        return true;
    }
    public bool Upgrade(int i)
    {
        long c = UpCost(i);
        if(c < 0 || GameManager.instance == null || GameManager.GetOre() < c) return false;
        GameManager.SetOre(-c);
        bool hardTop = i == 17 && hardUse >= up[17];   // 소행성 강화: 가장 높은 단계를 쓰고 있었으면 새 단계로 따라 올라가요
        up[i]++;
        if(hardTop) hardUse = up[17];
        return true;
    }
    #endregion

    #region 저장
    public void LoadData(GameData d)
    {
        for(int i = 0; i < MaxSlots; i++) slots[i] = d.astOreSlots != null && i < d.astOreSlots.Count && d.astOreSlots[i] >= 100 ? d.astOreSlots[i] : -1;
        inv.Clear(); if(d.astOreInv != null) foreach(int c in d.astOreInv) if(c >= 100) inv.Add(c);
        for(int i = 0; i < up.Length; i++) up[i] = d.astUp != null && i < d.astUp.Count ? Mathf.Clamp(d.astUp[i], 0, UpMax[i]) : 0;
        pendOre = d.astPend != null && d.astPend.Count > 0 ? Math.Max(0.0, d.astPend[0]) : 0.0;
        for(int g = 0; g < G; g++) pendStone[g] = d.astPend != null && d.astPend.Count > g + 1 ? Math.Max(0.0, d.astPend[g + 1]) : 0.0;
        lastUtc = d.astLastUtc; broken = d.astBroken; rareBroken = d.astRare; for(int g = 0; g < G; g++) specialG[g] = d.astSpecialG != null && g < d.astSpecialG.Count ? Mathf.Max(0, d.astSpecialG[g]) : 0;
        if(d.astSpecialG == null && d.astSpecial > 0) specialG[4] += d.astSpecial;   // 예전 저장 (전설 · 고대용 하나였어요) → 전설 성운 광석으로
        meteors = Mathf.Max(0, d.astMeteor);
        hardUse = Mathf.Clamp(d.astHardUse, 0, up[17]);
        MetLogKind.Clear(); MetLogCode.Clear(); MetLogAmt.Clear();
        if(d.astMetLogKind != null && d.astMetLogCode != null && d.astMetLogAmt != null)
            for(int i = 0; i < d.astMetLogKind.Count && i < d.astMetLogCode.Count && i < d.astMetLogAmt.Count && i < 10; i++) { MetLogKind.Add(d.astMetLogKind[i]); MetLogCode.Add(d.astMetLogCode[i]); MetLogAmt.Add(d.astMetLogAmt[i]); }
        SortInv();
        loaded = true;
        Accrue();   // 꺼져 있던 동안
    }

    public void SaveData(GameData d)
    {
        if(!loaded) return;   // 불러오기 전엔 덮어쓰지 않아요
        if(!ScreenOpen) Accrue(); else lastUtc = DateTime.UtcNow.Ticks;
        d.astOreSlots = new List<int>(slots);
        d.astOreInv = new List<int>(inv);
        d.astUp = new List<int>(up);
        var p = new List<double> { pendOre }; p.AddRange(pendStone); d.astPend = p;
        d.astLastUtc = lastUtc; d.astBroken = broken; d.astRare = rareBroken; d.astSpecialG = new List<int>(specialG); d.astSpecial = 0; d.astMeteor = meteors; d.astHardUse = hardUse;
        d.astMetLogKind = new List<int>(MetLogKind); d.astMetLogCode = new List<int>(MetLogCode); d.astMetLogAmt = new List<long>(MetLogAmt);
    }
    #endregion
}
