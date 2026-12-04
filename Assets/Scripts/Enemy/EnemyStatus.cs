using System.Collections.Generic;
using UnityEngine;

// 적 상태이상 (증강: 독·둔화·빙결·기절). Enemy.cs 와 같은 클래스예요.
public partial class Enemy
{
    [System.NonSerialized] public int PoisonStacks;
    [System.NonSerialized] public float PoisonLeft;
    [System.NonSerialized] public float SlowAmount, SlowLeft;
    [System.NonSerialized] public bool Frozen;
    float poisonTimer;

    // ---- 증강 v3 상태 칸 (2026-12-02 4단계, AugmentStatusV3.cs 가 써요)
    //  적중 굴림은 적마다 0.25초에 1번 (그 사이 피해는 합쳐서 · 치명이 있었으면 치명) · 같은 적 적중 수도 그 굴림마다 1
    [System.NonSerialized] public float AugRollAt = -99f;          // 마지막 굴림 시각
    [System.NonSerialized] public long AugPendDmg;                  // 굴림 사이에 쌓인 적중 피해
    [System.NonSerialized] public bool AugPendCrit;
    [System.NonSerialized] public int AugHits;                      // 같은 적 적중 수 (달군 쇠 · 녹이기 · 담금질 · 풀무질 · 단련 2 · 6)
    [System.NonSerialized] public bool AugSeen;                     // 날카로운 눈: 첫 적중이 지났어요
    [System.NonSerialized] public float AugArmorBreak;              // 갑옷 부수기 (방어력 -비율)
    [System.NonSerialized] public float AugShockUntil;              // 감전 (받는 피해 +)
    [System.NonSerialized] public float AugFreezeImmuneUntil;       // 증강 빙결 면역 (풀린 뒤 2초 · 보스 8초)
    [System.NonSerialized] public float AugStopImmuneUntil;         // 시간의 틈 (같은 적 3초에 1번)
    [System.NonSerialized] public float AugSiegeStart = -1f, AugSiegeLast = -99f;   // 장기전: 사냥감을 맞히기 시작한 · 마지막 시각
    [System.NonSerialized] public bool AugAmbushed;                 // 매복으로 사냥감이 됨
    [System.NonSerialized] public float[] AugSlowAmt = new float[8], AugSlowLeft = new float[8];   // 증강 둔화 (출처마다 하나 · 합은 더해요)
    // 전설 (5단계): 아폴론 확정 치명 · 모루 열 · 크로노스 정지 한 번 · 아르테미스 보스 한 번
    [System.NonSerialized] public float AugApolloUntil, AugApolloCd, AugHeat;
    [System.NonSerialized] public bool AugChronosDone, AugArtemisDone;
    [System.NonSerialized] public Dictionary<int, float> AugOneLast;   // 규칙 일격 필살: 무기마다 마지막 적중 시각

    const int MaxPoisonStacks = 30;
    static readonly Color IceTint = new Color(0.6f, 0.9f, 1f);

    public bool IsBoss => _typeofEnemy == typeofEnemy.InfiniteStageBoss || _typeofEnemy == typeofEnemy.boss || _typeofEnemy == typeofEnemy.DungeonBoss;
    public bool IsPoisoned => PoisonStacks > 0 && PoisonLeft > 0;

    void ClearStatus()
    {
        PoisonStacks = 0;
        PoisonLeft = SlowLeft = SlowAmount = poisonTimer = 0;
        Frozen = false;
        holdAliveUntil = 0f;   // 풀에서 다시 나온 적은 붙잡힘 없이
        AugRollAt = -99f; AugPendDmg = 0; AugPendCrit = false; AugHits = 0; AugSeen = false; AugArmorBreak = 0f;
        AugShockUntil = AugFreezeImmuneUntil = AugStopImmuneUntil = 0f; AugSiegeStart = -1f; AugSiegeLast = -99f; AugAmbushed = false;
        AugApolloUntil = AugApolloCd = AugHeat = 0f; AugChronosDone = AugArtemisDone = false;
        if(AugOneLast != null) AugOneLast.Clear();
        for(int i = 0; i < AugSlowLeft.Length; i++) { AugSlowLeft[i] = 0f; AugSlowAmt[i] = 0f; }
    }

    public void AddPoison(int stacks, float seconds)
    {
        if(_state == EnemyState.dead) return;
        PoisonStacks = Mathf.Min(MaxPoisonStacks, PoisonStacks + stacks);
        PoisonLeft = Mathf.Max(PoisonLeft, seconds);
    }

    public void AddSlow(float amount, float seconds)
    {
        if(_state == EnemyState.dead) return;
        SlowAmount = Mathf.Clamp(Mathf.Max(SlowLeft > 0 ? SlowAmount : 0f, amount), 0f, 0.8f);
        SlowLeft = Mathf.Max(SlowLeft, seconds);
    }

    // 기절: 움직이지 않아요 (더 긴 쪽이 남아요)
    public void Stun(float seconds)
    {
        if(_state == EnemyState.dead || _state == EnemyState.reached) return;
        _state = EnemyState.stunned;
        stunLeft = Mathf.Max(stunLeft, seconds);
    }

    public void Freeze(float seconds)
    {
        if(_state == EnemyState.dead || _state == EnemyState.reached) return;
        Stun(seconds);
        Frozen = true;
        SetTint(IceTint);
    }

    // 안 죽게 붙잡기 (2026-12-05 사용자 "독안개 드론 종결은 묶인 적은 죽이지 말고 마지막에 터질 때 죽여줘 · 안 그러면 거미줄 위치가 바뀐다"):
    //  이 시각까지는 어떤 피해 · 처치로도 안 죽고 체력이 아주 조금 남아요 (피해 숫자는 그대로 떠요). 풀면 다음 한 대에 죽어요
    [System.NonSerialized] public float holdAliveUntil;
    public bool HoldAlive => Time.time < holdAliveUntil;
    double HoldKeep => System.Math.Min(CurrentHealth, System.Math.Max(1e-9, EnemyHealth * 1e-9));

    // 증강 효과로 바로 처치 (처형, 표식, 역병, 방벽)
    public void ForceKill()
    {
        if(_state == EnemyState.dead || !gameObject.activeInHierarchy) return;
        if(HoldAlive) { CurrentHealth = HoldKeep; return; }   // 붙잡힌 적은 풀릴 때까지 (독의 그물)
        if(AugmentManager.DebugNoDeath) { DamagePopup.Create(transform.position, CurrentHealth, true); return; }   // 테스트 모드: 즉사 대신 숫자만
        double left = CurrentHealth;
        CurrentHealth = 0;
        _state = EnemyState.dead;
        DamagePopup.Create(transform.position, left, true);
        EnemyManager.EnemyDead(this);
    }

    // Update 에서 불러요: 독 틱, 둔화 시간
    void TickStatus(float dt)
    {
        if(SlowLeft > 0) SlowLeft -= dt;
        for(int i = 0; i < AugSlowLeft.Length; i++) if(AugSlowLeft[i] > 0f) AugSlowLeft[i] -= dt;
        if(PoisonLeft > 0) {
            PoisonLeft -= dt;
            poisonTimer += dt;
            if(poisonTimer >= 0.5f) {
                poisonTimer -= 0.5f;
                if(AugmentManager.Instance != null) AugmentManager.Instance.PoisonTick(this);
            }
            if(PoisonLeft <= 0) PoisonStacks = 0;
        }
    }

    // 기절이 풀릴 때 얼어 있었으면 녹으면서 (빙하 폭발)
    void OnStunEnded()
    {
        if(!Frozen) return;
        Frozen = false;
        SetTint(baseTint);
        if(AugmentManager.Instance != null) AugmentManager.Instance.OnThaw(this);
    }

    float MoveFactor => AugmentManager.Instance != null ? AugmentManager.Instance.MoveFactor(this) : 1f;
}
