using UnityEngine;

// 독 비행기: 10초마다 독탄을 여러 방향으로 뿌려요 (조준과 상관없이 계속 발사)
// 12-04 사용자 "독비행기가 목표지점으로 날라가면서 (비행기는 맵 밖으로 나가고) 목표지점에 독을 떨어트리는걸로":
//  탄 하나 = 작은 비행기 하나 (PoisonFlyer) — 예전 독탄이 터지던 자리를 목표로 날아가 그 위에서 독을 떨어뜨리고 그대로 화면 밖으로
//  Tuning poison_plane_fly 1 (0 = 예전 독탄) · 그림 px_pplane (tools/art/poison_plane.py)
public class PoisonPlane : WeaponBase
{
    public static PoisonPlane instance;

    [Header("#-----Shooting Point")]
    public Transform ShootingPoint;

    [HideInInspector] public int PoisonDamage;

    public bool extraBullet;
    public bool extraHit;
    public bool extraSizeOfPoisonArea;
    public bool Poison_canCrit;

    public float TimerAs;

    static readonly int[] Angles3 = { 300, 180, 60 };
    static readonly int[] Angles4 = { 0, 180, 90, 270 };

    protected override TraitsData.WeaponType TraitType => TraitsData.WeaponType.Poison;
    public override SideWeapon Side => SideWeapon.Poison;
    public override int BaseDamage => Balanced("poison", 25f);   // 무기 밸런스 (WeaponBase.LevelCurve)

    void Awake() => instance = this;

    public override void SetDamage() =>
        PoisonDamage = Balanced("poison", 25f);

    void Update()
    {
        TimerAs += Time.deltaTime * AugmentManager.AttackSpeedFactor * (1f + AugmentManager.Silver("pb_reload"));   // 실버 "독탄 장전" (역병 폭탄)   // 증강 공격속도(시간 가속·무거운 사슬·강철 장갑)만큼 빨리 차요 (2026-11-21 점검: 예전엔 안 먹었어요)
        if(TimerAs >= 10 * (1 - Trait(TraitsData.TraitsType.AttackSpeed))) {
            TimerAs = 0;
            long dmg = ClampDamage(HitDamage * (1.0 + AugmentManager.Silver("pb_power")));   // 실버 "맹독" (역병 폭탄)
            int pm = AugmentManager.WL("pb_more");   // 역병 살포: 독탄 +
            if(AugmentManager.Fused(AugmentDefs.FzPlague) && FireAimed((extraBullet ? 4 : 3) + (pm > 0 ? AugmentDefs.PbMore(pm) : 0), dmg)) return;   // 역병 폭탄: 적을 조준
            int spread = AugmentManager.WL("ps_spread");
            if(spread > 0) {
                // 살포 확장: 방향을 늘려 고르게 뿌려요 (180도 = 조준 방향)
                int n = (extraBullet ? 4 : 3) + spread;
                for(int i = 0; i < n; i++) CreateBullet(180 + Mathf.RoundToInt(360f * i / n), dmg);
            } else {
                foreach(int a in extraBullet ? Angles4 : Angles3)
                    CreateBullet(a, dmg);
            }
        }
    }

    public void CreateBullet(int angle) => CreateBullet(angle, HitDamage);

    // 합체 "역병 폭탄": 가까운 적들을 하나씩 노려서 쏴요.
    // 적보다 탄이 많으면 남는 탄은 그 적 주위(우주선 쪽 반원)에 둘러 떨어져요 (예전엔 한 자리에 겹쳐서 하나로 보였어요).
    // 노린 자리까지 날아가 터지고, 가다가 다른 적에 닿으면 그 전에 터져요. 화면에 적이 없으면 false (원래대로 쏴요)
    bool FireAimed(int count, long dmg)
    {
        Vector3 from = ShootingPoint.position;
        var targets = AugmentManager.NearestInRange(from, count);
        if(targets.Count == 0) return false;
        int t = targets.Count;
        float ring = Tuning.Get("plague_ring_radius", 1f);
        for(int i = 0; i < count; i++) {
            var e = targets[i % t];
            int rep = i / t;                                   // 이 적을 몇 번째로 노리는 탄인지 (0 = 적 자리)
            Vector3 aim = e.pos;
            if(rep > 0) {
                int extras = (count - 1 - i % t) / t;          // 이 적 주위로 가는 탄 수
                Vector3 toShip = from - e.pos;
                toShip.z = 0f;
                toShip = toShip.sqrMagnitude > 0.0001f ? toShip.normalized : Vector3.down;
                // 우주선 쪽 반원에 고르게 (적 뒤쪽은 가는 길에 적에 막혀서 피해요)
                float ang = extras <= 1 ? 75f : Mathf.Lerp(-75f, 75f, (rep - 1) / (float)(extras - 1));
                aim = e.pos + Quaternion.Euler(0f, 0f, ang) * toShip * ring;
            }
            Vector3 d = aim - from;
            d.z = 0f;
            if(d.sqrMagnitude < 0.0001f) d = Vector3.up * 0.01f;
            // 역병 폭탄은 비행기 없이 독 폭탄(px_plague)이 직접 날아가요 (12-04 사용자 "역병폭탄 지금 독비행기 날라가는데")
            PoisonBullet b = ObjectPoolBullet.Instance.GetPoolObject(PoolObjectTypeBullet.Poison).GetComponent<PoisonBullet>();
            b.BulletDamage = dmg;
            b.transform.position = from;
            // 독탄은 자기 아래(-up)로 날아가요
            b.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg - 90f);
            b.burstDistance = d.magnitude;
            b.gameObject.SetActive(true);
        }
        return true;
    }

    void CreateBullet(int angle, long dmg)
    {
        if(PoisonFlyer.On) {
            // 예전 독탄이 터지던 자리 = 그 방향(탄의 아래쪽)으로 화면 폭의 약 40% (PoisonBullet 과 같아요)
            Vector3 from = ShootingPoint.position;
            Vector3 dir = Quaternion.Euler(0, 0, angle) * transform.rotation * Vector3.down;
            Camera cam = Camera.main;
            float limit = cam != null ? 2f * cam.orthographicSize * cam.aspect / 2.3f : 3f;
            PoisonFlyer.Launch(from, from + dir * limit, dmg);
            return;
        }
        PoisonBullet b = ObjectPoolBullet.Instance.GetPoolObject(PoolObjectTypeBullet.Poison).GetComponent<PoisonBullet>();
        b.BulletDamage = dmg;
        b.transform.position = ShootingPoint.position;
        b.transform.rotation = Quaternion.Euler(0, 0, angle) * transform.rotation;
        b.burstDistance = -1f;   // 원래 거리에서 터져요
        b.gameObject.SetActive(true);
    }

    public override void DonShoot() => transform.rotation = Quaternion.identity;
    public override void NormalShooting() => Face(MouseWorld);
    // 자동 모드: 가장 가까운 적 쪽으로 (예전엔 자동 모드에서도 마지막 터치 방향으로만 쐈어요)
    public override void AutoShooting()
    {
        Enemy e = EnemyManager.Instance.FindCloseEnemy();
        if(e != null) Face(e.pos);
    }
}

// 독 비행기 한 대 (PoisonPlane 이 탄 하나 대신): 우주선에서 목표로 곧게 날아가 목표 위에서 독을 떨어뜨리고 (PoisonBullet.dropTime) 그대로 화면 밖으로 나가요
//  그림 = px_pplane 40칸 32방향 (한 칸 = 게임 2단위, 우주선과 같은 칸) · 그림자 = 같은 그림 검정 30% 를 오른쪽 아래로 (높이 나는 느낌)
//  빠르기 poison_plane_speed (칸/초) · 크기 fx_px_size_pplane
public class PoisonFlyer : MonoBehaviour
{
    static Sprite[] Frames => CombatPx.Frames("px_pplane", 40, 32, 8);
    public static bool On => CombatPx.On && Tuning.Get("poison_plane_fly", 1f) > 0f && Frames != null;

    Vector3 dir, target, shadowOff;
    long dmg;
    float speed, life;
    bool dropped;
    SpriteRenderer body, shadow;

    public static void Launch(Vector3 from, Vector3 to, long dmg)
    {
        from.z = 0f; to.z = 0f;
        var go = new GameObject("PoisonFlyer");
        go.transform.position = from;
        go.AddComponent<PoisonFlyer>().Init(from, to, dmg);
    }

    void Init(Vector3 from, Vector3 to, long damage)
    {
        Vector3 d = to - from;
        if(d.sqrMagnitude < 1e-6f) d = Vector3.up * 0.01f;
        dir = d.normalized;
        target = to;
        dmg = damage;
        speed = Mathf.Max(0.5f, Tuning.Get("poison_plane_speed", 4.5f));
        float s = CombatPx.Unit2 * CombatPx.Size("fx_px_size_pplane");
        shadowOff = new Vector3(3f, -4f, 0f) * s;   // 그림 3칸 오른쪽 · 4칸 아래 (미리보기와 같게)
        var f = Frames[CombatPx.Dir32(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f)];
        shadow = Make("Shadow", "Mine", 6, f, new Color(0f, 0f, 0f, 0.3f), s);
        body = Make("Plane", RemasterFx.FxLayer, 530, f, Color.white, s);
        Place(from);
    }

    SpriteRenderer Make(string name, string layer, int order, Sprite f, Color c, float s)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localScale = new Vector3(s, s, 1f);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = f;
        r.color = c;
        r.sortingLayerName = layer;
        r.sortingOrder = order;
        return r;
    }

    void Place(Vector3 p)
    {
        transform.position = p;
        if(shadow != null) shadow.transform.position = p + shadowOff;
    }

    void Update()
    {
        float step = speed * Time.deltaTime;
        Vector3 p = transform.position;
        // 목표 위를 지나는 그 프레임에 떨어뜨려요
        if(!dropped && Vector3.Dot(target - p, dir) <= step) {
            dropped = true;
            Drop();
        }
        Place(p + dir * step);
        life += Time.deltaTime;
        if((dropped && OffScreen(transform.position)) || life > 12f) Destroy(gameObject);
    }

    void Drop()
    {
        var go = ObjectPoolBullet.Instance != null ? ObjectPoolBullet.Instance.GetPoolObject(PoolObjectTypeBullet.Poison) : null;
        if(go == null) return;
        var b = go.GetComponent<PoisonBullet>();
        b.BulletDamage = dmg;
        b.transform.position = target;
        b.transform.rotation = Quaternion.identity;
        b.burstDistance = -1f;
        b.dropTime = Mathf.Max(0.01f, Tuning.Get("poison_drop_time", 0.2f));
        go.SetActive(true);
    }

    static bool OffScreen(Vector3 p)
    {
        Camera cam = Camera.main;
        if(cam == null) return true;
        Vector3 c = cam.transform.position;
        float h = cam.orthographicSize + 1.2f, w = cam.orthographicSize * cam.aspect + 1.2f;
        return Mathf.Abs(p.x - c.x) > w || Mathf.Abs(p.y - c.y) > h;
    }
}
