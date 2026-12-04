using System.Collections.Generic;
using UnityEngine;

// 새 픽셀 우주선 A '가디언' (2026-11-30 사용자: "A로 해줘, 게임에 넣어봐, 가운데 배치해야 해")
//  그림: Resources/PixelShip/ship_A.png — 작업 폴더 tools/art/ship_render.py sheet32 A 로 찍어요 (점 필터 · 압축 없음)
//   한 칸 88×88 · 가로 8칸 × 세로 12줄: 0~3줄 = 우주선 32방향 (반시계 11.25°씩, 0번 = 위) · 4~7줄 = 엔진 불꽃 1 · 8~11줄 = 불꽃 2 (깜빡임)
//   그림 가운데(44, 44) = 우주선 중심
//  기본총(= 우주선) 오브젝트에 붙어요. 원래 craftpix 그림(Plane)은 끄고, 돌지 않는 새 그림을 우주선 중심에 그려요
//   → 우주선 자리는 원래대로 (WeaponManager 가 정한 화면 가운데). 화면 픽셀에 맞춰 놓아서 픽셀 크기가 고르게 보여요
//   우주선이 적 쪽으로 돌면 가장 가까운 방향 그림으로 바꿔 끼워요 → 그림을 돌리지 않으니 픽셀이 안 깨지고, 빛은 늘 왼쪽 위
//  크기: 화면 세로 = 780칸 기준 × pixel_ship_scale (기본 2/3 → 그림 한 칸 = 게임 2단위). 카메라 크기를 따라 매 프레임 맞춰요
//  바닥 그림자 (오른쪽 아래 5·7칸, 검정 pixel_ship_shadow) — 바닥 바로 위·적 아래에 그려요 · 엔진 불꽃 두 장 번갈아
//  옆 무기의 craftpix 부품 그림(쌍발총·폭격기·유도탄·레이저·저격총·튕김총의 Plane / Gun / Tracking)은 새 우주선과 안 어울려서 숨겨요
//   (pixel_ship_parts 1 이면 보여요. 레이저 빛줄기 · 드론 · 탄은 그대로)
//  진화 (2026-11-30 사용자: "우주선 진화하면 할수록 멋지게" → "고정 말고 매 원정마다 일정 스테이지 달성하면 진화, 환생하면 다시 처음부터")
//   이번 원정의 지금 스테이지로 4단계: 관문을 넘으면 50 → 2 Mk.II · 150 → 3 Mk.III · 300 → 4 레전드 (pixel_ship_st2 / st3 / st4)
//   원정 스테이지는 원정 안에서 안 내려가요. 환생하면 1스테이지(출발 보너스가 있으면 그 스테이지)부터라 1단계로 돌아가요
//   그림 ship_A · ship_A2 · ship_A3 · ship_A4 (ship_render.py guardian(1~4)). 단계가 오르면 우주선이 한 번 커졌다 돌아오고 빛 고리 두 개
//   pixel_ship_stage 1~4 = 그 단계로 고정해서 보기 (0 = 스테이지로) · 개발 키 E = 단계 바꿔 보기
//  무기 장착 (2026-12-04 사용자: 강화 창 "장착형" + "실제 원정 · 행성 스테이지에서도 우주선에 장착되게")
//   출격 무기(AugmentManager.ShipMounts) 를 늘 대칭으로 겹쳐 그려요: 첫째(왼쪽 칸) = 코 옆 양쪽 · 둘째(오른쪽 칸) = 날개 뒤쪽 양쪽 · 추가 무기 = 등 가운데
//    (사용자 12-04 "왼쪽 쌍발총 · 오른쪽 폭격기로 비대칭인 우주선이 싫어" → previews/used/ship_mount_sym.png 2안 앞 · 뒤)
//   그림 Resources/PixelShip/wpn_<무기>_<F|B|C>.png (tools/art/weapon_ships.py sheets): 88×88 × 32방향, 가로 8 × 세로 4 (우주선과 같은 순서)
//   진화 단계와 상관없이 같은 그림 · 우주선 위(순서 +1) · 바닥 그림자도 같이. pixel_ship_mounts 0 = 안 그려요
//  pixel_ship 0 이면 모두 원래대로
public class PixelShip : MonoBehaviour
{
    const int Dirs = 32, Cell = 88;
    const float ArtPpu = 780f / 19f;            // 그림 칸 수 / 월드 1 (카메라 크기 9.5 에서 화면 세로 780칸)
    static readonly string[] PartNames = { "Plane", "Gun", "Tracking" };

    // 단계별 그림 (32방향 우주선 · 불꽃 두 장)
    class Set { public Sprite[] ship, flame1, flame2; }
    static readonly Set[] sets = new Set[5];
    static Sprite ringSprite;

    // 에디터는 도메인 리로드를 꺼 둬서 플레이마다 정적 값을 비워요 (그림을 다시 찍으면 새로 읽게)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { for(int i = 0; i < sets.Length; i++) sets[i] = null; ringSprite = null; DevStage = 0; LiveStage = 1; mountSets.Clear(); }

    // [개발] E 키 진화 시험 (2026-11-30 사용자 "진화 테스트키"): 누를 때마다 1 → 2 → 3 → 4 → 1 단계 (오를 때 진화 연출). 플레이를 다시 시작하면 원래대로
    public static int DevStage, LiveStage = 1;
    static readonly string[] StageNames = { "", "1단계 가디언", "2단계 가디언 Mk.II", "3단계 가디언 Mk.III", "4단계 레전드" };
    public static string DevNextStage()
    {
        DevStage = LiveStage >= 4 ? 1 : LiveStage + 1;
        return "우주선 진화 시험: " + StageNames[DevStage];
    }

    SpriteRenderer orig, body, flame, shadow, ring1, ring2;
    readonly SpriteRenderer[] mounts = new SpriteRenderer[3], mountShadows = new SpriteRenderer[3];
    readonly SideWeapon[] mountW = { SideWeapon.None, SideWeapon.None, SideWeapon.None };
    readonly Sprite[][] mountSet = new Sprite[3][];
    float mountNext;
    Set cur;
    int stage;
    float evolveT = -1f;
    readonly List<SpriteRenderer> hiddenParts = new List<SpriteRenderer>();
    float partsNext, groundNext;
    int groundLayer, groundOrder;
    bool groundKnown, logged;

    static Set LoadSet(int st)
    {
        st = Mathf.Clamp(st, 1, 4);
        var s = sets[st];
        if(s != null && s.ship[0] != null) return s;
        var tex = Resources.Load<Texture2D>(st <= 1 ? "PixelShip/ship_A" : "PixelShip/ship_A" + st);
        if(tex == null) return st > 1 ? LoadSet(1) : null;
        tex.filterMode = FilterMode.Point;
        s = new Set { ship = new Sprite[Dirs], flame1 = new Sprite[Dirs], flame2 = new Sprite[Dirs] };
        for(int k = 0; k < Dirs; k++) {
            int c = k % 8, r = k / 8;
            s.ship[k] = Cut(tex, c, r); s.flame1[k] = Cut(tex, c, r + 4); s.flame2[k] = Cut(tex, c, r + 8);
        }
        sets[st] = s;
        return s;
    }

    // 소행성대 화면(AsteroidUI)이 쓰는 우주선 그림: 지금 진화 단계의 위쪽(0번) 그림 + 불꽃 두 장 (2026-11-30)
    public static bool UiSprites(out Sprite ship, out Sprite flame1, out Sprite flame2)
    {
        var s = LoadSet(StageNow());
        ship = s != null ? s.ship[0] : null;
        flame1 = s != null ? s.flame1[0] : null;
        flame2 = s != null ? s.flame2[0] : null;
        return ship != null;
    }

    // 위에서부터 row 번째 줄 · col 번째 칸 (텍스처 좌표는 아래가 0)
    static Sprite Cut(Texture2D tex, int col, int row)
    {
        var rect = new Rect(col * Cell, tex.height - (row + 1) * Cell, Cell, Cell);
        var s = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), ArtPpu, 0, SpriteMeshType.FullRect);
        s.name = tex.name + "_" + row + "_" + col;
        return s;
    }

    // 진화 단계: 이번 원정의 지금 스테이지가 관문을 넘었나 (pixel_ship_stage 1~4 면 고정, 개발 키 E 가 먼저)
    static int StageNow()
    {
        if(DevStage >= 1) return DevStage;
        int force = Mathf.RoundToInt(Tuning.Get("pixel_ship_stage", 0f));
        if(force >= 1) return Mathf.Clamp(force, 1, 4);
        int s = InfiniteStage.Instance != null ? InfiniteStage.Instance.CurrentStage : 1;
        if(s > Tuning.Get("pixel_ship_st4", 300f)) return 4;
        if(s > Tuning.Get("pixel_ship_st3", 150f)) return 3;
        if(s > Tuning.Get("pixel_ship_st2", 50f)) return 2;
        return 1;
    }

    // 진화 빛 고리 (픽셀 원 두 줄: 안쪽 흰색 · 바깥 하늘색)
    static Sprite RingSprite()
    {
        if(ringSprite != null) return ringSprite;
        const int N = 48;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[N * N];
        for(int y = 0; y < N; y++)
            for(int x = 0; x < N; x++) {
                float dx = x + 0.5f - N / 2f, dy = y + 0.5f - N / 2f, d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * N + x] = d >= 20.5f && d < 21.7f ? new Color32(255, 255, 255, 255)
                              : d >= 21.7f && d < 23.2f ? new Color32(127, 246, 255, 255) : new Color32(0, 0, 0, 0);
            }
        t.SetPixels32(px); t.Apply();
        ringSprite = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), ArtPpu, 0, SpriteMeshType.FullRect);
        return ringSprite;
    }

    void Start()
    {
        stage = StageNow();
        cur = LoadSet(stage);
        if(cur == null) { Destroy(this); return; }
        var p = transform.Find("Plane");
        orig = p != null ? p.GetComponent<SpriteRenderer>() : null;
        body = Make("PixelShip");
        flame = Make("PixelShipFlame");
        shadow = Make("PixelShipShadow");
        ring1 = Make("PixelShipRing1"); ring2 = Make("PixelShipRing2");
        ring1.enabled = ring2.enabled = false;
        for(int i = 0; i < 3; i++) { mounts[i] = Make("PixelShipMount" + i); mountShadows[i] = Make("PixelShipMountShadow" + i); mounts[i].enabled = mountShadows[i].enabled = false; }
    }

    SpriteRenderer Make(string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        return go.AddComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        if(body == null) return;
        if(orig != null && orig.enabled) orig.enabled = false;   // 원래 그림은 매 프레임 꺼요 (다른 코드가 다시 켜도)

        // 진화: 단계가 바뀌면 그림 바꾸기 (오르면 연출)
        int st = StageNow();
        if(st != stage) {
            var set = LoadSet(st);
            if(set != null) { if(st > stage) evolveT = 0f; stage = st; cur = set; }
        }
        LiveStage = stage;

        // 방향: 우주선(무기)이 돈 각도 → 가장 가까운 그림
        float z = transform.eulerAngles.z;
        int k = Mathf.RoundToInt(z / (360f / Dirs)) % Dirs;
        if(k < 0) k += Dirs;
        int layer = orig != null ? orig.sortingLayerID : SortingLayer.NameToID("Weapons");
        int order = orig != null ? orig.sortingOrder : 0;
        // 12-04 사용자 "탄들이 나갈 때 비행기보다 아래에서 나오는 걸로 · 비행기 위에 탄이 있으니까 이상해": 우주선을 탄 층(Bullets) 맨 위 쪽으로
        //  (우리 탄 · 효과는 Bullets 40~560) · pixel_ship_over_bullets 0 = 예전 (원래 무기 그림 층)
        if(Tuning.Get("pixel_ship_over_bullets", 1f) > 0f) { layer = SortingLayer.NameToID(RemasterFx.FxLayer); order = Tuning.GetInt("pixel_ship_order", 600); }
        body.sprite = cur.ship[k];
        body.sortingLayerID = layer; body.sortingOrder = order;
        bool second = ((int)(Time.unscaledTime * Tuning.Get("pixel_ship_flame_fps", 12f))) % 2 == 1;
        flame.sprite = second ? cur.flame2[k] : cur.flame1[k];
        flame.sortingLayerID = layer; flame.sortingOrder = order - 1;

        // 크기: 화면 세로 = 780칸 (1080×2340 폰에서 한 칸 = 3픽셀 = 게임 3단위). 카메라 크기·부모(무기) 크기와 상관없이 늘 같아요
        //  (2026-11-30 shot_req_109: 월드 크기로 놓았더니 미리보기의 1.73배로 컸어요)
        var cam = Camera.main;
        // 2/3 = 그림 한 칸이 게임 2단위 → 폰(1080×2340)에서 딱 2픽셀, 에디터 게임 창(571×1237)에서 거의 1픽셀이라 선명해요
        //  (2026-11-30: 1 은 "너무 커", 칸 수를 줄인 34칸 그림은 "너무 흐릿" → 50칸 그림을 2/3 로)
        float user = Tuning.Get("pixel_ship_scale", 2f / 3f);
        float worldPerArt = (cam != null && cam.orthographic ? 2f * cam.orthographicSize / 780f : 1f / ArtPpu) * user;
        float parent = Mathf.Abs(transform.lossyScale.x);
        if(parent < 1e-4f) parent = 1f;
        float sc = worldPerArt * ArtPpu / parent;
        if(!logged) {
            logged = true;
            Debug.Log($"[픽셀 우주선] 카메라 크기 {(cam != null ? cam.orthographicSize : 0f):0.##} · 무기 크기 {parent:0.###} · 화면 {Screen.width}x{Screen.height} · 한 칸 = 화면 {Screen.height / 780f:0.###}px");
        }

        // 자리: 우주선 중심 (화면 픽셀에 맞춰요) · 돌지 않게
        Vector3 c = Snap(transform.position);
        Place(body.transform, c, sc);
        Place(flame.transform, c, sc);

        // 진화 연출: 우주선이 한 번 커졌다 돌아오고(0.35초) 빛 고리 두 개가 퍼져요(0.6초)
        if(evolveT >= 0f) {
            evolveT += Time.unscaledDeltaTime;
            float pop = evolveT < 0.35f ? 1f + 0.25f * Mathf.Sin(Mathf.PI * evolveT / 0.35f) : 1f;
            Place(body.transform, c, sc * pop);
            Place(flame.transform, c, sc * pop);
            Ring(ring1, c, sc, evolveT, layer, order + 1);
            Ring(ring2, c, sc, evolveT - 0.15f, layer, order + 1);
            if(evolveT > 0.9f) { evolveT = -1f; ring1.enabled = ring2.enabled = false; }
        }

        // 바닥 그림자: 오른쪽 아래 5·7칸, 바닥 바로 위 (적 아래)
        float sa = Tuning.Get("pixel_ship_shadow", 0.3f);
        shadow.enabled = sa > 0f;
        if(shadow.enabled) {
            FindGround();
            shadow.sprite = cur.ship[k];
            shadow.color = new Color(0f, 0f, 0f, sa);
            if(groundKnown) { shadow.sortingLayerID = groundLayer; shadow.sortingOrder = groundOrder + 1; }
            else { shadow.sortingLayerID = SortingLayer.NameToID("Map"); shadow.sortingOrder = 0; }
            Place(shadow.transform, c + new Vector3(5f, -7f, 0f) * worldPerArt, sc);
        }

        // 무기 부품: 우주선과 같은 방향 그림 · 같은 자리 · 같은 크기 (진화 연출 때 같이 커져요)
        float popNow = evolveT >= 0f && evolveT < 0.35f ? 1f + 0.25f * Mathf.Sin(Mathf.PI * evolveT / 0.35f) : 1f;
        UpdateMounts();
        for(int i = 0; i < 3; i++) {
            var set = mountSet[i];
            bool on = set != null && set[k] != null;
            if(mounts[i] == null) { if(!on) continue; mounts[i] = Make("PixelShipMount" + i); mountShadows[i] = Make("PixelShipMountShadow" + i); }   // Hot Reload 로 Start 가 안 불렸을 때
            mounts[i].enabled = on;
            mountShadows[i].enabled = on && shadow.enabled;
            if(!on) continue;
            mounts[i].sprite = set[k];
            mounts[i].sortingLayerID = layer; mounts[i].sortingOrder = order + 1;
            Place(mounts[i].transform, c, sc * popNow);
            if(mountShadows[i].enabled) {
                mountShadows[i].sprite = set[k];
                mountShadows[i].color = shadow.color;
                mountShadows[i].sortingLayerID = shadow.sortingLayerID; mountShadows[i].sortingOrder = shadow.sortingOrder;
                Place(mountShadows[i].transform, shadow.transform.position, sc);
            }
        }

        UpdateParts();
    }

    // ---- 무기 장착 그림
    static readonly Dictionary<string, Sprite[]> mountSets = new Dictionary<string, Sprite[]>();

    // 그림 파일 이름의 무기 이름 (강화 창 아이콘 icon_<이름> 도 같아요)
    public static string WeaponKey(SideWeapon w)
    {
        switch(w) {
            case SideWeapon.DoubleGun: return "double";
            case SideWeapon.Bomber: return "bomber";
            case SideWeapon.TrackingGun: return "tracking";
            case SideWeapon.Poison: return "poison";
            case SideWeapon.Orbital: return "orbital";
            case SideWeapon.Lazer: return "lazer";
            case SideWeapon.StrLaser: return "strlaser";
            case SideWeapon.Sniper: return "sniper";
            case SideWeapon.BounceGun: return "bounce";
            case SideWeapon.Meteor: return "meteor";
        }
        return null;
    }

    // 새 무기 창(WeaponPickUI)이 쓰는 위를 보는(0번) 부품 그림. slot 0 = 코 옆 · 1 = 날개 뒤 · 2 = 등 가운데
    public static Sprite MountSprite(SideWeapon w, int slot)
    {
        var a = slot >= 0 && slot < 3 ? LoadMount(w, slot) : null;
        return a != null ? a[0] : null;
    }

    static Sprite[] LoadMount(SideWeapon w, int slot)
    {
        var key = WeaponKey(w);
        if(key == null) return null;
        string n = "wpn_" + key + "_" + "FBC"[slot];
        if(mountSets.TryGetValue(n, out var cached)) return cached;
        var tex = Resources.Load<Texture2D>("PixelShip/" + n);
        Sprite[] arr = null;
        if(tex != null) {
            tex.filterMode = FilterMode.Point;
            arr = new Sprite[Dirs];
            for(int k = 0; k < Dirs; k++) arr[k] = Cut(tex, k % 8, k / 8);
        }
        mountSets[n] = arr;
        return arr;
    }

    // 출격 무기가 바뀌면 그림 바꾸기 (0.25초마다)
    void UpdateMounts()
    {
        if(Time.unscaledTime < mountNext) return;
        mountNext = Time.unscaledTime + 0.25f;
        var want = new SideWeapon[3];
        var am = AugmentManager.Instance;
        if(am != null && Tuning.Get("pixel_ship_mounts", 1f) > 0f) am.ShipMounts(want);
        else want[0] = want[1] = want[2] = SideWeapon.None;
        for(int i = 0; i < 3; i++) {
            if(want[i] == mountW[i] && (want[i] == SideWeapon.None || mountSet[i] != null)) continue;
            mountW[i] = want[i];
            mountSet[i] = want[i] == SideWeapon.None ? null : LoadMount(want[i], i);
        }
    }

    // 빛 고리 하나: t 0~0.6초 동안 0.5배 → 2.6배로 퍼지며 흐려져요
    void Ring(SpriteRenderer r, Vector3 c, float sc, float t, int layer, int order)
    {
        float p = Mathf.Clamp01(t / 0.6f);
        r.enabled = t >= 0f && p < 1f;
        if(!r.enabled) return;
        r.sprite = RingSprite();
        r.sortingLayerID = layer; r.sortingOrder = order;
        float e = 1f - (1f - p) * (1f - p);   // 처음엔 빠르게
        Place(r.transform, c, sc * Mathf.Lerp(0.5f, 2.6f, e));
        r.color = new Color(1f, 1f, 1f, 1f - p);
    }

    static void Place(Transform t, Vector3 p, float sc)
    {
        t.position = p;
        t.rotation = Quaternion.identity;
        t.localScale = new Vector3(sc, sc, 1f);
    }

    // 화면 픽셀 경계에 맞춰요 (점 필터 그림의 픽셀 폭이 고르게)
    static Vector3 Snap(Vector3 p)
    {
        var cam = Camera.main;
        if(cam == null) return p;
        Vector3 s = cam.WorldToScreenPoint(p);
        s.x = Mathf.Round(s.x); s.y = Mathf.Round(s.y);
        Vector3 w = cam.ScreenToWorldPoint(s);
        w.z = p.z;
        return w;
    }

    // 바닥(켜진 구간 배경)에서 가장 위에 그리는 순서 — 그림자를 그 바로 위에
    void FindGround()
    {
        if(Time.unscaledTime < groundNext) return;
        groundNext = Time.unscaledTime + 1f;
        var gm = GridManager.instance;
        GameObject grid = null;
        if(gm != null && gm.grids != null) foreach(var g in gm.grids) if(g != null && g.activeInHierarchy) { grid = g; break; }
        if(grid == null) return;
        // 구간 배경은 메시 한 장 + SortingGroup (Map 층) — 그 묶음 바로 위에 (2026-11-30: 그림자가 배경 아래로 들어가 안 보였어요)
        var sg = grid.GetComponentInChildren<UnityEngine.Rendering.SortingGroup>(true);
        if(sg != null) { groundLayer = sg.sortingLayerID; groundOrder = sg.sortingOrder; groundKnown = true; return; }
        int best = int.MinValue, layer = 0, ord = 0;
        foreach(var r in grid.GetComponentsInChildren<Renderer>(true)) {
            int v = SortingLayer.GetLayerValueFromID(r.sortingLayerID);
            if(v > best || (v == best && r.sortingOrder > ord)) { best = v; layer = r.sortingLayerID; ord = r.sortingOrder; }
        }
        if(best == int.MinValue) return;
        groundLayer = layer; groundOrder = ord; groundKnown = true;
    }

    // 옆 무기의 craftpix 부품 그림 숨기기 / 다시 보이기
    void UpdateParts()
    {
        if(Time.unscaledTime < partsNext) return;
        partsNext = Time.unscaledTime + 0.5f;
        bool show = Tuning.Get("pixel_ship_parts", 0f) > 0f;
        if(show) { ShowParts(); return; }
        var wm = WeaponManager.instance;
        if(wm == null) return;
        foreach(var w in wm.Weapons) {
            if(w == null || w.gameObject == gameObject) continue;
            foreach(var n in PartNames) {
                var t = w.transform.Find(n);
                var sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
                if(sr == null || !sr.enabled) continue;
                sr.enabled = false;
                if(!hiddenParts.Contains(sr)) hiddenParts.Add(sr);
            }
        }
    }

    void ShowParts()
    {
        foreach(var sr in hiddenParts) if(sr != null) sr.enabled = true;
        hiddenParts.Clear();
    }

    // pixel_ship 0: 원래 그림으로
    public void Off()
    {
        ShowParts();
        if(orig != null) orig.enabled = true;
        if(body != null) Destroy(body.gameObject);
        if(flame != null) Destroy(flame.gameObject);
        if(shadow != null) Destroy(shadow.gameObject);
        if(ring1 != null) Destroy(ring1.gameObject);
        if(ring2 != null) Destroy(ring2.gameObject);
        for(int i = 0; i < 3; i++) { if(mounts[i] != null) Destroy(mounts[i].gameObject); if(mountShadows[i] != null) Destroy(mountShadows[i].gameObject); }
        Destroy(this);
    }
}

public partial class RemasterUI
{
    float psNext;
    // 기본총(우주선)에 새 픽셀 우주선을 붙이거나 떼요 (PixelShip.cs, 2026-11-30)
    void UpdatePixelShip()
    {
        if(Time.unscaledTime < psNext) return;
        psNext = Time.unscaledTime + 0.5f;
        var wm = WeaponManager.instance;
        if(wm == null || wm.mainWeapon == null) return;
        bool on = Tuning.Get("pixel_ship", 1f) > 0f;
        var ps = wm.mainWeapon.GetComponent<PixelShip>();
        if(on && ps == null) wm.mainWeapon.gameObject.AddComponent<PixelShip>();
        else if(!on && ps != null) ps.Off();
    }
}
