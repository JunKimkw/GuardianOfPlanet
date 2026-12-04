using System.Collections.Generic;
using UnityEngine;

public class DoubleGunBullet : Bullet
{
    public long bullet_Damage;
    public float bullet_BulletSpeedScale;

    // 합체 "분열 쌍발": 맞히면 주변 적 2마리에게 갈라져요
    [HideInInspector] public int splitGen;       // 몇 번 갈라진 탄인지 (총에서 쏜 탄은 0)
    [HideInInspector] public float rootSpeedScale;   // 쌍발총이 처음 쏜 탄의 탄속 배율 (갈라진 탄 속도는 항상 이걸 기준으로)
    [HideInInspector] public Enemy ignore;       // 갈라진 자리의 적은 다시 맞히지 않아요

    protected override PoolObjectTypeBullet PoolType => PoolObjectTypeBullet.Double;
    protected override TraitsData.WeaponType TraitType => TraitsData.WeaponType.DoubleGun;
    protected override float OffScreenMargin => 1f;

    SpriteRenderer sr;
    static readonly Color SplitColor = new Color(0.45f, 1f, 1f);

    Rigidbody2D rb;

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        StopPhysics();
        BeginMeasure();
#if UNITY_EDITOR
        SplitLag.alive++;
#endif
    }

#if UNITY_EDITOR
    void OnDisable() { SplitLag.alive--; }
#endif

    // 이동은 코드로만 해요. 충돌에서 밀려난 물리 속도가 남으면 탄이 엄청 빨라지거나 방향이 틀어졌어요
    // (갈라진 탄은 적과 겹친 자리에서 생겨서 밀려나며 속도가 붙었고, 풀에서 다시 꺼낸 탄도 예전 속도가 남아 있었어요)
    void StopPhysics()
    {
        if(rb == null) return;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }

    // 갈라진 탄은 하늘색 (총에서 쏜 탄은 원래 색)
    public void SetSplitLook()
    {
        if(sr != null) sr.color = splitGen > 0 ? SplitColor : Color.white;
    }

    void Update()
    {
#if UNITY_EDITOR
        long lagT0 = SplitLag.Now;
#endif
        StopPhysics();
        MoveForward(bullet_BulletSpeedScale);
        Measure();
        if(IsOffScreen()) DestroyBullet();
#if UNITY_EDITOR
        SplitLag.upd += SplitLag.Ms(lagT0);
        SplitLag.Tick();
#endif
    }

    // ---- 속도 측정 (에디터, tuning.txt 의 debug_split_log = 1 일 때): 실제로 움직인 거리로 잰 속도를 콘솔에 찍어요
    Vector3 measureFrom;
    float measureAge;
    bool measured;
    static float nextLogTime;

    public void BeginMeasure()
    {
        measureFrom = transform.position;
        measureAge = 0f;
        measured = false;
    }

    void Measure()
    {
#if UNITY_EDITOR
        if(measured) return;
        measureAge += Time.deltaTime;
        if(measureAge < 0.3f) return;
        measured = true;
        if(Tuning.Get("debug_split_log", 0f) < 0.5f || Time.realtimeSinceStartup < nextLogTime) return;
        nextLogTime = Time.realtimeSinceStartup + 0.5f;
        float real = Vector3.Distance(measureFrom, transform.position) / measureAge;
        float calc = BulletSpeed * SpeedMultiplier * (1f + bullet_BulletSpeedScale);
        Debug.Log($"[분열 측정] {(splitGen == 0 ? "쌍발총 탄" : splitGen + "번 갈라진 탄")}: 실제 {real:0.0}칸/초 (계산 {calc:0.0}칸/초, 탄속 배율 {bullet_BulletSpeedScale:0.00}, 게임 속도 x{Time.timeScale:0.#})");
#endif
    }

    public void setBulletStats(long damage, float bulletSpeedScale)
    {
        bullet_Damage = damage;
        bullet_BulletSpeedScale = bulletSpeedScale;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if(ignore != null && collision.gameObject == ignore.gameObject) return;
#if UNITY_EDITOR
        long lagT0 = SplitLag.Now;
        try {
#endif
        if(!Hit(collision.gameObject, bullet_Damage, PlayerCritDamage)) return;
#if UNITY_EDITOR
        SplitLag.hits++;
        SplitLag.hit += SplitLag.Ms(lagT0);
        long lagT1 = SplitLag.Now;
#endif
        collision.gameObject.TryGetComponent(out Enemy enemy);
        if(enemy != null) { Split(enemy); AugmentManager.WeaponHitEvent(SideWeapon.DoubleGun); }   // 종결 증강 게이지
#if UNITY_EDITOR
        SplitLag.split += SplitLag.Ms(lagT1);
#endif
        // 무한 분열: 가끔 사라지지 않고 계속 날아가요
        int endless = AugmentManager.WL("sd_endless");
        if(enemy != null && endless > 0 && AugmentManager.Fused(AugmentDefs.FzSplitDbl) && Random.value < AugmentDefs.SdEndless(endless)) {
            ignore = enemy;
            return;
        }
        DestroyBullet();
#if UNITY_EDITOR
        } finally { SplitLag.col += SplitLag.Ms(lagT0); }
#endif
    }

    void Split(Enemy from)
    {
        if(!AugmentManager.Fused(AugmentDefs.FzSplitDbl)) return;
        int more = AugmentManager.WL("sd_more");
        int maxGen = 1 + (more > 0 ? AugmentDefs.SdMore(more) : 0);
        if(splitGen >= maxGen) return;
        int accel = AugmentManager.WL("sd_accel");
        // 갈라진 탄 1발 피해: 갈라지기 전 탄의 70% (또 갈라지면 70%의 70%), 튕김 가속이면 85%
        float dmgMul = accel > 0 ? Tuning.Get("split_damage_accel", 0.85f) : Tuning.Get("split_damage", 0.7f);
        long dmg = WeaponBase.ClampDamage(bullet_Damage * (double)dmgMul);
        // 갈라진 탄 속도 = 원래 탄과 같음 (tuning.txt split_bullet_speed). 튕김 가속이면 그만큼 빨라져요
        float SplitSpeed = Tuning.Get("split_bullet_speed", 1f);
        // 기준은 바로 앞 탄이 아니라 쌍발총이 처음 쏜 탄이에요.
        // (예전엔 앞 탄 기준이라 튕김 가속이 갈라질 때마다 또 곱해져서 1.7배 → 2.9배 → 4.9배 → 8배로 점점 빨라졌어요)
        float speed = (1f + rootSpeedScale) * SplitSpeed * (accel > 0 ? 1f + AugmentDefs.SdAccel(accel) : 1f) - 1f;
        Vector3 at = from.transform.position;
#if UNITY_EDITOR
        SplitLag.splits++;
        long lagT0 = SplitLag.Now;
#endif
        RemasterFx.Burst(at, 0.25f, SplitColor);   // 갈라지는 자리 표시 (작게)
#if UNITY_EDITOR
        SplitLag.burst += SplitLag.Ms(lagT0);
        lagT0 = SplitLag.Now;
#endif

        // 목표: 조금 떨어진 적 2마리 (바로 붙은 적을 노리면 날아가는 게 안 보이고 순간이동처럼 보였어요)
        // 없으면 날아오던 방향 기준 좌우 V 자로 갈라져요
        float minDist = Tuning.Get("split_min_dist", 1.5f);
        var targets = AugmentManager.NearestInRange(at, 12, new HashSet<Enemy> { from });
        targets.RemoveAll(e => (e.transform.position - at).sqrMagnitude < minDist * minDist);
#if UNITY_EDITOR
        SplitLag.find += SplitLag.Ms(lagT0);
#endif
        float vAngle = Tuning.Get("split_v_angle", 30f);
        Vector3 heading = transform.up;
        // (2026-11-23 사용자: 합체는 거의 종결 무기라 어떤 상황에서도 쓸 만하게 (상황별 차이 줄이기)) 갈라질 다른 적이 없으면(보스 혼자 등) 빈 파편 수만큼 맞은 적에게 바로 박혀요 (파편 피해 × split_solo_mul)
        int missing = Mathf.Max(0, 2 - targets.Count);
        if(missing > 0 && from != null && from._state != Enemy.EnemyState.dead) {
            float solo = Tuning.Get("split_solo_mul", 0.8f);
            if(solo > 0f) {
                for(int i = 0; i < missing; i++)
                    from.OnHit(WeaponBase.ClampDamage(dmg * (double)solo), false, Random.Range(1, 101) <= Player.instance.FinalCriticalChance, Player.instance.FinalCriticalDamage, 0f, SideWeapon.DoubleGun);
                RemasterFx.Burst(at, 0.35f, SplitColor);
                return;
            }
        }
        for(int i = 0; i < 2; i++) {
            Vector3 dir = i < targets.Count
                ? (targets[i].transform.position - at)
                : Quaternion.Euler(0f, 0f, i == 0 ? vAngle : -vAngle) * heading;
            dir.z = 0f;
            if(dir.sqrMagnitude < 0.0001f) dir = Vector3.up;
            dir.Normalize();
            var b = ObjectPoolBullet.Instance.GetPoolObject(PoolObjectTypeBullet.Double).GetComponent<DoubleGunBullet>();
            b.isCritical = Random.Range(1, 101) <= Player.instance.FinalCriticalChance;
            b.isStunning = false;
            b.transform.position = at + dir * 0.25f;
            b.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            b.setBulletStats(dmg, speed);
            b.splitGen = splitGen + 1;
            b.rootSpeedScale = rootSpeedScale;
            b.ignore = from;
            b.SetSplitLook();
            b.gameObject.SetActive(true);
            b.BeginMeasure();
#if UNITY_EDITOR
            SplitLag.spawned++;
#endif
            // (예전엔 여기서 0.8칸짜리 선을 순식간에 그렸는데, 이게 엄청 빠른 탄처럼 보였어요. 뺐어요)
        }
    }
}

#if UNITY_EDITOR
// 분열 쌍발 렉 재기 (2026-12-05 사용자 "분열쌍발 증강 다 MAX로 찍으니까 렉이 많이 걸리니까") — 에디터만 · Tuning lag_log 1
//  분열 쌍발 탄이 맞히는 동안 1초마다 Editor.log 에 [분열 렉] 줄: 살아 있는 탄 · 1초 동안 분열 · 새 탄 · 맞힘 · 평균 프레임
//  ms = 그 1초 동안 쓴 시간 합: 충돌 처리 (= 맞힘 피해 + 분열) · 맞힘 피해 안의 [피해 숫자 + 맞는 소리 · 적중 증강] (Enemy.OnHit) · 분열 안의 [적 찾기 · 터짐 그림] · 탄 Update (움직이기)
//  스크립트 합이 평균 프레임보다 많이 작으면 나머지는 물리 · 그리기 쪽이에요
public static class SplitLag
{
    public static int alive, splits, spawned, hits, frames, lastFrame = -1;
    public static double col, hit, popup, augHit, split, find, burst, upd, frameSum;
    static float next;
    public static long Now => System.Diagnostics.Stopwatch.GetTimestamp();
    public static double Ms(long t0) => (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;

    // 탄 Update 마다 불러요 (프레임은 한 번만 세요)
    public static void Tick()
    {
        if(Time.frameCount != lastFrame) { lastFrame = Time.frameCount; frames++; frameSum += Time.unscaledDeltaTime * 1000.0; }
        float now = Time.realtimeSinceStartup;
        if(now < next) return;
        if(next > 0f && Tuning.Get("lag_log", 1f) > 0f && (splits > 0 || hits > 0))
            Debug.Log($"[분열 렉] 탄 {alive}개 · 1초에 분열 {splits} · 새 탄 {spawned} · 맞힘 {hits} · 평균 프레임 {frameSum / Mathf.Max(1, frames):0.0}ms ({frames}프레임)\n" +
                      $"  1초 동안 ms: 충돌 처리 {col:0.0} (맞힘 피해 {hit:0.0} [피해 숫자 · 소리 {popup:0.0} · 적중 증강 {augHit:0.0}] · 분열 {split:0.0} [적 찾기 {find:0.0} · 터짐 그림 {burst:0.0}]) · 탄 Update {upd:0.0}");
        next = now + 1f;
        splits = spawned = hits = frames = 0;
        col = hit = popup = augHit = split = find = burst = upd = frameSum = 0;
    }
}
#endif
