using System.Collections.Generic;
using UnityEngine;

// 증강 v3 5단계 (2026-12-02): 규칙 바꾸는 증강 16 — 대가가 있는 한 방 (증강_재설계_v3.md 9장)
//  받는 길: 신의 관문을 이기면 열린 규칙 2장 중 1장 (받지 않아도 됨 · 자동 받기 없음 · 한 판 최대 2장 · 실드 규칙 4장은 1장 · 함께 불가는 같이 안 나옴)
//  창 모양은 사용자 고르기 대기 → 지금은 증강 고르기 창을 '규칙 모드'로 빌려 써요 (AugPickUI: 2장 · 받지 않기 · 30초 안 고르면 받지 않음 · 보류 칸 없음)
//  '추가 무장'(보조 무기 칸 +1) = 예전부터 있는 세 번째 칸 extraWeapon 을 써요 (AugmentManager Apply "extraarms") · 낄 무기가 없으면 안 나와요
public static partial class AugmentDefs
{
    public static readonly N3 GlassMul = new N3("glass_mul", 1.6f);
    public static readonly N3 OneFirst = new N3("onestrike_first", 2f), OneRepeat = new N3("onestrike_repeat", 0.5f), OneWindow = new N3("onestrike_window", 1f);
    public static readonly N3 BarrageAS = new N3("barrage_as", 0.6f), BarrageDmg = new N3("barrage_dmg", 0.8f);
    public static readonly N3 ChaosGold = new N3("chaos_gold", 0.3f), ChaosCount = new N3("chaos_count", 1.5f);
    public static readonly N3 EliteCount = new N3("elite_count", 0.6f), EliteReward = new N3("elite_reward", 2.2f), EliteInterval = new N3("elite_interval", 1.7f), EliteHp = new N3("elite_hp", 2.0f);
    public static readonly N3 ScalesBoss = new N3("scales_boss", 0.6f), ScalesNormal = new N3("scales_normal", 1.25f);
    public static readonly N3 RushPer = new N3("bossrush_per", 0.02f), RushMax = new N3("bossrush_max", 0.40f), RushEvery = new N3("bossrush_every", 5), RushHp = new N3("bossrush_hp", 1.2f);
    public static readonly N3 CompressSpeed = new N3("timecompress_speed", 1.25f);
    public static readonly N3 TwinPlus = new N3("twinstar_plus", 2), TwinCards = new N3("twinstar_cards", 2);
    public static readonly N3 ExtraArmsDmg = new N3("extraarms_dmg", 0.85f);
    public static readonly N3 OmniPer = new N3("omnivore_per", 0.08f);
    public static readonly N3 BerserkMax = new N3("berserker_max", 0.9f);
    public static readonly N3 LastStarSec = new N3("laststar_sec", 10f), LastStarMul = new N3("laststar_mul", 2.5f), LastStarFix = new N3("laststar_fix", 2);
    // 모래시계 12-02 사용자 "빡세 보이는데" → 1번: 15 → 30초 · 닿을 때 -5 → -3초 · 보스가 나오면 30초 새로
    public static readonly N3 HourSec = new N3("hourglass_sec", 30f), HourTouch = new N3("hourglass_touch", 3f);
    public static readonly N3 RuleMax = new N3("rule_max", 2);

    // 실드 규칙 4장 (한 판 1장) · 함께 불가 짝
    public static readonly string[] ShieldRules = { "glasscannon", "berserker", "laststar", "hourglass" };
    static readonly string[][] RuleExclusive = { new[] { "chaos", "elite" }, new[] { "twinstar", "forbidden" }, new[] { "onewell", "omnivore" } };
    public static bool RuleExclusiveWith(string a, string b)
    {
        foreach(var p in RuleExclusive) if((p[0] == a && p[1] == b) || (p[0] == b && p[1] == a)) return true;
        return System.Array.IndexOf(ShieldRules, a) >= 0 && System.Array.IndexOf(ShieldRules, b) >= 0;
    }
    // 그 판에 안 나오는 카드 (규칙 때문에 효과가 0 이 되거나 대가가 사라짐). 이미 가진 카드는 그대로, 꺼진 몫만 꺼져요
    static readonly Dictionary<string, string[]> RuleBans = new Dictionary<string, string[]> {
        { "glasscannon", new[] { "spareshield", "armor", "bloodprice", "regen", "rewind", "aegis", "barrier", "crisis", "indomitable", "frostveil", "counter" } },
        { "twinstar", new[] { "widesight" } },
        { "forbidden", new[] { "widesight" } },
        { "berserker", new[] { "regen", "rewind", "aegis", "barrier" } },
        { "laststar", new[] { "spareshield", "bloodprice" } },
        { "hourglass", new[] { "regen", "rewind", "aegis", "barrier", "indomitable", "crisis" } },
    };
    public static bool BannedBy(string rule, string card) => RuleBans.TryGetValue(rule, out var a) && System.Array.IndexOf(a, card) >= 0;
    // 금지된 지식에서 빼는 카드 (간격 · 횟수 · 실드)
    static readonly HashSet<string> ForbiddenSkip = new HashSet<string> { "regen", "secondhand", "coil", "deathmark", "aegis", "armor", "rewind", "chainbolt", "counter" };
    public static bool IsKeywordV3Public(AugTag t) => IsKeywordV3(t);
    public static bool ForbiddenOk(AugmentDef d) => d != null && d.grade != AugGrade.Prism && IsKeywordV3(d.tag) && !ForbiddenSkip.Contains(d.id);
}

public partial class AugmentManager
{
    bool R(string id) => V3 && loaded && Active && L(id) > 0;

    // ---- 피해 · 공속 ----
    // 무기 직접 적중에 곱해요 (BeforeHitV3). 효과 피해는 이걸 받은 적중 피해를 바탕으로 해요
    public static SideWeapon CurrentHitSrc;   // Enemy.OnHit 이 BeforeHit 전에 채워요 (일격 필살: 무기마다)
    double RuleDmgMul(Enemy e)
    {
        double m = 1;
        if(R("glasscannon")) m *= AugmentDefs.GlassMul[1];
        if(R("barrage")) m *= AugmentDefs.BarrageDmg[1];
        if(R("extraarms")) m *= AugmentDefs.ExtraArmsDmg[1];
        if(R("berserker")) {
            float max = Mathf.Max(2f, MaxShieldNow);
            m *= 1 + AugmentDefs.BerserkMax[1] * Mathf.Clamp01((max - Shield) / (max - 1f));
        }
        if(LastStarActive) m *= AugmentDefs.LastStarMul[1];
        if(R("onestrike") && e != null) {
            e.AugOneLast ??= new Dictionary<int, float>();
            int key = (int)CurrentHitSrc;
            if(!e.AugOneLast.TryGetValue(key, out float last)) m *= AugmentDefs.OneFirst[1];
            else if(Time.time - last < AugmentDefs.OneWindow[1]) m *= AugmentDefs.OneRepeat[1];
            e.AugOneLast[key] = Time.time;
        }
        return m;
    }
    // 잡식: 가진 키워드 종류 1개마다 피해 + (피해 주머니)
    float OmnivoreDmg()
    {
        if(!R("omnivore")) return 0f;
        int n = 0;
        foreach(var t in AugmentDefs.MainTags) if(TagCount(t) > 0) n++;
        return n * AugmentDefs.OmniPer[1];
    }
    public float RuleASMul => R("barrage") ? 1f + AugmentDefs.BarrageAS[1] : 1f;   // 난사: 증강 공속 상한과 따로

    // ---- 시너지 (한 우물 · 잡식) ----
    // 한 우물: 고를 때의 가장 많은 키워드 (저장: 스택 onewell_tag = 번호 + 1)
    AugTag? OneWellTag => R("onewell") && Stack("onewell_tag") > 0 ? (AugTag)(int)(Stack("onewell_tag") - 1) : (AugTag?)null;
    // KwOn 이 불러요: 잡식 = 시너지 꺼짐 · 한 우물 = 그 키워드 1개 일찍
    int RuleKwCount(AugTag tag, int count)
    {
        if(R("omnivore")) return -999;
        var w = OneWellTag;
        return w.HasValue && w.Value == tag ? count + 1 : count;
    }
    // 고르기에 나와도 되는지 (규칙 · 가진 규칙의 금지 카드 · 한 우물)
    bool RuleOfferOk(AugmentDef d)
    {
        if(!V3) return true;
        foreach(var r in AugmentDefs.ShieldRules) if(L(r) > 0 && AugmentDefs.BannedBy(r, d.id)) return false;
        foreach(var r in new[] { "twinstar", "forbidden" }) if(L(r) > 0 && AugmentDefs.BannedBy(r, d.id)) return false;
        var w = OneWellTag;
        if(w.HasValue && d.tag != AugTag.Treasure && d.tag != AugTag.Weapon && !d.Has(w.Value)) return false;
        return true;
    }
    // 금지된 지식: 키워드 카드 최대 레벨 +1
    //  (Level() 이 불러서 L() 을 쓰면 끝없이 돌아요 → 저장된 레벨을 바로 봐요)
    public int MaxLv(AugmentDef d) => d == null ? 0 : d.maxLevel + (V3 && levels.TryGetValue("forbidden", out int fv) && fv > 0 && AugmentDefs.ForbiddenOk(d) ? 1 : 0);
    // 쌍둥이 별 · 금지된 지식: 리롤 불가
    public bool RerollBlocked => R("twinstar") || R("forbidden");
    // 쌍둥이 별: 카드 3장 → 2장
    int ChoiceCountV3(int n) => R("twinstar") ? Mathf.Min(n, AugmentDefs.TwinCards.Int(1)) : n;
    // 쌍둥이 별: 고른 키워드 증강 레벨 +2 (★ 최대까지) — Apply 가 한 번 더 올려요
    int TwinExtra(AugmentDef d) => R("twinstar") && d != null && AugmentDefs.IsKeywordV3Public(d.tag) ? AugmentDefs.TwinPlus.Int(1) - 1 : 0;

    // ---- 스테이지 (혼돈 · 정예 · 저울 · 보스 러시 · 시간 압축) ----
    public float RuleCountMul => (R("chaos") ? AugmentDefs.ChaosCount[1] : 1f) * (R("elite") ? AugmentDefs.EliteCount[1] : 1f);
    public float RuleSpawnIntervalMul => R("elite") ? AugmentDefs.EliteInterval[1] : 1f;
    public double RuleHpMul(bool boss)
    {
        double m = 1;
        if(!boss && R("elite")) m *= AugmentDefs.EliteHp[1];
        if(R("scales")) m *= boss ? AugmentDefs.ScalesBoss[1] : AugmentDefs.ScalesNormal[1];
        if(boss && R("bossrush")) m *= AugmentDefs.RushHp[1];
        return m;
    }
    public double RuleRewardMul => R("elite") ? AugmentDefs.EliteReward[1] : 1;   // 1마리 골드 · 경험치
    public int RuleBossEvery => R("bossrush") ? Mathf.Max(1, AugmentDefs.RushEvery.Int(1)) : 10;
    public static bool PickCompressed => Instance != null && Instance.R("timecompress");
    float RuleGoldBonus => R("chaos") ? AugmentDefs.ChaosGold[1] : 0f;
    float RuleEnemySpeedMul => R("timecompress") ? AugmentDefs.CompressSpeed[1] : 1f;
    // 보스 러시: 보스 처치마다 이번 원정 환생 보상 + (최대 +40%)
    public float RushRebirthBonus => R("bossrush") ? Mathf.Min(AugmentDefs.RushMax[1], Stack("rush") * AugmentDefs.RushPer[1]) : 0f;

    // ---- 실드 (유리 대포 · 광전사 · 마지막 별 · 모래시계) ----
    public int RuleShieldFix => R("glasscannon") ? 1 : R("laststar") ? AugmentDefs.LastStarFix.Int(1) : 0;
    public bool RuleFall => R("glasscannon") || R("laststar");
    public bool ShieldRestoreOff => R("glasscannon") || R("berserker");   // 실드 회복 꺼짐 (재생 · 되감기 …)
    bool ShieldBlockOff => R("glasscannon") || R("berserker");            // 막기 꺼짐 (아이기스 · 수호 4 · 헤카테)
    bool BarrierOff => R("glasscannon") || R("berserker") || R("hourglass");
    public bool ShieldNeverLost => R("hourglass");

    // 마지막 별: 실드가 0 이 되면 10초간 무적 · 피해 ×2.5 (닿은 적은 처음 자리로) · 그 안에 스테이지를 넘기면 실드 1칸으로 계속, 못 넘기면 추락
    float lastStarUntil = -1f; bool lastStarUsedThisStage;
    public bool LastStarActive => lastStarUntil > 0f && Time.time < lastStarUntil;
    public bool LastStarStart()
    {
        if(!R("laststar") || lastStarUsedThisStage) return false;
        lastStarUsedThisStage = true;
        lastStarUntil = Time.time + AugmentDefs.LastStarSec[1];
        RemasterFx.Ring(ShipPos, 3f, new Color(1f, 0.9f, 0.5f, 0.9f), 0.5f);
        return true;
    }
    // InfiniteStage.Update: 창이 끝났는데 스테이지를 못 넘겼으면 true (추락)
    public bool LastStarExpired()
    {
        if(lastStarUntil <= 0f || Time.time < lastStarUntil) return false;
        lastStarUntil = -1f;
        return true;
    }
    // 스테이지를 넘기면 창 끝 (실드 1칸으로 계속)
    public bool LastStarCleared()
    {
        if(lastStarUntil <= 0f) return false;
        lastStarUntil = -1f;
        return true;
    }

    // 모래시계: 실드가 깎이지 않음 (닿은 적은 체력을 채워 처음 자리로) · 적이 다 나온 뒤 15초 · 닿을 때마다 -5초 · 넘기면 다시 시작
    float hourDeadline = -1f;
    public void HourglassArm() { if(R("hourglass") && hourDeadline < 0f) hourDeadline = Time.time + AugmentDefs.HourSec[1]; }
    // 보스가 나오면 시간을 새로 (보스 체력이 커서 남은 시간으론 못 깨요)
    public void HourglassBoss() { if(R("hourglass")) hourDeadline = Time.time + AugmentDefs.HourSec[1]; }
    public bool HourglassOver => R("hourglass") && hourDeadline > 0f && Time.time > hourDeadline;
    public float HourglassLeft => R("hourglass") && hourDeadline > 0f ? Mathf.Max(0f, hourDeadline - Time.time) : -1f;

    // 닿은 적을 처음 자리로 (마지막 별 창 · 모래시계). true = 처리했어요 (실드 · 처치 수 그대로)
    public bool TryBounceBack(Enemy e)
    {
        if(!V3 || !loaded || !Active || e == null) return false;
        bool hour = R("hourglass");
        if(!hour && !LastStarActive) return false;
        if(hour) {
            e.CurrentHealth = e.EnemyHealth;   // 체력도 가득 (보스 벽 그대로)
            if(hourDeadline > 0f) hourDeadline -= AugmentDefs.HourTouch[1];
        }
        e.transform.position = e.spawnPos;
        RemasterFx.Burst(ShipPos, 0.6f, new Color(1f, 0.95f, 0.7f, 0.7f));
        return true;
    }

    void ResetRuleStageState() { lastStarUntil = -1f; lastStarUsedThisStage = false; hourDeadline = -1f; }

    // ---- 신의 관문: 규칙 카드 2장 중 1장 ----
    readonly List<string> ruleOffer = new List<string>();
    public bool RuleOfferPending => ruleOffer.Count > 0;
    int RulesOwned { get { int n = 0; foreach(var d in AugmentDefs.All) if(d.tag == AugTag.Rule && L(d.id) > 0) n++; return n; } }
    // 열린 규칙 (6단계 해금 전엔 처음 열림 4장 · aug_rules_all 1 = 16장 모두, 시험용)
    bool RuleUnlocked(AugmentDef d) => devRulesAll || Tuning.Get("aug_rules_all", 0f) > 0f || UnlockedV3(d);   // 6단계 해금
    void BuildRuleOffer()
    {
        ruleOffer.Clear();
        if(!V3 || (!devRulesAll && RulesOwned >= AugmentDefs.RuleMax.Int(1))) return;   // Z(시험)는 한 판 최대 2장을 무시해요 (12-02 사용자 "2장이라 확인 안 돼")
        var cands = new List<AugmentDef>();
        foreach(var d in AugmentDefs.All) {
            if(d.tag != AugTag.Rule || L(d.id) > 0 || !RuleUnlocked(d)) continue;
            // 추가 무장: 세 번째 칸(extraWeapon)은 예전부터 있어요 (12-02 확인) — 낄 무기(안 낀 · 원정에 쓸 수 있는)가 없으면 안 나와요. aug_rule_extraarms 0 = 끔
            if(d.id == "extraarms" && (Tuning.Get("aug_rule_extraarms", 1f) <= 0f || FreeWeaponsForExtra().Count == 0)) continue;
            bool bad = false;
            foreach(var o in AugmentDefs.All) if(o.tag == AugTag.Rule && L(o.id) > 0 && AugmentDefs.RuleExclusiveWith(o.id, d.id)) { bad = true; break; }
            if(!bad) cands.Add(d);
        }
        for(int i = 0; i < 2 && cands.Count > 0; i++) {
            var d = cands[Random.Range(0, cands.Count)];
            ruleOffer.Add(d.id);
            cands.RemoveAll(c => c.id == d.id || AugmentDefs.RuleExclusiveWith(c.id, d.id));   // 함께 불가는 같이 안 나와요
        }
        if(ruleOffer.Count > 0) Debug.Log($"[규칙] 관문 보상: {string.Join(" · ", ruleOffer)}");
    }
    // 창을 띄울 수 있을 때 (증강 고르기와 같은 줄)
    public List<AugmentDef> RuleOfferDefs()
    {
        var list = new List<AugmentDef>();
        foreach(var id in ruleOffer) { var d = AugmentDefs.Get(id); if(d != null) list.Add(d); }
        return list;
    }
    public void AcceptRule(int index)
    {
        if(index < 0 || index >= ruleOffer.Count) return;
        var d = AugmentDefs.Get(ruleOffer[index]);
        ruleOffer.Clear();
        if(d == null) return;
        if(d.id == "onewell") {   // 한 우물: 고를 때 가장 많은 키워드로 고정
            AugTag? top = null; int topN = 0;
            foreach(var t in AugmentDefs.MainTags) if(TagCount(t) > topN) { topN = TagCount(t); top = t; }
            if(top.HasValue) stacks["onewell_tag"] = (int)top.Value + 1;
        }
        Apply(d, true);
        if(InfiniteStage.Instance != null) InfiniteStage.Instance.AddShieldNow(0);   // 실드 고정 규칙이면 지금 실드도 맞춰요
        ui.RefreshHUD();
    }
    // [개발] Z: 잠긴 규칙도 넣어서 2장 (가진 규칙 수 상한은 그대로)
    void DevRuleOffer()
    {
        devRulesAll = true;
        try { BuildRuleOffer(); } finally { devRulesAll = false; }
        if(ruleOffer.Count == 0) Debug.Log("[개발] 규칙: 더 받을 수 있는 규칙이 없어요 (다 가졌거나 함께 불가)");
    }
    bool devRulesAll;
    public void DeclineRule() { ruleOffer.Clear(); Debug.Log("[규칙] 받지 않았어요"); }

    // 창: 지금은 증강 고르기 창을 규칙 모드로 (창 모양은 사용자 고르기 전 임시)
    //  30초 (rule_auto_seconds) 안 고르면 받지 않음 = [받지 않기] 와 같아요 (2026-12-02 사용자: 보류 칸은 일부러 미루는 악용이 돼서 없앰)
    void TryShowRuleOffer()
    {
        if(!RuleOfferPending || pullShowing || ui.Busy) return;
        var defs = RuleOfferDefs();
        if(defs.Count == 0) { ruleOffer.Clear(); return; }
        pullShowing = true;
        PauseForUI();
        ui.ShowRuleOffer(defs,
            idx => { pullShowing = false; ResumeFromUI(); AcceptRule(idx); },
            () => { pullShowing = false; ResumeFromUI(); DeclineRule(); });
    }
}
