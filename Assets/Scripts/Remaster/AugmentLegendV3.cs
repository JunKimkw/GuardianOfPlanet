using UnityEngine;

// 증강 v3 5단계 (2026-12-02): 전설 8장 — 틀이 모두 달라요 (증강_재설계_v3.md '전설 8장의 틀')
//  아폴론 = 햇빛 표식 (치명타가 치명타를 부름) · 제우스 = 주기 창 · 보레아스 = 주기 화면 빙결 · 헤파이스토스 = 열 옮기기
//  아테나 = 쓰러질 때 버팀 · 헤카테 = 모아서 쓰기 · 크로노스 = 둘레 영역 · 아르테미스 = 체력 문턱
//  연출 (별자리 0.6초 반짝 등)은 8단계. 지금은 효과 + 최소 표시 (고리 · 반짝)
public static partial class AugmentDefs
{
    // 아폴론의 시선: 치명타를 맞은 적은 2초간 모든 적중이 확정 치명타 · 그 치명타 피해 +50% (보스 1초 · 같은 적 3초에 1번)
    public static readonly N3 ApolloSec = new N3("apollo_sec", 1f), ApolloBossSec = new N3("apollo_boss_sec", 1f), ApolloCD = new N3("apollo_cd", 0.5f), ApolloCool = new N3("apollo_cool", 3f);
    // 제우스의 분노: 15초마다 5초간 모든 적중이 번개
    public static readonly N3 ZeusEvery = new N3("zeus_every", 15f), ZeusSec = new N3("zeus_sec", 5f);
    // 보레아스의 숨결: 20초마다 화면 전체 3초간 빙결 (보스 1초 — 상태 이상 규칙)
    public static readonly N3 NorthEvery = new N3("north_every", 20f), NorthSec = new N3("north_sec", 3f);
    // 헤파이스토스의 모루: 같은 적 적중마다 그 적이 받는 피해 +2% (최대 +50%) · 죽으면 열이 가장 가까운 적에게
    public static readonly N3 AnvilPer = new N3("anvil_per", 0.02f), AnvilMax = new N3("anvil_max", 0.50f);
    // 아테나의 방벽: 실드가 0이 되면 1칸으로 버티고 화면의 일반 적 정리 (90초에 1번)
    public static readonly N3 BarrierCool = new N3("barrier_cool", 90f);
    // 헤카테의 계약: 처치마다 영혼 +1 (최대 300) · 영혼 10개마다 피해 +1% (누적 주머니) · 실드가 깎일 때 영혼 100개로 대신 막음
    public static readonly N3 HecateMax = new N3("hecate_max", 300), HecatePer = new N3("hecate_per", 0.01f), HecateBlock = new N3("hecate_block", 100);
    // 크로노스의 정지: 우주선 둘레 3칸에 들어온 적은 2초간 시간 정지 (적마다 1번 · 보스 1초)
    public static readonly N3 ChronosRadius = new N3("chronos_radius", 3f), ChronosSec = new N3("chronos_sec", 2f);
    // 아르테미스의 사냥: 체력이 절반 아래로 떨어진 적은 받는 피해 +40% · 보스는 그 순간 최대 체력의 10% 피해
    public static readonly N3 ArtemisLine = new N3("artemis_line", 0.5f), ArtemisTaken = new N3("artemis", 0.40f), ArtemisBoss = new N3("artemis_boss", 0.10f);
}

public partial class AugmentManager
{
    float zeusClock, zeusUntil = -1f, northClock, chronosCheck, barrierReadyAt;

    void ResetLegendState() { zeusClock = northClock = chronosCheck = 0f; zeusUntil = -1f; barrierReadyAt = 0f; }

    // 아폴론: 지금 확정 치명 창이 열린 적이면 true (BeforeHitV3 에서 · 직접 적중만)
    bool ApolloActive(Enemy e) => L("apollo") > 0 && e != null && Time.time < e.AugApolloUntil;
    // 치명타가 났을 때: 같은 적 3초에 1번 2초 창 (보스 1초)
    void ApolloMark(Enemy e)
    {
        if(L("apollo") <= 0 || e == null || Time.time < e.AugApolloCd) return;
        e.AugApolloCd = Time.time + AugmentDefs.ApolloCool[1];
        e.AugApolloUntil = Time.time + (e.IsBoss ? AugmentDefs.ApolloBossSec[1] : AugmentDefs.ApolloSec[1]) * DurMul;
        RemasterFx.Burst(e.transform.position, 0.5f, new Color(1f, 0.85f, 0.3f, 0.8f));
    }

    bool ZeusActive => L("zeus") > 0 && Time.time < zeusUntil;

    // 모루: 적중 굴림마다 열 +2% · 받는 피해 (TakenV3b)
    void AnvilHeat(Enemy e) { if(L("anvil") > 0) e.AugHeat = Mathf.Min(AugmentDefs.AnvilMax[1], e.AugHeat + AugmentDefs.AnvilPer[1]); }
    void AnvilPass(Enemy dead)
    {
        if(L("anvil") <= 0 || dead.AugHeat <= 0f) return;
        Enemy best = null; float bd = float.MaxValue;
        Vector3 p = dead.transform.position;
        foreach(var t in AllEnemies()) {
            if(t == dead) continue;
            float d = (t.transform.position - p).sqrMagnitude;
            if(d < bd) { bd = d; best = t; }
        }
        if(best == null) return;
        best.AugHeat = Mathf.Max(best.AugHeat, dead.AugHeat);
        RemasterFx.Line(p, best.transform.position, new Color(1f, 0.75f, 0.35f, 0.9f));
    }

    // 헤카테: 영혼 (스택 "hecate") · 누적 주머니 몫
    float HecateAccum() => L("hecate") > 0 ? Mathf.Floor(Stack("hecate") / 10f) * AugmentDefs.HecatePer[1] : 0f;
    // 실드가 깎일 때 영혼 100개로 대신 막음 (아이기스 · 수호 4 다음)
    bool HecateBlock()
    {
        if(L("hecate") <= 0 || Stack("hecate") < AugmentDefs.HecateBlock[1]) return false;
        AddStack("hecate", -AugmentDefs.HecateBlock[1]);
        RemasterFx.Ring(ShipPos, 1.6f, new Color(0.8f, 0.7f, 1f, 0.9f), 0.35f);
        return true;
    }

    // 아테나의 방벽 (v3): 90초에 1번 · 토스트 없이 (원칙 5)
    bool BarrierV3()
    {
        if(L("barrier") <= 0 || Time.time < barrierReadyAt) return false;
        barrierReadyAt = Time.time + AugmentDefs.BarrierCool[1];
        RemasterFx.Shockwave(ShipPos);
        int prev = effectDepth;
        effectDepth = 99;
        try { foreach(var t in AllEnemies()) if(!t.IsBoss) t.ForceKill(); }
        finally { effectDepth = prev; }
        return true;
    }

    // 아르테미스: 보스가 절반 아래로 떨어진 그 순간 최대 체력의 10% (한 번)
    void ArtemisCheck(Enemy e)
    {
        if(L("artemis") <= 0 || e == null || !e.IsBoss || e.AugArtemisDone || e.EnemyHealth <= 0) return;
        if(e.CurrentHealth / e.EnemyHealth >= AugmentDefs.ArtemisLine[1]) return;
        e.AugArtemisDone = true;
        RemasterFx.Burst(e.transform.position, 1.5f, new Color(0.9f, 0.93f, 1f, 0.9f));
        DamageMaxHp(e, AugmentDefs.ArtemisBoss[1]);
    }
    float ArtemisTaken(Enemy e) => L("artemis") > 0 && e.EnemyHealth > 0 && e.CurrentHealth / e.EnemyHealth < AugmentDefs.ArtemisLine[1] ? AugmentDefs.ArtemisTaken[1] : 0f;

    void TickLegend(float dt)
    {
        int L;
        // 제우스: 15초마다 5초간 모든 적중이 번개
        if(this.L("zeus") > 0) {
            zeusClock += dt;
            if(zeusClock >= AugmentDefs.ZeusEvery[1]) { zeusClock = 0f; zeusUntil = Time.time + AugmentDefs.ZeusSec[1] * DurMul; RemasterFx.Ring(ShipPos, 2f, new Color(1f, 1f, 0.8f, 0.9f), 0.4f); }
        }
        // 보레아스: 20초마다 화면 전체 빙결 (보스 1초 · 면역 규칙 그대로)
        if(this.L("northwind") > 0) {
            northClock += dt;
            if(northClock >= AugmentDefs.NorthEvery[1]) {
                northClock = 0f;
                RemasterFx.Ring(ShipPos, 8f, new Color(0.7f, 0.92f, 1f, 0.8f), 0.6f);
                foreach(var t in AllEnemies()) if(t.IsInRange) AugFreeze(t, AugmentDefs.NorthSec[1]);
            }
        }
        // 크로노스: 둘레 3칸에 들어온 적은 2초간 정지 (적마다 1번 · 보스 1초 + 면역)
        if((L = this.L("chronos")) > 0) {
            chronosCheck -= dt;
            if(chronosCheck <= 0f) {
                chronosCheck = 0.1f;
                float r = AugmentDefs.ChronosRadius[1] * AugmentDefs.Cell[1];
                foreach(var t in EnemiesInRadius(ShipPos, r)) {
                    if(t.AugChronosDone) continue;
                    t.AugChronosDone = true;
                    float secs = AugmentDefs.ChronosSec[1];
                    if(t.IsBoss) {
                        if(Time.time < t.AugFreezeImmuneUntil) continue;
                        secs = Mathf.Min(secs, AugmentDefs.BossCcMax[1]);
                        t.AugFreezeImmuneUntil = Time.time + secs + AugmentDefs.BossCcImmune[1];
                    }
                    t.Stun(secs);
                    RemasterFx.Burst(t.transform.position, 0.4f, new Color(1f, 0.85f, 0.4f, 0.7f));
                }
            }
        }
    }
}
