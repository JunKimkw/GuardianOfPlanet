using System.Collections.Generic;
using UnityEngine;

// 추천 장착 — 계산 (2026-12-02 사용자 "P5P6 1번 추천 장착" → 버튼 A (프리셋 줄) · 카드 [전투용] [보스용] 탭 "이대로 넣어 줘")
//  화면은 EquipRecommendUI.cs · 미리보기 tools/ui_preview/equip_rec_preview.js (previews/used/equip_rec_abc_A선택.png · equip_rec_tabs.png)
//  가방(EquipManager.All_Equips)에서 부위마다 하나씩 골라 5칸 조합 점수가 가장 높은 것을 찾아요 (세트 효과 포함)
//  - 전투용 점수 = 전투력 (Player.ComputePower 와 같은 식: 무기 1발 × 장비 공격력% × 공속 × 치명) — 그 식을 바꾸면 여기(Eval)도 같이
//  - 보스용 점수 = 다음 신의 관문 보스에게 1초에 들어가는 피해
//      무기마다 1발 (치명일 때 × (2 + 치명 피해) · 아닐 때 따로) × 보스 피해 % → 보스 방어력 (Armor.ForStage(관문, 보스) × (1 − 무기 관통 − 장비 관통)) 을 깎고 (Enemy.OnHit 순서)
//  - 같은 점수면 다른 쪽 점수가 큰 것 (전투용 ↔ 보스용), 그래도 같으면 지금 낀 것을 그대로 (괜히 안 바꿔요)
//  - 찾는 법: 부위마다 후보를 줄이고 (그 칸만 바꿨을 때 점수 위 eq_rec_top(6)개 + 세트마다 가장 센 것 + 지금 낀 것)
//    여러 출발점(지금 · 칸마다 최고 · 세트 하나 · 세트 두 개)에서 한 칸 · 두 칸 바꾸기로 더 안 오를 때까지 → 가장 높은 것
//    (장비 능력치 · 세트 효과는 미리 숫자 배열로 만들어 두고 셈 — 가방 100칸이어도 누를 때 멈추지 않게)
//  - 빼기만 하는 추천은 없어요 (부위에 장비가 하나도 없으면 빈칸 그대로)
public static class EquipRecommend
{
    // 화면 줄 순서 = 장착 칸 줄 순서 (EquipManager.setEquipSet 번호: 반지 0 · 목걸이 1 · 유물 2 · 장신구 3 · 고서 4)
    public static readonly Equips.Type[] Parts = { Equips.Type.Ring, Equips.Type.Necklace, Equips.Type.Relics, Equips.Type.Accessory, Equips.Type.Book };
    public static string PartName(Equips.Type t) => t switch { Equips.Type.Ring => "반지", Equips.Type.Necklace => "목걸이", Equips.Type.Book => "고서", Equips.Type.Accessory => "별의 핵", _ => "유물" };

    public class Result
    {
        public readonly EquipFrame[] now = new EquipFrame[5], rec = new EquipFrame[5];
        public double powerNow, powerRec;   // 전투용 점수 (전투력과 같은 단위, power_scale 은 빼고)
        public double bossNow, bossRec;     // 보스용 점수
        public bool Changed { get { for(int i = 0; i < 5; i++) if(now[i] != rec[i]) return true; return false; } }
    }

    struct St { public double flat, pct, asp, cc, cd, boss, pen; }
    struct W { public bool main; public double add, rest; public float pen; }
    class Ctx
    {
        public double atkBase, statMul = 1, star = 1, asBase, ccBase, cdBase, bossBase, penBase, armor;
        public float asCap = 0.75f;
        public W[] w = new W[0];
        // 후보: 부위 i 의 k 번째 장비 · 능력치 · 세트 번호 (0 = 세트 없음)
        public EquipFrame[][] f = new EquipFrame[5][];
        public St[][] st = new St[5][];
        public int[][] set = new int[5][];
        // 세트 번호별 주제 · n 개 효과 (n 0~5)
        public EquipSets.Theme[] theme;
        public float[][] val;
    }

    static Ctx MakeCtx()
    {
        var c = new Ctx();
        var p = Player.instance; var sm = StatsManager.instance; var wm = WeaponManager.instance;
        if(p == null) return c;
        double Stat(StatsData.TypeofStat t) => sm != null ? sm.getStatAmount(t) : 0.0;
        c.atkBase = p.Attack_Damage;
        c.statMul = 1.0 + Stat(StatsData.TypeofStat.Damage);
        c.star = AugmentManager.Instance != null ? AugmentManager.Instance.StarPowerMultiplier : 1.0;
        c.asBase = p.Attack_Speed + Stat(StatsData.TypeofStat.Attack_Speed);
        c.ccBase = p.CriticalChance + Stat(StatsData.TypeofStat.CritChance);
        c.cdBase = p.CriticalDamage + Stat(StatsData.TypeofStat.CritDamage);
        c.asCap = Tuning.Get("player_as_cap", 0.75f);
        c.bossBase = Stat(StatsData.TypeofStat.StunPercent) * Tuning.Get("stat_boss_mul", 1.5f);            // EquipBalance.BossMul 과 같게
        c.penBase = Stat(StatsData.TypeofStat.Attack_Bullet_Speed) * Tuning.Get("stat_pen_mul", 0.2f);       // EquipBalance.Pen 과 같게
        int stage = InfiniteStage.Instance != null ? Mathf.Max(1, InfiniteStage.Instance.CurrentStage) : 1;
        int gate = ((stage - 1) / 50 + 1) * 50;   // 다음 신의 관문 (지금이 관문이면 그 관문)
        c.armor = Armor.ForStage(gate, true);
        var ws = new List<W>();
        if(wm != null) {
            foreach(var w in wm.Weapons) {
                if(w == null) continue;
                bool isMain = w is MainWeapon;
                if(!isMain && w.UpgradeLevel <= 0) continue;   // 안 가진 무기 (ComputePower 와 같게)
                ws.Add(new W {
                    main = isMain,
                    add = (double)w.BaseDamage * w.DamageMultiplier,
                    rest = WeaponBase.Ratio(w.Side) * AugmentManager.AbyssWeaponMul(w.Side) * (1.0 + WeaponJob.Level(w.JobType) * WeaponJob.DamagePer),
                    pen = Armor.BasePen(w.JobType),   // 무기 관통만 (장비 관통은 조합마다 더해요)
                });
            }
        }
        c.w = ws.ToArray();
        return c;
    }

    // 두 점수 한 번에 (L[i] = 부위 i 후보 번호, −1 = 빈칸)
    static void Eval(Ctx c, int[] L, out double power, out double boss)
    {
        // 5칸 합 (EquipingManager.setEquipDamage) + 세트 효과 (EquipSets.Apply: 같은 세트 2개부터)
        St s = default;
        for(int i = 0; i < 5; i++) {
            int k = L[i]; if(k < 0) continue;
            var o = c.st[i][k];
            s.flat += o.flat; s.pct += o.pct; s.asp += o.asp; s.cc += o.cc; s.cd += o.cd; s.boss += o.boss; s.pen = Armor.Stack((float)s.pen, (float)o.pen);
        }
        for(int i = 0; i < 5; i++) {
            int k = L[i]; if(k < 0) continue;
            int d = c.set[i][k]; if(d == 0) continue;
            int n = 0; bool first = true;
            for(int j = 0; j < 5; j++) {
                int kj = L[j]; if(kj < 0 || c.set[j][kj] != d) continue;
                if(j < i) { first = false; break; }
                n++;
            }
            if(!first || n < 2) continue;
            float v = c.val[d][n];
            switch(c.theme[d]) {
                case EquipSets.Theme.Damage: s.pct += v; break;
                case EquipSets.Theme.AttackSpeed: s.asp += v; break;
                case EquipSets.Theme.Crit: s.cc += v; break;
                case EquipSets.Theme.CritDamage: s.cd += v; break;
                case EquipSets.Theme.Boss: s.boss += v; break;
                case EquipSets.Theme.Pen: s.pen = Armor.Stack((float)s.pen, (float)v); break;
            }
        }
        double a = (s.flat + c.atkBase) * c.statMul * c.star;
        double eq = 1.0 + s.pct;
        // 무기 1발: 기본총 + 가진 보조 무기 중 센 2개 (Player.ComputePower 와 같게)
        double main = 0, s1 = 0, s2 = 0; int iM = -1, i1 = -1, i2 = -1;
        for(int i = 0; i < c.w.Length; i++) {
            double hit = (a + c.w[i].add) * c.w[i].rest * eq;
            if(c.w[i].main) { main = hit; iM = i; }
            else if(hit > s1) { s2 = s1; i2 = i1; s1 = hit; i1 = i; }
            else if(hit > s2) { s2 = hit; i2 = i; }
        }
        float asTot = Mathf.Clamp(Mathf.Min((float)(c.asBase + EquipBalance.AsToGame((float)s.asp)), c.asCap), 0f, 0.75f);   // v4: 장비 공속 = 발사 속도 +x% (Player 와 같게)
        double asp = 1.0 / (1.0 - asTot);
        double p = Mathf.Clamp((float)(c.ccBase + s.cc), 0f, 100f) / 100.0;
        double cd = System.Math.Max(0.0, c.cdBase + s.cd);
        power = (main + s1 + s2) * asp * (1.0 + p * (1.0 + cd));
        // 보스: 1발마다 (치명 · 아닌 때) × 보스 피해 → 방어력 깎기 (Enemy.OnHit 순서)
        double bm = 1.0 + System.Math.Max(0.0, c.bossBase + s.boss) / 100.0;
        float pen = Armor.Stack((float)c.penBase, (float)s.pen);   // 방어 관통 곱 (2026-12-04)
        boss = (BossHit(c, iM, a, eq, bm, pen, p, cd) + BossHit(c, i1, a, eq, bm, pen, p, cd) + BossHit(c, i2, a, eq, bm, pen, p, cd)) * asp;
    }
    // 무기 하나가 보스에게 1발에 주는 피해 (평균: 치명 아닐 때 · 치명일 때 × (2 + 치명 피해), 방어력은 다 곱한 뒤에)
    static double BossHit(Ctx c, int i, double a, double eq, double bm, float pen, double p, double cd)
    {
        if(i < 0) return 0.0;
        double d = (a + c.w[i].add) * c.w[i].rest * eq * bm;
        double ar = c.armor * (1.0 - Armor.Stack(c.w[i].pen, pen));
        return (1.0 - p) * Armor.Apply(d, ar, 0f) + p * Armor.Apply(d * (2.0 + cd), ar, 0f);
    }

    // 비교 값: 주 점수 + 아주 작게 다른 점수 (같으면 다른 쪽이 큰 것)
    static double Key(Ctx c, int[] L, bool bossMode)
    {
        Eval(c, L, out double pw, out double bs);
        return bossMode ? bs + pw * 1e-6 : pw + bs * 1e-6;
    }
    static bool Better(double nv, double v) => nv > v + System.Math.Abs(v) * 1e-9 + 1e-12;
    static long Sig(int[] L) { long g = 0; for(int i = 0; i < 5; i++) g = g * 256 + (L[i] + 1); return g; }

    public static Result Find(bool bossMode)
    {
        var r = new Result();
        var em = EquipManager.Instance;
        if(em == null || em.All_Equips == null || EquipingManager.Instance == null || Player.instance == null) return r;
        var c = MakeCtx();
        for(int i = 0; i < 5; i++) { var slot = EquipBag.SlotOf(Parts[i]); r.now[i] = slot != null ? slot.equipment : null; }
        // 부위별 후보 (지금 낀 것 포함) → 숫자 배열
        var lists = new List<EquipFrame>[5];
        for(int i = 0; i < 5; i++) lists[i] = new List<EquipFrame>();
        foreach(var f in em.All_Equips) {
            if(f == null || f.equipData == null) continue;
            int k = System.Array.IndexOf(Parts, f.equipData.TypeOfEquip);
            if(k >= 0 && !lists[k].Contains(f)) lists[k].Add(f);
        }
        for(int i = 0; i < 5; i++) if(r.now[i] != null && r.now[i].equipData != null && !lists[i].Contains(r.now[i])) lists[i].Add(r.now[i]);
        var setId = new Dictionary<Equips.SetType, int>();
        var setTypes = new List<Equips.SetType> { Equips.SetType.None };
        for(int i = 0; i < 5; i++) {
            int n = Mathf.Min(lists[i].Count, 250);   // 번호를 8비트로 묶어요 (가방은 100칸이라 넉넉해요)
            c.f[i] = new EquipFrame[n]; c.st[i] = new St[n]; c.set[i] = new int[n];
            for(int k = 0; k < n; k++) {
                var f = lists[i][k]; var o = f.equipData.FinalOption.option;
                c.f[i][k] = f;
                c.st[i][k] = new St { flat = o.damage, pct = o.damagePercent, asp = o.AttackSpeed, cc = o.CritChance, cd = o.CritDamage, boss = o.StunPercent, pen = o.BulletSpeed };
                var stp = f.equipData.setType;
                if(stp == Equips.SetType.None || EquipSets.SizeOf(stp) < 2) { c.set[i][k] = 0; continue; }
                if(!setId.TryGetValue(stp, out int id)) { id = setTypes.Count; setId[stp] = id; setTypes.Add(stp); }
                c.set[i][k] = id;
            }
        }
        c.theme = new EquipSets.Theme[setTypes.Count];
        c.val = new float[setTypes.Count][];
        for(int d = 1; d < setTypes.Count; d++) {
            c.theme[d] = EquipSets.ThemeOf(setTypes[d]);
            c.val[d] = new float[6];
            for(int n = 2; n <= 5; n++) c.val[d][n] = EquipSets.ValueOf(setTypes[d], n);
        }
        var nowIdx = new int[5];
        for(int i = 0; i < 5; i++) nowIdx[i] = r.now[i] != null ? System.Array.IndexOf(c.f[i], r.now[i]) : -1;
        // 세트마다 장비가 있는 부위 수 (2 부위 이상이어야 세트 효과가 켜져요)
        var setParts = new int[setTypes.Count];
        for(int i = 0; i < 5; i++) {
            var seen = new HashSet<int>();
            foreach(int d in c.set[i]) if(d > 0 && seen.Add(d)) setParts[d]++;
        }
        var setsEl = new List<int>();
        for(int d = 1; d < setTypes.Count; d++) if(setParts[d] >= 2) setsEl.Add(d);
        setsEl.Sort((x, y) => EquipSets.Power(setTypes[y], setParts[y]).CompareTo(EquipSets.Power(setTypes[x], setParts[x])));
        int top = Mathf.Max(2, Tuning.GetInt("eq_rec_top", 10));
        int pairN = Mathf.Min(setsEl.Count, Mathf.Max(0, Tuning.GetInt("eq_rec_pair_sets", 6)));

        // 한 번 찾기: baseL 기준으로 후보를 줄이고 → 여러 출발점에서 오르기
        //  (12-02 플레이 로그: 처음처럼 지금 조합이 약하면 '지금 기준' 후보에 센 조합의 장비가 빠져서 보스용이 39,431 (최고 40,046) 에서 멈췄어요
        //   → 찾은 조합 기준으로 후보를 다시 줄여 한 번 더 (최대 eq_rec_rounds 3번). 시험 scratchpad rec_perf3.js: 가방 40개 중 놓침 6 → 0)
        int[] Search(int[] baseL, out double bestV)
        {
            // 후보 줄이기: baseL 에서 그 칸만 바꿨을 때 점수 위 top 개 + 세트마다 가장 센 것 + baseL · 지금 낀 것
            var pick = new int[5][];
            var bestOfSet = new Dictionary<int, int>[5];
            for(int i = 0; i < 5; i++) {
                int n = c.f[i].Length;
                var order = new int[n]; var score = new double[n];
                var L = (int[])baseL.Clone();
                for(int k = 0; k < n; k++) { order[k] = k; L[i] = k; score[k] = Key(c, L, bossMode); }
                System.Array.Sort(order, (x, y) => score[y].CompareTo(score[x]));
                var keep = new List<int>();
                for(int t = 0; t < n && keep.Count < top; t++) keep.Add(order[t]);
                bestOfSet[i] = new Dictionary<int, int>();
                foreach(int k in order) {
                    int d = c.set[i][k];
                    if(d == 0 || setParts[d] < 2 || bestOfSet[i].ContainsKey(d)) continue;
                    bestOfSet[i][d] = k;
                    if(!keep.Contains(k)) keep.Add(k);
                }
                foreach(int x in new[] { baseL[i], nowIdx[i] }) if(x >= 0 && !keep.Contains(x)) keep.Add(x);
                pick[i] = keep.ToArray();
            }
            // 출발점들
            var seeds = new List<int[]> { (int[])baseL.Clone(), (int[])nowIdx.Clone() };
            var topEach = new int[5];
            for(int i = 0; i < 5; i++) topEach[i] = pick[i].Length > 0 ? pick[i][0] : -1;
            seeds.Add(topEach);
            int[] WithSets(int s1, int s2)
            {
                var L = (int[])topEach.Clone(); var used = new bool[5];
                foreach(int d in new[] { s1, s2 }) {
                    if(d <= 0) continue;
                    for(int i = 0; i < 5; i++) if(!used[i] && bestOfSet[i].TryGetValue(d, out int k)) { L[i] = k; used[i] = true; }
                }
                return L;
            }
            foreach(int d in setsEl) seeds.Add(WithSets(d, 0));
            for(int x = 0; x < pairN; x++)
                for(int y = 0; y < pairN; y++)
                    if(x != y) seeds.Add(WithSets(setsEl[x], setsEl[y]));
            // 한 칸 · 두 칸 바꾸기로 오르기 (이번 찾기에서 이미 끝까지 오른 자리에 닿으면 그만 — 찾기마다 후보가 달라서 새로)
            var done = new HashSet<long>();
            var best = (int[])baseL.Clone();
            bestV = Key(c, best, bossMode);
            foreach(var seed in seeds) {
                var L = (int[])seed.Clone();
                double v = Key(c, L, bossMode);
                for(int it = 0; it < 40; it++) {
                    bool moved = false;
                    for(int i = 0; i < 5; i++) {
                        foreach(int k in pick[i]) {
                            if(k == L[i]) continue;
                            int old = L[i]; L[i] = k;
                            double nv = Key(c, L, bossMode);
                            if(Better(nv, v)) { v = nv; moved = true; } else L[i] = old;
                        }
                    }
                    if(moved) continue;
                    if(!done.Add(Sig(L))) break;   // 여기서 두 칸 바꾸기는 이미 해 봤어요
                    for(int i = 0; i < 5 && !moved; i++) {
                        for(int j = i + 1; j < 5 && !moved; j++) {
                            foreach(int ki in pick[i]) {
                                if(moved) break;
                                foreach(int kj in pick[j]) {
                                    if(ki == L[i] && kj == L[j]) continue;
                                    int oi = L[i], oj = L[j]; L[i] = ki; L[j] = kj;
                                    double nv = Key(c, L, bossMode);
                                    if(Better(nv, v)) { v = nv; moved = true; break; }
                                    L[i] = oi; L[j] = oj;
                                }
                            }
                        }
                    }
                    if(!moved) break;
                }
                if(Better(v, bestV)) { bestV = v; best = (int[])L.Clone(); }
            }
            return best;
        }

        var bestAll = (int[])nowIdx.Clone();
        double bestAllV = Key(c, bestAll, bossMode);
        var baseL0 = (int[])nowIdx.Clone();
        int rounds = Mathf.Max(1, Tuning.GetInt("eq_rec_rounds", 3));
        for(int round = 0; round < rounds; round++) {
            var b = Search(baseL0, out double bv);
            if(Better(bv, bestAllV)) { bestAllV = bv; bestAll = b; }
            if(Sig(b) == Sig(baseL0)) break;   // 찾은 조합 기준으로 다시 해도 그대로 → 끝
            baseL0 = b;
        }
        var best = bestAll;
        // 빼기만 하는 칸은 없게 (지금 낀 게 있는데 추천이 빈칸이면 그대로)
        for(int i = 0; i < 5; i++) if(best[i] < 0) best[i] = nowIdx[i];
        // 아주 조금만 오르면 (eq_rec_min_gain 0.1% 미만) 바꾸지 않아요 — '+0%' 줄이 뜨지 않게. 빈칸을 채우는 추천은 그대로 (가진 장비는 끼게)
        {
            Eval(c, nowIdx, out double pN, out double bN);
            Eval(c, best, out double pB, out double bB);
            double mN = bossMode ? bN : pN, mB = bossMode ? bB : pB;
            bool fills = false;
            for(int i = 0; i < 5; i++) if(nowIdx[i] < 0 && best[i] >= 0) fills = true;
            if(!fills && mN > 0 && mB / mN - 1.0 < Tuning.Get("eq_rec_min_gain", 0.001f)) best = (int[])nowIdx.Clone();
        }
        for(int i = 0; i < 5; i++) r.rec[i] = best[i] >= 0 ? c.f[i][best[i]] : r.now[i];
        Eval(c, nowIdx, out r.powerNow, out r.bossNow);
        Eval(c, best, out r.powerRec, out r.bossRec);
#if UNITY_EDITOR
        // 전투력 식이 게임과 같은지 (다르면 Player.ComputePower 가 바뀐 거예요)
        double game = Player.instance.TotalDamagePower / (double)Mathf.Max(1e-6f, Tuning.Get("power_scale", 1f));
        if(Tuning.Get("power_formula", 1f) > 0f && game > 0 && System.Math.Abs(r.powerNow / game - 1.0) > 0.02)
            Debug.LogWarning($"[추천 장착] 전투력 식 확인: 계산 {r.powerNow:0} · 게임 {game:0} (ComputePower 와 EquipRecommend.Eval 이 달라요)");
#endif
        return r;
    }

    // 이 조합을 지금 프리셋에 껴요 (EquipManager.EquipItem 과 같게: 장착 + 그 부위 isEquiped 표시) — 바뀐 칸 수를 돌려줘요
    public static int Apply(Result r)
    {
        var em = EquipManager.Instance; var eqm = EquipingManager.Instance;
        if(r == null || em == null || eqm == null) return 0;
        int n = 0;
        for(int i = 0; i < 5; i++) {
            var f = r.rec[i];
            if(f == null || f == r.now[i]) continue;
            eqm.SetEquipingItem(f);
            foreach(var e in em.All_Equips)
                if(e != null && e.equipData != null && e.equipData.TypeOfEquip == f.equipData.TypeOfEquip) e.isEquiped = e == f;
            n++;
        }
        if(n > 0) em.ChangeEquipsUI();
        return n;
    }
}
