using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class Enemy : MonoBehaviour
{
    [SerializeField] public string id;

    [ContextMenu("Generate guid for id")]
    private void GenerateGuid()
    {
        id = System.Guid.NewGuid().ToString();
    }

    [Header("적 스탯")]
    public double EnemyHealth;   // double: 우주 단위(최대 약 10^308)까지
    public int Enemy_EXP;
    public long enemy_Money;
    public float StunResistence;

    public enum typeofEnemy { normal, boss, Dungeon, InfiniteStage, InfiniteStageBoss, DungeonBoss, LabMonster }
    [Header("적 정보")]
    [Space(5)]
    public PoolObjectTypeEnemy typePool;
    public PoolObjectTypeDungeon typeDungeonPool;
    public typeofEnemy _typeofEnemy;
    public Vector3 pos => transform.position;
    [System.NonSerialized] public Vector3 spawnPos;   // 나온 자리 (행성 실패 진단, 2026-11-25)
    [System.NonSerialized] public float spawnTime;
    public float enemyMovingSpeed;
    public EnemyState _state;

    [Header("추가 요소")]
    public Sprite RawImage;

    [Header("초기 스탯")]
    public InitialValues initialValue = new InitialValues();

    [Header("Slider")]
    public HealthbarBehaviour Healthbar;

    [Header("ISAttackble")]
    public bool IsInRange;

    [Header("#----X Offset")]
    public float XOffset;

    public enum EnemyState
    {
        moving,
        attacked,
        stunned,
        dead,
        reached
    }

    [Header("스폰지역")]
    public Vector3 startLocation;
    public float distance;

    [Header("채력바")]
    public double CurrentHealth;
    [System.NonSerialized] public double LastHitTotal;   // 마지막으로 받은 피해 (치명타·증강 배율 포함, 체력과 같은 단위)

    // 구간의 힘 배율 (원정 적만, RemasterBalance.NumberScale). 받는 피해에도 같은 배율이 곱해져요
    [System.NonSerialized] public double NumberScale = 1;

    //Stunned: 남은 스턴 시간(초). 스턴 중에 다시 맞으면 1초로 갱신
    float stunLeft;

    // 매 프레임 GetComponents 를 부르지 않게 한 번만 찾아 둬요
    Collider2D[] colliders;
    SpriteRenderer[] sprites;

    // 원정 차원 색조 / 보스 각성 크기 (풀로 돌아갈 때 원래대로)
    Color baseTint = Color.white;

    // 받는 피해 배율 (관문 보스 보호막 패턴 등)
    [System.NonSerialized] public float DamageTakenMul = 1f;
    // 방어력 (원정 적만, Armor.ForStage). 구간의 힘 배율을 곱하기 전 피해 단위
    [System.NonSerialized] public double Armor;
    // 개발용 연습장: 제자리에 멈춰 있는 적 (AugmentManager.DebugArena)
    [System.NonSerialized] public bool DebugFrozen;
    Vector3 baseScale;
    bool baseScaleSaved;

    //Range Related
    Vector3 screenPos;

    private void Awake()
    {
        colliders = GetComponents<Collider2D>();
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        initialValue.SetInitialValues(EnemyHealth, Enemy_EXP, enemy_Money, StunResistence, enemyMovingSpeed);
    }

    private void Start()
    {
        //Speed
        enemyMovingSpeed = initialValue.initialSpeed;
        //Collider and Sprites Default
        SetLocationandRoatation();
        CurrentHealth = EnemyHealth;
    }

    private void OnEnable()
    {
        ResetVisuals();
        ClearStatus();
        stunLeft = 0;
        //Speed
        enemyMovingSpeed = initialValue.initialSpeed;

        //Collider and Sprites Default
        SetLocationandRoatation();
        //Default
        _state = EnemyState.moving;

        //Healthbar Loc
        if(Healthbar != null) {
            Healthbar.slider.gameObject.SetActive(false);


            Healthbar.slider.transform.position = Camera.main.WorldToScreenPoint(transform.position + Healthbar.Offset);
        }
    }

    void Update()
    {
        TickStatus(Time.deltaTime);
        if(_state == EnemyState.moving && !DebugFrozen) {
            float move = Time.deltaTime * enemyMovingSpeed * MoveFactor;
            if(_typeofEnemy == typeofEnemy.normal || _typeofEnemy == typeofEnemy.Dungeon || _typeofEnemy == typeofEnemy.InfiniteStage)
                transform.position = Vector3.MoveTowards(transform.position, WeaponManager.instance.mainWeapon.transform.position, move);
            else {
                if(Vector3.Distance(WeaponManager.instance.mainWeapon.transform.position, transform.position) > Camera.main.orthographicSize / 1.2f)
                    transform.position = Vector3.MoveTowards(transform.position, WeaponManager.instance.mainWeapon.transform.position, move * 10);
                else
                    transform.position = Vector3.MoveTowards(transform.position, WeaponManager.instance.mainWeapon.transform.position, move);

            }
        } else if(_state == EnemyState.stunned) {
            stunLeft -= Time.deltaTime;
            if(stunLeft <= 0) {
                _state = EnemyState.moving;
                OnStunEnded();
            }
        }
        distanceBetween();

        screenPos = GameManager.instance.mainCamera.WorldToScreenPoint(transform.position);

        if(_typeofEnemy == typeofEnemy.boss || _typeofEnemy == typeofEnemy.InfiniteStageBoss || _typeofEnemy == typeofEnemy.DungeonBoss) {
            IsInRange = true;
        } else {
            IsInRange = screenPos.x > 0f && screenPos.x < Screen.width && screenPos.y > 0f && screenPos.y < Screen.height;
            // 행성: 우주선 둘레 planet_attack_range(화면 가로 반폭의 85%) 안에 들어와야 쏠 수 있어요
            //  (2026-11-25 사용자: 화력이 세면 적이 화면에 나오자마자 죽어서 쓸어 담는 느낌이 안 나요 → 적이 안쪽까지 걸어 들어오게)
            if(IsInRange && _typeofEnemy == typeofEnemy.normal && StageManager.instance != null && StageManager.instance.isInStage) {
                var cam = GameManager.instance.mainCamera;
                // (2026-11-25 사용자 A안) 원(세로 반높이 × 0.6) 대신 화면 가장자리에서 planet_attack_inset(1.2칸) 안쪽에 들어오면 쏴요.
                //  세로 화면이라 원이면 위아래 적만 약 3.8칸을 아무도 안 쏘는 채로 걸어왔어요 → 이제 어느 방향이든 들어와서 같은 거리만 걸으면 잡혀요
                //  planet_attack_inset 을 0 이하로 하면 예전 원 (planet_attack_range)
                float inset = Tuning.Get("planet_attack_inset", 1.2f);
                if(inset > 0f) {
                    Vector3 d = transform.position - cam.transform.position;
                    float hh = cam.orthographicSize, hw = hh * cam.aspect;
                    IsInRange = Mathf.Abs(d.x) <= hw - inset && Mathf.Abs(d.y) <= hh - inset;
                } else IsInRange = distance <= cam.orthographicSize * Tuning.Get("planet_attack_range", 0.6f);
            }
        }
        if(Healthbar != null) {
            Healthbar.SetHealth(EnemyHealth > 0 ? (float)(CurrentHealth / EnemyHealth) : 0f, 1f);
            Healthbar.slider.transform.position = Camera.main.WorldToScreenPoint(transform.position + Healthbar.Offset);
        }

    }

    public void SetLocationandRoatation()
    {
        startLocation = new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z);
        _state = EnemyState.moving;

        if(startLocation.x < 0) {
            this.gameObject.transform.rotation = Quaternion.Euler(0.0f, 180, 0.0f);
            if(Healthbar != null)
                Healthbar.Offset = new Vector3(-XOffset, Healthbar.Offset.y, Healthbar.Offset.z);
        } else {
            this.gameObject.transform.rotation = Quaternion.Euler(0.0f, 0.0f, 0.0f);
            if(Healthbar != null)
                Healthbar.Offset = new Vector3(0, Healthbar.Offset.y, Healthbar.Offset.z);
        }
    }

    // keepScale: 죽는 연출 동안은 크기를 그대로 (2026-11-25 사용자: 죽고 사라질 때 갑자기 커져요 — 작게·크게 바꾼 적이 죽는 순간 원래 크기로 돌아갔어요)
    //  크기는 연출이 끝나고 풀로 돌아갈 때 되돌려요 (EnemyDeathEffect)
    // 무기 전직 (2026-11-26, WeaponJob): 연타 쌓임 · 마지막으로 때린 무기 (처치 골드·경험치)
    [System.NonSerialized] public int jobComboWeapon = -1, jobComboStacks, lastHitWeapon = -1;

    public void SetEnemyToDefault(bool keepScale = false)
    {
        jobComboWeapon = -1; jobComboStacks = 0; lastHitWeapon = -1;
        DebugFrozen = false;
        EnemyHealth = initialValue.EnemyHealth;
        Enemy_EXP = initialValue.Enemy_EXP;
        enemy_Money = initialValue.enemy_Money;
        StunResistence = initialValue.StunResistence;
        enemyMovingSpeed = initialValue.initialSpeed;
        distance = 0;
        baseTint = Color.white;
        if(baseScaleSaved && !keepScale) transform.localScale = baseScale;
        DamageTakenMul = 1f;
        Armor = 0;
        NumberScale = 1;
        ClearStatus();
        if(TryGetComponent(out GateBossAbilities gate)) gate.enabled = false;
        ResetVisuals();
    }

    // 차원 색조와 크기 배율 적용 (생성 직후 EnemyManager 가 불러요)
    public void ApplyLook(Color tint, float scaleMul)
    {
        if(!baseScaleSaved) { baseScale = transform.localScale; baseScaleSaved = true; }
        transform.localScale = baseScale * scaleMul;
        baseTint = tint;
        foreach(var r in sprites)
            if(r != null && r.name != "Shadow") r.color = tint;
    }

    // 충돌 켜기 + 색 원래대로 (그림자는 반투명 검정)
    void ResetVisuals()
    {
        foreach(var c in colliders) c.enabled = true;
        foreach(var r in sprites)
            r.color = r.name != "Shadow" ? baseTint : new Color(0, 0, 0, 0.62f);
        StopAllCoroutines();
    }

    public void distanceBetween()
    {
        var ship = WeaponManager.instance != null ? WeaponManager.instance.mainWeapon : null;
        if(ship != null)
            distance = Vector3.Distance(ship.transform.position, pos);
        if(distance < 0.5f && _state != EnemyState.dead) {
            shelterReached();
        }
    }

    // 블랙홀에 붙잡혀 끌려가는 중이면 이 시각까지 우주선에 닿아도 피해를 안 줘요 (2026-11-20, 끌려가다 우주선을 스쳐 실드가 깎이던 문제)
    [System.NonSerialized] public float gravityUntil;
    public bool InGravity => Time.time < gravityUntil;

    public void shelterReached()
    {
        if(InGravity) return;
        EnemyManager.EnemyReached(this);
    }
    // armorPen: 방어 관통력 0~1 (Armor.Pen(무기), Armor.EffectPen, Armor.UltPen). 1 이면 방어 무시
    public void OnHit(long DealtDamage, bool Stunned, bool Critical, float CritDamage, float armorPen = 0f, SideWeapon src = SideWeapon.None)
    {
        // 이미 죽었거나(사라지는 중) 비활성인 적은 무시 (비활성 오브젝트에서 코루틴 시작 오류 방지)
        if(_state == EnemyState.dead || !gameObject.activeInHierarchy)
            return;

        // 증강: 치명타 다시 굴리기 + 피해 배율 (예전 계산: 독·부식·얼음 깨기 / 새 계산(aug_dmg_pool): 무기 직접 피해에 피해 · 누적 주머니)
        var aug = AugmentManager.Instance;
        bool pool = aug != null && aug.PoolOn;
        bool raw = aug != null && aug.TakeRawHit();   // 새 계산의 '최대 체력의 N%' 피해: 배율 · 방어 없이 그대로 (2026-12-01 증강 v3 1단계)
        AugmentManager.CurrentHitSrc = src;   // 규칙 일격 필살: 무기마다 첫 적중
        double augMul = aug != null && !raw ? aug.BeforeHit(this, ref Critical, ref CritDamage) : 1;
        // 무기 전직 (2026-11-26): 그 무기의 전직 레벨·고른 칸 (치명·치명 피해·관통을 바꾸고 피해 배율)
        int jobWeapon = WeaponJob.WeaponIndexOf(src);
        double jobMul = jobWeapon >= 0 ? WeaponJob.OnHit(this, jobWeapon, ref Critical, ref CritDamage, ref armorPen) : 1.0;
        if(jobWeapon >= 0) lastHitWeapon = jobWeapon;

        // 기본 피해(구간 배율 전) → 증강 효과(분열 등)에 넘겨요. 실제로 깎이는 피해는 구간 배율을 곱한 값
        long baseDamage = Critical ? (long)(DealtDamage * (2 + (double)CritDamage)) : DealtDamage;
        if(augMul != 1) baseDamage = WeaponBase.ClampDamage(baseDamage * augMul);
        if(jobMul != 1.0) baseDamage = WeaponBase.ClampDamage(baseDamage * jobMul);
        // 적중 피해 = 맞은 적 쪽 배율(받는 피해 · 보스 배율 · 방어) 전. 새 계산에선 증강 효과(번개 · 파편 등)가 이걸 바탕으로 해요
        //  (예전엔 다 곱한 피해를 넘겨서 효과가 다시 OnHit 을 지나며 배율을 두 번 받았어요)
        long hitDamage = baseDamage;
        if(!raw) {
            // 증강 '받는 피해' 주머니 (새 계산만, 부식 · 얼음 깨기)
            if(pool) { double taken = aug.TakenMul(this); if(taken != 1.0) baseDamage = WeaponBase.ClampDamage(baseDamage * taken); }
            if(DamageTakenMul != 1f) baseDamage = (long)(baseDamage * (double)DamageTakenMul);
            // 환생 트리 "보스 사냥꾼"
            if(_typeofEnemy == typeofEnemy.InfiniteStageBoss && aug != null)
                baseDamage = (long)(baseDamage * (double)aug.BossDamageMul);
            // 장비·능력치 '보스 피해' (2026-11-25): 보스·관문 보스에게만
            if(IsBoss) { double bm = EquipBalance.BossMul; if(bm != 1.0) baseDamage = WeaponBase.ClampDamage(baseDamage * bm); }
            // 합체 보스 추가 피해 (2026-11-24 사용자: 합체 보스 추가 피해 배율): 합체 무기가 보스를 때릴 때만
            if(src != SideWeapon.None && IsBoss) { double fb = AugmentManager.FusionBossMul(src); if(fb != 1.0) baseDamage = WeaponBase.ClampDamage(baseDamage * fb); }
            // 방어력 (2026-11-20): 치명타·배율을 다 곱한 뒤에 깎아요 → 큰 한 방일수록 덜 깎여요. 최소 1
            if(Armor > 0 && baseDamage > 0) {
                // 증강 v3 (4단계): 갑옷 부수기 · 담금질(언 적) = 방어력 깎기 · 단련 4 = 방어 관통 +
                double arm = Armor; float pen = armorPen;
                if(pool) { arm *= aug.ArmorMulV3(this); pen = global::Armor.Stack(pen, aug.ArmorPenV3); }   // 방어 관통 곱 (2026-12-04)
                baseDamage = System.Math.Max(1L, (long)global::Armor.Apply(baseDamage, arm, pen));
            }
        }
        double totalDamage = baseDamage * NumberScale;
        LastHitTotal = totalDamage;   // 저격총 "남는 피해 이월"이 읽어요 (2026-11-20)
        

        if(Stunned)
            Stunned = Random.Range(0, 101) >= StunResistence;

        // 보스는 위쪽 보스 체력 막대(BossHpUI.cs)로 보여 줘서 몸 위 작은 막대는 안 켜요 (2026-11-30 사용자 "바가 아직 뜨는데") · boss_hp_bar 0 이면 예전처럼
        if(Healthbar != null && !(IsBoss && RemasterUI.BossHpBarOn))
            Healthbar.slider.gameObject.SetActive(true);

#if UNITY_EDITOR
        long lagT0 = src == SideWeapon.DoubleGun ? SplitLag.Now : 0;   // 분열 쌍발 렉 재기 (DoubleGunBullet.cs SplitLag)
#endif
        DamagePopup.Create(this.transform.position, totalDamage, Critical);
        SoundManager.Instance.playEnemyHit();
#if UNITY_EDITOR
        if(lagT0 != 0) { SplitLag.popup += SplitLag.Ms(lagT0); lagT0 = SplitLag.Now; }
#endif

        //리마스터: 적중 증강 효과(분열 등)
        if(aug != null) {
            aug.OnEnemyHit(this, pool ? hitDamage : baseDamage, Critical);
#if UNITY_EDITOR
            if(lagT0 != 0) SplitLag.augHit += SplitLag.Ms(lagT0);
#endif
            if(_state == EnemyState.dead || !gameObject.activeInHierarchy) return;   // 효과가 먼저 처치했으면 끝
        }

        // 오프라인 진행 계산용 초당 피해 측정 (원정 적만, 넘친 피해 제외)
        if(_typeofEnemy == typeofEnemy.InfiniteStage || _typeofEnemy == typeofEnemy.InfiniteStageBoss)
            OfflineProgress.RecordDamage(System.Math.Min(totalDamage, CurrentHealth) / NumberScale);
        // 개발용: 무기별 DPS 기록 (테스트 모드에선 체력이 다시 차니까 피해 전부)
        DevTools.RecordHit((AugmentManager.DebugNoDeath ? totalDamage : System.Math.Min(totalDamage, CurrentHealth)) / NumberScale, IsBoss);

        // 처형: 남을 체력이 기준 이하면 바로 처치
        if(aug != null && !AugmentManager.DebugNoDeath && CurrentHealth - totalDamage > 0 && aug.ShouldExecute(this, CurrentHealth - totalDamage))
            totalDamage = CurrentHealth;

        // 개발용 테스트 모드: 체력이 다 닳으면 다시 채워요 (우주선에 닿아야 사라져요)
        // 연습장(2026-11-21 사용자 결정)은 적이 진짜 죽고 새로 나와요 (WeaponAugments.DebugArenaTick)
        if(AugmentManager.DebugNoDeath && CurrentHealth - totalDamage <= 0)
            CurrentHealth = EnemyHealth + totalDamage;

        // 붙잡힌 적 (독의 그물 · EnemyStatus.HoldAlive): 죽을 피해여도 체력이 아주 조금 남아요
        if(HoldAlive && CurrentHealth - totalDamage <= 0)
            totalDamage = System.Math.Max(0.0, CurrentHealth - HoldKeep);

        //Dead
        if(CurrentHealth - totalDamage > 0) {
            CurrentHealth -= totalDamage;
            //Stun
            if(Stunned) {
                _state = EnemyState.stunned;
                stunLeft = Mathf.Max(stunLeft, 1f);
            }
            StartCoroutine(DamagedEffect());
        } else if(CurrentHealth - totalDamage <= 0 && _state != EnemyState.dead) {
            _state = EnemyState.dead;
            EnemyManager.EnemyDead(this);
        }
    }

    IEnumerator DamagedEffect()
    {
        SetTint(Color.red);
        yield return new WaitForSeconds(0.25f);
        SetTint(Frozen ? IceTint : baseTint);
    }

    // 그림자(Circle)는 빼고 색 바꾸기
    void SetTint(Color c)
    {
        foreach(var r in sprites)
            if(r != null && (r.sprite == null || r.sprite.name != "Circle")) r.color = c;
    }

    public void EnemyDeath()
    {
        if(Healthbar != null)
            Healthbar.slider.gameObject.SetActive(false);

        enemyMovingSpeed = 0;
        foreach(var c in colliders) c.enabled = false;
        for(int i = 0; i < sprites.Length; i++)
            EnemyDeathEffect(sprites[i], i == sprites.Length - 1);

        SoundManager.Instance.Invoke("playEnemyDead", SoundManager.Instance.EnemyDamagedSFX.length);
    }

    public async void EnemyDeathEffect(SpriteRenderer sprite, bool isLast)
    {
        sprite.color = new Color(sprite.color.r, sprite.color.g, sprite.color.b, 1f);
        for(float f = 1f; f >= -0.1f; f -= 0.075f) {
            if(this == null || sprite == null) return;   // 플레이 종료·파괴 후 접근 오류 방지
            sprite.color = new Color(sprite.color.r, sprite.color.g, sprite.color.b, f);
            await Task.Delay(50);
        }
        if(this == null) return;
        if(isLast) {
            if(baseScaleSaved) transform.localScale = baseScale;   // 연출이 끝난 뒤 원래 크기로
            if(_typeofEnemy == typeofEnemy.Dungeon || _typeofEnemy == typeofEnemy.DungeonBoss) {
                ObjectPoolDungeon.Instance.CoolObject(gameObject, typeDungeonPool);
            } else {
                ObjectPoolEnemy.Instance.CoolObject(gameObject, typePool);
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if(collision.collider.tag == "MainWeapon")
            shelterReached();
    }
}
public class InitialValues
{
    public double EnemyHealth;

    public int Enemy_EXP;

    public long enemy_Money;

    public float StunResistence;

    public float initialSpeed;

    public void SetInitialValues(double health, int exp, long money, float stun, float speed)
    {
        EnemyHealth = health;
        Enemy_EXP = exp;
        enemy_Money = money;
        StunResistence = stun;
        initialSpeed = speed;
    }
}
