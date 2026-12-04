using UnityEngine;

// 새 픽셀 적 (2026-11-30 사용자: "베헤모스 그린 거 적용시켜 봐") — 1 베헤모스 행성 일반 적에 '베헤모스 새끼 짐승'
//  그림: Resources/PixelMob/mob_behemoth.png — 88×88 걷기 8장 가로 한 줄 (작업 폴더 tools/art/mob_behemoth.py). 머리가 아래
//  원래 적 프리팹은 그대로: 원래 그림(Body)은 끄고 새 그림을 얹어요. 매 프레임 Body 의 색(맞음·얼음·죽음 흐려짐)·그리는 순서를 따라가요
//  크기 = 우주선과 같은 픽셀 크기 (화면 세로 780칸 × pixel_mob_scale, 기본 2/3 → 그림 한 칸 = 게임 2단위). 바닥 그림자 · 마리마다 걸음 박자 다르게
//  pixel_mob 0 이면 원래 그림. 지금은 1 베헤모스 행성만 (테스트실 O 에서 배경을 베헤모스로 바꿔도 돼요)
//  2026-11-30 사용자 "베헤모스 두 번째 몬스터 → 더 다양하게, 4마리일 필요 없어, 원정에서도 다양하게":
//   원래 적 4종(능력치 자리)은 그대로 두고, 자리마다 몬스터 그림을 무작위로 골라요 (적이 다시 나올 때마다 새로 골라요)
//   Normal-1 (보통·느림) = 베헤모스 새끼 짐승 · 가시 고슴도치 / Normal-2 (약함·빠름) = 흙 도마뱀
//   Normal-3 (튼튼·느림) = 바위 골렘 · 돌 아르마딜로 / Normal-4 (보통·빠름) = 바위 멧돼지   (그림: tools/art/mob_gaia2.py · mob_export_kind.py)
public class PixelMob : MonoBehaviour
{
    const int Frames = 8, Dirs = 16;   // 그림 칸 크기는 그림 높이 ÷ 16방향 (2026-11-30 1.5배 → 128칸)   // 16방향 (반시계 22.5°씩, 0번 = 아래를 봄) × 8장 — 2026-11-30 "밑에서 올라오는 적이 뒤로 걷는 것 같아"
    const float ArtPpu = 780f / 19f;
    class Kind { public Sprite[] walk, die; public int dieN = Frames; }
    static readonly System.Collections.Generic.Dictionary<string, Kind> kinds = new System.Collections.Generic.Dictionary<string, Kind>();
    // 가이아 자리별 후보 (Normal-1 ~ 4)
    static readonly string[][] GaiaPool = {
        new[] { "behemoth", "hedgehog" },
        new[] { "lizard" },
        new[] { "golem", "armadillo" },
        new[] { "boar" },
    };
    // 2 아르테미스 (2026-11-30 사용자 "사슴왕 다듬고 아르테미스 넣어 줘" · tools/art/mob_planet_artemis2.py)
    //  Normal-1 보통·느림 = 달빛 늑대 · Normal-2 약함·빠름 = 달빛 버섯 정령 · Normal-3 튼튼·느림 = 큰 집게 사슴벌레 · Normal-4 보통·빠름 = 사냥 올빼미
    static readonly string[][] ArtemisPool = {
        new[] { "wolf" },
        new[] { "mushroom" },
        new[] { "stagbeetle" },
        new[] { "owl" },
    };
    static readonly System.Collections.Generic.Dictionary<int, string[][]> PlanetPools = new System.Collections.Generic.Dictionary<int, string[][]> {
        { 0, GaiaPool }, { 1, ArtemisPool },
    };
    public static bool HasArt(int planet) => PlanetPools.ContainsKey(planet);
    // 몬스터마다 능력치·크기 (2026-11-30 사용자 "내가 정한 능력치 안 지켜도 돼, 밸런스에 맞게"):
    //  체력 배율 · 빠르기(원래 프리팹 빠르기 대신) · 그림 크기. 체력 배율은 구간 평균이 1 이 되게 맞췄어요
    //  (앞 반 = Normal-1·2 반반 → 베헤모스·고슴도치·도마뱀 ¼·¼·½ · 뒤 반 = Normal-3·4 → 골렘·아르마딜로·멧돼지 ¼·¼·½). 골드·경험치도 체력 배율만큼
    //  Tuning mob_hp_<이름> · mob_spd_<이름> · mob_size_<이름>
    static readonly System.Collections.Generic.Dictionary<string, Vector3> Stats = new System.Collections.Generic.Dictionary<string, Vector3> {
        // (체력 배율, 빠르기, 크기)
        //  크기는 그림에 넣었어요 (tools/art/mob_gaia2.py BIG 1.5 × SIZE — 픽셀 크기를 우주선과 같게). 여기 크기는 더 고칠 때만 (기본 1)
        { "behemoth",  new Vector3(1.33f, 0.15f, 1f) },
        { "hedgehog",  new Vector3(1.07f, 0.17f, 1f) },
        { "lizard",    new Vector3(0.80f, 0.26f, 1f) },
        { "golem",     new Vector3(1.66f, 0.11f, 1f) },
        { "armadillo", new Vector3(0.98f, 0.21f, 1f) },
        { "boar",      new Vector3(0.68f, 0.24f, 1f) },
        // 아르테미스: 자리마다 한 종이라 앞 반(늑대·버섯) · 뒤 반(사슴벌레·올빼미) 평균이 1 이 되게. 빠르기는 가이아 같은 자리와 비슷하게
        { "wolf",       new Vector3(1.20f, 0.17f, 1f) },
        { "mushroom",   new Vector3(0.80f, 0.26f, 1f) },
        { "stagbeetle", new Vector3(1.30f, 0.12f, 1f) },
        { "owl",        new Vector3(0.70f, 0.24f, 1f) },
    };
    // 맞는 범위 (2026-11-30 사용자: "가이아 행성에서 히트박스가 작아서 잘 안 맞아"):
    //  원래 프리팹 충돌 범위는 예전 작은 그림 크기 (Normal-1 0.43×0.34 단위) 인데 새 그림은 약 0.9 단위 → 원래 충돌체를 그림에 맞춘 원으로 바꿔요
    //  지름 = 그림 몸 크기 (아래를 볼 때 폭·높이 평균, 굵은 선 포함 · 그림 칸) × mob_hitbox (기본 0.85) × 몬스터 크기
    //  몸 크기 = tools/art 내보낸 그림의 0번 방향 bbox. Tuning mob_hit_<이름> 으로 몬스터마다 따로 고쳐도 돼요
    static readonly System.Collections.Generic.Dictionary<string, float> ArtBody = new System.Collections.Generic.Dictionary<string, float> {
        { "behemoth", 56f }, { "hedgehog", 53.5f }, { "lizard", 46.5f }, { "golem", 63f },
        { "armadillo", 40.5f }, { "boar", 44f }, { "titan", 91.5f }, { "alpha", 84.5f },
        { "wolf", 54.5f }, { "mushroom", 36f }, { "stagbeetle", 51.5f }, { "owl", 45f }, { "stagking", 88.5f }, { "mothqueen", 105.5f },   // 아르테미스 (2026-11-30 내보낸 그림 0번 방향)
    };
    static float HitDiameterArt(string key)
    {
        float b = ArtBody.TryGetValue(key ?? "", out var v) ? v : 56f;
        return Tuning.Get("mob_hit_" + key, b) * Tuning.Get("mob_hitbox", 0.85f);
    }
    static float Stat(string key, int i)
    {
        var v = Stats.TryGetValue(key, out var x) ? x : new Vector3(1f, 0f, 1f);
        return i == 0 ? Tuning.Get("mob_hp_" + key, v.x) : i == 1 ? Tuning.Get("mob_spd_" + key, v.y) : Tuning.Get("mob_size_" + key, v.z);
    }
    // 보스 (2026-11-30 사용자 "관문 보스 게임에 넣어 줘"): 프리팹 이름 'Boss - N' → 그림. 가이아: Boss - 2 = 관문 보스 '대지의 거인' (titan, 192칸)
    public static string BossKeyFor(int planet, string name)
    {
        // 보스 번호로 (행성 k = 2k+1 중간 · 2k+2 관문). 그림이 있는 것만 · 2026-11-30 아르테미스 3 은빛 사슴왕 · 4 달 나방 여왕
        switch(BossNumber(name)) {
            case 1: return "alpha";
            case 2: return "titan";
            case 3: return "stagking";
            case 4: return "mothqueen";
        }
        return null;   // 2026-11-30 사용자 "가이아부터 보스 두 개 다 적용": Boss - 1 = 중간 보스 '베헤모스 우두머리' (alpha, 192칸 · tools/art/mob_bossmid2.py)
    }
    // 프리팹 'Boss - N' 의 N (행성 k 의 중간 보스 = 2k+1 · 관문 보스 = 2k+2). 없으면 -1
    public static int BossNumber(string name)
    {
        if(name == null) return -1;
        int i = name.IndexOf("Boss - ");
        if(i < 0) return -1;
        int n = 0, j = i + 7;
        while(j < name.Length && char.IsDigit(name[j])) { n = n * 10 + (name[j] - '0'); j++; }
        return j > i + 7 ? n : -1;
    }
    // 행성 planet 의 자리 slot (Normal-1 ~ 4 → 0~3) 후보. 픽셀 몬스터가 없는 행성은 null
    public static string[] PoolFor(int planet, int slot)
    {
        if(!PlanetPools.TryGetValue(planet, out var pools) || slot < 0 || slot >= pools.Length) return null;
        return pools[slot];
    }
    // 적 프리팹이 나오는 행성 (StageManager 의 스테이지 표에서 찾아요, 없으면 -1)
    public static int PlanetOfPrefab(Enemy prefab)
    {
        var sm = StageManager.instance;
        if(prefab == null || sm == null || sm.planets == null) return -1;
        for(int i = 0; i < sm.planets.Count; i++) {
            var ps = sm.planets[i];
            if(ps == null || ps.StagesOfThisPlanet == null) continue;
            foreach(var st in ps.StagesOfThisPlanet) {
                if(st == null) continue;
                if((st.enemiesPrefab != null && System.Array.IndexOf(st.enemiesPrefab, prefab) >= 0) || (st.bossPrefab != null && System.Array.IndexOf(st.bossPrefab, prefab) >= 0)) return i;
            }
        }
        return -1;
    }
    // 일반 적 프리팹 자리의 픽셀 몬스터 종류 (도감이 종류마다 칸을 만들어요). 보스 · 픽셀 그림 없는 행성은 null
    public static string[] KindsForPrefab(Enemy prefab)
    {
        if(prefab == null || prefab._typeofEnemy != Enemy.typeofEnemy.normal) return null;
        return PoolFor(PlanetOfPrefab(prefab), SlotOf(prefab.name));
    }
    public static int SlotOfName(string name) => SlotOf(name);
    static int SlotOf(string name)
    {
        int i = name.IndexOf("Normal - ");
        int slot = i >= 0 && i + 9 < name.Length ? name[i + 9] - '1' : -1;
        return slot >= 0 && slot < 4 ? slot : -1;
    }
    static bool On => Tuning.Get("pixel_mob", 1f) > 0f;

    // 적이 나올 때 (EnemyManager.createInfiniteEnemy · createEnemy): 몬스터를 고르고 체력·빠르기·보상을 그 몬스터에 맞춰요
    public static void AssignOnSpawn(Enemy e, Enemy prefab)
    {
        if(e == null || prefab == null || !On || e.IsBoss) return;
        var pool = PoolFor(RemasterUI.PgPlanet(), SlotOf(prefab.name));
        if(pool == null) return;
        string key = pool[Random.Range(0, pool.Length)];
        float hp = Stat(key, 0), spd = Stat(key, 1);
        e.EnemyHealth *= hp;
        e.enemy_Money = (long)System.Math.Max(1, e.enemy_Money * hp);
        e.Enemy_EXP = (int)System.Math.Max(1, e.Enemy_EXP * hp);
        if(spd > 0f && prefab.enemyMovingSpeed > 0f) e.enemyMovingSpeed *= spd / prefab.enemyMovingSpeed;
        SetKind(e, key);
    }
    // 그림만 정하기 (테스트실에서 종마다 하나씩)
    public static void SetKind(Enemy e, string key)
    {
        if(e == null) return;
        var m = e.GetComponent<PixelMob>() ?? e.gameObject.AddComponent<PixelMob>();
        m.KindName = key; m.pick = false; m.cur = null; m.forced = true;
    }
    bool forced;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { kinds.Clear(); }

    SpriteRenderer body, art, shadow, oldShadow;   // oldShadow = 원래 프리팹의 둥근 그림자 (두 겹이 돼서 숨겨요)
    SpriteRenderer[] oldParts;                      // 원래 그림 조각 (보스 다리 · 팔 등) — 모두 숨겨요
    Enemy enemy;
    float offset;
    bool dying, pick = true;
    Kind cur;
    public string KindName { get; private set; }

    static Kind Load(string key)
    {
        if(kinds.TryGetValue(key, out var k) && k != null && k.walk != null && k.walk[0] != null) return k;
        var tex = Resources.Load<Texture2D>("PixelMob/mob_" + key);
        if(tex == null) return null;
        tex.filterMode = FilterMode.Point;
        k = new Kind { walk = Cut(tex) };
        // 죽는 모션 Y = 사용자 타임라인 + 다듬기 (tools/art/mob_death_v5.py 의 frames_Y, 11장 · 25장/초 = 0.44초)
        //  0~40ms 온몸 하양 (+ 밀림) → 40~120ms 납작 → 튕겨 늘어나며 몸 색 돌아옴
        //  → 120~250ms 몸 색 픽셀 72개 (대부분 1칸) 가 몸 둘레로 튀었다 떨어짐 + 가운데 작은 회색 연기 → 250~440ms 반투명 잔상이 줄며 사라짐
        //  2026-11-30 사용자: 회색 연기 → 타임라인 (ChatGPT 표) → "네 방식대로" → "더 작게 더 많이, 범위 줄여". 장수는 그림 폭에서 읽어요. 화면 흔들림은 끔 (KillShake)
        var dt = Resources.Load<Texture2D>("PixelMob/mob_" + key + "_die");
        if(dt != null) {
            dt.filterMode = FilterMode.Point;
            k.dieN = Mathf.Max(1, dt.width / Mathf.Max(1, dt.height / Dirs));
            k.die = Cut(dt, k.dieN);
        }
        kinds[key] = k;
        return k;
    }

    // 나올 때 정해지지 않은 적 (예: 픽셀 켜기 전에 나온 적): 이름의 자리 → 후보 중 하나 (능력치는 그대로)
    string PickKey()
    {
        var bk = BossKeyFor(RemasterUI.PgPlanet(), gameObject.name);
        if(bk != null) return bk;
        int slot = SlotOf(gameObject.name);
        var pool = PoolFor(RemasterUI.PgPlanet(), slot) ?? PoolFor(RemasterUI.PgPlanet(), 0) ?? GaiaPool[0];
        return pool[Random.Range(0, pool.Length)];
    }

    void OnEnable() { if(!forced) pick = true; forced = false; }   // 풀에서 다시 나오면 새로 골라요 (나올 때 AssignOnSpawn 이 다시 정해요)

    // 줄 k(위에서부터) = 방향, 칸 i = 장 → [k * 8 + i]
    static Sprite[] Cut(Texture2D t, int n = Frames)
    {
        int Cell = Mathf.Max(1, t.height / Dirs);   // 16방향 줄
        int rows = Mathf.Max(1, t.height / Cell);
        var a = new Sprite[rows * n];
        for(int k = 0; k < rows; k++)
            for(int i = 0; i < n; i++)
                a[k * n + i] = Sprite.Create(t, new Rect(i * Cell, t.height - (k + 1) * Cell, Cell, Cell), new Vector2(0.5f, 0.5f), ArtPpu, 0, SpriteMeshType.FullRect);
        return a;
    }

    // 우주선 쪽을 보는 방향 줄
    int DirRow()
    {
        if(cur == null || cur.walk.Length < Dirs * Frames) return 0;
        var wm = WeaponManager.instance;
        Vector3 ship = wm != null && wm.mainWeapon != null ? wm.mainWeapon.transform.position : Vector3.zero;
        Vector3 f = ship - transform.position;
        if(f.sqrMagnitude < 1e-4f) return dir;
        float a = Mathf.Atan2(f.x, -f.y) * Mathf.Rad2Deg;   // 아래(0,-1)에서 반시계로 돌린 각
        int k = Mathf.RoundToInt(a / (360f / Dirs)) % Dirs;
        return k < 0 ? k + Dirs : k;
    }
    int dir;

    void Start()
    {
        var t = transform.Find("Body");
        body = t != null ? t.GetComponent<SpriteRenderer>() : null;
        if(body == null || Load("behemoth") == null) { Destroy(this); return; }
        enemy = GetComponent<Enemy>();
        var os = transform.Find("Shadow");
        oldShadow = os != null ? os.GetComponent<SpriteRenderer>() : null;
        var list = new System.Collections.Generic.List<SpriteRenderer>();
        // 보스만: 원래 그림 조각 (다리 · 머리 · 팔 · 날개 · 꼬리) 을 숨겨요 (일반 적은 Body · Shadow 뿐이고, 상태 효과 그림은 건드리지 않아요)
        //  2026-11-30 사용자 "이전 몬스터들이 같이 나와": 아르테미스 보스(Boss - 3 · 4)는 'Head' · 'Arm' 조각이 있어서 예전 머리가 그대로 보였어요 (가이아는 'Leg' 뿐)
        if(enemy != null && enemy.IsBoss)
            foreach(var r in GetComponentsInChildren<SpriteRenderer>(true)) {
                if(r == body || r == oldShadow) continue;
                string n = r.gameObject.name;
                if(n.StartsWith("Leg") || n.StartsWith("Head") || n.StartsWith("Arm") || n.StartsWith("Wing") || n.StartsWith("Tail") || n.StartsWith("Horn")) list.Add(r);
            }
        oldParts = list.ToArray();
        art = Make("PixelMob");
        shadow = Make("PixelMobShadow");
        offset = Random.value * 10f;
    }

    SpriteRenderer Make(string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        return go.AddComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        if(body == null || art == null) return;
        if(pick || cur == null) {
            if(pick || string.IsNullOrEmpty(KindName)) KindName = PickKey();
            pick = false;
            cur = Load(KindName) ?? Load("behemoth");
            if(cur == null) return;
        }
        var walk = cur.walk; var die = cur.die; int dieN = cur.dieN;
        // 죽으면 그 자리에 죽는 모션을 따로 띄우고 (적이 바로 회수돼도 끝까지), 이 그림은 숨겨요. 다시 나오면(풀) 원래대로
        bool dead = enemy != null && enemy._state == Enemy.EnemyState.dead;
        if(!dead) dir = DirRow();
        if(dead && !dying && art.enabled && die != null) {
            // 밀려나기 (pixel_mob_die_push 3 그림 칸, 0~50ms 강한 피격 동안 — 거의 제자리)
            var wm = WeaponManager.instance;
            Vector3 away = wm != null && wm.mainWeapon != null ? art.transform.position - wm.mainWeapon.transform.position : Vector3.up;
            away.z = 0f;
            away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.up;
            float wpa = art.transform.lossyScale.x / ArtPpu;   // 그림 한 칸 = 게임 몇 단위
            PixelMobDeath.Play(Row(die, dir, dieN), art.transform.position, art.transform.lossyScale.x, art.sortingLayerID, art.sortingOrder,
                away * Tuning.Get("pixel_mob_die_push", 3f) * wpa);
        }
        dying = dead;
        bool show = body.gameObject.activeInHierarchy && !(dead && die != null);
        art.enabled = shadow.enabled = show;
        if(body.enabled) body.enabled = false;
        if(oldShadow != null && oldShadow.enabled) oldShadow.enabled = false;
        if(oldParts != null) foreach(var r in oldParts) if(r != null && r.enabled) r.enabled = false;
        if(!show) return;
        int f = (int)((Time.time + offset) * Tuning.Get("pixel_mob_fps", 10f)) % Frames;
        art.sprite = shadow.sprite = walk[Mathf.Min(walk.Length - 1, dir * Frames + f)];
        art.color = body.color;
        shadow.color = new Color(0f, 0f, 0f, 0.28f * body.color.a);
        art.sortingLayerID = shadow.sortingLayerID = body.sortingLayerID;
        art.sortingOrder = body.sortingOrder;
        shadow.sortingOrder = body.sortingOrder - 1;
        var cam = Camera.main;
        float worldPerArt = (cam != null && cam.orthographic ? 2f * cam.orthographicSize / 780f : 1f / ArtPpu) * Tuning.Get("pixel_mob_scale", 2f / 3f);
        float parent = Mathf.Abs(transform.lossyScale.x);
        if(parent < 1e-4f) parent = 1f;
        float sc = worldPerArt * ArtPpu / parent * Stat(KindName, 2);   // 몬스터마다 크기 (골렘 1.4배 등)
        Vector3 c = body.bounds.center;
        art.transform.position = c;
        shadow.transform.position = c + new Vector3(4f, -5f, 0f) * worldPerArt * Stat(KindName, 2);
        art.transform.rotation = shadow.transform.rotation = Quaternion.identity;
        art.transform.localScale = shadow.transform.localScale = new Vector3(sc, sc, 1f);
        FitHit(c, HitDiameterArt(KindName) * worldPerArt * Stat(KindName, 2) / parent);
    }

    // 원래 충돌체 (몸에 붙은 것만) 를 그림 가운데 원으로 · 원래 값은 저장했다가 Off 에서 되돌려요
    struct HitOrig { public Collider2D c; public Vector2 off, size; public float r; public CapsuleDirection2D dir; }
    HitOrig[] hitOrig;
    float hitD = -1f; Vector2 hitOff;
    void FitHit(Vector3 worldCenter, float d)
    {
        if(Tuning.Get("mob_hitbox", 0.85f) <= 0f) { RestoreHit(); return; }   // 0 = 원래 충돌 범위
        if(hitOrig == null) {
            var cs = GetComponents<Collider2D>();
            hitOrig = new HitOrig[cs.Length];
            for(int i = 0; i < cs.Length; i++) {
                var h = new HitOrig { c = cs[i], off = cs[i].offset };
                if(cs[i] is CapsuleCollider2D cc) { h.size = cc.size; h.dir = cc.direction; }
                else if(cs[i] is BoxCollider2D bc) h.size = bc.size;
                else if(cs[i] is CircleCollider2D ci) h.r = ci.radius;
                hitOrig[i] = h;
            }
        }
        Vector2 off = transform.InverseTransformPoint(worldCenter);
        if(Mathf.Abs(d - hitD) < 0.01f && (off - hitOff).sqrMagnitude < 1e-4f) return;   // 바뀔 때만 (물리 모양 다시 만들기 줄이기)
        hitD = d; hitOff = off;
        foreach(var h in hitOrig) {
            if(h.c == null) continue;
            h.c.offset = off;
            if(h.c is CapsuleCollider2D cc) { cc.size = new Vector2(d, d); cc.direction = CapsuleDirection2D.Vertical; }
            else if(h.c is BoxCollider2D bc) bc.size = new Vector2(d, d) * 0.8862f;   // 같은 넓이의 네모
            else if(h.c is CircleCollider2D ci) ci.radius = d * 0.5f;
        }
    }
    void RestoreHit()
    {
        if(hitOrig == null) return;
        foreach(var h in hitOrig) {
            if(h.c == null) continue;
            h.c.offset = h.off;
            if(h.c is CapsuleCollider2D cc) { cc.size = h.size; cc.direction = h.dir; }
            else if(h.c is BoxCollider2D bc) bc.size = h.size;
            else if(h.c is CircleCollider2D ci) ci.radius = h.r;
        }
        hitOrig = null; hitD = -1f;
    }

    static Sprite[] Row(Sprite[] a, int k, int n = Frames)
    {
        var r = new Sprite[n];
        int b = a.Length >= (k + 1) * n ? k * n : 0;
        for(int i = 0; i < n; i++) r[i] = a[b + i];
        return r;
    }

    public void Off()
    {
        if(body != null) body.enabled = true;
        if(oldShadow != null) oldShadow.enabled = true;
        if(oldParts != null) foreach(var r in oldParts) if(r != null) r.enabled = true;
        RestoreHit();
        if(art != null) Destroy(art.gameObject);
        if(shadow != null) Destroy(shadow.gameObject);
        Destroy(this);
    }
}

// 죽는 모션 한 번 (따로 떨어진 오브젝트, 끝나면 사라져요)
public class PixelMobDeath : MonoBehaviour
{
    Sprite[] frames; SpriteRenderer sr; float t;
    Vector3 from, push;
    public static void Play(Sprite[] frames, Vector3 pos, float scale, int layer, int order, Vector3 push = default)
    {
        var go = new GameObject("PixelMobDeath");
        go.transform.position = pos;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var d = go.AddComponent<PixelMobDeath>();
        d.frames = frames;
        d.sr = go.AddComponent<SpriteRenderer>();
        d.sr.sortingLayerID = layer; d.sr.sortingOrder = order;
        d.sr.sprite = frames[0];
        d.from = pos; d.push = push;
    }
    void Update()
    {
        t += Time.deltaTime;
        float fps = Tuning.Get("pixel_mob_die_fps", 25f);
        int f = (int)(t * fps);
        if(f >= frames.Length) { Destroy(gameObject); return; }
        sr.sprite = frames[f];
        // 밀려나기: 하얀 두 장 동안 빠르게 → 멈춤 (그림 칸에 맞춰 반올림하지 않아도 2단위라 또렷해요)
        float k = Mathf.Clamp01(t / 0.05f);   // 50ms 안에 다 밀려나요 (타임라인 1단계)
        transform.position = from + push * (1f - (1f - k) * (1f - k));
    }
}

public partial class RemasterUI
{
    float pmNext;
    // 1 베헤모스 행성 일반 적에 새 픽셀 적 (PixelMob.cs, 2026-11-30)
    void UpdatePixelMob()
    {
        if(Time.unscaledTime < pmNext) return;
        pmNext = Time.unscaledTime + 0.25f;
        var em = EnemyManager.Instance;
        if(em == null || em.enemyData == null) return;
        bool on = Tuning.Get("pixel_mob", 1f) > 0f && PixelMob.HasArt(PgPlanet());   // 그림이 있는 행성만 (가이아 · 아르테미스)
        foreach(var e in em.enemyData) {
            if(e == null || e.IsBoss) continue;
            var m = e.GetComponent<PixelMob>();
            if(on && m == null) e.gameObject.AddComponent<PixelMob>();
            else if(!on && m != null) m.Off();
        }
        // 보스: 그림이 있는 보스만 (가이아 관문 보스 · 2026-11-30)
        if(em.bossData != null) foreach(var b in em.bossData) {
            if(b == null) continue;
            var m = b.GetComponent<PixelMob>();
            bool has = on && Tuning.Get("pixel_boss", 1f) > 0f && PixelMob.BossKeyFor(PgPlanet(), b.gameObject.name) != null;
            if(has && m == null) b.gameObject.AddComponent<PixelMob>();
            else if(!has && m != null) m.Off();
        }
    }
}
