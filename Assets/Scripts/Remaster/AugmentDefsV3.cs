using System.Collections.Generic;
using UnityEngine;

// 증강 v3 (증강_재설계_v3.md · 2026-12-01 사용자 결정) — 키워드 8 × 9 · 규칙 16 · 풍요 12 = 100장
//  스위치 Tuning aug_v3: 1 = 새 판 · 0 = 예전 77장 (AugmentDefs.cs). 카드 목록 · 키워드 이름 · 시너지 · 축복이 여기서 갈라져요.
//  숫자는 모두 Tuning 'a3_<이름>_<레벨>' (레벨마다 같은 값이면 'a3_<이름>') 로 바꿀 수 있어요. 임시값 — 7단계 시뮬레이션에서 맞춰요.
//  3단계(12-01 밤)는 카드 정의 · 키워드 판 · 쉬운 능력치 카드 효과까지. 효과가 아직 없는 카드는 고르기에 안 나와요 (ReadyV3, aug_v3_unready 1 = 그래도 보이기)
//  사용자 결정 (12-01 밤): 큰 사냥감 → 선제 사격 · 번개 실드 → 방패 전류 (헤카테의 영혼 · 사냥 본능 · 서리탄은 그대로)
//   여분 주사위 → 빼고 '공명' · 신의 하사품 = 관문 뒤 고르기 금 이상 + 리롤 1번 무료 · 학살자 대가 상한 +15%

// 카드 숫자 하나 (레벨마다 값). 키 문자열을 미리 만들어 둬서 적중마다 불러도 쓰레기가 안 생겨요
public sealed class N3
{
    readonly string[] keys;
    readonly float[] def;
    public N3(string key, params float[] d)
    {
        def = d;
        keys = new string[d.Length];
        for(int i = 0; i < d.Length; i++) keys[i] = d.Length == 1 ? "a3_" + key : "a3_" + key + "_" + (i + 1);
    }
    public float this[int L] {
        get {
            // 금지된 지식(규칙)으로 최대 레벨 +1: 마지막 값 + 마지막 단계 증가의 절반
            if(L > def.Length && def.Length >= 2) { float a = Tuning.Get(keys[def.Length - 1], def[def.Length - 1]), b = Tuning.Get(keys[def.Length - 2], def[def.Length - 2]); return a + (a - b) * 0.5f; }
            int i = Mathf.Clamp(L - 1, 0, def.Length - 1); return Tuning.Get(keys[i], def[i]);
        }
    }
    public int Int(int L) => Mathf.RoundToInt(this[L]);
}

// 키워드 이름 (AugTag 번호는 저장에 쓰여서 그대로 두고 뜻만 바꿨어요: Chain = 단련, Curse = 영혼, Split = 사냥, Gravity = 시간, Treasure = 풍요, Plague = 비움)
public static class Kw
{
    public const AugTag Crit = AugTag.Crit, Thunder = AugTag.Thunder, Frost = AugTag.Frost, Forge = AugTag.Chain,
                        Guard = AugTag.Guard, Soul = AugTag.Curse, Chrono = AugTag.Gravity, Hunt = AugTag.Split,
                        Bounty = AugTag.Treasure, Rule = AugTag.Rule;
}

public static partial class AugmentDefs
{
    public static bool V3 => Tuning.Get("aug_v3", 1f) > 0f;

    // ---- 키워드 8 (시너지를 세는 것) · 축복 9 (키워드 + 풍요)
    static readonly AugTag[] KeywordsV3 = { Kw.Crit, Kw.Thunder, Kw.Frost, Kw.Forge, Kw.Guard, Kw.Soul, Kw.Chrono, Kw.Hunt };
    static readonly AugTag[] BlessV3 = { Kw.Crit, Kw.Thunder, Kw.Frost, Kw.Forge, Kw.Guard, Kw.Soul, Kw.Chrono, Kw.Hunt, Kw.Bounty };
    static readonly int[] TiersV3 = { 2, 4, 6 };
    static readonly ComboDef[] NoCombos = new ComboDef[0];
    static bool IsKeywordV3(AugTag t) => t != AugTag.Treasure && t != AugTag.Weapon && t != AugTag.Plague && t != AugTag.Rule;
    // 시너지 효과가 들어간 키워드 (3단계 = 치명 · 수호 · 영혼 · 시간). 나머지(번개 · 냉기 · 단련 · 사냥)는 4단계 — 그 전엔 개수가 차도 '켜짐' 표시를 안 해요 (사용자 12-02)
    //  4단계(12-02): 번개 · 냉기 · 단련 · 사냥도 넣어서 키워드 8개 모두 켜져요 (aug_syn_ready_all 0 = 3단계처럼)
    public static bool SynergyReady(AugTag t) => !V3 || Tuning.Get("aug_syn_ready_all", 1f) > 0f || t == Kw.Crit || t == Kw.Guard || t == Kw.Soul || t == Kw.Chrono;

    // 원정 준비 창 축복 3×3 (예전 = 9계열)
    public static AugTag[] BlessingTags => V3 ? BlessV3 : OldMainTags;

    static string Pc(float v) => $"{v * 100f:0.#}%";
    static string Pp(float v) => $"{v:0.#}%p";

    // ======== 숫자 (임시값) ========
    // 치명
    public static readonly N3 AimCC = new N3("aim", 5, 8, 11);
    public static readonly N3 VitalCC = new N3("vital_cc", 3), VitalCD = new N3("vital", 0.20f, 0.35f, 0.50f);
    public static readonly N3 SharpEyeCC = new N3("sharpeye", 25, 40, 55);
    public static readonly N3 WeakCC = new N3("weakspot_cc", 15), WeakCD = new N3("weakspot", 0.20f, 0.35f, 0.50f);
    public static readonly N3 StreakCC = new N3("critchain_cc", 4), CritChainPer = new N3("critchain_per", 0.08f), CritChainMax = new N3("critchain", 6, 10), StreakSec = new N3("critchain_sec", 3);
    public static readonly N3 OverCC = new N3("overcrit", 8, 12), OverRate = new N3("overcrit_rate", 1);
    public static readonly N3 CritBoltCC = new N3("critbolt_cc", 3), CritBoltChance = new N3("critbolt", 0.30f, 0.45f, 0.60f);
    public static readonly N3 IcicleCC = new N3("icicle", 15, 25);
    public static readonly N3 ApolloCC = new N3("apollo_cc", 5);
    // 번개
    public static readonly N3 StaticChanceV3 = new N3("static", 0.08f, 0.12f, 0.16f);
    public static readonly N3 OverloadDmg = new N3("overload", 0.25f, 0.40f, 0.55f);
    public static readonly N3 SwiftboltMax = new N3("swiftbolt", 0.08f, 0.12f, 0.16f);
    public static readonly N3 RodDmg = new N3("lightrod", 0.40f, 0.70f, 1.00f);
    public static readonly N3 ShockTaken = new N3("shock", 0.15f, 0.25f);
    public static readonly N3 ChainboltJumps = new N3("chainbolt", 1, 2);
    public static readonly N3 CoilEvery = new N3("coil", 20, 16, 12);
    public static readonly N3 ShieldCurrent = new N3("shieldcurrent", 3, 4);
    // 냉기
    public static readonly N3 FrostshotSlow = new N3("frostshot", 0.15f, 0.25f, 0.35f);
    public static readonly N3 ColdsnapTaken = new N3("coldsnap", 0.08f, 0.14f, 0.20f);
    public static readonly N3 LongWinterSec = new N3("longwinter", 1f, 1.5f, 2f);
    public static readonly N3 FrostVeilSec = new N3("frostveil", 3, 4, 5);
    public static readonly N3 FreezeChanceV3 = new N3("freeze", 0.04f, 0.06f, 0.08f);
    public static readonly N3 ShatterTaken = new N3("shatter", 0.40f, 0.70f);
    public static readonly N3 SupercondLC = new N3("supercond", 8, 12);
    public static readonly N3 TundraSec = new N3("tundra", 0.5f, 1f);
    // 단련
    public static readonly N3 HotIronMax = new N3("hotiron", 0.15f, 0.22f, 0.30f);
    public static readonly N3 ArmorBreakMax = new N3("armorbreak", 0.25f, 0.35f, 0.45f);
    public static readonly N3 Hammering = new N3("hammering", 0.30f, 0.45f, 0.60f);
    public static readonly N3 SiegeMax = new N3("siege", 0.20f, 0.30f, 0.40f);
    public static readonly N3 MeltPct = new N3("melt", 0.04f, 0.06f), MeltBoss = new N3("melt_boss", 0.01f, 0.015f);
    public static readonly N3 FurnacePerV3 = new N3("blastfurnace_per", 0.04f), FurnaceMaxV3 = new N3("blastfurnace", 0.18f, 0.30f);
    public static readonly N3 TemperArmor = new N3("temper", 0.5f, 1f);
    public static readonly N3 BellowsMax = new N3("bellows", 0.12f, 0.20f);
    // 수호
    public static readonly N3 RegenEveryV3 = new N3("regen", 10, 7, 5);
    public static readonly N3 PolishPerV3 = new N3("polish", 0.03f, 0.04f, 0.05f);
    public static readonly N3 OathPerV3 = new N3("oath_per", 0.005f, 0.0075f, 0.01f), OathCapV3 = new N3("oath", 0.15f, 0.22f, 0.30f);
    public static readonly N3 CrisisCC = new N3("crisis", 5, 8, 11);
    public static readonly N3 AegisV3 = new N3("aegis", 1, 2, 3);
    public static readonly N3 CounterRing = new N3("counter_ring", 1, 2), CounterPct = new N3("counter", 0.20f, 0.30f), CounterBoss = new N3("counter_boss", 0.02f, 0.03f);
    public static readonly N3 ArmorShield = new N3("armor", 1, 2);
    public static readonly N3 IndomPer = new N3("indomitable", 0.12f, 0.18f), IndomMax = new N3("indomitable_max", 3);
    // 영혼
    public static readonly N3 SoulRate = new N3("soul_rate", 0.00012f, 0.00024f, 0.00035f), SoulCap = new N3("soul", 0.20f, 0.30f, 0.40f);
    public static readonly N3 WraithPer = new N3("wraith_per", 0.02f, 0.03f, 0.04f), WraithCap = new N3("wraith", 0.20f, 0.30f, 0.40f);
    public static readonly N3 BloodDmg = new N3("bloodprice", 0.12f, 0.18f, 0.24f);
    public static readonly N3 SoulHunterCap = new N3("soulhunter", 0.20f, 0.30f, 0.40f);
    public static readonly N3 DeathmarkEveryV3 = new N3("deathmark", 15, 12, 10), DeathmarkBossSec = new N3("deathmark_boss_sec", 10), DeathmarkBossPct = new N3("deathmark_boss", 0.03f);
    public static readonly N3 SlaughterRate = new N3("slaughter_rate", 0.0005f, 0.0007f), SlaughterCap = new N3("slaughter", 0.40f, 0.60f), SlaughterSpeedCap = new N3("slaughter_speed_cap", 0.15f);
    public static readonly N3 SoulDischarge = new N3("souldischarge", 0.10f, 0.15f, 0.20f);
    public static readonly N3 MassPerV3 = new N3("mass", 0.01f, 0.015f);
    // 시간
    public static readonly N3 QuickHand = new N3("quickhand", 0.06f, 0.10f, 0.14f);
    public static readonly N3 TimeSlowV3 = new N3("timeslow", 0.15f, 0.22f, 0.30f);
    public static readonly N3 SlowWorld = new N3("chains", 0.05f, 0.08f, 0.11f);
    public static readonly N3 SoulHastePer = new N3("soulhaste_per", 0.01f, 0.015f, 0.02f), SoulHasteMax = new N3("soulhaste", 0.10f, 0.15f, 0.20f);
    public static readonly N3 HasteSecV3 = new N3("haste", 4, 5), HasteEvery = new N3("haste_every", 10), HasteAS = new N3("haste_as", 0.5f);
    public static readonly N3 RiftSec = new N3("timerift", 0.5f, 0.8f);
    public static readonly N3 SecondHandEvery = new N3("secondhand", 1f, 0.6f), SecondHandCD = new N3("secondhand_cd", 0.5f);
    public static readonly N3 RewindUses = new N3("rewind", 1, 2), RewindDelay = new N3("rewind_delay", 6);
    // 사냥
    public static readonly N3 MarkPrey = new N3("markprey", 0.15f, 0.25f, 0.35f);
    public static readonly N3 FirstShot = new N3("firstshot", 0.10f, 0.18f, 0.25f);
    public static readonly N3 LastHunt = new N3("lasthunt", 0.12f, 0.20f, 0.28f), LastHuntLeft = new N3("lasthunt_left", 10);
    public static readonly N3 AmbushTaken = new N3("ambush", 0.20f, 0.30f, 0.40f);
    public static readonly N3 FarTarget = new N3("fartarget", 0.30f, 0.45f), FarNear = new N3("fartarget_near", 2f), FarFar = new N3("fartarget_far", 9f);
    public static readonly N3 ExecuteV3 = new N3("execute", 0.10f, 0.14f, 0.18f);
    public static readonly N3 TrophyCC = new N3("trophy_cc", 3), TrophyPer = new N3("trophy_per", 0.06f, 0.10f), TrophyMax = new N3("trophy", 0.60f, 1.00f);
    public static readonly N3 DriveFreeze = new N3("drive_freeze", 0.15f), DriveTaken = new N3("drive", 0.20f, 0.30f);
    // 풍요
    public static readonly N3 SpareShieldV3 = new N3("spareshield", 1, 2, 3);
    public static readonly N3 GoldVein = new N3("goldvein", 0.10f, 0.20f, 0.30f);
    public static readonly N3 BountyMul = new N3("bounty", 1.5f, 2f);
    public static readonly N3 CollectorV3 = new N3("collector", 0.15f, 0.30f);
    public static readonly N3 HarvestV3 = new N3("harvest", 0.10f, 0.15f, 0.20f);
    public static readonly N3 OmenMul = new N3("omen", 1.2f, 1.4f);
    // 시너지 (키워드 2 · 4 · 6개)
    public static readonly N3 SynCrit2 = new N3("syn_crit2", 4), SynCrit4 = new N3("syn_crit4", 0.25f), SynCrit6CC = new N3("syn_crit6_cc", 6), SynCrit6CD = new N3("syn_crit6", 0.40f);
    public static readonly N3 SynGuard6 = new N3("syn_guard6", 0.25f);
    public static readonly N3 SynSoul2Per = new N3("syn_soul2_per", 0.01f), SynSoul2Cap = new N3("syn_soul2", 0.20f), SynSoul4 = new N3("syn_soul4", 1.5f), SynSoul6 = new N3("syn_soul6", 1.3f);
    public static readonly N3 SynTime2 = new N3("syn_time2", 0.08f), SynTime4 = new N3("syn_time4", 0.08f), SynTime6 = new N3("syn_time6", 0.12f), SynTime6Dur = new N3("syn_time6_dur", 0.30f);

    // ======== 4단계 (12-02): 공통 규칙 · 카드 글에 박힌 숫자 · 시너지 (번개 · 냉기 · 단련 · 사냥) ========
    // 공통: 칸 = 월드 단위 · 적중 굴림 묶음 · 번개 (옆 적 2마리 · 적중 피해 50% · 초당 40번 · 선 초당 12줄)
    public static readonly N3 Cell = new N3("cell", 1f), RollWindow = new N3("roll_window", 0.25f);
    public static readonly N3 BoltRatio = new N3("bolt_ratio", 0.35f), BoltJumps = new N3("bolt_jumps", 2), BoltRadius = new N3("bolt_radius", 3.5f);
    public static readonly N3 BoltPerSec = new N3("bolt_per_sec", 40), BoltLinesPerSec = new N3("bolt_lines", 12);
    // 상태 이상: 빙결 2초 · 풀린 뒤 면역 2초 · 보스 최대 1초 + 면역 8초 · 둔화 하한 (일반 50% · 보스 60% 속도) · 넘친 둔화 1%p = 받는 피해 +0.5% (최대 +30%)
    public static readonly N3 FreezeSec = new N3("freeze_sec", 2f), FreezeImmune = new N3("freeze_immune", 2f), BossCcMax = new N3("boss_cc_max", 1f), BossCcImmune = new N3("boss_cc_immune", 8f);
    public static readonly N3 SlowCap = new N3("slow_cap", 0.5f), SlowCapBoss = new N3("slow_cap_boss", 0.4f), SlowOverTaken = new N3("slow_over_taken", 0.5f), SlowOverMax = new N3("slow_over_max", 0.30f);
    // 치명 · 번개 확률 (카드 글의 +N%p)
    public static readonly N3 OverloadLC = new N3("overload_lc", 4), SwiftLC = new N3("swiftbolt_lc", 4), RodLC = new N3("lightrod_lc", 5), ShockLC = new N3("shock_lc", 6), ChainLC = new N3("chainbolt_lc", 6);
    public static readonly N3 SwiftPer = new N3("swiftbolt_per", 0.01f), SwiftSec = new N3("swiftbolt_sec", 3f), ShockSec = new N3("shock_sec", 2f), CoilJumps = new N3("coil_jumps", 4);
    // 냉기
    public static readonly N3 ColdsnapSlow = new N3("coldsnap_slow", 0.15f), LongWinterP = new N3("longwinter_p", 0.10f), LongWinterSlow = new N3("longwinter_slow", 0.30f), LongWinterSlowSec = new N3("longwinter_slow_sec", 3f);
    public static readonly N3 IcicleP = new N3("icicle_p", 0.10f), IcicleSlow = new N3("icicle_slow", 0.20f), SupercondSlow = new N3("supercond_slow", 0.15f);
    public static readonly N3 ShatterFC = new N3("shatter_fc", 4), TundraFC = new N3("tundra_fc", 4), FrostVeilSlow = new N3("frostveil_slow", 0.40f), FrostVeilBoss = new N3("frostveil_boss", 0.20f), DriveSec = new N3("drive_sec", 1f);
    // 단련
    public static readonly N3 HotIronPer = new N3("hotiron_per", 0.02f), ArmorBreakPer = new N3("armorbreak_per", 0.05f), MeltEvery = new N3("melt_every", 4), TemperEvery = new N3("temper_every", 4), TemperSec = new N3("temper_sec", 1f);
    public static readonly N3 SiegePer = new N3("siege_per", 0.04f), SiegeEvery = new N3("siege_every", 2f);
    public static readonly N3 BellowsEvery = new N3("bellows_every", 4), BellowsPer = new N3("bellows_per", 0.03f), BellowsSec = new N3("bellows_sec", 4f);
    // 영혼 · 시간 · 사냥
    public static readonly N3 SoulHunterPer = new N3("soulhunter_per", 0.004f, 0.006f, 0.008f), SoulHunterBoss = new N3("soulhunter_boss", 10);
    public static readonly N3 SoulDischargePct = new N3("souldischarge_pct", 0.30f), SoulDischargeJumps = new N3("souldischarge_jumps", 3);
    public static readonly N3 RiftRadius = new N3("timerift_radius", 2f), RiftImmune = new N3("timerift_immune", 3f), AmbushRadius = new N3("ambush_radius", 5f);
    // 시너지 — 번개 2 피해 +20% · 4 튐 +1 · 6 확률 ×1.5 / 냉기 2 둔화 10% · 4 빙결 +3%p · 6 언 적 치명 +40%p / 단련 2 같은 적 +1% (최대 10%) · 4 방어 관통 +15%p · 6 10번 맞은 적 처치 → 3초간 공속 +20% / 사냥 2 사냥감 피해 +10% · 4 사냥감 2마리 · 6 사냥감 처치 → 체력 20% 이하 일반 적 처형
    public static readonly N3 SynThunder2 = new N3("syn_thunder2", 0.20f), SynThunder4 = new N3("syn_thunder4", 1), SynThunder6 = new N3("syn_thunder6", 1.5f);
    public static readonly N3 SynFrost2 = new N3("syn_frost2", 0.10f), SynFrost4 = new N3("syn_frost4", 3), SynFrost6 = new N3("syn_frost6", 40);
    public static readonly N3 SynForge2Per = new N3("syn_forge2_per", 0.01f), SynForge2Max = new N3("syn_forge2", 0.10f), SynForge4 = new N3("syn_forge4", 0.15f);
    public static readonly N3 SynForge6 = new N3("syn_forge6", 0.20f), SynForge6Sec = new N3("syn_forge6_sec", 3f), SynForge6Hits = new N3("syn_forge6_hits", 10);
    public static readonly N3 SynHunt2 = new N3("syn_hunt2", 0.10f), SynHunt6 = new N3("syn_hunt6", 0.20f);
    // 공통 상한
    public static readonly N3 AccTotalCap = new N3("acc_total_cap", 2.5f);      // 누적 주머니 합계 최대 +250%
    public static readonly N3 GoldBonusCap = new N3("gold_bonus_cap", 1f);       // 골드 보너스 합계 최대 +100%
    public static readonly N3 DustBonusCap = new N3("dust_bonus_cap", 0.6f);     // 환생 보상 보너스 합계 최대 +60%

    // ======== 카드 100장 ========
    static AugmentDef K(string id, string name, AugTag tag, AugGrade g, int max, bool open, System.Func<int, string> d, AugTag? tag2 = null)
    {
        var a = new AugmentDef(id, name, tag, g, max, id, d);
        a.tag2 = tag2;
        a.open = open;
        return a;
    }
    // 규칙 카드: 좋은 점 (describe) + 대가 (cost). 등급 그림은 새로 안 만들어서 금 판을 써요
    static AugmentDef Rl(string id, string name, bool open, string good, string cost)
    {
        var a = new AugmentDef(id, name, AugTag.Rule, AugGrade.Gold, 1, id, _ => good);
        a.cost = cost;
        a.open = open;
        return a;
    }

    static List<AugmentDef> V3Cards()
    {
        const AugGrade S = AugGrade.Silver, G = AugGrade.Gold, P = AugGrade.Prism;
        return new List<AugmentDef> {
            // ---- 1. 치명 · 아폴론
            K("aim", "정조준", Kw.Crit, S, 3, true, L => $"치명타 확률 +{Pp(AimCC[L])}"),
            K("vital", "급소", Kw.Crit, S, 3, true, L => $"치명타 확률 +{Pp(VitalCC[L])}\n치명타 피해 +{Pc(VitalCD[L])}"),
            K("sharpeye", "날카로운 눈", Kw.Crit, S, 3, true, L => $"적마다 첫 적중의\n치명타 확률 +{Pp(SharpEyeCC[L])}"),
            K("weakspot", "약점 노출", Kw.Crit, S, 3, false, L => $"사냥감에게 치명타 확률 +{Pp(WeakCC[L])}\n치명타 피해 +{Pc(WeakCD[L])}", Kw.Hunt),
            K("critchain", "연속 치명", Kw.Crit, G, 2, true, L => $"치명타 확률 +{Pp(StreakCC[L])}\n치명타 시 {StreakSec[L]:0.#}초간 치명타 피해 +{Pc(CritChainPer[L])}씩 (최대 {CritChainMax.Int(L)}번)"),
            K("overcrit", "초과 치명", Kw.Crit, G, 2, true, L => $"치명타 확률 +{Pp(OverCC[L])}\n넘친 치명타 확률 1%p마다 치명타 피해 +{1f + OverRate[L]:0.#}%"),
            K("critbolt", "치명 방전", Kw.Crit, G, 3, false, L => $"치명타 확률 +{Pp(CritBoltCC[L])}\n치명타 시 {Pc(CritBoltChance[L])} 확률로 번개", Kw.Thunder),
            K("icicle", "얼음 송곳", Kw.Crit, G, 2, false, L => $"적중 시 10% 확률로 2초간 이동속도 -20%\n느려지거나 언 적에게 치명타 확률 +{Pp(IcicleCC[L])}", Kw.Frost),
            K("apollo", "아폴론의 시선", Kw.Crit, P, 1, false, L => $"치명타 확률 +{Pp(ApolloCC[L])}\n치명타를 맞은 적은 1초간 확정 치명타 · 그 치명타 피해 +50%\n(같은 적 3초에 1번)"),

            // ---- 2. 번개 · 제우스
            K("static", "정전기", Kw.Thunder, S, 3, true, L => $"적중 시 {Pc(StaticChanceV3[L])} 확률로 번개"),
            K("overload", "과부하", Kw.Thunder, S, 3, true, L => $"번개 확률 +4%p\n모든 번개 피해 +{Pc(OverloadDmg[L])}"),
            K("swiftbolt", "전광석화", Kw.Thunder, S, 3, true, L => $"번개 확률 +4%p\n번개가 튈 때마다 3초간 공격속도 +1% (최대 +{Pc(SwiftboltMax[L])})"),
            K("lightrod", "피뢰침", Kw.Thunder, S, 3, false, L => $"번개 확률 +5%p · 번개가 사냥감에게 먼저 튐\n사냥감에게 번개 피해 +{Pc(RodDmg[L])}", Kw.Hunt),
            K("shock", "감전", Kw.Thunder, G, 2, true, L => $"번개 확률 +6%p\n번개 맞은 적은 2초간 받는 피해 +{Pc(ShockTaken[L])}"),
            K("chainbolt", "연쇄 번개", Kw.Thunder, G, 2, true, L => $"번개 확률 +6%p\n모든 번개 튐 +{ChainboltJumps.Int(L)}"),
            K("coil", "충전 코일", Kw.Thunder, G, 3, false, L => $"적중 {CoilEvery.Int(L)}번마다 번개 확정\n(4번 튐)", Kw.Forge),
            K("shieldcurrent", "방패 전류", Kw.Thunder, G, 2, false, L => $"남은 실드 1칸마다\n번개 확률 +{Pp(ShieldCurrent[L])}", Kw.Guard),
            K("zeus", "제우스의 분노", Kw.Thunder, P, 1, false, L => "15초마다 5초간\n모든 적중이 번개"),

            // ---- 3. 냉기 · 보레아스
            K("frostshot", "서리탄", Kw.Frost, S, 3, true, L => $"적중 시 2초간 이동속도 -{Pc(FrostshotSlow[L])}"),
            K("coldsnap", "한기", Kw.Frost, S, 3, true, L => $"적중 시 2초간 이동속도 -15%\n느려진 적이 받는 피해 +{Pc(ColdsnapTaken[L])}"),
            K("longwinter", "긴 겨울", Kw.Frost, S, 3, true, L => $"적중 시 10% 확률로 3초간 이동속도 -30%\n모든 둔화 지속 +{LongWinterSec[L]:0.#}초"),
            K("frostveil", "서리 장막", Kw.Frost, S, 3, false, L => $"피격 시 화면 전체 {FrostVeilSec[L]:0.#}초간 이동속도 -40%\n(보스 -20%)", Kw.Guard),
            K("freeze", "급속 냉동", Kw.Frost, G, 3, true, L => $"적중 시 {Pc(FreezeChanceV3[L])} 확률로 2초간 빙결"),
            K("shatter", "얼음 깨기", Kw.Frost, G, 2, true, L => $"빙결 확률 +4%p\n언 적이 받는 피해 +{Pc(ShatterTaken[L])}"),
            K("supercond", "초전도", Kw.Frost, G, 2, false, L => $"적중 시 2초간 이동속도 -15%\n느려진 적을 맞히면 번개 확률 +{Pp(SupercondLC[L])}", Kw.Thunder),
            K("tundra", "영구 동토", Kw.Frost, G, 2, false, L => $"빙결 확률 +4%p\n모든 빙결 지속 +{TundraSec[L]:0.#}초", Kw.Chrono),
            K("northwind", "보레아스의 숨결", Kw.Frost, P, 1, false, L => "20초마다 화면 전체 3초간 빙결\n(보스 1초)"),

            // ---- 4. 단련 · 헤파이스토스
            K("hotiron", "달군 쇠", Kw.Forge, S, 3, true, L => $"같은 적 적중마다 그 적에게 피해 +2%\n(최대 +{Pc(HotIronMax[L])})"),
            K("armorbreak", "갑옷 부수기", Kw.Forge, S, 3, true, L => $"적중 시 그 적 방어력 -5% (최대 -{Pc(ArmorBreakMax[L])})\n보스 · 단단한 적에게 효과 큼"),
            K("hammering", "망치질", Kw.Forge, S, 3, true, L => $"3번째 적중마다 피해 +{Pc(Hammering[L])}"),
            K("siege", "장기전", Kw.Forge, S, 3, false, L => $"사냥감을 맞히는 동안 2초마다 그 적에게 피해 +4%\n(최대 +{Pc(SiegeMax[L])})", Kw.Hunt),
            K("melt", "녹이기", Kw.Forge, G, 2, true, L => $"같은 적 {MeltEvery.Int(1)}번째 적중마다 그 적 최대 체력의 {Pc(MeltPct[L])} 피해\n(보스 {Pc(MeltBoss[L])})"),
            K("blastfurnace", "용광로", Kw.Forge, G, 2, true, L => $"쉬지 않고 적중하는 동안 1초마다 피해 +{Pc(FurnacePerV3[L])} (최대 +{Pc(FurnaceMaxV3[L])})\n1초간 적중이 없으면 처음부터"),
            K("temper", "담금질", Kw.Forge, G, 2, false, L => $"같은 적 {TemperEvery.Int(1)}번째 적중마다 1초간 빙결 (보스 제외)\n언 적의 방어력 -{Pc(TemperArmor[L])}", Kw.Frost),
            K("bellows", "풀무질", Kw.Forge, G, 2, false, L => $"같은 적 {BellowsEvery.Int(1)}번째 적중마다 4초간 공격속도 +3%\n(최대 +{Pc(BellowsMax[L])})", Kw.Chrono),
            K("anvil", "헤파이스토스의 모루", Kw.Forge, P, 1, false, L => "같은 적 적중마다 그 적이 받는 피해 +2% (최대 +50%)\n그 적이 죽으면 열이 가까운 적에게 옮겨감"),

            // ---- 5. 수호 · 아테나
            K("regen", "재생", Kw.Guard, S, 3, true, L => $"{RegenEveryV3.Int(L)}스테이지마다 실드 1칸 회복"),
            K("polish", "방패 연마", Kw.Guard, S, 3, true, L => $"남은 실드 1칸마다 피해 +{Pc(PolishPerV3[L])}"),
            K("oath", "수호의 맹세", Kw.Guard, S, 3, true, L => $"실드가 깎이지 않고 넘긴 스테이지마다 피해 +{Pc(OathPerV3[L])}\n(누적 · 최대 +{Pc(OathCapV3[L])})"),
            K("crisis", "위기 본능", Kw.Guard, S, 3, false, L => $"잃은 실드 1칸마다\n치명타 확률 +{Pp(CrisisCC[L])}", Kw.Crit),
            K("aegis", "아이기스", Kw.Guard, G, 3, true, L => $"스테이지마다 처음 {AegisV3.Int(L)}번 피격 방어"),
            K("counter", "반격", Kw.Guard, G, 2, true, L => $"피격 시 밀쳐내기 고리 +{CounterRing.Int(L)}칸\n밀린 적에게 남은 체력의 {Pc(CounterPct[L])} 피해 (보스 {Pc(CounterBoss[L])})"),
            K("armor", "강철 장갑", Kw.Guard, G, 2, false, L => $"최대 실드 +{ArmorShield.Int(L)}\n보스에게 닿아도 실드 -1만", Kw.Forge),
            K("indomitable", "불굴", Kw.Guard, G, 2, false, L => $"실드가 깎일 때마다 이번 스테이지 피해 +{Pc(IndomPer[L])}\n(최대 {IndomMax.Int(L)}번)", Kw.Soul),
            K("barrier", "아테나의 방벽", Kw.Guard, P, 1, false, L => "실드가 0이 되면 1칸으로 버티고\n화면의 일반 적 정리 (90초에 1번)"),

            // ---- 6. 영혼 · 헤카테
            K("soul", "영혼 수확", Kw.Soul, S, 3, true, L => $"처치할수록 피해 증가\n(누적 · 갈수록 천천히 · 최대 +{Pc(SoulCap[L])})"),
            K("wraith", "망령", Kw.Soul, S, 3, true, L => $"보스 처치마다 피해 +{Pc(WraithPer[L])}\n(누적 · 최대 +{Pc(WraithCap[L])})"),
            K("bloodprice", "피의 대가", Kw.Soul, S, 3, true, L => $"최대 실드 -1\n피해 +{Pc(BloodDmg[L])}"),
            K("soulhunter", "영혼 사냥꾼", Kw.Soul, S, 3, false, L => $"사냥감 처치할수록 피해 증가\n(누적 · 보스는 10마리분 · 최대 +{Pc(SoulHunterCap[L])})", Kw.Hunt),
            K("deathmark", "죽음의 손길", Kw.Soul, G, 3, true, L => $"처치 {DeathmarkEveryV3.Int(L)}마리마다 일반 적 1마리 즉사\n보스만 남으면 {DeathmarkBossSec[L]:0}초마다 보스 최대 체력의 {Pc(DeathmarkBossPct[L])} 피해"),
            K("slaughter", "학살자", Kw.Soul, G, 2, true, L => $"처치할수록 피해 증가 (누적 · 최대 +{Pc(SlaughterCap[L])})\n처치 1000마리마다 적 이동속도 +1% (최대 +{Pc(SlaughterSpeedCap[L])})"),
            K("souldischarge", "영혼 방전", Kw.Soul, G, 3, false, L => $"처치 시 {Pc(SoulDischarge[L])} 확률로 번개가 옆 적 3마리에게\n(죽은 적 최대 체력의 30%)", Kw.Thunder),
            K("mass", "원혼의 무리", Kw.Soul, G, 2, false, L => $"화면의 적 1마리마다 피해 +{Pc(MassPerV3[L])}\n(최대 30마리)"),
            K("hecate", "헤카테의 계약", Kw.Soul, P, 1, false, L => "처치마다 영혼 +1 (최대 300) · 영혼 10개마다 피해 +1%\n실드가 깎일 때 영혼 100개로 대신 막음"),

            // ---- 7. 시간 · 크로노스
            K("quickhand", "빠른 손", Kw.Chrono, S, 3, true, L => $"공격속도 +{Pc(QuickHand[L])}"),
            K("timeslow", "시간 지연", Kw.Chrono, S, 3, true, L => $"사냥감 이동속도 -{Pc(TimeSlowV3[L])}"),
            K("chains", "느린 세계", Kw.Chrono, S, 3, true, L => $"모든 적 이동속도 -{Pc(SlowWorld[L])}"),
            K("soulhaste", "영혼 가속", Kw.Chrono, S, 3, false, L => $"처치 100마리마다 공격속도 +{Pc(SoulHastePer[L])}\n(누적 · 최대 +{Pc(SoulHasteMax[L])})", Kw.Soul),
            K("haste", "시간 가속", Kw.Chrono, G, 2, true, L => $"{HasteEvery[L]:0}초마다 {HasteSecV3[L]:0.#}초간 공격속도 +{Pc(HasteAS[L])}"),
            K("timerift", "시간의 틈", Kw.Chrono, G, 2, true, L => $"처치 시 둘레 2칸 적 {RiftSec[L]:0.#}초간 정지\n(보스 제외 · 같은 적 3초에 1번)"),
            K("secondhand", "초침", Kw.Chrono, G, 2, false, L => $"{SecondHandEvery[L]:0.#}초마다 다음 적중 1번 확정 치명타\n그 치명타 피해 +{Pc(SecondHandCD[L])}", Kw.Crit),
            K("rewind", "되감기", Kw.Chrono, G, 2, false, L => $"실드가 깎이면 {RewindDelay[L]:0}초 뒤 1칸 회복\n(스테이지마다 {RewindUses.Int(L)}번)", Kw.Guard),
            K("chronos", "크로노스의 정지", Kw.Chrono, P, 1, false, L => "우주선 둘레 3칸에 들어온 적은 2초간 시간 정지\n(적마다 1번 · 보스 1초)"),

            // ---- 8. 사냥 · 아르테미스
            K("markprey", "사냥감 표시", Kw.Hunt, S, 3, true, L => $"사냥감이 받는 피해 +{Pc(MarkPrey[L])}"),
            K("firstshot", "선제 사격", Kw.Hunt, S, 3, true, L => $"남은 체력이 많은 적일수록 피해 증가\n(체력 가득 +{Pc(FirstShot[L])} · 보스는 늘 최대)"),
            K("lasthunt", "사냥 본능", Kw.Hunt, S, 3, true, L => $"스테이지에 남은 적이 {LastHuntLeft[L]:0}마리 이하면\n피해 +{Pc(LastHunt[L])}"),
            K("ambush", "매복", Kw.Hunt, S, 3, false, L => $"우주선 둘레 {AmbushRadius[1]:0.#}칸에 들어온 적이 곧바로 사냥감\n그 적이 받는 피해 +{Pc(AmbushTaken[L])}", Kw.Guard),
            K("fartarget", "먼 과녁", Kw.Hunt, G, 2, true, L => $"우주선에서 먼 적일수록 피해 증가\n(최대 +{Pc(FarTarget[L])})"),
            K("execute", "처형", Kw.Hunt, G, 3, true, L => $"체력 {Pc(ExecuteV3[L])} 이하 일반 적 즉사"),
            K("trophy", "트로피", Kw.Hunt, G, 2, false, L => $"치명타 확률 +{Pp(TrophyCC[L])}\n보스 처치마다 치명타 피해 +{Pc(TrophyPer[L])} (누적 · 최대 +{Pc(TrophyMax[L])})", Kw.Crit),
            K("drive", "몰이사냥", Kw.Hunt, G, 2, false, L => $"사냥감이 받는 피해 +{Pc(DriveTaken[L])} (언 사냥감은 2배)\n사냥감 적중 시 {Pc(DriveFreeze[L])} 확률로 1초간 빙결", Kw.Frost),
            K("artemis", "아르테미스의 사냥", Kw.Hunt, P, 1, false, L => "체력이 절반 아래로 떨어진 적은 받는 피해 +40%\n보스는 그 순간 최대 체력의 10% 피해"),

            // ---- 10. 풍요 · 데메테르 (결제 재화 · 경험치는 안 늘려요)
            K("widesight", "넓은 시야", Kw.Bounty, S, 1, true, L => "고르기마다 리롤 1번 무료"),
            K("resonance", "공명", Kw.Bounty, S, 1, true, L => "고른 키워드 카드가\n다음 고르기에 1장 더 나옴"),
            K("spareshield", "예비 실드", Kw.Bounty, S, 3, true, L => $"최대 실드 +{SpareShieldV3.Int(L)}"),
            K("goldvein", "금맥", Kw.Bounty, S, 3, true, L => $"이번 원정 골드 +{Pc(GoldVein[L])}"),
            K("bounty", "현상금", Kw.Bounty, S, 2, false, L => $"보스 · 관문 보스 골드 ×{BountyMul[L]:0.#}"),
            K("collector", "별의 먼지 수집가", Kw.Bounty, G, 2, true, L => $"이번 원정 환생 보상 +{Pc(CollectorV3[L])}"),
            K("harvest", "풍년", Kw.Bounty, G, 3, true, L => $"증강을 받을 때 {Pc(HarvestV3[L])} 확률로 1개 더\n(더 받은 고르기에선 다시 안 터짐)"),
            // 2026-12-02: 기본 '내 키워드 칸'을 없애고 이 카드가 그 칸을 줘요 (aug_my_kw_slot 1 이면 예전처럼 2장)
            K("guidestar", "인도하는 별", Kw.Bounty, G, 1, false, L => AugmentManager.MyKwSlotOn ? "고르기 카드 3장 중 2장이 내 키워드 카드\n(보통 1장)" : "고르기 카드 3장 중 1장이 내 키워드 카드\n(가진 키워드에서 안 가진 카드 먼저)"),
            K("omen", "길조", Kw.Bounty, G, 2, false, L => $"금 · 전설 증강 확률 ×{OmenMul[L]:0.#}"),
            K("godsgift", "신의 하사품", Kw.Bounty, G, 1, false, L => "신의 관문을 이긴 다음 고르기는\n3장 모두 금 이상 · 리롤 1번 무료"),
            K("rewrite", "다시 쓰기", Kw.Bounty, G, 1, false, L => "고르면 바로: 가진 증강 1개를 버리고\n그 레벨만큼 다시 고르기 (규칙 제외)"),
            K("demeter", "데메테르의 씨앗", Kw.Bounty, P, 1, false, L => "환생할 때 이번 원정 증강 1개를 골라\n다음 원정을 그 증강 ★1로 시작"),

            // ---- 9. 규칙 바꾸는 증강 16 (신의 관문을 이길 때 2장 중 1장 · 5단계)
            //  문구 = 12-02 사용자 "규칙 카드 설명이 이해하기 힘들어 · 짧게, 무엇이 어떻게 되는지" → 한 줄 짧은 문장 (숫자는 코드 그대로)
            Rl("glasscannon", "유리 대포", true, "주는 피해 1.6배", "실드가 1칸 · 맞으면 5스테이지 뒤로"),
            Rl("onestrike", "일격 필살", true, "적마다 첫 한 발이 피해 2배", "바로 또 맞히면 피해 절반"),
            Rl("barrage", "난사", true, "공격이 60% 빨라져요", "주는 피해 -20%"),
            Rl("chaos", "혼돈의 행성", true, "골드를 30% 더 받아요", "적이 50% 더 많이 나와요"),
            Rl("elite", "정예의 행성", false, "적이 40% 적게 나와요 · 1마리 보상 2.2배", "적 체력 2배"),
            Rl("scales", "기울어진 저울", false, "보스 체력 40% 줄어요", "일반 적 체력 25% 늘어요"),
            Rl("bossrush", "보스 러시", false, "보스를 잡을 때마다 환생 보상 +2%", "보스가 5스테이지마다 나와요"),
            Rl("timecompress", "시간 압축", false, "증강을 더 자주 골라요", "적이 25% 빨라져요"),
            Rl("twinstar", "쌍둥이 별", false, "고른 증강이 ★ 2개씩 올라요", "카드가 2장만 나오고 리롤 불가"),
            Rl("forbidden", "금지된 지식", false, "증강을 ★ 하나 더 올릴 수 있어요", "리롤 불가"),
            Rl("extraarms", "추가 무장", false, "보조 무기를 하나 더 껴요", "주는 피해 -15%"),
            Rl("onewell", "한 우물", false, "가장 많은 키워드 시너지가 일찍 켜져요", "그 키워드 증강만 나와요"),
            Rl("omnivore", "잡식", false, "키워드 종류마다 피해 +8%", "시너지가 꺼져요"),
            Rl("berserker", "광전사", false, "실드가 적을수록 피해가 세져요", "실드 회복 · 막기가 꺼져요"),
            Rl("laststar", "마지막 별", false, "실드가 0이 되면 10초간 무적 · 피해 2.5배", "실드 2칸 · 못 깨면 5스테이지 뒤로"),
            Rl("hourglass", "모래시계", false, "실드가 안 깎여요", "적이 다 나온 뒤 30초 안에 못 깨면 다시"),
        };
    }

    // 3단계에서 효과를 넣은 카드 (나머지는 4단계 = 적 상태 · 사냥감 · 상태 이상 · 번개, 5단계 = 전설 · 규칙 · 풍요 M)
    static readonly HashSet<string> ReadyV3 = new HashSet<string> {
        "aim", "vital", "critchain", "overcrit",                                  // 치명
        // 4단계 (12-02): 남은 키워드 카드 34장
        "sharpeye", "weakspot", "critbolt", "icicle",
        "static", "overload", "swiftbolt", "lightrod", "shock", "chainbolt", "coil", "shieldcurrent",
        "frostshot", "coldsnap", "longwinter", "frostveil", "freeze", "shatter", "supercond", "tundra",
        "hotiron", "armorbreak", "siege", "melt", "temper", "bellows",
        "counter", "soulhunter", "souldischarge", "timeslow", "timerift", "markprey", "ambush", "drive",
        // 5단계 (12-02): 전설 8
        "apollo", "zeus", "northwind", "anvil", "barrier", "hecate", "chronos", "artemis",
        // 5단계: 규칙 16 (관문 보상 창으로만 · 일반 고르기엔 안 나와요)
        "glasscannon", "onestrike", "barrage", "chaos", "elite", "scales", "bossrush", "timecompress", "twinstar", "forbidden", "extraarms", "onewell", "omnivore", "berserker", "laststar", "hourglass",
        "hammering", "blastfurnace",                                              // 단련
        "regen", "polish", "oath", "crisis", "aegis", "armor", "indomitable",     // 수호
        "soul", "wraith", "bloodprice", "deathmark", "slaughter", "mass",         // 영혼
        "quickhand", "chains", "soulhaste", "haste", "secondhand", "rewind",      // 시간
        "firstshot", "lasthunt", "fartarget", "execute", "trophy",                // 사냥
        "widesight", "resonance", "spareshield", "goldvein", "bounty", "collector", "harvest", "guidestar", "omen", "godsgift", "rewrite", "demeter",   // 다시 쓰기 · 데메테르 = 12-02 고르기 창 (AugSelectUI)   // 풍요
    };
    // 고르기에 나와도 되는 카드 (예전 판 · 무기 · 행성 카드는 늘 됨)
    public static bool Ready(AugmentDef d) => !V3 || d.tag == AugTag.Weapon || d.planetOnly || ReadyV3.Contains(d.id) || Tuning.Get("aug_v3_unready", 0f) > 0f;

    // ======== 키워드 이름 · 신 · 그림 · 시너지 (v3) ========
    static string TagNameV3(AugTag t)
    {
        switch(t) {
            case AugTag.Crit: return "치명";
            case AugTag.Thunder: return "번개";
            case AugTag.Frost: return "냉기";
            case AugTag.Chain: return "단련";
            case AugTag.Guard: return "수호";
            case AugTag.Curse: return "영혼";
            case AugTag.Gravity: return "시간";
            case AugTag.Split: return "사냥";
            case AugTag.Treasure: return "풍요";
            case AugTag.Rule: return "규칙";
            case AugTag.Weapon: return "무기 전용";
        }
        return "없음";
    }

    static string GodNameV3(AugTag t)
    {
        switch(t) {
            case AugTag.Crit: return "아폴론";
            case AugTag.Thunder: return "제우스";
            case AugTag.Frost: return "보레아스";
            case AugTag.Chain: return "헤파이스토스";
            case AugTag.Guard: return "아테나";
            case AugTag.Curse: return "헤카테";
            case AugTag.Gravity: return "크로노스";
            case AugTag.Split: return "아르테미스";
            case AugTag.Treasure: return "데메테르";
            case AugTag.Rule: return "운명";
            case AugTag.Weapon: return "무기";
            case AugTag.Plague: return "없음";   // 예전 축복 전염 (v3 엔 없는 신)
        }
        return "";
    }

    static string TagPicV3(AugTag t)
    {
        // 키워드 아이콘 새로 (2026-12-02 사용자 고름: 단련 = 모루 + 달군 쇠 · 규칙 = 카드 두 장 + ! · 무기 = 우리 우주선 + 탄)
        //  그림 = tools/ui_preview/aug_icons_v3.js kwexport → Resources/RemasterUI/KwV3_* · kw_icon_v3 0 = 예전 그림
        if(Tuning.Get("kw_icon_v3", 1f) > 0f) {
            switch(t) {
                case AugTag.Crit: return "KwV3_Crit";
                case AugTag.Thunder: return "KwV3_Thunder";
                case AugTag.Frost: return "KwV3_Frost";
                case AugTag.Chain: return "KwV3_Forge";
                case AugTag.Guard: return "KwV3_Guard";
                case AugTag.Curse: return "KwV3_Soul";
                case AugTag.Gravity: return "KwV3_Chrono";
                case AugTag.Split: return "KwV3_Hunt";
                case AugTag.Treasure: return "KwV3_Bounty";
                case AugTag.Rule: return "KwV3_Rule";
                case AugTag.Weapon: return "KwV3_Weapon";
            }
        }
        switch(t) {
            case AugTag.Gravity: return "PictoIcon_Clock_1";
            case AugTag.Rule: return "ItemIcon_Star_Purple";
        }
        return OldTagPic(t);
    }

    static Color TagColorV3(AugTag t)
    {
        switch(t) {
            case AugTag.Split: return new Color(0.75f, 0.85f, 0.95f);   // 사냥: 은빛 초승달
            case AugTag.Gravity: return new Color(1f, 0.82f, 0.4f);     // 시간: 금빛 모래
            case AugTag.Rule: return new Color(1f, 0.54f, 0.54f);       // 규칙: 대가 빨강 (#ff8a8a)
        }
        return OldTagColor(t);
    }

    // 축복이 열리는 신의 관문 (그 신을 처음 구하면 축복 · 전설이 같이 열려요)
    static int BlessingGateV3(AugTag t)
    {
        switch(t) {
            case AugTag.Split: return 2;      // 아르테미스 (100)
            case AugTag.Chain: return 4;      // 헤파이스토스 (200)
            case AugTag.Curse: return 5;      // 헤카테 (250)
            case AugTag.Crit: return 8;       // 아폴론 (400)
            case AugTag.Treasure: return 9;   // 데메테르 (450)
            case AugTag.Frost: return 10;     // 보레아스 (500)
            case AugTag.Guard: return 12;     // 아테나 (600)
            case AugTag.Thunder: return 15;   // 올림포스 자리 (750)
            case AugTag.Gravity: return 20;   // 타르타로스 자리 (1000)
        }
        return -1;
    }

    // 시너지 (키워드 2 · 4 · 6개). 번개 · 냉기 · 단련 · 사냥은 4단계에서 효과가 들어가요
    static string SynergyTextV3(AugTag t, int tier)
    {
        int i = tier >= 6 ? 2 : tier >= 4 ? 1 : 0;
        string[] s;
        switch(t) {
            case AugTag.Crit: s = new[] { $"치명타 확률 +{Pp(SynCrit2[1])}", $"치명타 피해 +{Pc(SynCrit4[1])}", $"치명타 확률 +{Pp(SynCrit6CC[1])} · 치명타 피해 +{Pc(SynCrit6CD[1])}" }; break;
            case AugTag.Thunder: s = new[] { "모든 번개 피해 +20%", "모든 번개 튐 +1", "번개 확률 ×1.5" }; break;
            case AugTag.Frost: s = new[] { "적중 시 2초간 이동속도 -10%", "빙결 확률 +3%p", "언 적에게 치명타 확률 +40%p" }; break;
            case AugTag.Chain: s = new[] { "같은 적 적중마다 피해 +1% (최대 +10%)", "방어 관통 +15%p", "10번 이상 맞은 적 처치 시 3초간 공격속도 +20%" }; break;
            case AugTag.Guard: s = new[] { "최대 실드 +1", "스테이지마다 피격 1번 방어", $"이번 스테이지 실드가 안 깎였으면 피해 +{Pc(SynGuard6[1])}" }; break;
            case AugTag.Curse: s = new[] { $"처치 100마리마다 피해 +{Pc(SynSoul2Per[1])} (누적 · 최대 +{Pc(SynSoul2Cap[1])})", $"누적 카드 상한 ×{SynSoul4[1]:0.#}", $"누적 효과 ×{SynSoul6[1]:0.#}" }; break;
            case AugTag.Gravity: s = new[] { $"공격속도 +{Pc(SynTime2[1])}", $"모든 적 이동속도 -{Pc(SynTime4[1])}", $"공격속도 +{Pc(SynTime6[1])} · 'N초간' 효과 지속 +{Pc(SynTime6Dur[1])}" }; break;
            case AugTag.Split: s = new[] { "사냥감에게 피해 +10%", "사냥감 2마리 (두 번째로 강한 적)", "사냥감 처치 시 체력 20% 이하 일반 적 모두 처형" }; break;
            default: return "";
        }
        return s[i];
    }

}
