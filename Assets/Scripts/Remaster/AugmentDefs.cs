using System.Collections.Generic;
using UnityEngine;

// 증강 데이터 정의 (설계서 v3 2-4-2, 증강_목록_초안.md)
// 번호는 저장 데이터(축복)에 쓰여서 앞의 넷은 순서를 바꾸지 말고 뒤에만 추가해요.
// 증강 v3 (2026-12-01): 번호는 그대로 쓰고 뜻만 바꿔요 — Chain = 단련, Curse = 영혼, Split = 사냥, Gravity = 시간, Treasure = 풍요, Plague = 비움, Rule = 규칙 (뒤에 추가). 이름은 AugmentDefsV3.cs
public enum AugTag { Chain, Curse, Split, Treasure, Crit, Plague, Thunder, Frost, Gravity, Guard, Weapon, Rule }
public enum AugGrade { Silver = 0, Gold = 1, Prism = 2 }

// 출격 가능한 보조 무기 (기본총 제외)
public enum SideWeapon { None = -1, DoubleGun = 0, Bomber, TrackingGun, Poison, Orbital, Lazer, StrLaser, Sniper, BounceGun, Meteor }   // Meteor: 2026-11-21 추가 (저장은 숫자라 맨 뒤에만 붙여요)

public class AugmentDef
{
    public string id;
    public string name;
    public AugTag tag;
    public AugGrade grade;
    public int maxLevel;
    public string icon;
    public SideWeapon requiredWeapon = SideWeapon.None;
    public int fusion = -1;           // 합체 번호 (AugmentDefs.Fusions). 카드 또는 합체 무기 전용 증강
    public bool fusionCard;           // 합체 카드 (고르면 무기 A + B 합체)
    public bool ultimate;             // 합체 무기 종결 증강 (합체 전용 3개를 다 모으면 나와요)
    public bool planetOnly;           // 행성 한 판 전용 능력치 카드 (2026-11-25)
    public SideWeapon grantWeapon = SideWeapon.None;   // 행성 '추가 무기' 카드: 고르면 이 무기를 두 번째 칸에 (2026-11-25)
    public AugTag? tag2;              // 증강 v3: 두 번째 키워드 (다리 카드 23장). 시너지를 양쪽에 다 세요
    public bool open = true;          // 증강 v3: 처음부터 열림 (아니면 인정 환생 · 관문 등으로 열려요, 6단계)
    public string cost;               // 증강 v3 규칙 카드: 대가 (빨간 글)
    public System.Func<int, string> describe;
    public bool Has(AugTag t) => tag == t || (tag2.HasValue && tag2.Value == t);

    public AugmentDef(string id, string name, AugTag tag, AugGrade grade, int maxLevel, string icon, System.Func<int, string> describe, SideWeapon req = SideWeapon.None)
    {
        this.id = id; this.name = name; this.tag = tag; this.grade = grade;
        this.maxLevel = maxLevel; this.icon = icon; this.describe = describe; requiredWeapon = req;
    }
}

// 무기 합체 (설계서 2-4-1): 무기 A 전용 증강 3개를 모두 모으면 짝 무기 B 카드가 나와요
public class FusionDef
{
    public SideWeapon a, b;
    public string name, card, effect;
    public string[] augs;      // 합체 무기 전용 증강 3개
    public FusionDef(SideWeapon a, SideWeapon b, string name, string card, string effect, params string[] augs)
    {
        this.a = a; this.b = b; this.name = name; this.card = card; this.effect = effect; this.augs = augs;
    }
}

// 조합 계열: 두 메인 계열을 각각 2개 이상(2단계는 4개 이상) 모으면 켜지는 약한 보너스
public class ComboDef
{
    public string god, name;
    public AugTag a, b;
    public string tier1, tier2;
    public ComboDef(string god, string name, AugTag a, AugTag b, string tier1, string tier2)
    {
        this.god = god; this.name = name; this.a = a; this.b = b; this.tier1 = tier1; this.tier2 = tier2;
    }
}

public static partial class AugmentDefs
{
    // 메인 계열 9개 (보물·무기 전용 제외) · 증강 v3 = 키워드 8개 (AugmentDefsV3.cs)
    static readonly AugTag[] OldMainTags = {
        AugTag.Chain, AugTag.Curse, AugTag.Split, AugTag.Crit, AugTag.Plague,
        AugTag.Thunder, AugTag.Frost, AugTag.Gravity, AugTag.Guard
    };
    public static AugTag[] MainTags => V3 ? KeywordsV3 : OldMainTags;
    public static bool IsMain(AugTag t) => V3 ? IsKeywordV3(t) : t != AugTag.Treasure && t != AugTag.Weapon && t != AugTag.Rule;

    static float Lin(int L, float a, float b) => a + b * (L - 1);

    // ---- 효과 수치 (★ 레벨 L). 숫자는 시뮬레이션·테스트 전 초안
    // 연쇄
    public static float IgniteDamage(int L) => Lin(L, 0.5f, 0.15f);          // 플레이어 공격력 대비
    public static float GunpowderRadius(int L) => Lin(L, 0.15f, 0.05f);
    public static float EmberTick(int L) => Lin(L, 0.15f, 0.05f);            // 폭발 피해 대비 (0.5초마다 4번)
    public static int ChainDepth(int L) => 4 + L;
    public static float FurnacePer(int L) => Lin(L, 0.002f, 0.0005f);         // 폭발 1회당 폭발 피해 +
    public const float FurnaceCap = 2f;
    public static float ShrapnelDamage(int L) => Lin(L, 0.3f, 0.1f);
    public static float HeatwaveDamage(int L) => Lin(L, 0.2f, 0.1f);
    public static float HammerDamage(int L) => Lin(L, 3f, 1.5f);
    public static int CarpetBombs(int L) => Mathf.Min(2 + L, 6);
    // 저주
    public static float SoulPerKill(int L) => 0.001f * (1 + 0.375f * (L - 1));
    public static float BloodDamage(int L) => V3 ? BloodDmg[L] : Lin(L, 0.4f, 0.1f);   // v3 숫자는 AugmentDefsV3.cs
    public static float ChainsSlow(int L) => Lin(L, 0.10f, 0.025f);
    public static float WraithPerBoss(int L) => 0.03f * (1 + 0.25f * (L - 1));
    public static float SlaughterPerKill(int L) => 0.002f * (1 + 0.25f * (L - 1));
    public static float AbyssPerCurse(int L) => Lin(L, 0.06f, 0.02f);
    public static int DeathmarkEvery(int L) => 50 - 5 * (L - 1);
    public static float TartarusMult(int L) => Lin(L, 2f, 0.25f);
    // 증식
    public static float MultiShotChance(int L) => Lin(L, 0.15f, 0.05f);
    public static float BigShotSize(int L) => Lin(L, 0.15f, 0.05f);
    public static float TwinChance(int L) => Lin(L, 0.10f, 0.03f);
    public static int RicochetCount(int L) => L;   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float StardustShotPer100(int L) => 0.05f * (1 + 0.25f * (L - 1));
    public static float SplitChance(int L) => Lin(L, 0.10f, 0.03f);
    public static float RefractChance(int L) => Lin(L, 0.25f, 0.10f);
    public static int StarswarmGenerations(int L) => 1 + L;
    // 치명
    public static float AimChance(int L) => Lin(L, 8f, 2f);                   // %p
    public static float VitalDamage(int L) => Lin(L, 0.3f, 0.1f);
    public static float ExecuteLine(int L) => V3 ? ExecuteV3[L] : Lin(L, 0.10f, 0.01f);
    public static float HuntChance(int L) => Lin(L, 15f, 5f);
    public static float StreakPer(int L) => Lin(L, 0.10f, 0.025f);
    public const int StreakMax = 10;
    public static float OvercritRate(int L) => Lin(L, 1f, 0.25f);
    public static float RevengeSeconds(int L) => Lin(L, 10f, 2f);
    public static int MoonhuntEvery(int L) => 1000 - 200 * (L - 1);
    // 전염
    public static float InfectSeconds(int L) => Lin(L, 2f, 0.5f);
    public static float PoisonTickBase(int L) => L > 0 ? Lin(L, 0.10f, 0.02f) : 0.10f;   // 0.5초마다 중첩 1당 공격력 대비
    public static float VenomBonus(int L) => Lin(L, 0.3f, 0.1f);
    public static float CloudSize(int L) => Lin(L, 0.25f, 0.05f);
    public static float CorrodeBonus(int L) => Lin(L, 0.10f, 0.03f);
    public static int ContagionTargets(int L) => 2 + L;   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float MutatePer(int L) => Lin(L, 0.005f, 0.001f);
    public const float MutateCap = 3f;
    public static int ToxburstStacks(int L) => 10 - (L - 1);
    public static float NemesisBoss(int L) => Lin(L, 0.3f, 0.1f);
    // 번개
    public static float StaticChance(int L) => Lin(L, 0.10f, 0.03f);
    public static int ConductJumps(int L) => L;   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float OverloadBonus(int L) => Lin(L, 0.3f, 0.1f);
    public static float RodBonus(int L) => Lin(L, 0.10f, 0.05f);
    public static float ChainlightPer(int L) => Lin(L, 0.15f, 0.05f);
    public static int CapacitorEvery(int L) => 100 - 10 * (L - 1);
    public static float StormInterval(int L) => Lin(L, 10f, -1f);
    public static int JudgmentJumps(int L) => 2 + L;
    // 냉기
    public static float FrostSlow(int L) => Lin(L, 0.20f, 0.05f);
    public static float ChillSeconds(int L) => Lin(L, 1f, 0.25f);
    public static float FreezeChance(int L) => Lin(L, 0.05f, 0.015f);
    public static float ShatterBonus(int L) => Lin(L, 0.5f, 0.15f);
    public static float SnowflakeRadius(int L) => Lin(L, 2f, 0.3f);
    public static float PermafrostPer(int L) => 0.01f * (1 + 0.25f * (L - 1));
    public static float GlacierDamage(int L) => Lin(L, 0.6f, 0.15f);
    public static float NorthwindInterval(int L) => Lin(L, 20f, -3f);
    // 중력
    public static float PullRadius(int L) => Lin(L, 1.5f, 0.25f);
    public static float FieldSlow(int L) => Lin(L, 0.15f, 0.05f);
    public static float TimeSlow(int L) => Lin(L, 0.15f, 0.05f);
    public static float MassPer(int L) => Lin(L, 0.02f, 0.005f);
    // 중력 우물 간격 (2026-11-25 사용자: 블랙홀 무기가 증강보다 좋아야 → 10~6초 에서 12~8초, 무기는 8초)
    public static float HorizonInterval(int L) => Lin(L, Tuning.Get("horizon_interval_base", 12f), -Tuning.Get("horizon_interval_step", 1f));
    public static float HasteSeconds(int L) => Lin(L, 3f, 0.5f);
    public static float CollapseDamage(int L) => Lin(L, 1.5f, 0.5f);
    public static float ChronoSeconds(int L) => Lin(L, 5f, 1f);
    public const int ChronoUses = 3;
    // 수호
    public static float CounterDamage(int L) => Lin(L, 3f, 1f);
    public static float PolishPer(int L) => V3 ? PolishPerV3[L] : Lin(L, 0.05f, 0.01f);
    public static int RegenEvery(int L) => V3 ? Mathf.Max(1, RegenEveryV3.Int(L)) : 30 - 4 * (L - 1);
    public static int AegisBlocks(int L) => V3 ? AegisV3.Int(L) : L;   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float UnyieldBonus(int L) => Lin(L, 0.5f, 0.15f);
    public static float OathPer(int L) => Lin(L, 0.01f, 0.0025f);
    public const float OathCap = 2f;
    // 보물
    public static float CollectorBonus(int L) => V3 ? CollectorV3[L] : Lin(L, 0.25f, 0.10f);
    public static float HarvestChance(int L) => V3 ? HarvestV3[L] : Lin(L, 0.10f, 0.05f);
    // 무기 전용 (무기마다 3개, 설계서 2-4-1)
    public static float QualityBonus(int L) => 0.15f * (L - 1);              // 효과가 숫자 없는 증강: ★2부터 그 무기 피해 +15%씩
    // 2026-11-22 증강 하나씩 측정 → 조정안 v3 (탄 개수는 그대로, 피해만)
    public static float DgRapid(int L) => Lin(L, Tuning.Get("dg_rapid_base", 0.50f), Tuning.Get("dg_rapid_step", 0.20f));   // 쌍발총 공격속도 (측정 ×1.37 → 15~35% 에서 40~100%, 셋 다 최대 ×5 목표)
    public static float DgAccelDamage(int L) => Lin(L, Tuning.Get("dg_accel_dmg_base", 0.25f), Tuning.Get("dg_accel_dmg_step", 0.15f));   // 탄 가속 피해 + (측정 ×1.02 라서 추가)
    public static float DgAccel(int L) => Lin(L, 0.30f, 0.10f);              // 쌍발총 탄속
    public static float BmBig(int L) => Lin(L, 0.25f, 0.08f);                // 폭격기 폭발 범위
    public static float BmSecond(int L) => Lin(L, Tuning.Get("bm_second_base", 0.40f), Tuning.Get("bm_second_step", 0.05f));   // 2차 폭발 피해 (40~100% → 40~60%)
    public static float CarpetDamage => Tuning.Get("carpet_damage", 0.4f);   // 연속 투하 추가 폭탄 피해 (100% → 40%, 측정 ×4.25)
    public static int MtRain(int L) => L;                                    // 운석 유성우: 운석 +1·2·3 (최대 ★3, 2026-11-25 개수 규칙: 레벨마다 +1)
    public static float MtBig(int L) => Lin(L, 0.25f, 0.08f);                // 운석 범위 +
    public static float MtBurn(int L) => Lin(L, Tuning.Get("mt_burn_base", 0.20f), Tuning.Get("mt_burn_step", 0.06f));   // 불타는 구덩이: 0.5초마다 운석 피해의 이 비율 (2026-11-22 사용자: 초반형·후반형 나누기, 후반형: 15~35% → 20~44%)
    // 운석 합체 (2026-11-21)
    public static int BdMore(int L) => L; // 별의 낙인: 낙인 운석 +   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float BdAim(int L) => Lin(L, 0.5f, 0.2f);                  // 별의 낙인: 치명 피해 +
    public static int BdChain(int L) => L;                                   // 별의 낙인 처형 낙인 (R ★3): 옮겨 가는 횟수
    public static float ImWell(int L) => Lin(L, 0.08f, 0.03f);               // 대충돌: 블랙홀 범위 + (2026-11-21 사용자: 30~70% → 15~35% → 최대 20%: 8·11·14·17·20%)
    public static int ImMore(int L) => L; // 대충돌 소행성대: 블랙홀마다 운석 + ("중력 지속" 대신, 2026-11-21)   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float ImEnergy(int L) => Lin(L, 0.8f, 0.4f);               // 대충돌 충돌 에너지 (R ★3): 큰 운석 피해 + 80·120·160% (2026-11-21, 연쇄 충돌 대신)
    public static int TkMulti(int L) => L;                                   // 미사일 추가 +1·2·3 (최대 ★3, 2026-11-25 개수 규칙: 레벨마다 +1)
    public static float TkHoming(int L) => Lin(L, 0.50f, 0.15f);             // 선회 속도
    public static float TkHomingDamage(int L) => Lin(L, Tuning.Get("tk_homing_dmg_base", 0.15f), Tuning.Get("tk_homing_dmg_step", 0.10f));   // 추적 강화 미사일 피해 + (측정 ×0.96 라서 추가)
    public static float TkWarhead(int L) => Lin(L, 0.30f, 0.10f);            // 명중 폭발 피해
    public static float PsLong(int L) => Lin(L, 2f, 0.5f);                   // 독 지대 지속 (초)
    public static float PsToxic(int L) => Lin(L, Tuning.Get("ps_toxic_base", 0.80f), Tuning.Get("ps_toxic_step", 0.25f));   // 독 지대 피해 (2026-11-22 사용자: 초반형·후반형 나누기, 후반형: 50~110% → 80~180%)
    public static float ObFast(int L) => Lin(L, 0.30f, 0.10f);               // 드론 공격속도 (속사)
    // 드론 추가: 드론이 늘수록 한 대 피해가 줄어요 (1/2/3/4대 = 100/75/60/50%, 측정 ×3.97). 드론 수는 그대로
    public static float ObShare(int L) => L > 0 ? 1f / (1f + Tuning.Get("drone_share", 0.2f) * L) : 1f;
    public static float ObShock(int L) => Lin(L, 15f, 5f);                   // (예전 충격탄, 지금은 안 써요)
    public static float LzLong(int L) => Lin(L, 2f, 0.5f);                   // 360 레이저 지속 (초)
    // 레이저 폭 (2026-11-20: +30~70% 는 빔이 원래 가늘어서 눈에 안 띄었어요 → 배율 3 = ★1 +90%, ★5 +210%. tuning.txt beam_width_mul)
    public static float BeamWidth(int L) => Lin(L, 0.30f, 0.10f) * Tuning.Get("beam_width_mul", 3f);
    // 블랙홀 (2026-11-20, 예전 직선 레이저 자리)
    public static float BhBigDamage(int L) => Lin(L, Tuning.Get("bh_big_dmg_base", 0.30f), Tuning.Get("bh_big_dmg_step", 0.15f));   // 거대 중력 빨아들이는 피해 + (측정 ×1.11 라서 추가)
    public static float BhBig(int L) => Lin(L, 0.10f, 0.05f);                // 반경 + (2026-11-21 사용자: 만렙이 너무 커서 20~60% → 10~30%)
    public static float BhLong(int L) => Lin(L, 0.5f, 0.25f);                // 열려 있는 시간 + (초)
    public static float BhCollapse(int L) => Lin(L, Tuning.Get("bh_collapse_base", 1.0f), Tuning.Get("bh_collapse_step", 0.5f));   // (50~150% → 100~300%, 2026-11-22 사용자: 초반형·후반형 나누기 초반형)            // 붕괴 폭발 피해 +
    // 블랙홀 합체 (2026-11-20)
    public static float SgCharge(int L) => Lin(L, 0.4f, 0.4f);               // 특이점 저격: 블랙홀 간격 - (초). ★5 = 2초 (2026-11-20: 3초는 너무 많다고 해서)
    public static float SgMark(int L) => Lin(L, 0.05f, 0.025f);              // 특이점 저격: 모인 적 1마리당 피해 + (추가)
    public static float SgEcho(int L) => Lin(L, 0.2f, 0.1f);                 // 특이점 저격: 저격 뒤 작은 블랙홀이 다시 열릴 확률
    public static float GvBig(int L) => Lin(L, 0.25f, 0.1f);                 // 중력 폭탄: 폭발 범위 +
    public static int GvMore(int L) => L; // 중력 폭탄 블랙홀탄 추가: 한 번에 쏘는 블랙홀탄 +   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float GvMass(int L) => Lin(L, 0.04f, 0.02f);               // 중력 폭탄: 모인 적 1마리당 피해 + (추가)
    public static float SnFast(int L) => Lin(L, 0.20f, 0.05f);               // 저격총 장전 감소
    public static float SnHead(int L) => Lin(L, 1.0f, 0.3f);                 // 저격총 치명 피해
    public static float BnAccel(int L) => Lin(L, 0.20f, 0.05f);              // 튈 때마다 탄속
    public static float BnAccelDamage(int L) => Lin(L, Tuning.Get("bn_accel_dmg_base", 0.01f), Tuning.Get("bn_accel_dmg_step", 0.01f));   // 탄성 가속: 튈 때마다 피해 + (처음 피해 기준, 측정 ×1.03 라서 추가)
    public static float BounceGrowDamage(int L) => Lin(L, Tuning.Get("bouncegrow_base", 0.05f), Tuning.Get("bouncegrow_step", 0.0125f));   // 튈 때마다 처음 피해의 + (v3: 곱하지 않고 더해요. 2026-11-22 사용자: 40% 너무 높아 → 10~20%)
    public static int BounceExtra(int L) => 1 + L;                           // 튕김 강화
    public static float CmTail(int L) => Lin(L, 0.25f, 0.125f);              // 혜성탄 긴 꼬리: 꼬리 길이·피해 +
    public static int CmBounce(int L) => L; // 혜성탄 궤도 연장: 튕김 +   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float CmImpact(int L) => Lin(L, 0.4f, 0.2f);               // 혜성탄 혜성 충돌 (R ★3): 1발 × 이 값 × (1 + 0.1 × 튕긴 수)

    // 합체 무기 전용
    // 합체 증강 피해 배율 (2026-11-23 사용자: 합체 증강 최대 250k~400k 로): 합체 전용 증강 레벨 합 ÷ 최대 레벨 합 만큼 1 → 이 값으로. 셋 다 최대면 그대로 곱해요. 탄 개수는 그대로
    //  측정 "합체 확인"(11-23)의 합체 증강 최대를 250k~400k 에 맞춘 값. tuning fz_aug_mul_<카드 id>
    public static readonly System.Collections.Generic.Dictionary<string, float> FusionAugMulDefaults = new System.Collections.Generic.Dictionary<string, float> {
        { "fz_guided", 0.59f },   // 집중 포화 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_satlaser", 2.96f },   // 위성 레이저 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_railgun", 2.7f },   // 레일건 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_plague", 0.9f },   // 역병 폭탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_splitdbl", 0.11f },   // 분열 쌍발 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_micro", 0.7f },   // 마이크로 미사일 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_toxsat", 1.3f },   // 독안개 드론 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_starlight", 1.18f },   // 별빛 섬광 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_singularity", 5.32f },   // 특이점 저격 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_gravbomb", 1.01f },   // 중력 폭탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_constellation", 1.25f },   // 혜성탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_brand", 3.86f },   // 운석 낙인 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_impact", 3.11f },   // 대충돌 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
    };
    // 합체 기본 피해 배율 (2026-11-24 사용자: 합체만(증강 없음)일 때 무리 + 보스 합이 비슷하게). tuning fz_base_mul_<카드 id>
    //  합체 증강 없을 때부터 곱해요. 합체 증강 최대(무리)는 그대로 두려고 fz_aug_mul 을 이만큼 나눠 뒀어요
    public static readonly System.Collections.Generic.Dictionary<string, float> FusionBaseMulDefaults = new System.Collections.Generic.Dictionary<string, float> {
        { "fz_splitdbl", 1.43f },   // 분열 쌍발 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_railgun", 0.38f },   // 레일건 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_brand", 0.68f },   // 운석 낙인 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_gravbomb", 1.41f },   // 중력 폭탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_satlaser", 0.36f },   // 위성 레이저 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_constellation", 0.75f },   // 혜성탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_starlight", 0.94f },   // 별빛 섬광 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_plague", 2.96f },   // 역병 폭탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_singularity", 0.57f },   // 특이점 저격 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_impact", 1.23f },   // 대충돌 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_toxsat", 2.75f },   // 독안개 드론 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_guided", 0.73f },   // 집중 포화 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_micro", 2.23f },   // 마이크로 미사일 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
    };
    // 종결 배율·종결 보스 배율 (2026-11-25 사용자: 종결도 분류 점수대로 (A)). tuning ult_scale_<카드 id>, ult_boss_mul_<카드 id> (기본 1, 종결만 측정 뒤에 맞춰요)
    //  (2026-11-25 종결만 측정(3분, 무기 멈춤) + 사용자 분류 점수 (6점 무리 = 1.5M, 보스 1점 = 무리 1점 × 0.55))
    //  보스 배율은 종결이 직접 때리는 피해에만 붙어요. 무기 탄을 빌려 쓰는 종결(역병·분열·마이크로·운석 낙인)은 보스 피해도 종결 배율로만
    public static readonly System.Collections.Generic.Dictionary<string, float> UltScaleDefaults = new System.Collections.Generic.Dictionary<string, float> {
        { "fz_guided", 1.83f },   // 집중 포화
        { "fz_satlaser", 1.37f },   // 위성 레이저
        { "fz_railgun", 0.2f },   // 레일건
        { "fz_plague", 2.6f },   // 역병 폭탄
        { "fz_splitdbl", 8.5f },   // 분열 쌍발
        { "fz_micro", 1.95f },   // 마이크로 미사일
        { "fz_toxsat", 3.19f },   // 독안개 드론
        { "fz_starlight", 4.52f },   // 별빛 섬광
        { "fz_singularity", 2.1f },   // 특이점 저격
        { "fz_gravbomb", 8.34f },   // 중력 폭탄
        { "fz_constellation", 1.26f },   // 혜성탄
        { "fz_brand", 8.57f },   // 운석 낙인
        { "fz_impact", 1.99f },   // 대충돌
    };
    public static readonly System.Collections.Generic.Dictionary<string, float> UltBossMulDefaults = new System.Collections.Generic.Dictionary<string, float> {
        { "fz_guided", 1.67f },   // 집중 포화
        { "fz_satlaser", 31.3f },   // 위성 레이저
        { "fz_railgun", 16.9f },   // 레일건
        { "fz_plague", 0.84f },   // 역병 폭탄 (보스 배율 자리를 거의 안 거쳐요)
        { "fz_splitdbl", 2.66f },   // 분열 쌍발 (보스 배율 자리를 거의 안 거쳐요)
        { "fz_micro", 2.59f },   // 마이크로 미사일 (보스 배율 자리를 거의 안 거쳐요)
        { "fz_toxsat", 6.54f },   // 독안개 드론
        { "fz_starlight", 4f },   // 별빛 섬광
        { "fz_singularity", 12.87f },   // 특이점 저격
        { "fz_gravbomb", 6.21f },   // 중력 폭탄
        { "fz_constellation", 11.86f },   // 혜성탄
        { "fz_brand", 1.95f },   // 운석 낙인 (보스 배율 자리를 거의 안 거쳐요)
        { "fz_impact", 3.77f },   // 대충돌
    };
    public static float UltScale(int f) => Tuning.Get("ult_scale_" + Fusions[f].card, UltScaleDefaults.TryGetValue(Fusions[f].card, out float v) ? v : 1f);
    public static float UltBossMul(int f) => Tuning.Get("ult_boss_mul_" + Fusions[f].card, UltBossMulDefaults.TryGetValue(Fusions[f].card, out float v) ? v : 1f);
    public static float FusionBaseMul(FusionDef f) => Tuning.Get("fz_base_mul_" + f.card, FusionBaseMulDefaults.TryGetValue(f.card, out float v) ? v : 1f);
    public static float FusionAugMul(FusionDef f) =>Tuning.Get("fz_aug_mul_" + f.card, FusionAugMulDefaults.TryGetValue(f.card, out float v) ? v : 1f);
    // 합체 보스 추가 피해 배율 (2026-11-24 사용자: 합체 보스 추가 피해 배율): 합체 무기가 보스를 때릴 때만 곱해요 (무리 상대 피해·탄 개수는 그대로). tuning fz_boss_mul_<카드 id>
    //  (2026-11-24 사용자: 합체만(합체 증강 없음) 기준, 보스 피해 = 자기 무리 피해의 약 절반) 측정 "합체 확인"(11-24 03:03) 합체만 값으로 정했어요. 증강 최대는 아직 안 맞췄어요
    public static readonly System.Collections.Generic.Dictionary<string, float> FusionBossMulDefaults = new System.Collections.Generic.Dictionary<string, float> {
        { "fz_micro", 0.2f },   // 마이크로 미사일 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_brand", 1.53f },   // 운석 낙인 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_guided", 1.35f },   // 집중 포화 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_railgun", 1.94f },   // 레일건 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_satlaser", 8.99f },   // 위성 레이저 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_plague", 0.23f },   // 역병 폭탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_toxsat", 0.17f },   // 독안개 드론 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_singularity", 2.8f },   // 특이점 저격 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_impact", 1.6f },   // 대충돌 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_starlight", 2.28f },   // 별빛 섬광 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_constellation", 3.6f },   // 혜성탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_splitdbl", 0.2f },   // 분열 쌍발 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_gravbomb", 0.88f },   // 중력 폭탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
    };
    // 합체 증강 최대일 때 보스 배율 (2026-11-25 측정(tools/fusion_balance_measured.js): 사용자 분류 + 증강 최대 예전 목표 × 실버 1.4). 합체 증강 레벨만큼 fz_boss_mul → fz_boss_mul_max (합체만과 증강 최대의 보스 비율을 따로 맞추려고)
    public static readonly System.Collections.Generic.Dictionary<string, float> FusionBossMulMaxDefaults = new System.Collections.Generic.Dictionary<string, float> {
        { "fz_guided", 0.75f },   // 집중 포화 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_satlaser", 3.23f },   // 위성 레이저 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_railgun", 1.79f },   // 레일건 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_plague", 0.25f },   // 역병 폭탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_splitdbl", 4f },   // 분열 쌍발 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_micro", 0.2f },   // 마이크로 미사일 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_toxsat", 0.76f },   // 독안개 드론 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_starlight", 2.92f },   // 별빛 섬광 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_singularity", 1.7f },   // 특이점 저격 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_gravbomb", 4.4f },   // 중력 폭탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_constellation", 4.3f },   // 혜성탄 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_brand", 1.29f },   // 운석 낙인 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
        { "fz_impact", 1.5f },   // 대충돌 (2026-11-25 측정 + 사용자 분류 점수 (무리 전용 8:2 … 보스 전용 3:8), 증강 최대 6점 무리 770k)
    };
    public static float FusionBossMulMax(FusionDef f) => Tuning.Get("fz_boss_mul_max_" + f.card, FusionBossMulMaxDefaults.TryGetValue(f.card, out float v) ? v : FusionBossMul(f));
    public static float FusionBossMul(FusionDef f) => Tuning.Get("fz_boss_mul_" + f.card, FusionBossMulDefaults.TryGetValue(f.card, out float v) ? v : 1f);
    public static SideWeapon SideOf(TraitsData.WeaponType t) => t switch {
        TraitsData.WeaponType.DoubleGun => SideWeapon.DoubleGun, TraitsData.WeaponType.TrackingMissile => SideWeapon.TrackingGun,
        TraitsData.WeaponType.SniperGun => SideWeapon.Sniper, TraitsData.WeaponType.Bomber => SideWeapon.Bomber,
        TraitsData.WeaponType.BounceGun => SideWeapon.BounceGun, TraitsData.WeaponType.Poison => SideWeapon.Poison,
        TraitsData.WeaponType.CircleLaser => SideWeapon.Lazer, TraitsData.WeaponType.StrLaser => SideWeapon.StrLaser,
        TraitsData.WeaponType.CodeA => SideWeapon.Orbital, TraitsData.WeaponType.Meteor => SideWeapon.Meteor, _ => SideWeapon.None };
    public const float FusionPower = 3f, FusionPowerFull = 5f;               // 합체 직후 A의 3배, 전용 증강 3개를 다 모으면 5배
    public static float GbDouble(int L) => Lin(L, 1.0f, 0.2f);
    public static int GbMissile(int L) => 2 + (L - 1) / 2;
    public static int GbFleet(int L) => 4 + L;
    public static int SatMore(int L) => 1 + L;   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float SatLong(int L) => Lin(L, 3f, 1f);
    public static float SatFocus(int L) => Lin(L, 1.5f, 0.5f);
    public static float RgCharge(int L) => Lin(L, 0.25f, 0.05f);
    public static float RgBlast(int L) => Lin(L, 0.30f, 0.10f);
    public static int RgMegaEvery(int L) => 5 - L;
    // 증강별 피해 보정 (2026-11-25 사용자: 효과가 거의 없는 증강은 '약함'(골드 ×1.8·실버 ×1.3), 너무 센 증강은 '셈'(골드 ×3·실버 ×1.6) 으로). tuning aug_adj_<id>
    //  그 증강을 가지면 합체 무기 피해 × Lerp(1, 이 값, 레벨/최대). 탄 개수 같은 효과는 그대로 두고 피해만 (사용자 규칙)
    //  측정 "합체 확인" 11-24 05:09 증강 하나씩 (무리 3상황 평균, 합체만 대비 배수)
    public static readonly System.Collections.Generic.Dictionary<string, float> AugAdjDefaults = new System.Collections.Generic.Dictionary<string, float> {
        { "bd_more", 0.51f },   // 운석 낙인 연속 낙인: 측정 ×5.87 → ×3
        { "ts_more", 0.51f },   // 독안개 드론 드론 증원: 측정 ×5.92 → ×3
        { "ts_ring", 0.64f },   // 독안개 드론 역병의 고리: 측정 ×4.66 → ×3
        { "sd_more", 0.72f },   // 분열 쌍발 분열 추가: 측정 ×4.18 → ×3
        { "pb_spread", 0.75f },   // 역병 폭탄 역병 확산: 측정 ×4.00 → ×3
        { "gv_more", 0.82f },   // 중력 폭탄 블랙홀탄 추가: 측정 ×3.66 → ×3
        { "sd_extra", 0.44f },   // 분열 쌍발 추가 탄: 측정 ×3.61 → ×1.6
        { "sat_cool", 1.32f },   // 위성 레이저 냉각 장치: 측정 ×0.98 → ×1.3
        { "gv_support", 1.36f },   // 중력 폭탄 폭격 지원: 측정 ×0.95 → ×1.3
        { "gv_power", 1.26f },   // 중력 폭탄 대형 폭약: 측정 ×1.04 → ×1.3
        { "fc_keep", 1.29f },   // 집중 포화 조준 유지: 측정 ×1.01 → ×1.3
        { "fc_escort_power", 1.15f },   // 집중 포화 호위 화력: 측정 ×1.13 → ×1.3
        { "sd_accel", 1.7f },   // 분열 쌍발 튕김 가속: 측정 ×1.06 → ×1.8
        { "sd_endless", 1.43f },   // 분열 쌍발 무한 분열: 측정 ×1.26 → ×1.8
        { "pb_toxic", 1.66f },   // 역병 폭탄 맹독 폭발: 측정 ×1.08 → ×1.8
    };
    public static float AugAdj(string id) => Tuning.Get("aug_adj_" + id, AugAdjDefaults.TryGetValue(id, out float v) ? v : 1f);
    // 약한 증강을 올린 몫은 설명에도 보여요 ("합체 피해 +N%")
    static string AdjText(string id, int L, AugmentDef def)
    {
        float a = AugAdj(id);
        if(a <= 1.001f || def == null) return "";
        return $"\n합체 피해 +{P((a - 1f) * Mathf.Clamp01(L / (float)Mathf.Max(1, def.maxLevel)))}";
    }

    public static int FcStack(int L) => 5 * L;                               // 집중 강화: 쌓임 최대 +5 / 레벨 (+25% 피해)
    public static int FcSalvo(int L) => L;                                   // 집중 사격: 폭탄 +1 / 레벨
    public static float FcFinale(int L) => Tuning.Get("focus_finale_mul", 20f) + 8f * (L - 1);   // 최후의 일격: 지금 폭탄 1발 × 20 · 28 · 36 (2026-11-24 빨리 쏘게 바꾸며 1발이 작아져서 올렸어요)
    public static int RgBolts(int L) => L;   // 번개 추가(실버): 주변 번개 +1 / 레벨 (2026-11-24 사용자)
    public static float FzSilverPct(int L) => Tuning.Get("fz_silver_per", 0.1f) * L;   // 합체 실버 증강: 레벨당 +10% (피해 또는 공격 속도)
    // 합체마다 실버 증강 id (FusionDef.augs 밖이라 합체 위력·종결 조건에 안 들어가요). 테스트 창·합체 풀기에서 써요
    public static readonly string[][] FusionSilvers = {
        new[] { "gb_power", "gb_rapid", "fc_escort", "fc_escort_power", "fc_keep" }, new[] { "sat_power", "sat_cool" }, new[] { "rg_static", "rg_bolt" }, new[] { "pb_reload", "pb_power" }, new[] { "sd_extra", "sd_rapid" },
        new[] { "mc_fuel", "mc_reload" }, new[] { "ts_rapid", "ts_power" }, new[] { "sl_power", "sl_reload" }, new[] { "sg_twin", "sg_scope", "sg_power" }, new[] { "gv_cluster", "gv_support", "gv_power" },
        new[] { "cm_power", "cm_rapid" }, new[] { "bd_rain", "bd_reload" }, new[] { "im_rain", "im_reload" },
    };
    public static int PbMore(int L) => L;                                    // 역병 폭탄 역병 살포 (최대 ★3): 독탄 +1·2·3 (2026-11-21, "독 장판 확대" 대신)
    public static float PbToxic(int L) => Lin(L, 1.0f, 0.3f);
    public static int PbSpread(int L) => L;
    public static int SdMore(int L) => L;   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float SdAccel(int L) => Lin(L, 0.30f, 0.10f);
    public static float SdEndless(int L) => Lin(L, 0.15f, 0.10f);
    // 록온 미사일 (2026-11-21, 예전 사냥개 탄 자리)
    public static int LkMore(int L) => L; // 다중 록온: 록온 +   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static int McPod(int L) => L; // 마이크로 미사일 미사일 포드: 적마다 미사일 +   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float LkBlast(int L) => Lin(L, 0.5f, 0.25f);               // 고폭 탄두 (R ★3): 꽂힐 때 범위 폭발 피해 (미사일 피해의 비율)
    public static float TsTrail(int L) => Lin(L, 0.50f, 0.15f);
    public static int TsMore(int L) => L;   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float TsRing(int L) => Lin(L, 2.5f, 0.5f);
    // 별빛 섬광 (2026-11-21, 360 레이저 + 운석. 예전 프리즘 빔 자리)
    public static int SlMore(int L) => L; // 별무리: 한 번에 떨어지는 별 +   // 2026-11-25 개수 규칙: 레벨마다 +1, 최대 ★3 (최대값은 예전과 같아요)
    public static float SlLong(int L) => Lin(L, 0.25f, 0.10f);               // 긴 빛살: 빛살 길이 +
    public static float SlEight(int L) => Lin(L, 0.5f, 0.25f);               // 여덟 갈래 (R ★3): 대각선 빛살 길이 (가로·세로 빛살의 비율)

    static string P(float v) => $"{v * 100:0.#}%";

    static AugmentDef A(string id, string name, AugTag tag, AugGrade grade, System.Func<int, string> d, int max = 0, SideWeapon req = SideWeapon.None)
        => new AugmentDef(id, name, tag, grade, max > 0 ? max : grade == AugGrade.Prism ? 3 : 5, id, d, req);

    const AugGrade S = AugGrade.Silver, G = AugGrade.Gold, R = AugGrade.Prism;

    // 지금 쓰는 증강 목록: aug_v3 1 = v3 100장 + 무기 · 행성 카드, 0 = 예전 9계열 77장 + 무기 · 행성 카드
    public static List<AugmentDef> All => V3 ? AllV3 : AllOld;
    static List<AugmentDef> allOld, allV3;
    static List<AugmentDef> AllOld { get { if(allOld == null) { allOld = new List<AugmentDef>(OldKw); allOld.AddRange(SharedList); } return allOld; } }
    static List<AugmentDef> AllV3 { get { if(allV3 == null) { allV3 = V3Cards(); allV3.AddRange(SharedList); } return allV3; } }

    // 예전 9계열 + 보물 (aug_v3 0)
    static readonly List<AugmentDef> OldKw = new List<AugmentDef> {
        // ---- 연쇄 (헤파이스토스)
        A("ignite", "점화탄", AugTag.Chain, S, L => $"적을 처치하면 작은 폭발\n(공격력의 {P(IgniteDamage(L))} 범위 피해)"),
        A("gunpowder", "화약 연구", AugTag.Chain, S, L => $"모든 폭발 범위 +{P(GunpowderRadius(L))}"),
        A("embers", "잔불", AugTag.Chain, S, L => $"폭발 자리에 2초간 불길이 남음\n(0.5초마다 폭발 피해의 {P(EmberTick(L))})"),
        A("chain", "연쇄 폭발", AugTag.Chain, G, L => $"폭발로 죽은 적도 폭발\n(최대 {ChainDepth(L)}단 연쇄)"),
        A("furnace", "용광로", AugTag.Chain, G, L => $"누적: 폭발 1번마다 폭발 피해 +{FurnacePer(L) * 100:0.##}%\n(최대 +{P(FurnaceCap)})"),
        A("shrapnel", "파편", AugTag.Chain, G, L => $"폭발할 때 파편 3개가 주변 적에게 튐\n(폭발 피해의 {P(ShrapnelDamage(L))})"),
        A("heatwave", "열폭풍", AugTag.Chain, G, L => $"폭발이 주변 적을 밀어내며\n폭발 피해의 {P(HeatwaveDamage(L))} 추가 피해"),
        A("hammer", "대장장이의 망치", AugTag.Chain, R, L => $"연쇄가 10단에 닿으면 화면 전체 충격파\n(공격력의 {P(HammerDamage(L))})"),

        // ---- 저주 (타르타로스)
        A("soul", "영혼 수확", AugTag.Curse, S, L => $"누적: 이번 원정에서 처치할수록 피해 증가\n(처음 100마리 동안 +{SoulPerKill(L) * 10000:0.#}%, 갈수록 천천히)"),
        A("bloodprice", "피의 대가", AugTag.Curse, S, L => $"실드 -1, 피해 +{P(BloodDamage(L))}"),
        A("chains", "무거운 사슬", AugTag.Curse, S, L => $"적 이동속도 -{P(ChainsSlow(L))}\n대신 내 공격속도 -5%"),
        A("wraith", "망령", AugTag.Curse, S, L => $"누적: 보스 처치마다 피해 +{P(WraithPerBoss(L))}"),
        A("slaughter", "학살자의 저주", AugTag.Curse, G, L => $"누적: 처치할수록 피해 크게 증가\n(처음 100마리 동안 +{SlaughterPerKill(L) * 10000:0.#}%, 갈수록 천천히)\n대신 처치 1000마다 적 이동속도 +1%"),
        A("abyss", "심연의 계약", AugTag.Curse, G, L => $"가진 저주 증강 1개마다\n모든 누적 효과 +{P(AbyssPerCurse(L))}"),
        A("deathmark", "죽음의 표식", AugTag.Curse, G, L => $"처치 {DeathmarkEvery(L)}마리마다 적 하나 즉사\n(보스는 최대 체력의 10%)"),
        A("tartarus", "타르타로스의 문", AugTag.Curse, R, L => $"실드가 1칸만 남으면\n모든 누적 효과 ×{TartarusMult(L):0.##}"),

        // ---- 증식 (닉스)
        A("multishot", "다중 사격", AugTag.Split, S, L => $"모든 총이 {P(MultiShotChance(L))} 확률로 1발 추가 발사"),
        A("bigshot", "큰 탄", AugTag.Split, S, L => $"탄 크기 +{P(BigShotSize(L))}"),
        A("twin", "쌍둥이탄", AugTag.Split, S, L => $"{P(TwinChance(L))} 확률로 탄 1발 추가 발사\n(다중 사격과 별도 판정)"),
        A("ricochet", "반사 파편", AugTag.Split, S, L => $"탄이 화면 끝에 닿으면 {RicochetCount(L)}회 반사", 3),
        A("stardustshot", "별의 먼지탄", AugTag.Split, G, L => $"누적: 처치 100마다 탄 크기 +{P(StardustShotPer100(L))}"),
        A("split", "분열", AugTag.Split, G, L => $"적중 시 {P(SplitChance(L))} 확률로\n주변 적 2마리에게 파편"),
        A("refract", "굴절", AugTag.Split, G, L => $"레이저가 적을 맞히면 {P(RefractChance(L))} 확률로\n옆 적 2마리에게 굴절 (피해 50%)"),
        A("starswarm", "닉스의 별무리", AugTag.Split, R, L => $"파편이 다시 분열\n(최대 {StarswarmGenerations(L)}세대)"),

        // ---- 치명 (아르테미스)
        A("aim", "정조준", AugTag.Crit, S, L => $"치명타 확률 +{AimChance(L):0.#}%p"),
        A("vital", "급소", AugTag.Crit, S, L => $"치명타 피해 +{P(VitalDamage(L))}"),
        A("execute", "처형", AugTag.Crit, S, L => $"체력이 {P(ExecuteLine(L))} 이하로 남은 일반 적은 즉사"),
        A("hunt", "사냥감 표시", AugTag.Crit, S, L => $"보스에게 치명타 확률 +{HuntChance(L):0.#}%p"),
        A("streak", "연속 치명", AugTag.Crit, G, L => $"치명타가 이어질수록 치명 피해 +{P(StreakPer(L))}\n(최대 {StreakMax}번, 치명타가 아니면 처음부터)"),
        A("overcrit", "초과 치명", AugTag.Crit, G, L => $"치명타 확률이 100%를 넘은 만큼\n치명 피해로 전환 (×{OvercritRate(L):0.##})"),
        A("revenge", "복수", AugTag.Crit, G, L => $"실드를 잃으면 {RevengeSeconds(L):0.#}초 동안\n치명타 확률 100%"),
        A("moonhunt", "달의 사냥", AugTag.Crit, R, L => $"누적: 치명타 {MoonhuntEvery(L):N0}번마다\n화면 전체에 치명타 3배 피해"),

        // ---- 전염 (아레스)
        A("infect", "감염탄", AugTag.Plague, S, L => $"모든 탄에 {InfectSeconds(L):0.#}초 독 부여\n(0.5초마다 중첩 1당 공격력의 {P(PoisonTickBase(L))})"),
        A("venom", "맹독", AugTag.Plague, S, L => $"독 피해 +{P(VenomBonus(L))}\n(독 비행기 독 지대 포함)"),
        A("cloud", "독구름 확장", AugTag.Plague, S, L => $"독 지대 크기 +{P(CloudSize(L))}"),
        A("corrode", "부식", AugTag.Plague, S, L => $"독에 걸린 적은 받는 피해 +{P(CorrodeBonus(L))}"),
        A("contagion", "전염", AugTag.Plague, G, L => $"독에 걸린 적이 죽으면\n주변 {ContagionTargets(L)}마리에게 독 전염", 3),
        A("mutate", "변이", AugTag.Plague, G, L => $"누적: 독이 옮을 때마다 독 피해 +{MutatePer(L) * 100:0.##}%\n(최대 +{P(MutateCap)})"),
        A("toxburst", "독 폭발", AugTag.Plague, G, L => $"독이 {ToxburstStacks(L)}중첩 쌓이면 터지며\n주변 적에게 피해와 독"),
        A("nemesis", "아레스의 역병", AugTag.Plague, R, L => $"화면의 일반 적(5마리 이상)이 모두 독에 걸리면\n3초 뒤 한꺼번에 소멸 · 15초에 한 번\n(보스는 최대 체력의 {P(NemesisBoss(L))})"),

        // ---- 번개 (제우스)
        A("static", "정전기탄", AugTag.Thunder, S, L => $"적중 시 {P(StaticChance(L))} 확률로\n번개가 옆 적에게 2번 튐 (공격력의 50%)"),
        A("conduct", "전도", AugTag.Thunder, S, L => $"번개가 튀는 횟수 +{ConductJumps(L)}", 3),
        A("overload", "과부하", AugTag.Thunder, S, L => $"번개 피해 +{P(OverloadBonus(L))}"),
        A("rod", "피뢰침", AugTag.Thunder, S, L => $"번개가 보스를 먼저 노리고\n보스에게 번개 피해 +{P(RodBonus(L))}"),
        A("chainlight", "연쇄 번개", AugTag.Thunder, G, L => $"번개가 튈 때마다 피해 +{P(ChainlightPer(L))}"),
        A("capacitor", "축전", AugTag.Thunder, G, L => $"누적: 번개 {CapacitorEvery(L)}번마다 낙뢰 1번\n(공격력의 300% 범위 피해)"),
        A("storm", "뇌운", AugTag.Thunder, G, L => $"{StormInterval(L):0}초마다 무작위 적 5마리에 낙뢰"),
        A("judgment", "제우스의 심판", AugTag.Thunder, R, L => $"낙뢰를 맞은 적에게서\n번개가 {JudgmentJumps(L)}회 추가로 튐"),

        // ---- 냉기 (보레아스)
        A("frostshot", "서리탄", AugTag.Frost, S, L => $"적중 시 2초 동안 이동속도 -{P(FrostSlow(L))}"),
        A("chill", "한기", AugTag.Frost, S, L => $"둔화 지속 +{ChillSeconds(L):0.##}초"),
        A("freeze", "빙결", AugTag.Frost, S, L => $"느려진 적을 맞히면 {P(FreezeChance(L))} 확률로\n2초간 빙결 (보스 제외)"),
        A("shatter", "얼음 깨기", AugTag.Frost, S, L => $"얼어 있는 적에게 피해 +{P(ShatterBonus(L))}"),
        A("snowflake", "눈송이", AugTag.Frost, G, L => $"처치 시 반경 {SnowflakeRadius(L):0.#} 안의 적을 둔화"),
        A("permafrost", "영구동토", AugTag.Frost, G, L => $"누적: 빙결 50번마다 빙결 확률 +{PermafrostPer(L) * 100:0.##}%p\n(최대 +15%p)"),
        A("glacier", "빙하 폭발", AugTag.Frost, G, L => $"얼었던 적이 깨지거나 얼어서 죽으면\n주변에 공격력의 {P(GlacierDamage(L))} 폭발"),
        A("northwind", "북풍", AugTag.Frost, R, L => $"{NorthwindInterval(L):0}초마다 화면 전체 3초 빙결\n(보스는 1초)"),

        // ---- 중력 (크로노스)
        A("pull", "끌어당김", AugTag.Gravity, S, L => $"적중 시 반경 {PullRadius(L):0.##} 안의 적을\n맞은 적 쪽으로 끌어당겨 한데 모음"),
        A("field", "중력장", AugTag.Gravity, S, L => $"우주선 가까이 온 적 이동속도 -{P(FieldSlow(L))}"),
        A("timeslow", "시간 지연", AugTag.Gravity, S, L => $"보스 이동속도 -{P(TimeSlow(L))}"),
        A("mass", "질량 증폭", AugTag.Gravity, S, L => $"화면의 적 1마리마다 피해 +{P(MassPer(L))}\n(최대 30마리)"),
        A("horizon", "중력 우물", AugTag.Gravity, G, L => $"{HorizonInterval(L):0}초마다 블랙홀이\n적을 한곳에 모음"),
        A("haste", "시간 가속", AugTag.Gravity, G, L => $"10초마다 {HasteSeconds(L):0.#}초 동안 공격속도 +50%"),
        A("collapse", "중력 붕괴", AugTag.Gravity, G, L => $"블랙홀이 사라질 때 큰 폭발\n(공격력의 {P(CollapseDamage(L))})"),
        A("chronostop", "크로노스의 정지", AugTag.Gravity, R, L => $"실드가 깎이면 {ChronoSeconds(L):0}초간 적의 시간 정지\n(원정마다 {ChronoUses}회)"),

        // ---- 수호 (아테나)
        A("armor", "강철 장갑", AugTag.Guard, S, L => $"실드 +{L}, 공격속도 -{3 * L}%"),
        A("counter", "반격", AugTag.Guard, S, L => $"실드가 깎이면 우주선 주변 큰 폭발\n(공격력의 {P(CounterDamage(L))})"),
        A("polish", "방패 연마", AugTag.Guard, S, L => $"남은 실드 1칸마다 피해 +{P(PolishPer(L))}"),
        A("regen", "재생", AugTag.Guard, S, L => $"{RegenEvery(L)}스테이지마다 실드 1칸 회복"),
        A("aegis", "아이기스", AugTag.Guard, G, L => $"스테이지마다 처음 {AegisBlocks(L)}회의 실드 피해 방어", 3),
        A("unyield", "불굴", AugTag.Guard, G, L => $"실드가 1칸이면 피해 +{P(UnyieldBonus(L))}"),
        A("oath", "수호의 맹세", AugTag.Guard, G, L => $"누적: 실드를 잃지 않고 넘긴 스테이지마다\n피해 +{OathPer(L) * 100:0.##}% (최대 +{P(OathCap)})"),
        A("barrier", "아테나의 방벽", AugTag.Guard, R, L => $"실드가 0이 되면 1칸으로 버티고\n화면의 일반 적을 정리 (원정마다 {L}번)"),

        // ---- 보물 (아프로디테)
        A("extraarms", "추가 무장", AugTag.Treasure, G, L => "이번 원정에 무기 칸 +1\n(가진 무기 중 하나를 골라 장착)", 1),
        A("collector", "별의 먼지 수집가", AugTag.Treasure, G, L => $"이번 원정 환생 보상 +{P(CollectorBonus(L))}"),
        A("rerollbag", "리롤 주머니", AugTag.Treasure, S, L => "이번 원정 리롤 +3회"),
        A("spareshield", "예비 실드", AugTag.Treasure, S, L => "실드 +1", 3),
        A("harvest", "풍년", AugTag.Treasure, G, L => $"증강을 받을 때 {P(HarvestChance(L))} 확률로\n1개 추가 선택", 3),
    };

    // 두 판이 같이 쓰는 카드: 행성 능력치 · 추가 무기 · 무기 전용 · 합체 (static 생성자에서 합체 카드를 붙여요)
    static readonly List<AugmentDef> SharedList = new List<AugmentDef> {
        // ---- 행성 전용 능력치 카드 (2026-11-25 사용자: 행성은 무기 증강 + 능력치 카드만, 확률로 섞여서. 계열 증강은 세트가 있어야 의미가 있어서 행성에선 빼요)
        Planet(A("pl_power", "화력 강화", AugTag.Weapon, S, L => $"모든 무기 피해 +{P(PlPower(L))}", 5)),
        Planet(A("pl_rapid", "속사 강화", AugTag.Weapon, S, L => $"모든 무기 공격 속도 +{P(PlRapid(L))}", 5)),
        Planet(A("pl_crit", "약점 포착", AugTag.Weapon, S, L => $"치명타 확률 +{PlCrit(L):0.#}%p", 5)),
        // 행성 '추가 무기' 카드 (2026-11-25 사용자: 두 번째 무기는 무조건 주지 말고 증강으로, 확률은 너무 낮지 않게). 이미 깬 행성의 무기만
        GrantWeapon(SideWeapon.DoubleGun, "pw_dg"),
        GrantWeapon(SideWeapon.TrackingGun, "pw_tk"),
        GrantWeapon(SideWeapon.Bomber, "pw_bm"),
        GrantWeapon(SideWeapon.Poison, "pw_ps"),
        GrantWeapon(SideWeapon.BounceGun, "pw_bn"),
        GrantWeapon(SideWeapon.Sniper, "pw_sn"),
        GrantWeapon(SideWeapon.Lazer, "pw_lz"),
        GrantWeapon(SideWeapon.Orbital, "pw_ob"),
        GrantWeapon(SideWeapon.StrLaser, "pw_bh"),
        GrantWeapon(SideWeapon.Meteor, "pw_mt"),

        // ---- 무기 전용 (무기마다 3개. 원정 준비에서 고른 무기 것만 나와요. 3개를 다 모으면 합체 카드)
        A("dg_rapid", "쌍둥이 연사", AugTag.Weapon, S, L => $"[쌍발총] 공격속도 +{P(DgRapid(L))}", 0, SideWeapon.DoubleGun),
        A("dg_accel", "탄 가속", AugTag.Weapon, S, L => $"[쌍발총] 탄속 +{P(DgAccel(L))}\n피해 +{P(DgAccelDamage(L))}", 0, SideWeapon.DoubleGun),
        A("dg_cross", "교차 사격", AugTag.Weapon, G, L => $"[쌍발총] 두 총구가 서로 다른 적을 조준{Q(L)}", 3, SideWeapon.DoubleGun),
        A("bm_big", "대형 폭탄", AugTag.Weapon, S, L => $"[폭격기] 폭발 범위 +{P(BmBig(L))}", 0, SideWeapon.Bomber),
        A("bm_second", "2차 폭발", AugTag.Weapon, S, L => $"[폭격기] 0.5초 뒤 한 번 더 폭발\n(피해 {P(BmSecond(L))})", 0, SideWeapon.Bomber),
        A("carpet", "연속 투하", AugTag.Weapon, G, L => $"[폭격기] 폭탄을 쏠 때 {CarpetBombs(L)}발을 일렬로 추가 투하\n(추가 폭탄 피해 {P(CarpetDamage)})", 4, SideWeapon.Bomber),
        A("tk_multi", "다탄두", AugTag.Weapon, S, L => $"[유도탄] 록온하는 적 +{TkMulti(L)} (미사일 +{TkMulti(L)}발)", 3, SideWeapon.TrackingGun),
        A("tk_homing", "추적 강화", AugTag.Weapon, S, L => $"[유도탄] 선회 속도 +{P(TkHoming(L))}\n미사일 피해 +{P(TkHomingDamage(L))}", 0, SideWeapon.TrackingGun),
        A("tk_warhead", "폭발 탄두", AugTag.Weapon, G, L => $"[유도탄] 명중하면 작은 폭발\n(미사일 피해의 {P(TkWarhead(L))})", 0, SideWeapon.TrackingGun),
        A("ps_spread", "살포 확장", AugTag.Weapon, S, L => $"[독 비행기] 독 발사 방향 +{L}", 3, SideWeapon.Poison),
        A("ps_long", "오래가는 독", AugTag.Weapon, S, L => $"[독 비행기] 독 지대 지속 +{PsLong(L):0.#}초", 0, SideWeapon.Poison),
        A("ps_toxic", "맹독 지대", AugTag.Weapon, G, L => $"[독 비행기] 독 지대 피해 +{P(PsToxic(L))}", 0, SideWeapon.Poison),
        A("ob_extra", "드론 추가", AugTag.Weapon, S, L => $"[드론] 드론 +{L}대\n(드론 한 대 피해 {P(ObShare(L))})", 3, SideWeapon.Orbital),
        A("ob_fast", "속사", AugTag.Weapon, S, L => $"[드론] 공격속도 +{P(ObFast(L))}", 0, SideWeapon.Orbital),
        A("ob_multi", "추가 발사", AugTag.Weapon, G, L => $"[드론] 발사 시 탄 +{L}발 부채꼴 추가 발사\n(추가 탄 피해 {P(Tuning.Get("drone_extra_damage", 0.35f))})", 3, SideWeapon.Orbital),
        A("lz_long", "지속 연장", AugTag.Weapon, S, L => $"[360 레이저] 쏘는 시간 +{LzLong(L):0.#}초", 0, SideWeapon.Lazer),
        A("lz_thick", "굵은 광선", AugTag.Weapon, S, L => $"[360 레이저] 광선 폭 +{P(BeamWidth(L))}", 0, SideWeapon.Lazer),
        A("lz_twin", "2중 회전", AugTag.Weapon, G, L => $"[360 레이저] 반대 방향 광선 추가" + (Tuning.Get("lz_twin_quality", 0f) > 0f ? Q(L) : ""), 3, SideWeapon.Lazer),
        A("bh_big", "거대 중력", AugTag.Weapon, S, L => $"[블랙홀] 빨아들이는 반경 +{P(BhBig(L))}\n빨아들이는 피해 +{P(BhBigDamage(L))}", 0, SideWeapon.StrLaser),
        A("bh_long", "중력 유지", AugTag.Weapon, S, L => $"[블랙홀] 열려 있는 시간 +{BhLong(L):0.##}초", 0, SideWeapon.StrLaser),
        A("bh_collapse", "초신성 붕괴", AugTag.Weapon, G, L => $"[블랙홀] 닫힐 때 폭발 피해 +{P(BhCollapse(L))}, 범위 +25%", 0, SideWeapon.StrLaser),
        A("sn_fast", "속사 장전", AugTag.Weapon, S, L => $"[저격총] 장전 시간 -{P(SnFast(L))}", 0, SideWeapon.Sniper),
        A("sn_ap", "철갑탄", AugTag.Weapon, S, L => $"[저격총] 관통 +{L}", 3, SideWeapon.Sniper),
        A("sn_head", "헤드샷", AugTag.Weapon, G, L => $"[저격총] 치명 피해 +{P(SnHead(L))}", 0, SideWeapon.Sniper),
        A("bn_more", "튕김 강화", AugTag.Weapon, S, L => $"[튕김총] 튕김 +{BounceExtra(L)}회", 0, SideWeapon.BounceGun),
        A("bn_accel", "탄성 가속", AugTag.Weapon, S, L => $"[튕김총] 튈 때마다 탄속 +{P(BnAccel(L))}\n튈 때마다 피해 +{P(BnAccelDamage(L))}", 0, SideWeapon.BounceGun),
        A("mt_rain", "유성우", AugTag.Weapon, S, L => $"[운석] 한 번에 떨어지는 운석 +{MtRain(L)}", 3, SideWeapon.Meteor),
        A("mt_big", "거대 운석", AugTag.Weapon, S, L => $"[운석] 떨어지는 범위 +{P(MtBig(L))}", 0, SideWeapon.Meteor),
        A("mt_burn", "불타는 구덩이", AugTag.Weapon, G, L => $"[운석] 낙하 지점에 2초간 불길\n(0.5초마다 운석 피해의 {P(MtBurn(L))})", 0, SideWeapon.Meteor),
        A("bouncegrow", "증식 튕김", AugTag.Weapon, G, L => $"[튕김총] 튈 때마다 처음 피해의 +{P(BounceGrowDamage(L))}\n(튕겨도 피해 감소 없음)", 0, SideWeapon.BounceGun),

        // ---- 합체 카드 (프리즘). 합체 무기 전용 증강은 아래 FusionAugs 에서 만들어요
    };

    static string Q(int L) => L > 1 ? $"\n그 무기 피해 +{P(QualityBonus(L))}" : "";

    // 합체 8종 (A + B). 같은 A 가 둘이면 (360 레이저) 하나를 고르면 다른 하나는 그 원정에서 안 나와요
    public static readonly FusionDef[] Fusions = {
        new FusionDef(SideWeapon.Bomber, SideWeapon.TrackingGun, "집중 포화", "fz_guided", "가장 강한 적(보스 우선)을 표적으로 지정해 유도 폭탄 집중 투하. 같은 표적을 맞힐수록 피해 누적 (최대 2배), 폭발 범위는 좁음. 호위 폭격기 2대가 따라다니며 가까운 적에게 폭탄 투하", "fc_stack", "fc_salvo", "fc_finale"),   // 2026-11-24 사용자: 유도 폭격 → 보스 전용 새 무기 "집중 포화" (A안)
        new FusionDef(SideWeapon.Lazer, SideWeapon.Orbital, "위성 레이저", "fz_satlaser", "우주선 양쪽 날개의 위성 2대가 가장 가까운 적에게 레이저를 계속 조사. 처음엔 아주 약하고 같은 적을 비출수록 빠르게 강해짐 (2초면 최대)", "sat_more", "sat_long", "sat_focus"),
        new FusionDef(SideWeapon.Sniper, SideWeapon.None, "레일건", "fz_railgun", "탄 대신 화면 끝까지 꿰뚫는 빔 발사", "rg_charge", "rg_blast", "rg_mega"),
        new FusionDef(SideWeapon.Poison, SideWeapon.Bomber, "역병 폭탄", "fz_plague", "독탄이 적을 조준해 날아가 폭발. 독 지대 1.5배 확대, 적 이동속도 -30%", "pb_more", "pb_toxic", "pb_spread"),
        new FusionDef(SideWeapon.DoubleGun, SideWeapon.BounceGun, "분열 쌍발", "fz_splitdbl", "탄이 적을 맞히면 주변 적 2마리에게 분열 (1발당 피해 70%)", "sd_more", "sd_accel", "sd_endless"),
        new FusionDef(SideWeapon.TrackingGun, SideWeapon.DoubleGun, "마이크로 미사일", "fz_micro", "록온한 적마다 작고 빠른 미사일 5발 연속 발사", "lk_more", "mc_pod", "lk_blast"),   // 2026-11-21 사용자 결정: 사냥개 탄 → (록온은 기본 유도탄으로) → 유도탄 + 쌍발총 마이크로 미사일
        new FusionDef(SideWeapon.Orbital, SideWeapon.Poison, "독안개 드론", "fz_toxsat", "드론 탄에 맞은 적은 이동속도 -30%와 독, 주변 적에게 독 확산", "ts_trail", "ts_more", "ts_ring"),
        // 2026-11-21 사용자 결정: 360 레이저 + 운석 "별빛 섬광" (예전 "프리즘 빔" 자리. 무지개·회전 빔 대신). 동작은 Lazer.cs + StarFlash.cs
        new FusionDef(SideWeapon.Lazer, SideWeapon.Meteor, "별빛 섬광", "fz_starlight", "화면의 적 3마리 위로 하얀 별이 떨어지고, 닿는 순간 가로·세로 빛살이 뻗어 그 줄의 적을 모두 타격", "sl_more", "sl_long", "sl_eight"),
        new FusionDef(SideWeapon.StrLaser, SideWeapon.Sniper, "특이점 저격", "fz_singularity", "블랙홀이 닫히는 순간 저격총이 중심을 관통. 모인 적은 모두 치명타, 모인 적이 많을수록 강해짐", "sg_charge", "sg_mark", "sg_echo"),
        new FusionDef(SideWeapon.StrLaser, SideWeapon.Bomber, "중력 폭탄", "fz_gravbomb", "적이 가장 많이 몰린 곳으로 블랙홀탄 발사. 맞은 자리에 블랙홀이 열려 적을 모으고, 닫히는 순간 거대 폭탄 폭발. 모인 적이 많을수록 폭발 강화", "gv_big", "gv_more", "gv_mass"),
        // 2026-11-20 사용자 결정: 튕김총 진화 "혜성탄" (내부 이름은 constellation, 종결 "운명의 별자리"). 동작은 CometShot.cs
        new FusionDef(SideWeapon.BounceGun, SideWeapon.None, "혜성탄", "fz_constellation", "혜성 1발이 갈라지지 않고 적 사이를 6회 튕김. 뒤따르는 꼬리에 닿은 적도 피해, 튕길수록 꼬리가 길어짐", "cm_tail", "cm_bounce", "cm_impact"),
        // 2026-11-21 사용자 결정: 운석 합체 2개. 동작은 MeteorGun.cs
        new FusionDef(SideWeapon.Meteor, SideWeapon.Sniper, "운석 낙인", "fz_brand", "운석이 계속 떨어지고, 4초마다 적이 가장 몰린 곳에 낙인을 찍어 큰 운석과 작은 운석 6개 낙하. 낙인 운석은 모두 치명타", "bd_more", "bd_aim", "bd_chain"),   // 2026-11-24 사용자: 별의 낙인 → 운석 낙인 (운석이 기본 공격, 무리에 낙인)
        new FusionDef(SideWeapon.Meteor, SideWeapon.StrLaser, "대충돌", "fz_impact", "운석이 계속 떨어지고, 5초마다 블랙홀이 적이 몰린 곳을 끌어모은 뒤 그 자리에 큰 운석 낙하", "im_well", "im_more", "im_energy"),
    };
    public const int FzGuided = 0, FzSatLaser = 1, FzRailgun = 2, FzPlague = 3, FzSplitDbl = 4, FzMicro = 5, FzToxSat = 6, FzStarlight = 7, FzSingularity = 8, FzGravBomb = 9,
                     FzConstellation = 10, FzBrand = 11, FzImpact = 12;

    // 개수 증강: 레벨마다 +1, 최대 레벨을 짧게 3 (사용자 규칙)
    static AugmentDef Count(AugmentDef d) { d.maxLevel = 3; return d; }
    static AugmentDef Planet(AugmentDef d) { d.planetOnly = true; return d; }
    static AugmentDef GrantWeapon(SideWeapon w, string id)
    {
        var d = A(id, $"추가 무기: {WeaponName(w)}", AugTag.Weapon, G, L => $"{WeaponName(w)}을(를) 두 번째 무기로 사용\n(이 행성에서만)", 1);
        d.planetOnly = true;
        d.grantWeapon = w;
        return d;
    }
    // 행성 능력치 카드 숫자 (tuning.txt pl_*)
    public static float PlPower(int L) => L * Tuning.Get("pl_power", 0.12f);
    public static float PlRapid(int L) => L * Tuning.Get("pl_rapid", 0.08f);
    public static float PlCrit(int L) => L * Tuning.Get("pl_crit", 4f);

    static AugmentDef F(int fusion, string id, string name, AugGrade grade, System.Func<int, string> d)
    {
        var f = Fusions[fusion];
        AugmentDef def = null;
        def = A(id, name, AugTag.Weapon, grade, L => $"[{f.name}] " + d(L), 0, f.a);   // (2026-11-25 사용자: "합체 피해 +N%" 는 설명에 안 넣어요, 약한 증강도 있어야)
        def.fusion = fusion;
        return def;
    }

    static List<AugmentDef> FusionAugs()
    {
        var list = new List<AugmentDef>();
        for(int i = 0; i < Fusions.Length; i++) {
            var f = Fusions[i];
            var card = A(f.card, f.name, AugTag.Weapon, R, L => FusionCardText(f), 1, f.a);
            card.fusion = i;
            card.fusionCard = true;
            list.Add(card);
        }
        // 집중 포화 (2026-11-24 사용자: 유도 폭격 → 보스 전용 새 무기 "집중 포화" (A안))
        list.Add(F(FzGuided, "fc_stack", "집중 강화", G, L => $"쌓임 최대 +{FcStack(L)}번\n(최대 피해 +{P(FcStack(L) * 0.05f)})"));
        list.Add(Count(F(FzGuided, "fc_salvo", "집중 사격", G, L => $"표적에게 폭탄 +{FcSalvo(L)}발")));
        list.Add(F(FzGuided, "fc_finale", "최후의 일격", R, L => $"최대까지 쌓이면 표적에 거대 폭발\n(폭탄 1발 × {FcFinale(L):0}배, 쌓임은 절반으로)"));
        list.Add(Count(F(FzSatLaser, "sat_more", "위성 추가", G, L => $"레이저 드론 +{SatMore(L)}대")));
        list.Add(F(FzSatLaser, "sat_long", "레이저 연장", G, L => $"360 레이저 쏘는 시간 +{SatLong(L):0.#}초"));
        list.Add(F(FzSatLaser, "sat_focus", "궤도 일제 사격", R, L => $"모든 드론이 가장 강한 적 하나를 집중 공격\n(드론 피해 ×{SatFocus(L):0.#})"));
        list.Add(F(FzRailgun, "rg_charge", "충전 가속", G, L => $"장전 시간 -{P(RgCharge(L))}"));
        list.Add(F(FzRailgun, "rg_blast", "관통 폭발", G, L => $"빔에 뚫린 적마다 작은 폭발\n(빔 피해의 {P(RgBlast(L))})"));
        list.Add(F(FzRailgun, "rg_mega", "초전자포", R, L => $"{RgMegaEvery(L)}번째 발사마다 4배 굵기,\n3배 피해의 거대 빔"));
        var pbMore = F(FzPlague, "pb_more", "역병 살포", G, L => $"한 번에 쏘는 독탄 +{PbMore(L)}\n(서로 다른 적을 조준)");
        pbMore.maxLevel = 3;   // ★1·2·3 = 독탄 +1·2·3 (2026-11-21 사용자: +1 +1 이 이상해서)
        list.Add(pbMore);
        list.Add(F(FzPlague, "pb_toxic", "맹독 폭발", G, L => $"독탄 폭발 피해 +{P(PbToxic(L))},\n맞은 적은 독 3중첩"));
        list.Add(F(FzPlague, "pb_spread", "역병 확산", R, L => $"독 지대가 사라질 때 가까운 적 자리에\n작은 독 지대 {PbSpread(L)}개 생성"));
        list.Add(Count(F(FzSplitDbl, "sd_more", "분열 추가", G, L => $"갈라진 탄이 한 번 더 분열 (+{SdMore(L)}세대)")));
        list.Add(F(FzSplitDbl, "sd_accel", "튕김 가속", G, L => $"갈라진 탄 탄속 +{P(SdAccel(L))} (쌍발총 탄 기준),\n갈라진 탄 피해 70% → 85%"));
        list.Add(F(FzSplitDbl, "sd_endless", "무한 분열", R, L => $"{P(SdEndless(L))} 확률로 탄이 맞혀도 사라지지 않음"));
        list.Add(Count(F(FzMicro, "lk_more", "다중 록온", G, L => $"록온하는 적 +{LkMore(L)}")));
        list.Add(Count(F(FzMicro, "mc_pod", "미사일 포드", G, L => $"록온한 적마다 미사일 +{McPod(L)}발")));
        list.Add(F(FzMicro, "lk_blast", "고폭 탄두", R, L => $"미사일이 꽂힐 때 범위 폭발 (미사일 피해의 {P(LkBlast(L))})"));
        list.Add(F(FzToxSat, "ts_trail", "독안개 확대", G, L => $"독이 퍼지는 범위 +{P(TsTrail(L))}"));
        list.Add(Count(F(FzToxSat, "ts_more", "드론 증원", G, L => $"드론 +{TsMore(L)}대")));
        list.Add(F(FzToxSat, "ts_ring", "역병의 고리", R, L => $"독이 반경 {TsRing(L):0.#}칸까지 3중첩으로 확산"));
        list.Add(Count(F(FzStarlight, "sl_more", "별무리", G, L => $"한 번에 떨어지는 별 +{SlMore(L)}")));
        list.Add(F(FzStarlight, "sl_long", "긴 빛살", G, L => $"빛살 길이 +{P(SlLong(L))}"));
        list.Add(F(FzSingularity, "sg_charge", "가속 특이점", G, L => $"블랙홀이 {SgCharge(L):0.#}초 더 자주 열림"));
        list.Add(F(FzSingularity, "sg_mark", "약점 표시", G, L => $"모인 적 1마리당 저격 피해 +{P(SgMark(L))} 더"));
        list.Add(F(FzSingularity, "sg_echo", "여진", R, L => $"저격 뒤 {P(SgEcho(L))} 확률로 작은 블랙홀이 다시 열림"));
        list.Add(F(FzGravBomb, "gv_big", "거대 폭탄", G, L => $"폭발 범위 +{P(GvBig(L))}"));
        list.Add(Count(F(FzGravBomb, "gv_more", "블랙홀탄 추가", G, L => $"한 번에 쏘는 블랙홀탄 +{GvMore(L)}")));
        list.Add(F(FzGravBomb, "gv_mass", "임계 질량", R, L => $"모인 적 1마리당 폭발 피해 +{P(GvMass(L))} 더"));
        list.Add(F(FzStarlight, "sl_eight", "여덟 갈래", R, L => $"대각선으로도 빛살이 뻗어 8갈래\n(대각선 빛살 길이 {P(SlEight(L))})"));
        list.Add(F(FzConstellation, "cm_tail", "긴 꼬리", G, L => $"꼬리 길이·꼬리 피해 +{P(CmTail(L))}"));
        list.Add(Count(F(FzConstellation, "cm_bounce", "궤도 연장", G, L => $"튕김 +{CmBounce(L)}번")));
        list.Add(F(FzConstellation, "cm_impact", "혜성 충돌", R, L => $"마지막 튕김 뒤 혜성이 떨어져 큰 폭발\n(1발 피해의 {P(CmImpact(L))}, 튕긴 적 1마리당 +10%)"));
        list.Add(Count(F(FzBrand, "bd_more", "연속 낙인", G, L => $"낙인을 찍는 무리 +{BdMore(L)}곳")));
        list.Add(F(FzBrand, "bd_aim", "약점 조준", G, L => $"낙인 운석 치명 피해 +{P(BdAim(L))}"));
        list.Add(F(FzBrand, "bd_chain", "처형 낙인", R, L => $"큰 운석에 낙인 적이 죽으면 가까운 적에게\n낙인이 옮겨 운석 추가 낙하 (최대 {BdChain(L)}번)"));
        list.Add(F(FzImpact, "im_well", "강한 중력", G, L => $"블랙홀 범위 +{P(ImWell(L))}"));
        list.Add(Count(F(FzImpact, "im_more", "소행성대", G, L => $"블랙홀마다 떨어지는 운석 +{ImMore(L)}")));
        list.Add(F(FzImpact, "im_energy", "충돌 에너지", R, L => $"블랙홀 자리에 떨어지는 큰 운석 피해 +{P(ImEnergy(L))}"));
        // 합체 실버 증강 (2026-11-24 사용자: 합체 기술이 아니라 상시 공격·무기 자체를 키우는 실버). 합체한 뒤에만 나와요.
        //  합체 위력·합체 증강 배율·종결 증강 조건(합체 증강 3개)에는 안 들어가요 (FusionDef.augs 밖, FusionSilvers)
        list.Add(F(FzGuided, "gb_power", "폭약 증량", S, L => $"폭탄 피해 +{P(FzSilverPct(L))}"));
        list.Add(F(FzGuided, "gb_rapid", "속사 폭격", S, L => $"폭탄 공격 속도 +{P(FzSilverPct(L))}"));
        list.Add(Count(F(FzGuided, "fc_escort", "호위기 추가", S, L => $"호위 폭격기 +{L}대")));
        list.Add(F(FzGuided, "fc_escort_power", "호위 화력", S, L => $"호위 폭격기 폭탄 피해 +{P(FzSilverPct(L))}"));
        list.Add(F(FzGuided, "fc_keep", "조준 유지", S, L => $"표적이 바뀌어도 쌓임 {P(Mathf.Clamp01(FzSilverPct(L) * Tuning.Get("focus_keep_mul", 1.5f)))} 유지"));
        list.Add(F(FzSatLaser, "sat_power", "위성 출력", S, L => $"위성 빔 피해 +{P(FzSilverPct(L))}"));
        list.Add(F(FzRailgun, "rg_static", "전류 증폭", S, L => $"주변 번개 피해 +{P(FzSilverPct(L))}\n번개 간격 -{P(1f - 1f / (1f + FzSilverPct(L)))}"));
        list.Add(Count(F(FzRailgun, "rg_bolt", "번개 추가", S, L => $"주변 번개 +{RgBolts(L)}줄기")));
        list.Add(F(FzPlague, "pb_reload", "독탄 장전", S, L => $"독탄 공격 속도 +{P(FzSilverPct(L))}"));
        list.Add(Count(F(FzSplitDbl, "sd_extra", "추가 탄", S, L => $"쏠 때마다 탄 +{L}발")));
        list.Add(F(FzMicro, "mc_fuel", "추진제", S, L => $"미사일 피해 +{P(FzSilverPct(L))}"));
        list.Add(F(FzToxSat, "ts_rapid", "드론 속사", S, L => $"드론 공격 속도 +{P(FzSilverPct(L))}"));
        list.Add(F(FzStarlight, "sl_power", "별빛 응축", S, L => $"별·빛살 피해 +{P(FzSilverPct(L))}"));
        list.Add(Count(F(FzSingularity, "sg_twin", "연속 조준", S, L => $"보라 저격탄 +{L}발\n(다음으로 가까운 적에게)")));
        list.Add(Count(F(FzGravBomb, "gv_cluster", "집속 폭격", S, L => $"일반 폭탄 +{L}발\n(다음으로 가까운 적에게)")));
        list.Add(F(FzConstellation, "cm_power", "혜성 가속", S, L => $"혜성 피해 +{P(FzSilverPct(L))}"));
        list.Add(Count(F(FzBrand, "bd_rain", "유성 추가", S, L => $"기본 운석 +{L}개")));
        list.Add(Count(F(FzImpact, "im_rain", "유성 추가", S, L => $"기본 운석 +{L}개")));
        // 둘째·셋째 실버 (2026-11-24 사용자: 합체마다 어울리는 실버를 더 (개수는 달라도 됨))
        list.Add(F(FzSatLaser, "sat_cool", "냉각 장치", S, L => $"위성 빔이 최대 세기에\n더 빨리 도달 +{P(FzSilverPct(L))}"));
        list.Add(F(FzPlague, "pb_power", "맹독", S, L => $"독탄 피해 +{P(FzSilverPct(L))}"));
        list.Add(F(FzSplitDbl, "sd_rapid", "연사 강화", S, L => $"공격 속도 +{P(FzSilverPct(L))}"));
        list.Add(F(FzMicro, "mc_reload", "속사 장전", S, L => $"일제 사격 장전 속도 +{P(FzSilverPct(L))}"));
        list.Add(F(FzToxSat, "ts_power", "독 탄두", S, L => $"드론 탄 피해 +{P(FzSilverPct(L))}"));
        list.Add(F(FzStarlight, "sl_reload", "별 장전", S, L => $"별 떨어지는 속도 +{P(FzSilverPct(L))}"));
        list.Add(F(FzSingularity, "sg_scope", "속사 조준경", S, L => $"보라 저격탄 공격 속도 +{P(FzSilverPct(L))}"));
        list.Add(F(FzSingularity, "sg_power", "중력 탄두", S, L => $"보라 저격탄 피해 +{P(FzSilverPct(L))}"));
        list.Add(F(FzGravBomb, "gv_support", "폭격 지원", S, L => $"일반 폭탄 공격 속도 +{P(FzSilverPct(L))}"));
        list.Add(F(FzGravBomb, "gv_power", "대형 폭약", S, L => $"일반 폭탄 피해 +{P(FzSilverPct(L))}"));
        list.Add(F(FzConstellation, "cm_rapid", "혜성 장전", S, L => $"혜성 발사 속도 +{P(FzSilverPct(L))}"));
        list.Add(F(FzBrand, "bd_reload", "유성 장전", S, L => $"기본 운석 공격 속도 +{P(FzSilverPct(L))}"));
        list.Add(F(FzImpact, "im_reload", "유성 장전", S, L => $"기본 운석 공격 속도 +{P(FzSilverPct(L))}"));
        // 종결 증강 (합체마다 1개, 프리즘 ★1). 게이지가 차면(약 30초) 자동 발동, 그 무기가 맞힐 때 1% 확률로 바로 발동
        for(int i = 0; i < Fusions.Length; i++) {
            int f = i;
            var u = F(f, UltIds[f], UltNames[f], R, L => UltDescs[f] + "\n(게이지가 차면 자동 발동 · 맞힐 때 1% 확률로 바로)");
            u.maxLevel = 1;
            u.ultimate = true;
            list.Add(u);
        }
        return list;
    }

    // 종결 증강 (Fusions 순서와 같아요)
    public static readonly string[] UltIds = { "ult_guided", "ult_satlaser", "ult_railgun", "ult_plague", "ult_splitdbl", "ult_micro", "ult_toxsat", "ult_polaris", "ult_singularity", "ult_gravbomb", "ult_constellation", "ult_brand", "ult_impact" };
    public static readonly string[] UltNames = { "일점 폭격", "궤도 포격", "천공", "역병의 비", "별똥별 폭풍", "전탄 발사", "독의 그물", "북극성", "사건의 지평선", "중력 대폭격", "운명의 별자리", "천벌", "소행성 충돌" };
    static readonly string[] UltDescs = {
        "가장 강한 적 하나에 로켓 30발이 퍼졌다가 휘어 박히고\n박힌 로켓이 차례로 연쇄 폭발 (남는 로켓은 다른 적에게)",   // 2026-11-24 사용자: 집중 포화 종결 · 12-04 로켓 · 나누기 · 시한 신관
        "위성 6대가 화면 끝까지 닿는 레이저로 화면을 쓸고\n한 점에 모아 하얗게 대폭발",
        "레일건 4연사 후 우주선에서 사방으로 초전자포 발사\n꿰뚫린 적 중 체력 30% 이하는 처형 (모두 치명타)",
        "먹구름이 몰려와 독비가 쏟아지고 모든 적 둔화\n비가 그치면 독에 걸린 적이 한꺼번에 폭발",
        "유성 12개가 쏟아지며 터질 때마다 파편으로 분열\n마지막 거대 유성이 사방으로 폭발",
        "화면의 모든 적에게 록온 표식\n미사일 수십 발이 한꺼번에 퍼졌다가 휘어 꽂힘",
        "독 줄기가 적에서 적으로 번지며 화면을 그물처럼 잇고\n그물이 두 번 맥동하며 모두에게 피해",
        "배경이 밤하늘로 바뀌고 북극성이 세 번 반짝임\n반짝일 때마다 모든 적 위에서 별빛 폭발, 마지막은 8갈래로 크게",
        "화면 한가운데 거대 블랙홀이 모든 적을 빨아들이고\n초거대 저격으로 관통 (모두 치명타)",
        "화면의 모든 적을 한가운데로 끌어모은 뒤\n거대 폭탄 연속 폭발",
        "혜성 12개가 날아가며 황도 12궁을 그리고\n화면 전체가 한 번에 폭발",
        "화면의 모든 적에게 낙인\n하나하나에 운석 낙하 (모두 치명타, 마지막은 보스에게 거대 운석)",
        "블랙홀이 화면의 모든 적을 한곳에 끌어모은 뒤\n거대한 충돌로 한꺼번에 폭발",
    };

    static AugmentDefs() => SharedList.AddRange(FusionAugs());

    public static FusionDef FusionOfCard(AugmentDef d) => d != null && d.fusion >= 0 ? Fusions[d.fusion] : null;

    // 무기 A 의 전용 증강 3개 (합체 증강 제외)
    public static List<AugmentDef> WeaponAugs(SideWeapon w) => All.FindAll(d => d.tag == AugTag.Weapon && d.fusion < 0 && d.requiredWeapon == w);

    // ---- 조합 계열 9개 (설계서 2-4-3). 메인 계열마다 정확히 두 조합에 들어가요 · 증강 v3 엔 조합이 없어요 (키워드 2개짜리 카드가 대신)
    public static ComboDef[] Combos => V3 ? NoCombos : OldCombos;
    static readonly ComboDef[] OldCombos = {
        new ComboDef("브론테스", "천둥망치", AugTag.Chain, AugTag.Thunder, "폭발 시 15% 확률로 번개 발생", "폭발 시 30% 확률로 번개 발생"),
        new ComboDef("타나토스", "사신", AugTag.Crit, AugTag.Curse, "치명타로 처치하면 처치 2회로 계산", "치명타로 처치하면 처치 3회로 계산"),
        new ComboDef("히프노스", "깊은 잠", AugTag.Plague, AugTag.Frost, "독에 걸린 적 이동속도 -10%", "독에 걸린 적 이동속도 -20%"),
        new ComboDef("이리스", "무지개", AugTag.Thunder, AugTag.Split, "파편 적중 시 15% 확률로 번개 발생", "파편 적중 시 30% 확률로 번개 발생"),
        new ComboDef("포보스", "공포", AugTag.Gravity, AugTag.Chain, "폭발이 주변 적을 중심으로 끌어당김", "끌어당김 + 폭발 피해 +20%"),
        new ComboDef("에리스", "불화", AugTag.Curse, AugTag.Plague, "독에 걸린 적을 처치하면 처치 1번 더", "독에 걸린 적을 처치하면 처치 2번 더"),
        new ComboDef("니케", "승리", AugTag.Split, AugTag.Crit, "파편도 치명타 적용 (확률 절반)", "파편도 치명타 적용 (같은 확률)"),
        new ComboDef("키오네", "눈보라", AugTag.Frost, AugTag.Guard, "실드가 깎이면 화면 전체 3초 둔화", "실드가 깎이면 화면 전체 1.5초 빙결 (보스는 둔화)"),
        new ComboDef("모로스", "운명", AugTag.Guard, AugTag.Gravity, "실드가 깎이면 즉시 블랙홀 생성", "실드가 깎이면 즉시 큰 블랙홀 생성"),
    };
    public const int ComboThunderHammer = 0, ComboReaper = 1, ComboDeepSleep = 2, ComboRainbow = 3, ComboFear = 4,
                     ComboDiscord = 5, ComboVictory = 6, ComboBlizzard = 7, ComboFate = 8;

    // ---- 무기처럼 공격하는 일반 증강은 뽑기에서 빼요 (2026-12-01 사용자 "증강 중에 무기랑 겹치는 증강들은 일단 없애 봐" → '무기처럼 공격하는 일반 증강')
    //  블랙홀(중력 우물 · 중력 붕괴) = 블랙홀 무기 · 독(감염탄 · 독구름 확장) = 독 비행기 · 추가 발사(다중 사격 · 쌍둥이탄) = 쌍발총
    //  반사(반사 파편) = 튕김총 · 굴절 = 레이저 · 폭발(점화탄 · 연쇄 폭발) = 폭격기 · 낙뢰(뇌운 · 축전) = 운석
    //  지우지 않아요: 이미 가진 판은 효과 그대로 (저장 그대로) · 계열 창에선 가진 것만 보여요 · aug_cut_weaponlike 0 이면 다시 나와요
    static readonly HashSet<string> CutIds = new HashSet<string> {
        "horizon", "collapse", "infect", "cloud", "multishot", "twin", "ricochet", "refract", "ignite", "chain", "storm", "capacitor",
    };
    public static bool Cut(string id) => !V3 && id != null && CutIds.Contains(id) && Tuning.Get("aug_cut_weaponlike", 1f) > 0f;   // v3 판엔 그런 카드가 없어요

    // 지금 판(aug_v3)의 증강만 찾아요 — 다른 판에만 있는 id 는 null (그 판 카드는 효과도 꺼져요, AugmentManager.Level)
    static Dictionary<string, AugmentDef> byIdOld, byIdV3;
    public static AugmentDef Get(string id) => id == null ? null : Get(id, V3);
    static AugmentDef Get(string id, bool v3)
    {
        var map = v3 ? byIdV3 : byIdOld;
        if(map == null) {
            map = new Dictionary<string, AugmentDef>();
            foreach(var d in v3 ? AllV3 : AllOld) map[d.id] = d;
            if(v3) byIdV3 = map; else byIdOld = map;
        }
        map.TryGetValue(id, out var def);
        return def;
    }

    public static string TagName(AugTag t) => V3 ? TagNameV3(t) : OldTagName(t);
    public static string GodName(AugTag t) => V3 ? GodNameV3(t) : OldGodName(t);
    public static string TagPic(AugTag t) => V3 ? TagPicV3(t) : OldTagPic(t);
    public static Color TagColor(AugTag t) => V3 ? TagColorV3(t) : OldTagColor(t);
    public static int[] SetTiers => V3 ? TiersV3 : OldSetTiers;
    public static string SynergyText(AugTag t, int tier) => V3 ? SynergyTextV3(t, tier) : OldSynergyText(t, tier);
    public static int BlessingGate(AugTag t) => V3 ? BlessingGateV3(t) : OldBlessingGate(t);

    static string OldTagName(AugTag t)
    {
        switch(t) {
            case AugTag.Chain: return "연쇄";
            case AugTag.Curse: return "저주";
            case AugTag.Split: return "증식";
            case AugTag.Crit: return "치명";
            case AugTag.Plague: return "전염";
            case AugTag.Thunder: return "번개";
            case AugTag.Frost: return "냉기";
            case AugTag.Gravity: return "중력";
            case AugTag.Guard: return "수호";
            case AugTag.Weapon: return "무기 전용";
            default: return "보물";
        }
    }

    static string OldGodName(AugTag t)
    {
        switch(t) {
            case AugTag.Chain: return "헤파이스토스";
            case AugTag.Curse: return "타르타로스";
            case AugTag.Split: return "닉스";   // 2026-11-30 행성 이름을 신화 신으로 바꾸며 (예전 아스테리아)
            case AugTag.Crit: return "아르테미스";
            case AugTag.Plague: return "아레스";   // (예전 네메시스)
            case AugTag.Thunder: return "제우스";
            case AugTag.Frost: return "보레아스";
            case AugTag.Gravity: return "크로노스";
            case AugTag.Guard: return "아테나";
            case AugTag.Weapon: return "무기";
            default: return "아프로디테";   // 보물 (예전 픽시)
        }
    }

    // 계열 그림 (게임 아이콘 팩, Resources/RemasterUI). 한 글자 배지(증·중) 대신 그림 + 이름으로 (2026-11-28 사용자 정리안 A · 고르기 카드 A)
    static string OldTagPic(AugTag t)
    {
        switch(t) {
            case AugTag.Chain: return "PictoIcon_Fire";
            case AugTag.Curse: return "ItemIcon_Skull";
            case AugTag.Split: return "ItemIcon_Battle";
            case AugTag.Crit: return "ItemIcon_Damage";
            case AugTag.Plague: return "ItemIcon_Clover_Green";
            case AugTag.Thunder: return "ItemIcon_Energy_Blue";
            case AugTag.Frost: return "ItemIcon_Gem_Star_Blue";
            case AugTag.Gravity: return "ItemIcon_Earth";
            case AugTag.Guard: return "Icon_Shield";
            case AugTag.Treasure: return "ItemIcon_Key_Gold";
            default: return "ItemIcon_Gear_Sword";
        }
    }

    static Color OldTagColor(AugTag t)
    {
        switch(t) {
            case AugTag.Chain: return new Color(1f, 0.45f, 0.22f);
            case AugTag.Curse: return new Color(0.66f, 0.4f, 0.95f);
            case AugTag.Split: return new Color(0.3f, 0.68f, 1f);
            case AugTag.Crit: return new Color(1f, 0.33f, 0.45f);
            case AugTag.Plague: return new Color(0.45f, 0.85f, 0.3f);
            case AugTag.Thunder: return new Color(1f, 0.92f, 0.3f);
            case AugTag.Frost: return new Color(0.55f, 0.92f, 1f);
            case AugTag.Gravity: return new Color(0.45f, 0.35f, 0.85f);
            case AugTag.Guard: return new Color(0.85f, 0.85f, 0.7f);
            case AugTag.Weapon: return new Color(0.6f, 0.75f, 0.9f);
            default: return new Color(1f, 0.8f, 0.3f);
        }
    }

    // 계열 아이콘 (그림이 없는 계열은 글자로 대신해요)
    public static string TagIcon(AugTag t)
    {
        switch(t) {
            case AugTag.Chain: return "bless_chain";
            case AugTag.Curse: return "bless_curse";
            case AugTag.Split: return "bless_split";
        }
        return "tag_" + t.ToString().ToLowerInvariant();
    }

    public static Color GradeColor(AugGrade g)
    {
        switch(g) {
            case AugGrade.Silver: return new Color(0.8f, 0.84f, 0.88f);
            case AugGrade.Gold: return new Color(1f, 0.78f, 0.25f);
            default: return new Color(0.95f, 0.5f, 1f);
        }
    }

    public static string GradeName(AugGrade g)
    {
        switch(g) {
            case AugGrade.Silver: return "실버";
            case AugGrade.Gold: return "골드";
            default: return "프리즘";
        }
    }

    static readonly int[] OldSetTiers = { 2, 4, 6, 8 };

    // 계열 세트 효과 (2/4/6/8)
    static string OldSynergyText(AugTag t, int tier)
    {
        int i = tier >= 8 ? 3 : tier >= 6 ? 2 : tier >= 4 ? 1 : 0;
        string[] s;
        switch(t) {
            case AugTag.Chain: s = new[] { "폭발 범위 +10%", "연쇄 단수 +2", "모든 처치가 폭발", "폭발마다 작은 폭발이 3번 더" }; break;
            case AugTag.Curse: s = new[] { "누적 속도 +20%", "저주의 대가 절반", "누적 효과 ×1.5", $"누적 상한 +{RemasterBalance.CurseCap * 100f:0}% → +{RemasterBalance.CurseCapSet8 * 100f:0}%" }; break;
            case AugTag.Split: s = new[] { "탄 크기 +10%", "파편 피해 100%", "모든 총 발사 수 +1", "모든 적중이 2갈래로 분열" }; break;
            case AugTag.Crit: s = new[] { "치명타 확률 +5%p", "치명타 피해 +50%", "치명타가 뒤의 적도 꿰뚫음", "모든 공격이 치명타" }; break;
            case AugTag.Plague: s = new[] { "독 지속 +1초", "전염 대상 +2", "보스에게도 전염", "지속 피해 2배 + 처치하면 무조건 전염" }; break;
            case AugTag.Thunder: s = new[] { "번개 튐 +1", "번개에 맞으면 잠깐 기절", "처치 20마다 낙뢰", "모든 적중이 번개를 띰" }; break;
            case AugTag.Frost: s = new[] { "적 이동속도 -10%", "얼어 있는 적 피해 2배", "얼었다 깨지면 폭발", "보스도 얼어붙음 + 빙결 확률 2배" }; break;
            case AugTag.Gravity: s = new[] { "적중 시 적을 끌어당김", "보스 이동속도 -15%", $"블랙홀이 {(1f - Tuning.Get("horizon_set6_mul", 0.75f)) * 100f:0}% 더 자주 (없으면 {40f * Tuning.Get("horizon_set6_mul", 0.75f):0}초마다)", "블랙홀 가운데의 일반 적 즉시 처치" }; break;
            case AugTag.Guard: s = new[] { "실드 +1", "실드가 깎이면 반격 폭발", "남은 실드 1칸마다 피해 +4%", "스테이지마다 1번, 실드가 깎이면 10초 무적" }; break;
            default: return "";
        }
        return s[i];
    }

    // 계열 축복이 열리는 신의 관문 번호 (관문 = 스테이지 50의 배수)
    static int OldBlessingGate(AugTag t)
    {
        switch(t) {
            case AugTag.Guard: return 2;
            case AugTag.Crit: return 3;
            case AugTag.Chain: return 4;
            case AugTag.Plague: return 6;
            case AugTag.Curse: return 8;
            case AugTag.Split: return 10;
            case AugTag.Thunder: return 12;
            case AugTag.Frost: return 14;
            case AugTag.Gravity: return 16;
        }
        return -1;
    }

    // 합체 재료 표시: 짝 무기가 없으면 "저격총 진화" (레일건·혜성탄, 2026-11-20)
    public static string FusionPair(FusionDef f) => f.b == SideWeapon.None ? WeaponName(f.a) + " 진화" : WeaponName(f.a) + " + " + WeaponName(f.b);

    // 합체 카드 설명: 지금 어느 무기로 합체하는지에 따라 달라요 (양쪽 합체, 2026-11-20)
    static string FusionCardText(FusionDef f)
    {
        var m = AugmentManager.Instance;
        var via = m != null ? m.FusionVia(f) : SideWeapon.None;
        if(via == SideWeapon.None) via = f.a;
        string text = $"[합체] {FusionPair(f)}\n{f.effect}\n({WeaponName(via)} 전용 증강 3개 제거)";
        if(via == f.b && m != null && !m.IsEquipped(f.a)) text += $"\n{WeaponName(f.b)} 자리에 {WeaponName(f.a)} 배치";
        return text;
    }

    public static string WeaponName(SideWeapon w)
    {
        switch(w) {
            case SideWeapon.DoubleGun: return "쌍발총";
            case SideWeapon.Bomber: return "폭격기";
            case SideWeapon.TrackingGun: return "유도탄";
            case SideWeapon.Poison: return "독 비행기";
            case SideWeapon.Orbital: return "드론";
            case SideWeapon.Lazer: return "360 레이저";
            case SideWeapon.StrLaser: return "블랙홀";   // 2026-11-20: 직선 레이저 자리
            case SideWeapon.Sniper: return "저격총";
            case SideWeapon.BounceGun: return "튕김총";
            case SideWeapon.Meteor: return "운석";
        }
        return "없음";
    }

    // 무기 카드 색 (잘 맞는 계열)
    public static AugTag? WeaponTag(SideWeapon w)
    {
        switch(w) {
            case SideWeapon.Bomber: case SideWeapon.TrackingGun: return AugTag.Chain;
            case SideWeapon.Lazer: return AugTag.Curse;
            case SideWeapon.BounceGun: case SideWeapon.DoubleGun: return AugTag.Split;
            case SideWeapon.Sniper: return AugTag.Crit;
            case SideWeapon.Poison: return AugTag.Plague;
            case SideWeapon.StrLaser: return AugTag.Thunder;
            case SideWeapon.Orbital: return AugTag.Guard;
            case SideWeapon.Meteor: return AugTag.Gravity;   // 하늘에서 떨어지니까 중력
        }
        return null;
    }
}
