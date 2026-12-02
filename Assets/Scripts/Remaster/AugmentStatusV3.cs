using System.Collections.Generic;
using UnityEngine;

// 증강 v3 4단계 (2026-12-02): 적 상태 칸 · 사냥감 · 증강 상태 이상 · 번개 공통 → 남은 키워드 카드 34장 + 시너지 (번개 · 냉기 · 단련 · 사냥)
//  설계 = 증강_재설계_v3.md '공통 규칙' (적중 굴림 · 번개 · 상태 이상 · 사냥감 · 효과 피해) · 숫자 = AugmentDefsV3.cs (Tuning a3_*)
//  - 적중 굴림: 직접 적중만, 적마다 0.25초에 1번 (그 사이 피해는 합쳐 한 번 · 치명이 있었으면 치명). 같은 적 적중 수도 굴림마다 1
//  - 효과 피해(번개 · 녹이기 · 반격 · 영혼 방전)는 치명 없음 · 다른 적중 · 처치 효과를 다시 안 일으켜요 (effectDepth > 0). 처치 수에는 들어가요
//  - 증강 상태 이상은 여기 함수로만 걸어요 (무기 · 종결 · 밀쳐내기는 Enemy.Stun/AddSlow 그대로)
public partial class AugmentManager
{
    #region 상태 (원정 동안 · 저장 안 함)
    readonly List<Enemy> preys = new List<Enemy>();          // 사냥감 (보통 1 · 사냥 4 = 2 · 매복은 더)
    readonly Dictionary<Enemy, SpriteRenderer> preyMarks = new Dictionary<Enemy, SpriteRenderer>();
    float preyCheck;
    float boltBudget = 40f, boltLines = 12f; double boltCarry;   // 번개: 초당 40번 (넘친 피해는 다음 번개에) · 선 초당 12줄
    int coilCount;                                              // 충전 코일: 적중 굴림 수
    readonly List<float> swiftUntil = new List<float>();        // 전광석화: 튈 때마다 3초간 공속 +1%
    readonly List<float> bellowsUntil = new List<float>();      // 풀무질: 10번째 적중마다 4초간 공속 +3%
    float forge6Until = -1f;                                    // 단련 6: 10번 맞은 적 처치 → 3초간 공속 +20%
    float frostVeilUntil = -1f;                                 // 서리 장막: 화면 전체 둔화

    void ResetV3bState()
    {
        preys.Clear();
        foreach(var kv in preyMarks) if(kv.Value != null) Destroy(kv.Value.gameObject);
        preyMarks.Clear();
        preyCheck = 0f; boltBudget = AugmentDefs.BoltPerSec[1]; boltLines = AugmentDefs.BoltLinesPerSec[1]; boltCarry = 0;
        coilCount = 0; swiftUntil.Clear(); bellowsUntil.Clear(); forge6Until = frostVeilUntil = -1f;
        ResetLegendState();   // 5단계 전설 (AugmentLegendV3.cs)
    }

    // 증강 둔화 출처 (같은 출처는 새로 고침 · 다른 출처끼리는 더해요)
    const int SlowFrostshot = 0, SlowColdsnap = 1, SlowLongWinter = 2, SlowIcicle = 3, SlowSupercond = 4, SlowSyn = 5;
    #endregion

    #region 사냥감
    // 사냥감을 쓰는 카드가 있을 때만 골라요 (초승달 표시도)
    bool UsesPrey => L("markprey") > 0 || L("weakspot") > 0 || L("lightrod") > 0 || L("siege") > 0 || L("soulhunter") > 0
                     || L("timeslow") > 0 || L("ambush") > 0 || L("drive") > 0 || KwOn(Kw.Hunt, 2);
    public bool IsPrey(Enemy e) => e != null && preys.Contains(e);

    // 화면 안 적 중 최대 체력이 가장 큰 적 (보스 먼저, 같으면 우주선에 가까운 적). 죽거나 사라질 때까지 그대로
    void TickPrey(float dt)
    {
        if(!UsesPrey) { if(preys.Count > 0) { preys.Clear(); SyncPreyMarks(); } return; }
        preyCheck -= dt;
        if(preyCheck > 0f) { SyncPreyMarks(); return; }
        preyCheck = 0.15f;
        preys.RemoveAll(e => e == null || e._state == Enemy.EnemyState.dead || !e.gameObject.activeInHierarchy || e._state == Enemy.EnemyState.reached);
        var all = AllEnemies();
        // 매복: 우주선 둘레 N칸에 들어온 적은 곧바로 사냥감
        if(L("ambush") > 0) {
            float r = AugmentDefs.AmbushRadius[1] * AugmentDefs.Cell[1];
            Vector3 ship = ShipPos;
            foreach(var e in all) {
                if(e.AugAmbushed || !e.IsInRange) continue;
                Vector3 d = e.transform.position - ship; d.z = 0f;
                if(d.sqrMagnitude > r * r) continue;
                e.AugAmbushed = true;
                if(!preys.Contains(e)) preys.Add(e);
            }
        }
        int want = KwOn(Kw.Hunt, 4) ? 2 : 1;
        int normal = 0;
        foreach(var p in preys) if(!p.AugAmbushed) normal++;
        while(normal < want) {
            Enemy best = null;
            foreach(var e in all) {
                if(!e.IsInRange || preys.Contains(e)) continue;
                if(best == null || Stronger(e, best)) best = e;
            }
            if(best == null) break;
            preys.Add(best); normal++;
        }
        SyncPreyMarks();
    }
    static bool Stronger(Enemy a, Enemy b)
    {
        if(a.IsBoss != b.IsBoss) return a.IsBoss;
        if(a.EnemyHealth != b.EnemyHealth) return a.EnemyHealth > b.EnemyHealth;
        return a.distance < b.distance;
    }

    // 사냥감 머리 위 은빛 초승달 (돌지 않아요 · 빨간 조준선 없음)
    static Sprite crescent;
    static Sprite Crescent {
        get {
            if(crescent != null) return crescent;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            float r1 = N * 0.46f, r2 = N * 0.40f;
            Vector2 c1 = new Vector2(N * 0.5f, N * 0.5f), c2 = new Vector2(N * 0.66f, N * 0.62f);
            for(int y = 0; y < N; y++) for(int x = 0; x < N; x++) {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float a = Mathf.Clamp01(r1 - Vector2.Distance(p, c1) + 0.5f) * Mathf.Clamp01(Vector2.Distance(p, c2) - r2 + 0.5f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            crescent = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            return crescent;
        }
    }
    void SyncPreyMarks()
    {
        // 없어진 사냥감 표시 지우기
        List<Enemy> gone = null;
        foreach(var kv in preyMarks) if(!preys.Contains(kv.Key) || kv.Key == null) (gone ??= new List<Enemy>()).Add(kv.Key);
        if(gone != null) foreach(var e in gone) { if(preyMarks[e] != null) Destroy(preyMarks[e].gameObject); preyMarks.Remove(e); }
        float size = Tuning.Get("prey_mark_size", 0.45f), dy = Tuning.Get("prey_mark_dy", 0.85f);
        foreach(var e in preys) {
            if(!preyMarks.TryGetValue(e, out var sr) || sr == null) {
                var go = new GameObject("PreyMark");
                sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Crescent;
                sr.sortingLayerName = RemasterFx.FxLayer; sr.sortingOrder = 460;
                sr.color = new Color(0.9f, 0.93f, 1f, 0.9f);
                preyMarks[e] = sr;
            }
            float s = size * (e.IsBoss ? 1.4f : 1f);
            sr.transform.localScale = new Vector3(s, s, 1f);
            sr.transform.position = e.transform.position + new Vector3(0f, dy * (e.IsBoss ? 1.8f : 1f), -0.1f);
        }
    }
    #endregion

    #region 증강 상태 이상 (둔화 · 빙결 · 정지)
    void AugSlow(Enemy e, int src, float amt, float secs)
    {
        if(e == null || e._state == Enemy.EnemyState.dead || amt <= 0f) return;
        int L = this.L("longwinter");
        if(L > 0) secs += AugmentDefs.LongWinterSec[L];   // 긴 겨울: 모든 둔화 지속 +
        e.AugSlowAmt[src] = Mathf.Max(e.AugSlowLeft[src] > 0f ? e.AugSlowAmt[src] : 0f, amt);
        e.AugSlowLeft[src] = Mathf.Max(e.AugSlowLeft[src], secs);
    }
    // 증강 둔화 합 (사냥감 시간 지연 · 서리 장막 포함) — 넘친 몫은 받는 피해로
    float AugSlowRaw(Enemy e)
    {
        float s = 0f;
        for(int i = 0; i < e.AugSlowLeft.Length; i++) if(e.AugSlowLeft[i] > 0f) s += e.AugSlowAmt[i];
        int L;
        if((L = this.L("timeslow")) > 0 && IsPrey(e)) s += AugmentDefs.TimeSlowV3[L];
        if(Time.time < frostVeilUntil) s += e.IsBoss ? AugmentDefs.FrostVeilBoss[1] : AugmentDefs.FrostVeilSlow[1];
        return s;
    }
    float AugSlowCapped(Enemy e) => Mathf.Min(AugSlowRaw(e), e.IsBoss ? AugmentDefs.SlowCapBoss[1] : AugmentDefs.SlowCap[1]);
    float AugSlowOverTaken(Enemy e)
    {
        float over = AugSlowRaw(e) - (e.IsBoss ? AugmentDefs.SlowCapBoss[1] : AugmentDefs.SlowCap[1]);
        return over > 0f ? Mathf.Min(AugmentDefs.SlowOverMax[1], over * AugmentDefs.SlowOverTaken[1]) : 0f;
    }
    // "느려진 적" = 증강 · 무기 둔화 또는 언 적
    bool IsSlowed(Enemy e) => e.Frozen || e.SlowLeft > 0f || AugSlowRaw(e) > 0f;

    // 빙결: 2초 · 언 동안 다시 안 걸림 · 풀린 뒤 2초 면역 · 보스 최대 1초 + 8초 면역
    bool AugFreeze(Enemy e, float secs)
    {
        if(e == null || e._state == Enemy.EnemyState.dead || e._state == Enemy.EnemyState.reached) return false;
        if(e.Frozen || Time.time < e.AugFreezeImmuneUntil) return false;
        int L = this.L("tundra");
        if(L > 0) secs += AugmentDefs.TundraSec[L];   // 영구 동토: 모든 빙결 지속 +
        if(e.IsBoss) { secs = Mathf.Min(secs, AugmentDefs.BossCcMax[1]); e.AugFreezeImmuneUntil = Time.time + secs + AugmentDefs.BossCcImmune[1]; }
        else e.AugFreezeImmuneUntil = Time.time + secs + AugmentDefs.FreezeImmune[1];
        e.Freeze(secs);
        return true;
    }
    // 정지 (시간의 틈): 보스 제외 · 같은 적 N초에 1번
    void AugStop(Enemy e, float secs)
    {
        if(e == null || e.IsBoss || e._state == Enemy.EnemyState.dead || Time.time < e.AugStopImmuneUntil) return;
        e.AugStopImmuneUntil = Time.time + AugmentDefs.RiftImmune[1];
        e.Stun(secs);
    }
    #endregion

    #region 번개
    float BoltDmgMul {
        get {
            float s = 0f; int L;
            if((L = this.L("overload")) > 0) s += AugmentDefs.OverloadDmg[L];
            if(KwOn(Kw.Thunder, 2)) s += AugmentDefs.SynThunder2[1];
            return 1f + s;
        }
    }
    int BoltJumpsNow(int baseJumps)
    {
        int j = baseJumps, L;
        if((L = this.L("chainbolt")) > 0) j += AugmentDefs.ChainboltJumps.Int(L);
        if(KwOn(Kw.Thunder, 4)) j += AugmentDefs.SynThunder4.Int(1);
        return j;
    }
    // 적중 굴림마다 번개 확률 (카드끼리 더해요 · 번개 6 = ×1.5)
    float BoltChance(Enemy e, bool slowedBefore)
    {
        float c = 0f; int L;
        if((L = this.L("static")) > 0) c += AugmentDefs.StaticChanceV3[L];
        if(this.L("overload") > 0) c += AugmentDefs.OverloadLC[1] / 100f;
        if(this.L("swiftbolt") > 0) c += AugmentDefs.SwiftLC[1] / 100f;
        if(this.L("lightrod") > 0) c += AugmentDefs.RodLC[1] / 100f;
        if(this.L("shock") > 0) c += AugmentDefs.ShockLC[1] / 100f;
        if(this.L("chainbolt") > 0) c += AugmentDefs.ChainLC[1] / 100f;
        if((L = this.L("shieldcurrent")) > 0) c += AugmentDefs.ShieldCurrent[L] / 100f * Mathf.Max(0, Shield);
        if((L = this.L("supercond")) > 0 && slowedBefore) c += AugmentDefs.SupercondLC[L] / 100f;
        if(KwOn(Kw.Thunder, 6)) c *= AugmentDefs.SynThunder6[1];
        return c;
    }

    // 번개 하나: from 에서 옆 적에게 jumps 번 튀어요 (적중 피해 × 50%). 튈 적이 없으면 from 몸에 감겨요 (남은 튐마다 50%)
    //  초당 bolt_per_sec 번까지 · 넘친 번개 피해는 버리지 않고 다음 번개에 더해요. 선은 초당 bolt_lines 줄까지만
    void BoltV3(Enemy from, Vector3 at, double perJump, int jumps)
    {
        if(perJump <= 0 || jumps <= 0) return;
        if(boltBudget < 1f) { boltCarry += perJump * jumps; return; }
        boltBudget -= 1f;
        if(boltCarry > 0) { perJump += boltCarry / jumps; boltCarry = 0; }
        var hit = new HashSet<Enemy>();
        if(from != null) hit.Add(from);
        Vector3 p = at;
        float r = AugmentDefs.BoltRadius[1] * AugmentDefs.Cell[1];
        int rod = L("lightrod");
        int left = jumps;
        Color col = new Color(1f, 1f, 0.82f, 0.95f);
        while(left > 0) {
            Enemy next = null; float best = float.MaxValue;
            foreach(var t in EnemiesInRadius(p, r)) {
                if(hit.Contains(t)) continue;
                float d = (t.transform.position - p).sqrMagnitude;
                if(rod > 0 && IsPrey(t)) d -= 10000f;   // 피뢰침: 사냥감에게 먼저
                if(d < best) { best = d; next = t; }
            }
            if(next == null) break;
            hit.Add(next);
            double dmg = perJump * (rod > 0 && IsPrey(next) ? 1f + AugmentDefs.RodDmg[rod] : 1f);
            BoltLine(p, next.transform.position, col);
            p = next.transform.position;
            HitEffect(next, (long)System.Math.Max(1, dmg), 1);
            OnBoltHit(next);
            left--;
        }
        // 감김: 튈 적이 없으면 처음 맞은 적 몸에 (남은 튐마다 50%)
        if(left > 0 && from != null && from._state != Enemy.EnemyState.dead && from.gameObject.activeInHierarchy) {
            BoltLine(at + new Vector3(-0.25f, 0.3f, 0f), at + new Vector3(0.25f, -0.3f, 0f), col);
            HitEffect(from, (long)System.Math.Max(1, perJump * left), 1);
            OnBoltHit(from);
        }
    }
    void BoltLine(Vector3 a, Vector3 b, Color c)
    {
        if(boltLines < 1f) return;
        boltLines -= 1f;
        RemasterFx.Line(a, b, c);
    }
    void OnBoltHit(Enemy t)
    {
        int L;
        if(this.L("shock") > 0 && t != null) t.AugShockUntil = Time.time + AugmentDefs.ShockSec[1] * DurMul;   // 감전
        if((L = this.L("swiftbolt")) > 0) {   // 전광석화: 튈 때마다 3초간 공속 +1%
            int max = Mathf.RoundToInt(AugmentDefs.SwiftboltMax[L] / Mathf.Max(0.0001f, AugmentDefs.SwiftPer[1]));
            if(swiftUntil.Count >= max) swiftUntil.RemoveAt(0);
            swiftUntil.Add(Time.time + AugmentDefs.SwiftSec[1] * DurMul);
        }
    }
    #endregion

    #region 적중 굴림 (AugmentEffects.OnEnemyHit 에서 · 직접 적중만)
    void OnEnemyHitV3(Enemy e, long hitDamage, bool crit, bool direct)
    {
        if(e == null) return;
        ArtemisCheck(e);   // 아르테미스: 보스가 절반 아래로 떨어진 그 순간 (어떤 피해든)
        if(!direct) return;
        // 장기전: 사냥감을 맞히는 동안 (1초 넘게 끊기면 처음부터)
        if(L("siege") > 0 && IsPrey(e)) {
            if(Time.time - e.AugSiegeLast > 1f) e.AugSiegeStart = Time.time;
            e.AugSiegeLast = Time.time;
        }
        e.AugPendDmg += hitDamage;
        e.AugPendCrit |= crit;
        if(Time.time - e.AugRollAt < AugmentDefs.RollWindow[1]) return;
        e.AugRollAt = Time.time;
        long dmg = e.AugPendDmg; bool c = e.AugPendCrit;
        e.AugPendDmg = 0; e.AugPendCrit = false;
        RollV3(e, dmg, c);
    }

    void RollV3(Enemy e, long dmg, bool crit)
    {
        e.AugHits++;
        AnvilHeat(e);   // 모루: 열 +2%
        int n = e.AugHits, L;
        bool slowedBefore = IsSlowed(e);
        // ---- 냉기: 둔화
        if((L = this.L("frostshot")) > 0) AugSlow(e, SlowFrostshot, AugmentDefs.FrostshotSlow[L], 2f);
        if(this.L("coldsnap") > 0) AugSlow(e, SlowColdsnap, AugmentDefs.ColdsnapSlow[1], 2f);
        if(this.L("longwinter") > 0 && Random.value < AugmentDefs.LongWinterP[1]) AugSlow(e, SlowLongWinter, AugmentDefs.LongWinterSlow[1], AugmentDefs.LongWinterSlowSec[1]);
        if(this.L("icicle") > 0 && Random.value < AugmentDefs.IcicleP[1]) AugSlow(e, SlowIcicle, AugmentDefs.IcicleSlow[1], 2f);
        if(this.L("supercond") > 0) AugSlow(e, SlowSupercond, AugmentDefs.SupercondSlow[1], 2f);
        if(KwOn(Kw.Frost, 2)) AugSlow(e, SlowSyn, AugmentDefs.SynFrost2[1], 2f);
        // ---- 냉기: 빙결 (급속 냉동 + 얼음 깨기 · 영구 동토 · 냉기 4 의 +%p)
        float fc = 0f;
        if((L = this.L("freeze")) > 0) fc += AugmentDefs.FreezeChanceV3[L];
        if(this.L("shatter") > 0) fc += AugmentDefs.ShatterFC[1] / 100f;
        if(this.L("tundra") > 0) fc += AugmentDefs.TundraFC[1] / 100f;
        if(KwOn(Kw.Frost, 4)) fc += AugmentDefs.SynFrost4[1] / 100f;
        if(fc > 0f && Random.value < fc) AugFreeze(e, AugmentDefs.FreezeSec[1]);
        if((L = this.L("drive")) > 0 && IsPrey(e) && Random.value < AugmentDefs.DriveFreeze[L]) AugFreeze(e, AugmentDefs.DriveSec[1]);
        // ---- 단련
        if((L = this.L("armorbreak")) > 0) e.AugArmorBreak = Mathf.Min(AugmentDefs.ArmorBreakMax[L], e.AugArmorBreak + AugmentDefs.ArmorBreakPer[1]);
        if((L = this.L("temper")) > 0 && !e.IsBoss && n % Mathf.Max(1, AugmentDefs.TemperEvery.Int(1)) == 0) AugFreeze(e, AugmentDefs.TemperSec[1]);
        if((L = this.L("bellows")) > 0 && n % Mathf.Max(1, AugmentDefs.BellowsEvery.Int(1)) == 0) {
            int max = Mathf.RoundToInt(AugmentDefs.BellowsMax[L] / Mathf.Max(0.0001f, AugmentDefs.BellowsPer[1]));
            if(bellowsUntil.Count >= max) bellowsUntil.RemoveAt(0);
            bellowsUntil.Add(Time.time + AugmentDefs.BellowsSec[1] * DurMul);
        }
        // 녹이기: 같은 적 8번째 적중마다 최대 체력의 N% (배율 · 방어 없이)
        if((L = this.L("melt")) > 0 && n % Mathf.Max(1, AugmentDefs.MeltEvery.Int(1)) == 0) {
            DamageMaxHp(e, e.IsBoss ? AugmentDefs.MeltBoss[L] : AugmentDefs.MeltPct[L]);
            if(e._state == Enemy.EnemyState.dead || !e.gameObject.activeInHierarchy) return;
        }
        // ---- 번개 (마지막에: 이 적이 죽어도 위치에서 튀어요)
        Vector3 at = e.transform.position;
        double per = dmg * (double)AugmentDefs.BoltRatio[1] * BoltDmgMul;
        float bc = ZeusActive ? 1f : BoltChance(e, slowedBefore);   // 제우스: 모든 적중이 번개
        if(bc > 0f && Random.value < bc) BoltV3(e, at, per, BoltJumpsNow(AugmentDefs.BoltJumps.Int(1)));
        if(crit && (L = this.L("critbolt")) > 0 && Random.value < AugmentDefs.CritBoltChance[L]) BoltV3(e, at, per, BoltJumpsNow(AugmentDefs.BoltJumps.Int(1)));
        if((L = this.L("coil")) > 0 && ++coilCount >= Mathf.Max(1, AugmentDefs.CoilEvery.Int(L))) {
            coilCount = 0;
            BoltV3(e, at, per, BoltJumpsNow(AugmentDefs.CoilJumps.Int(1)));
        }
    }
    #endregion

    #region 능력치에 더하는 몫 (AugmentEffectsV3 가 불러요)
    // 그 적에게만 피해 + (달군 쇠 · 장기전 · 단련 2 · 사냥 2)
    float HitDamageAddV3b(Enemy e)
    {
        float s = 0f; int L;
        if((L = this.L("hotiron")) > 0) s += Mathf.Min(AugmentDefs.HotIronMax[L], AugmentDefs.HotIronPer[1] * e.AugHits);
        if((L = this.L("siege")) > 0 && IsPrey(e) && e.AugSiegeStart >= 0f && Time.time - e.AugSiegeLast <= 1f)
            s += Mathf.Min(AugmentDefs.SiegeMax[L], Mathf.Floor((Time.time - e.AugSiegeStart) / Mathf.Max(0.1f, AugmentDefs.SiegeEvery[1])) * AugmentDefs.SiegePer[1]);
        if(KwOn(Kw.Forge, 2)) s += Mathf.Min(AugmentDefs.SynForge2Max[1], AugmentDefs.SynForge2Per[1] * e.AugHits);
        if(KwOn(Kw.Hunt, 2) && IsPrey(e)) s += AugmentDefs.SynHunt2[1];
        return s;
    }
    // 받는 피해 (맞는 적 쪽)
    float TakenV3b(Enemy e)
    {
        float s = 0f; int L;
        if((L = this.L("shock")) > 0 && Time.time < e.AugShockUntil) s += AugmentDefs.ShockTaken[L];
        if((L = this.L("coldsnap")) > 0 && IsSlowed(e)) s += AugmentDefs.ColdsnapTaken[L];
        if((L = this.L("shatter")) > 0 && e.Frozen) s += AugmentDefs.ShatterTaken[L];
        bool prey = IsPrey(e);
        if((L = this.L("markprey")) > 0 && prey) s += AugmentDefs.MarkPrey[L];
        if((L = this.L("ambush")) > 0 && prey && e.AugAmbushed) s += AugmentDefs.AmbushTaken[L];
        if((L = this.L("drive")) > 0 && prey) s += AugmentDefs.DriveTaken[L] * (e.Frozen ? 2f : 1f);   // 12-02 사용자 승인: 사냥감 늘 + (언 사냥감 2배)
        s += AugSlowOverTaken(e);
        if(this.L("anvil") > 0) s += e.AugHeat;   // 모루
        s += ArtemisTaken(e);              // 아르테미스
        return s;
    }
    // 치명타 확률 + (그 적에 따라)
    float CritChanceV3b(Enemy e)
    {
        if(e == null) return 0f;
        float b = 0f; int L;
        if((L = this.L("sharpeye")) > 0 && !e.AugSeen) b += AugmentDefs.SharpEyeCC[L];
        if(this.L("weakspot") > 0 && IsPrey(e)) b += AugmentDefs.WeakCC[1];
        if(this.L("critbolt") > 0) b += AugmentDefs.CritBoltCC[1];
        if((L = this.L("icicle")) > 0 && IsSlowed(e)) b += AugmentDefs.IcicleCC[L];
        if(KwOn(Kw.Frost, 6) && e.Frozen) b += AugmentDefs.SynFrost6[1];
        if(this.L("apollo") > 0) b += AugmentDefs.ApolloCC[1];
        return b;
    }
    float CritDamageV3b(Enemy e)
    {
        int L;
        if(e != null && (L = this.L("weakspot")) > 0 && IsPrey(e)) return AugmentDefs.WeakCD[L];
        return 0f;
    }
    // 공격속도 + (전광석화 · 풀무질 · 단련 6)
    float AttackSpeedV3b()
    {
        float s = 0f; int L;
        if((L = this.L("swiftbolt")) > 0) s += Mathf.Min(AugmentDefs.SwiftboltMax[L], swiftUntil.Count * AugmentDefs.SwiftPer[1]);
        if((L = this.L("bellows")) > 0) s += Mathf.Min(AugmentDefs.BellowsMax[L], bellowsUntil.Count * AugmentDefs.BellowsPer[1]);
        if(Time.time < forge6Until) s += AugmentDefs.SynForge6[1];
        return s;
    }
    // 방어력 깎기 (Enemy.OnHit): 갑옷 부수기 · 담금질(언 적)
    public float ArmorMulV3(Enemy e)
    {
        if(!V3 || !loaded || !Active || e == null) return 1f;
        float m = 1f - e.AugArmorBreak;
        // 담금질: 언 적 방어력 - (12-02 사용자 "방어력 줄이는 걸로 — 후반부에 적 방어력을 올릴 거야")
        int L = this.L("temper");
        if(L > 0 && e.Frozen) m *= 1f - AugmentDefs.TemperArmor[L];
        return Mathf.Max(0f, m);
    }
    public float ArmorPenV3 => V3 && loaded && Active && KwOn(Kw.Forge, 4) ? AugmentDefs.SynForge4[1] : 0f;
    #endregion

    #region 처치 · 피격 · 매 프레임
    // 처치 (OnEnemyKilledV3 에서) — 효과로 죽은 적은 처치 효과를 다시 안 일으켜요
    void OnEnemyKilledV3b(Enemy enemy, bool byEffect)
    {
        bool wasPrey = IsPrey(enemy);
        preys.Remove(enemy);
        int L;
        // 헤카테: 처치마다 영혼 +1 (최대 300) · 모루: 열이 가장 가까운 적에게
        if(this.L("hecate") > 0 && Stack("hecate") < AugmentDefs.HecateMax[1]) AddStack("hecate", 1);
        AnvilPass(enemy);
        // 영혼 사냥꾼: 사냥감 처치 (보스는 10마리분) — 효과로 잡아도 세요 (처치 수)
        if((L = this.L("soulhunter")) > 0 && wasPrey) AddStack("soulhunter", enemy.IsBoss ? AugmentDefs.SoulHunterBoss[1] : 1f);
        if(byEffect) return;
        Vector3 at = enemy.transform.position;
        // 영혼 방전: 처치 시 확률로 번개가 옆 적 3마리에게 (죽은 적 최대 체력의 30%)
        if((L = this.L("souldischarge")) > 0 && Random.value < AugmentDefs.SoulDischarge[L]) {
            double per = enemy.EnemyHealth * (double)AugmentDefs.SoulDischargePct[1] / System.Math.Max(1e-9, enemy.NumberScale);
            BoltV3(null, at, per, AugmentDefs.SoulDischargeJumps.Int(1));
        }
        // 시간의 틈: 둘레 2칸 적 정지 (보스 제외 · 같은 적 3초에 1번)
        if((L = this.L("timerift")) > 0) {
            float r = AugmentDefs.RiftRadius[1] * AugmentDefs.Cell[1];
            foreach(var t in EnemiesInRadius(at, r)) AugStop(t, AugmentDefs.RiftSec[L] * DurMul);
        }
        // 단련 6: 10번 이상 맞은 적을 처치하면 3초간 공속 +20%
        if(KwOn(Kw.Forge, 6) && enemy.AugHits >= AugmentDefs.SynForge6Hits.Int(1)) forge6Until = Time.time + AugmentDefs.SynForge6Sec[1] * DurMul;
        // 사냥 6: 사냥감을 처치하면 체력 20% 이하 일반 적 모두 처형
        if(KwOn(Kw.Hunt, 6) && wasPrey) {
            int prev = effectDepth;
            effectDepth = 99;
            try {
                foreach(var t in AllEnemies()) {
                    if(t.IsBoss || t.EnemyHealth <= 0) continue;
                    if(t.CurrentHealth / t.EnemyHealth <= AugmentDefs.SynHunt6[1]) { RemasterFx.Burst(t.transform.position, 0.6f, Color.white); t.ForceKill(); }
                }
            } finally { effectDepth = prev; }
        }
    }
    // 영혼 사냥꾼 누적 (누적 주머니)
    float SoulHunterAccum(float capMul)
    {
        int L = this.L("soulhunter");
        return L > 0 ? Mathf.Min(AugmentDefs.SoulHunterCap[L] * capMul, AugmentDefs.SoulHunterPer[L] * Stack("soulhunter")) : 0f;
    }

    // 피격 (적이 우주선에 닿음 · 막아도) — AugmentEffects.FilterShieldLoss 에서
    void OnShipHitV3()
    {
        int L;
        // 서리 장막: 화면 전체 N초간 이동속도 -40% (보스 -20%)
        if((L = this.L("frostveil")) > 0) {
            frostVeilUntil = Time.time + AugmentDefs.FrostVeilSec[L] * DurMul;
            RemasterFx.Ring(ShipPos, 6f, new Color(0.6f, 0.9f, 1f, 0.6f), 0.4f);
        }
        // 반격: 밀쳐내기 고리 +N칸 · 밀린 적에게 남은 체력의 N% (보스 더 작게)
        if((L = this.L("counter")) > 0) {
            float r = Tuning.Get("hit_push_radius", 2.5f) + AugmentDefs.CounterRing.Int(L) * AugmentDefs.Cell[1];
            Vector3 c = ShipPos; c.z = 0f;
            var hitList = EnemiesInRadius(c, r);
            HitGuard.PushRing(c, r);
            foreach(var t in hitList) DamageCurHp(t, t.IsBoss ? AugmentDefs.CounterBoss[L] : AugmentDefs.CounterPct[L]);
        }
    }
    // 남은 체력의 N% 피해 (배율 · 방어 없이)
    void DamageCurHp(Enemy t, float ratio)
    {
        if(t == null || t._state == Enemy.EnemyState.dead) return;
        double raw = t.CurrentHealth * ratio / System.Math.Max(1e-9, t.NumberScale);
        rawHit = PoolOn;
        try { HitEffect(t, WeaponBase.ClampDamage(raw), 99); }
        finally { rawHit = false; }
    }

    void TickV3b(float dt)
    {
        boltBudget = Mathf.Min(AugmentDefs.BoltPerSec[1], boltBudget + AugmentDefs.BoltPerSec[1] * dt);
        boltLines = Mathf.Min(AugmentDefs.BoltLinesPerSec[1], boltLines + AugmentDefs.BoltLinesPerSec[1] * dt);
        float now = Time.time;
        swiftUntil.RemoveAll(t => t <= now);
        bellowsUntil.RemoveAll(t => t <= now);
        TickPrey(dt);
        TickLegend(dt);
    }
    #endregion
}
