using System.Collections.Generic;
using UnityEngine;

// 증강 v3 효과 (3단계 · 2026-12-01 밤~): 쉬운 능력치 카드 + 시너지(치명 · 수호 · 영혼 · 시간) + 고르기(내 키워드 칸 · 축복 9 · 풍요 편의)
//  aug_v3 1 일 때만 여기로 와요 (AugmentEffects.cs 의 각 함수 첫 줄에서 갈라져요). 숫자는 AugmentDefsV3.cs
//  4단계: 적 상태 칸 · 사냥감 · 상태 이상 · 번개 → 남은 키워드 카드 · 시너지(번개 · 냉기 · 단련 · 사냥) / 5단계: 전설 · 규칙 · 풍요 M
public partial class AugmentManager
{
    static bool V3 => AugmentDefs.V3;
    // v3 시너지 (키워드 2 · 4 · 6개). 예전 Synergy() 는 v3 에서 늘 꺼져요
    public bool KwOn(AugTag tag, int tier) => V3 && RuleKwCount(tag, TagCount(tag)) >= tier;   // 규칙: 잡식 = 꺼짐 · 한 우물 = 1개 일찍

    #region v3 상태 (저장 안 하는 짧은 것 · 원정 동안 쌓이는 건 stacks 에)
    float v3HitStreakStart = -99f, v3LastDirectHit = -99f;   // 용광로: 쉬지 않고 맞힌 시작 · 마지막 적중
    int v3HitCount;                                          // 망치질: 직접 적중 수 (모든 무기)
    int v3CritStacks; float v3CritStackLeft;                 // 연속 치명
    float v3SecondHandClock; bool v3SecondHandReady;         // 초침
    int v3StageLosses;                                       // 불굴: 이번 스테이지에 실드가 깎인 수
    int v3RewindUsed;                                        // 되감기: 이번 스테이지에 쓴 수
    readonly List<float> v3RewindAt = new List<float>();     // 되감기: 실드를 돌려줄 시각
    float v3DeathBossClock, v3OnlyBossCheck; bool v3OnlyBoss;   // 죽음의 손길: 보스만 남았을 때

    void ResetV3State()
    {
        v3HitStreakStart = v3LastDirectHit = -99f;
        v3HitCount = 0;
        v3CritStacks = 0; v3CritStackLeft = 0f;
        v3SecondHandClock = 0f; v3SecondHandReady = false;
        v3StageLosses = 0; v3RewindUsed = 0;
        v3RewindAt.Clear();
        v3DeathBossClock = v3OnlyBossCheck = 0f; v3OnlyBoss = false;
        pullFreeRerolls = 0; pullFromHarvest = false; harvestQueued = 0;
        ResetV3bState();   // 4단계: 사냥감 · 번개 · 공속 쌓임 (AugmentStatusV3.cs)
    }

    float MaxShieldNow => InfiniteStage.Instance != null ? InfiniteStage.Instance.MaxShield : 3;
    // 시간 6: 'N초간' 효과 지속 +30%
    float DurMul => KwOn(Kw.Chrono, 6) ? 1f + AugmentDefs.SynTime6Dur[1] : 1f;
    #endregion

    #region v3 능력치
    // ① 피해 주머니 (실드 · 적 수 · 스테이지처럼 그때그때 바뀌는 것)
    float DamagePoolV3()
    {
        float s = 0f;
        int L;
        if((L = this.L("bloodprice")) > 0) s += AugmentDefs.BloodDmg[L];
        int sh = Shield;
        if((L = this.L("polish")) > 0) s += AugmentDefs.PolishPerV3[L] * Mathf.Max(0, sh);
        if((L = this.L("indomitable")) > 0) s += AugmentDefs.IndomPer[L] * Mathf.Min(v3StageLosses, AugmentDefs.IndomMax.Int(L));
        if((L = this.L("mass")) > 0) s += AugmentDefs.MassPerV3[L] * Mathf.Min(30, enemyCount);
        if((L = this.L("lasthunt")) > 0 && InfiniteStage.Instance != null && InfiniteStage.Instance.EnemiesLeft <= AugmentDefs.LastHuntLeft[L]) s += AugmentDefs.LastHunt[L];
        if((L = this.L("blastfurnace")) > 0 && Time.time - v3LastDirectHit <= 1f)
            s += Mathf.Min(AugmentDefs.FurnaceMaxV3[L], Mathf.Floor(Time.time - v3HitStreakStart) * AugmentDefs.FurnacePerV3[L]);
        if(KwOn(Kw.Guard, 6) && !shieldLostThisStage) s += AugmentDefs.SynGuard6[1];
        s += OmnivoreDmg();   // 규칙 잡식
        return s;
    }

    // ① 에 그 적중만 더하는 몫 (맞는 적 · 몇 번째 적중에 따라)
    float HitDamageAddV3(Enemy e, bool countHit)
    {
        float s = 0f;
        int L;
        if((L = this.L("hammering")) > 0 && countHit && v3HitCount % 3 == 0) s += AugmentDefs.Hammering[L];
        if((L = this.L("firstshot")) > 0) {
            float ratio = e.IsBoss || e.EnemyHealth <= 0 ? 1f : (float)System.Math.Max(0, System.Math.Min(1, e.CurrentHealth / e.EnemyHealth));
            s += AugmentDefs.FirstShot[L] * ratio;
        }
        if((L = this.L("fartarget")) > 0) {
            float near = AugmentDefs.FarNear[1], far = Mathf.Max(near + 0.1f, AugmentDefs.FarFar[1]);
            s += AugmentDefs.FarTarget[L] * Mathf.Clamp01((e.distance - near) / (far - near));
        }
        s += HitDamageAddV3b(e);   // 4단계: 달군 쇠 · 장기전 · 단련 2 · 사냥 2
        return s;
    }

    // ② 누적 주머니: 카드마다 상한 · 영혼 4 = 카드 상한 ×1.5 · 영혼 6 = 합 ×1.3 · 합계 최대 +250%
    float AccumPoolV3()
    {
        float capMul = KwOn(Kw.Soul, 4) ? AugmentDefs.SynSoul4[1] : 1f;
        float k = RemasterBalance.EffectiveKills(expKills);
        float s = 0f;
        int L;
        if((L = this.L("soul")) > 0) s += Mathf.Min(AugmentDefs.SoulCap[L] * capMul, AugmentDefs.SoulRate[L] * k);
        if((L = this.L("slaughter")) > 0) s += Mathf.Min(AugmentDefs.SlaughterCap[L] * capMul, AugmentDefs.SlaughterRate[L] * k);
        if((L = this.L("wraith")) > 0) s += Mathf.Min(AugmentDefs.WraithCap[L] * capMul, AugmentDefs.WraithPer[L] * expBossKills);
        if((L = this.L("oath")) > 0) s += Mathf.Min(AugmentDefs.OathCapV3[L] * capMul, Stack("oath"));
        s += SoulHunterAccum(capMul);   // 4단계: 영혼 사냥꾼
        s += HecateAccum();             // 5단계: 헤카테의 계약 (영혼 10개마다 +1%)
        if(KwOn(Kw.Soul, 2)) s += Mathf.Min(AugmentDefs.SynSoul2Cap[1], (expKills / 100) * AugmentDefs.SynSoul2Per[1]);
        if(KwOn(Kw.Soul, 6)) s *= AugmentDefs.SynSoul6[1];
        return Mathf.Min(s, AugmentDefs.AccTotalCap[1]);
    }

    // ③ 받는 피해 (맞는 적 쪽) — 4단계 카드(감전 · 한기 · 얼음 깨기 · 사냥감 표시 …)가 여기 들어와요
    float TakenV3(Enemy e) => TakenV3b(e);

    // ⑤ 공격속도 주머니 (최대 +aug_as_cap)
    float AttackSpeedV3()
    {
        float s = 0f;
        int L;
        if((L = this.L("quickhand")) > 0) s += AugmentDefs.QuickHand[L];
        if((L = this.L("haste")) > 0) {
            float every = Mathf.Max(1f, AugmentDefs.HasteEvery[L]);
            if(hasteClock % every < AugmentDefs.HasteSecV3[L] * DurMul) s += AugmentDefs.HasteAS[L];
        }
        if((L = this.L("soulhaste")) > 0) s += Mathf.Min(AugmentDefs.SoulHasteMax[L], (expKills / 100) * AugmentDefs.SoulHastePer[L]);
        if(KwOn(Kw.Chrono, 2)) s += AugmentDefs.SynTime2[1];
        if(KwOn(Kw.Chrono, 6)) s += AugmentDefs.SynTime6[1];
        s += AttackSpeedV3b();   // 4단계: 전광석화 · 풀무질 · 단련 6
        return Mathf.Min(Tuning.Get("aug_as_cap", 1.5f), s);
    }

    // 치명타 확률 + (%p)
    float CritChanceV3(bool boss, Enemy e = null)
    {
        float b = CritChanceV3b(e);   // 4단계: 그 적에 따라 (날카로운 눈 · 약점 노출 · 얼음 송곳 · 냉기 6 …)
        int L;
        if((L = this.L("aim")) > 0) b += AugmentDefs.AimCC[L];
        if((L = this.L("vital")) > 0) b += AugmentDefs.VitalCC[L];
        if((L = this.L("critchain")) > 0) b += AugmentDefs.StreakCC[L];
        if((L = this.L("overcrit")) > 0) b += AugmentDefs.OverCC[L];
        if((L = this.L("trophy")) > 0) b += AugmentDefs.TrophyCC[L];
        if((L = this.L("crisis")) > 0) b += AugmentDefs.CrisisCC[L] * Mathf.Max(0f, MaxShieldNow - Shield);
        if(KwOn(Kw.Crit, 2)) b += AugmentDefs.SynCrit2[1];
        if(KwOn(Kw.Crit, 6)) b += AugmentDefs.SynCrit6CC[1];
        return b;
    }

    // 치명타 피해 + (배율에 더해요) · 100% 넘은 확률 1%p 마다 +crit_over_rate% (초과 치명이면 그만큼 더)
    float CritDamageV3(bool boss, Enemy e = null)
    {
        float b = CritDamageV3b(e);   // 4단계: 약점 노출
        int L;
        if((L = this.L("vital")) > 0) b += AugmentDefs.VitalCD[L];
        if((L = this.L("critchain")) > 0) b += AugmentDefs.CritChainPer[L] * Mathf.Min(v3CritStacks, AugmentDefs.CritChainMax.Int(L));
        if((L = this.L("trophy")) > 0) b += Mathf.Min(AugmentDefs.TrophyMax[L], AugmentDefs.TrophyPer[L] * expBossKills);
        if(KwOn(Kw.Crit, 4)) b += AugmentDefs.SynCrit4[1];
        if(KwOn(Kw.Crit, 6)) b += AugmentDefs.SynCrit6CD[1];
        float over = Player.instance.RawCriticalChance + CritChanceV3(boss, e) - 100f;
        if(over > 0f) b += over / 100f * (Tuning.Get("crit_over_rate", 1f) + ((L = this.L("overcrit")) > 0 ? AugmentDefs.OverRate[L] : 0f));
        return b;
    }

    int ShieldBonusV3()
    {
        int b = 0, L;
        if((L = this.L("spareshield")) > 0) b += AugmentDefs.SpareShieldV3.Int(L);
        if((L = this.L("armor")) > 0) b += AugmentDefs.ArmorShield.Int(L);
        if(this.L("bloodprice") > 0) b -= 1;
        if(KwOn(Kw.Guard, 2)) b += 1;
        return b;
    }

    // 보스가 우주선에 닿을 때 잃는 실드 (강철 장갑 = 1, 보통 2)
    public int BossContactLoss => V3 && loaded && Active && L("armor") > 0 ? 1 : 2;

    float MoveFactorV3(Enemy e)
    {
        float f = 1f;
        int L;
        if((L = this.L("chains")) > 0) f *= 1f - AugmentDefs.SlowWorld[L];
        if(KwOn(Kw.Chrono, 4)) f *= 1f - AugmentDefs.SynTime4[1];
        if(e.SlowLeft > 0) f *= 1f - e.SlowAmount;   // 무기 · 합체가 거는 둔화는 그대로
        f *= 1f - AugSlowCapped(e);   // 4단계: 증강 둔화 (더해요 · 일반 50% · 보스 40% 까지)
        return f;
    }

    float EnemySpeedV3()
    {
        int L = this.L("slaughter");
        float rule = RuleEnemySpeedMul;   // 시간 압축 +25%
        if(L <= 0) return rule;
        return rule * (1f + Mathf.Min(AugmentDefs.SlaughterSpeedCap[L], (expKills / 1000) * 0.01f));
    }

    // 골드 보너스 (금맥 · 현상금 · 5단계 혼돈의 행성) — 합계 최대 +100%. 처치 · 클리어 골드에만 (InfiniteStage)
    public static float AugGoldMul(bool boss)
    {
        var m = Instance;
        if(m == null || !V3 || !m.loaded || !m.Active) return 1f;
        float b = 0f;
        int L;
        if((L = m.L("goldvein")) > 0) b += AugmentDefs.GoldVein[L];
        if(boss && (L = m.L("bounty")) > 0) b += AugmentDefs.BountyMul[L] - 1f;
        b += m.RuleGoldBonus;   // 혼돈의 행성
        return 1f + Mathf.Min(AugmentDefs.GoldBonusCap[1], b);
    }
    #endregion

    #region v3 적중 · 처치 · 실드 · 스테이지
    // 적중 전: 치명 다시 굴리기 · 연속 치명 · 초침 · 피해 주머니 (AugmentEffects.BeforeHit 에서 와요)
    double BeforeHitV3(Enemy e, ref bool crit, ref float critDamage)
    {
        bool boss = e.IsBoss;
        bool direct = effectDepth == 0 && splitGen == 0 && !IsPoisonHit;
        if(direct) {
            // 용광로 · 망치질: 직접 적중을 세요
            if(Time.time - v3LastDirectHit > 1f) v3HitStreakStart = Time.time;
            v3LastDirectHit = Time.time;
            v3HitCount++;
            bool forced = false;
            bool apollo = ApolloActive(e);   // 아폴론: 확정 치명 창
            if(apollo) crit = true;
            if(!crit && v3SecondHandReady && L("secondhand") > 0) { crit = true; forced = true; v3SecondHandReady = false; v3SecondHandClock = 0f; }
            if(!crit) {
                float baseC = Player.instance.FinalCriticalChance;
                float bonus = CritChanceV3(boss, e);
                if(bonus > 0 && baseC < 100f && Random.value < bonus / (100f - baseC)) crit = true;
            }
            e.AugSeen = true;   // 날카로운 눈: 이 적의 첫 적중이 지났어요
            if(crit) {
                critDamage += CritDamageV3(boss, e);
                if(forced) critDamage += AugmentDefs.SecondHandCD[L("secondhand")];
                if(apollo) critDamage += AugmentDefs.ApolloCD[1]; else ApolloMark(e);
                int sl = L("critchain");
                if(sl > 0) {
                    v3CritStacks = Mathf.Min(v3CritStacks + 1, AugmentDefs.CritChainMax.Int(sl));
                    v3CritStackLeft = AugmentDefs.StreakSec[sl] * DurMul;
                }
            }
        }
        double mul = 1;
        // 무기가 직접 준 피해(무기 독 지대 포함)만 피해 · 누적 주머니를 받아요. 받는 피해는 Enemy.OnHit 에서 TakenMul 로 한 번
        if(effectDepth == 0 && splitGen == 0 && CurrentHitKind != HitKind.Poison) {
            RefreshPools();
            mul *= (1.0 + poolDmg + HitDamageAddV3(e, direct)) * (1.0 + poolAcc);
            if(direct) mul *= RuleDmgMul(e);   // 규칙 ×N (유리 대포 · 난사 · 광전사 · 마지막 별 · 일격 필살 · 추가 무장)
        }
        return mul;
    }

    void OnEnemyKilledV3(Enemy enemy)
    {
        bool isBoss = enemy.IsBoss;
        expKills += 1;
        if(isBoss) { expBossKills++; if(R("bossrush")) AddStack("rush", 1); }   // 보스 러시: 환생 보상 +
        OnEnemyKilledV3b(enemy, effectDepth > 0);   // 4단계: 사냥감 · 영혼 사냥꾼 · 영혼 방전 · 시간의 틈 · 단련 6 · 사냥 6
        int L;
        // 죽음의 손길: 처치 N 마리마다 일반 적 1마리 즉사
        if((L = this.L("deathmark")) > 0) {
            AddStack("dm3", 1);
            if(Stack("dm3") >= AugmentDefs.DeathmarkEveryV3.Int(L)) { stacks["dm3"] = 0; DeathMarkV3(); }
        }
    }

    void DeathMarkV3()
    {
        Enemy target = null;
        foreach(var t in AllEnemies()) if(!t.IsBoss && t.IsInRange) { target = t; break; }
        if(target == null) return;
        RemasterFx.Burst(target.transform.position, 1f, Color.white);
        int prev = effectDepth;
        effectDepth = 99;
        try { target.ForceKill(); } finally { effectDepth = prev; }
    }

    void OnShieldLostV3(int loss)
    {
        shieldLostThisStage = true;
        v3StageLosses++;
        int L;
        if((L = this.L("rewind")) > 0 && v3RewindUsed < AugmentDefs.RewindUses.Int(L)) {
            v3RewindUsed++;
            v3RewindAt.Add(Time.time + AugmentDefs.RewindDelay[L]);
        }
    }

    void OnStageStartV3()
    {
        ResetRuleStageState();   // 마지막 별 창 · 모래시계 시간
        v3StageLosses = 0;
        v3RewindUsed = 0;
        if(KwOn(Kw.Guard, 4)) aegisLeft += 1;   // 수호 4: 스테이지마다 피격 1번 방어
    }

    void TickV3(float dt)
    {
        TickV3b(dt);   // 4단계: 사냥감 · 번개 예산 · 공속 쌓임
        int L;
        if(v3CritStackLeft > 0f) { v3CritStackLeft -= dt; if(v3CritStackLeft <= 0f) v3CritStacks = 0; }
        if((L = this.L("secondhand")) > 0 && !v3SecondHandReady) {
            v3SecondHandClock += dt;
            if(v3SecondHandClock >= AugmentDefs.SecondHandEvery[L]) v3SecondHandReady = true;
        }
        // 되감기
        for(int i = v3RewindAt.Count - 1; i >= 0; i--) {
            if(Time.time < v3RewindAt[i]) continue;
            v3RewindAt.RemoveAt(i);
            if(InfiniteStage.Instance != null) InfiniteStage.Instance.AddShieldNow(1);
            ui.RefreshHUD();
        }
        // 죽음의 손길: 보스만 남으면 N초마다 보스 최대 체력의 3%
        if((L = this.L("deathmark")) > 0) {
            v3OnlyBossCheck -= dt;
            if(v3OnlyBossCheck <= 0f) {
                v3OnlyBossCheck = 0.5f;
                bool anyNormal = false, anyBoss = false;
                foreach(var t in AllEnemies()) { if(t.IsBoss) anyBoss = true; else if(t.IsInRange) anyNormal = true; }
                v3OnlyBoss = anyBoss && !anyNormal;
            }
            if(v3OnlyBoss) {
                v3DeathBossClock += dt;
                if(v3DeathBossClock >= AugmentDefs.DeathmarkBossSec[L]) {
                    v3DeathBossClock = 0f;
                    foreach(var t in AllEnemies()) {
                        if(!t.IsBoss) continue;
                        RemasterFx.Burst(t.transform.position, 1.5f, Color.white);
                        DamageMaxHp(t, AugmentDefs.DeathmarkBossPct[L]);
                        break;
                    }
                }
            } else v3DeathBossClock = 0f;
        }
    }
    #endregion

    #region v3 고르기 (내 키워드 칸 · 축복 · 풍요 편의)
    int pullFreeRerolls;       // 이번 고르기 창의 공짜 리롤 (넓은 시야 · 신의 하사품)
    bool pullFromHarvest;      // 풍년으로 더 받은 고르기 (여기선 풍년이 다시 안 터져요)
    int harvestQueued;
    readonly List<AugTag?> shownKw = new List<AugTag?>();   // 카드 자리마다 키워드 칸이면 그 키워드 (리롤도 같은 칸으로)

    // 고르기 창을 띄울 때 (원정 · v3): 몇 번째 고르기 · 공짜 리롤 · 하사품
    int v3PullMinGrade = -1;
    void BeginPullV3()
    {
        pullFreeRerolls = RerollFreePerPick + (L("widesight") > 0 ? 1 : 0);   // 창마다 공짜 1 (사용자 12-02) + 넓은 시야 1
        v3PullMinGrade = -1;
        if(Stack("gift") > 0f) { stacks["gift"] = 0f; v3PullMinGrade = (int)AugGrade.Gold; pullFreeRerolls++; }
        pullFromHarvest = harvestQueued > 0;
        if(pullFromHarvest) harvestQueued--;
        AddStack("pulls", 1);
    }

    // '내 키워드 칸' 기본으로 줄지 (2026-12-02 사용자: 없애고 인도하는 별에만 — 시뮬레이션 tools/reroll_mode_sim.js: 칸 없음 + 카드마다 공짜 리롤 1 ≈ 칸 있음 + 리롤 없음)
    public static bool MyKwSlotOn => Tuning.Get("aug_my_kw_slot", 0f) > 0f;

    // 자동으로 받을 때 가장 좋은 카드 (2026-12-02 사용자 "자동 고르기 중에서 제일 좋은 걸 선택하는 기능" — 예전엔 첫 카드)
    //  합체 카드 > 행성 추가 무기 > 시너지가 켜지는 카드 > 가장 많이 가진 키워드를 늘리는 새 카드 > 등급 > 새 카드 > 레벨업
    public int BestChoice(List<AugmentDef> defs)
    {
        if(defs == null || defs.Count == 0) return 0;
        AugTag? top = null; int topN = 0;
        foreach(var t in AugmentDefs.MainTags) if(TagCount(t) > topN) { topN = TagCount(t); top = t; }
        int best = 0; float bs = float.MinValue;
        for(int i = 0; i < defs.Count; i++) {
            var d = defs[i];
            if(d == null) continue;
            bool isNew = Level(d.id) == 0;
            float s = (int)d.grade * 100f + (isNew ? 40f : 20f);
            if(d.fusionCard) s += 2000f;
            if(d.grantWeapon != SideWeapon.None) s += 1500f;
            if(isNew) {
                foreach(var t in d.tag2.HasValue && d.tag2.Value != d.tag ? new[] { d.tag, d.tag2.Value } : new[] { d.tag }) {
                    if(!AugmentDefs.IsMain(t)) continue;
                    if(System.Array.IndexOf(AugmentDefs.SetTiers, TagCount(t) + 1) >= 0 && AugmentDefs.SynergyReady(t)) s += 1000f;
                    if(top.HasValue && top.Value == t) s += 300f; else if(TagCount(t) > 0) s += 80f;
                }
            }
            if(s > bs) { bs = s; best = i; }
        }
        return best;
    }

    // 가진 키워드 중 고르기: 가장 많은 것 aug_kw_p1 · 둘째 aug_kw_p2 · 나머지 (셋째부터 똑같이 나눠요)
    //  2026-12-02 사용자 "고르게 40 · 30 · 30" (예전 50 · 35 · 15). 키워드가 둘뿐이면 40 : 30 비율로 (57 : 43)
    AugTag? MyKeyword()
    {
        var owned = new List<AugTag>();
        foreach(var t in AugmentDefs.MainTags) if(TagCount(t) > 0) owned.Add(t);
        if(owned.Count == 0) return null;
        owned.Sort((a, b) => TagCount(b).CompareTo(TagCount(a)));
        if(owned.Count == 1) return owned[0];
        float p1 = Mathf.Max(0f, Tuning.Get("aug_kw_p1", 0.40f)), p2 = Mathf.Max(0f, Tuning.Get("aug_kw_p2", 0.30f));
        float rest = owned.Count >= 3 ? Mathf.Max(0f, 1f - p1 - p2) : 0f;
        float r = Random.value * Mathf.Max(0.0001f, p1 + p2 + rest);
        if(r < p1) return owned[0];
        if(r < p1 + p2) return owned[1];
        return owned[Random.Range(2, owned.Count)];
    }

    // 3장 (v3 원정). 3번째 고르기부터 1장은 내 키워드 칸 (인도하는 별 = 2장) · 공명 = 방금 고른 키워드 1장 더
    List<AugmentDef> RollChoicesV3(List<string> exclude)
    {
        var list = new List<AugmentDef>();
        shownKw.Clear();
        rollExcludes.Clear();
        if(exclude != null) foreach(var id in exclude) rollExcludes.Add(id);
        int n = ChoiceCountV3(Mathf.Clamp(Tuning.GetInt("aug_choices", 3), 1, 3));   // 쌍둥이 별: 2장
        // 자리 종류 정하기
        var kinds = new List<AugTag?>();
        if(Stack("pulls") >= 3f) {
            int mine = (MyKwSlotOn ? 1 : 0) + (L("guidestar") > 0 ? 1 : 0);   // 2026-12-02: 기본 칸은 없애고 인도하는 별이 그 칸을 줘요 (aug_my_kw_slot 1 = 예전처럼 기본 1칸)
            for(int i = 0; i < mine && kinds.Count < n; i++) { var k = MyKeyword(); if(k.HasValue) kinds.Add(k); }
        }
        int reso = (int)Stack("reso");
        if(reso > 0) { stacks["reso"] = 0f; if(kinds.Count < n) kinds.Add((AugTag)(reso - 1)); }
        while(kinds.Count < n) kinds.Add(null);
        for(int i = kinds.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (kinds[i], kinds[j]) = (kinds[j], kinds[i]); }

        int pityBefore = pity;
        bool goldOrBetter = false;
        for(int i = 0; i < n; i++) {
            pity = pityBefore;
            var d = RollV3(out AugGrade g, v3PullMinGrade, kinds[i]);
            if(d == null) continue;
            list.Add(d);
            shownKw.Add(kinds[i]);
            rollExcludes.Add(d.id);
            if(g >= AugGrade.Gold) goldOrBetter = true;
        }
        pity = list.Count == 0 ? pityBefore : goldOrBetter ? 0 : pityBefore + 1;
        rollExcludes.Clear();
        if(list.Count == 0 && exclude != null && exclude.Count > 0) return RollChoicesV3(null);
        return list;
    }

    // 등급 굴리기 (행운 트리 · 길조 · 천장) → 그 등급에서 카드. kw 가 있으면 그 키워드 칸 (안 가진 카드 먼저)
    AugmentDef RollV3(out AugGrade grade, int minGrade, AugTag? kw)
    {
        float luck = tree[0];
        float omen = L("omen") > 0 ? AugmentDefs.OmenMul[L("omen")] : 1f;
        float prism = (0.03f + luck * 0.004f) * omen;
        float gold = (0.22f + luck * 0.02f) * omen;
        float r = Random.value;
        grade = r < prism ? AugGrade.Prism : r < prism + gold ? AugGrade.Gold : AugGrade.Silver;
        if(minGrade < 0) {
            if(grade == AugGrade.Silver && pity >= PityLimit - 2 * T(9)) grade = AugGrade.Gold;
            pity = grade == AugGrade.Silver ? pity + 1 : 0;
        } else if((int)grade < minGrade) grade = (AugGrade)minGrade;

        AugmentDef def = null;
        if(kw.HasValue) {
            // 보조 무기가 있으면 이 칸의 15% 는 그 무기 전용 증강
            if(HasSideWeaponEquipped() && Random.value < Tuning.Get("aug_kw_weapon_share", 0.15f))
                def = PickV3(c => c.tag == AugTag.Weapon, grade, minGrade) ?? null;
            if(def == null) def = PickKeywordV3(kw.Value, grade, minGrade);
        }
        if(def == null) {
            float share = Tuning.Get("aug_bounty_share", TreasureShare) * (BlessingOnV3 && blessing == (int)AugTag.Treasure ? 2f : 1f);   // 풍요 축복 = 15% → 30%
            bool bounty = Random.value < share;
            def = PickV3(c => (c.tag == AugTag.Treasure) == bounty, grade, minGrade) ?? PickV3(c => (c.tag == AugTag.Treasure) != bounty, grade, minGrade);
        }
        if(def != null) grade = def.grade;
        return def;
    }

    bool HasSideWeaponEquipped()
    {
        foreach(var w in OwnedWeapons()) if(IsEquipped(w)) return true;
        return false;
    }

    // v3 고르기에 나와도 되는 카드 (원정)
    bool OfferableV3(AugmentDef d)
    {
        if(d.planetOnly || d.tag == AugTag.Rule || d.tag == AugTag.Plague) return false;
        if(Level(d.id) >= MaxLv(d)) return false;
        if(rollExcludes.Contains(d.id)) return false;
        if(!RuleOfferOk(d)) return false;   // 규칙: 그 판에 안 나오는 카드 · 한 우물
        if(!AugmentDefs.Ready(d)) return false;
        if(!UnlockedV3(d)) return false;   // 6단계: 인정 환생 · 관문 · 행성 · 도감으로 열려요
        if(d.requiredWeapon != SideWeapon.None && !d.fusionCard && !IsEquipped(d.requiredWeapon)) return false;
        if(!WeaponAugAllowed(d)) return false;
        return true;
    }

    // 조건에 맞는 카드 중 하나 (그 등급 먼저 → 없으면 아무 등급, 최소 등급 아래는 빼요). 축복 키워드 = 2배
    AugmentDef PickV3(System.Predicate<AugmentDef> ok, AugGrade grade, int minGrade)
    {
        var d = PickV3Grade(ok, grade);
        if(d != null) return d;
        return PickV3Grade(c => ok(c) && (int)c.grade >= Mathf.Max(0, minGrade), null);
    }

    AugmentDef PickV3Grade(System.Predicate<AugmentDef> ok, AugGrade? grade)
    {
        var cands = new List<AugmentDef>();
        var weights = new List<float>();
        float total = 0f;
        foreach(var d in AugmentDefs.All) {
            if(!OfferableV3(d) || !ok(d)) continue;
            if(grade.HasValue && d.grade != grade.Value) continue;
            float w = 1f;
            if(BlessingOnV3 && blessing != (int)AugTag.Treasure && d.Has((AugTag)blessing)) w = 2f;   // 축복: 두 번째 키워드만 맞아도 2배
            cands.Add(d); weights.Add(w); total += w;
        }
        if(cands.Count == 0) return null;
        float x = Random.value * total;
        for(int i = 0; i < cands.Count; i++) { x -= weights[i]; if(x <= 0f) return cands[i]; }
        return cands[cands.Count - 1];
    }

    // 키워드 칸: 그 등급의 안 가진 카드 → 그 등급 레벨업 → 다른 등급의 안 가진 카드 → 아무 카드
    AugmentDef PickKeywordV3(AugTag kw, AugGrade grade, int minGrade)
    {
        System.Predicate<AugmentDef> isKw = c => c.Has(kw) && c.tag != AugTag.Treasure;
        return PickV3Grade(c => isKw(c) && Level(c.id) == 0, grade)
            ?? PickV3Grade(c => isKw(c), grade)
            ?? PickV3Grade(c => isKw(c) && Level(c.id) == 0 && (int)c.grade >= Mathf.Max(0, minGrade), null)
            ?? PickV3Grade(c => isKw(c) && (int)c.grade >= Mathf.Max(0, minGrade), null);
    }

    // 카드를 받은 뒤 (v3 원정): 풍년 · 공명
    void AfterAcceptV3(AugmentDef def)
    {
        int hv = L("harvest");
        if(hv > 0 && def.id != "harvest" && !pullFromHarvest && Random.value < AugmentDefs.HarvestChance(hv)) {
            pendingPulls++;
            harvestQueued++;
        }
        if(L("resonance") > 0 && AugmentDefs.IsMain(def.tag)) stacks["reso"] = (int)def.tag + 1;
    }

    // 신의 관문을 이기면: 신의 하사품 = 다음 고르기 3장 모두 금 이상 + 리롤 1번 무료
    void OnGateClearedV3()
    {
        if(L("godsgift") > 0) stacks["gift"] = 1f;
    }

    // (저장: 지금 판에 없는 증강은 불러올 때 버려요 — AugmentManager.LoadExpeditionFields, 2026-12-02 사용자)
    #endregion
}
