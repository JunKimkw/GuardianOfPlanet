using System.Collections.Generic;
using UnityEngine;

// 전투 그림 픽셀판 (2026-12-04 사용자 "모든 걸 다 픽셀 좀 많이 써서 디테일 있게" → "바로 게임에 몇 개 넣어보자"
//  → "폭격기 날아가는 탄, 유도탄 꼬리, 록온 크기, 그리고 나머지도 다 넣어봐 · 내가 확인하면서 하나씩 수정하자")
//  그림 = tools/art/combat_px_game.py (1차) · combat_px_game2.py (2차) · combat_px_game3.py (3차 차분판) → Resources/CombatPx/*.png
//  1 · 2차 = 한 칸이 게임 1단위 (fx_px_unit) · 에디터 게임 창이 작으면(571×1237) 한 칸이 반 픽셀이라 반짝이며 떨려요
//  3차 (사용자 "독 · 드론 · 블랙홀 눈이 아파", "튕김총 · 운석 · 터지는 것 디자인 별로", "폭격기는 예전처럼 폭탄 말고"):
//   한 칸 = 게임 2단위 (우주선 · 몬스터 픽셀과 같은 크기, Unit2) · 체크 · 디더 무늬 없이 띠 몇 개 · 큰 면은 반투명 · 깜빡이는 장 없이
//   단단한 물건(독 덩이 · 운석 돌)은 우주선 그림기(ship_render)로 무기 장착 그림과 같은 모양 · 빛
//  4차 (사용자 "드론 · 블랙홀은 원래 디자인 좋았는데 눈 아픈 것만 없애면 됐어" · "유도탄은 왜 바꿨어" · "튕김총은 테니스공처럼" · "운석 터지는 게 너무 커"):
//   드론 · 블랙홀 = 1 · 2차 그림 그대로 + 디더 · 체크 무늬 없이 · 날개 깜빡임 없이 · 블랙홀은 덜 밝게 · 바깥 반투명 (combat_px_game4.py)
//   폭발 · 고리 = 2차로 되돌림 (유도탄 · 증강 폭발이 3차 그림으로 바뀌었던 것) · 3차 폭발은 운석 떨어진 자리만 (meteor_boom_size 로 작게)
//   드론 · 블랙홀 · 테니스공 시트는 밉맵을 켜 뒀어요 (에디터 작은 게임 창에서 반 픽셀 떨림 막기 · 폰 원래 크기에선 그대로)
//  탄은 32방향을 미리 그려 뒀어요 (0번 = 위 · 반시계 11.25°씩, 우주선 그림과 같은 순서). 픽셀 그림을 돌리면 계단이 깨져서 그림을 고르고 돌리지 않아요
//  원래 그림은 끄지 않고 forceRenderingOff 로만 숨겨요 → 원래 코드가 켜고 끄는 것 · 색(치명타 · 분열) · 크기 계산은 그대로, 새 그림이 따라가요
//  Tuning fx_px 1 = 새 그림 · 0 = 예전 그림 (플레이 중에 바로 바뀌어요) · 크기는 fx_px_size_<이름> (1 = 그림 그대로)
//  | 그림 (Resources/CombatPx) | 칸 | 장 | 크기 · 붙는 곳 |
//  | px_main 기본총 탄 | 36 | 32방향 | 한 칸 1단위 × 탄 크기 증강 · 룰렛 크기 |
//  | px_double 쌍발총 탄 | 38 | 32방향 | 〃 |
//  | px_missile 유도탄 | 48 | 32방향 × 불꽃 2 | 〃 (마이크로 미사일은 작게) · 록온 미사일 연기 = px_puff 14 × 6장 (꼬리 대신) |
//  | px3_bomb 폭격기 탄 (빛 덩이, 예전 노란 빛 공처럼) | 24 | 4 (천천히 반짝) | 한 칸 2단위 × 폭탄마다 크기 |
//  | px_boom 폭발 | 150 | 10 (0.6초) | 충격파 고리 지름(147칸) = 폭발 지름 |
//  | 블랙홀 A3 (PxBlackHole): px_bh_core 가운데 + 바닥 비틀기 셰이더 + 땅 조각 | 232 (368 중 가운데) | 24 (팔 하나 자리만큼) | 지름 = 빨아들이는 범위 · 바닥은 범위 × bh_reach 까지 서서히 |
//  | px_sniper 저격총 탄 | 54 | 32방향 | 한 칸 1단위 × 탄 크기 |
//  | px_tennis 튕김총 = 테니스공 (4차) | 56 | 16 (솔기가 돌아요) | 한 칸 1단위 × 탄 크기 |
//  | px3_poison 독탄 | 34 | 4 (꿈틀) | 한 칸 2단위 · 터질 때 = 초록 폭발 (px3_burst) |
//  | px_plague 역병 폭탄 독 덩이 (12-04 "블랙홀처럼 스며들게" 2번) | 48 | 8 (초록 줄기가 감기며 스며듦) | 한 칸 1단위 = 폭격기 탄과 같은 크기 · 역병 폭탄 합체일 때만 |
//  | px_pplane 독 비행기 (12-04 1번, PoisonFlyer) | 40 | 32방향 | 한 칸 2단위 (우주선과 같은 칸) · 그림자 검정 30% |
//  | 독 지대 A 스며듦 (12-04 "그냥 A로", PxPool ①) | — | 셰이더 PxPoisonPool | 바닥 칸 그대로 · 충돌 캡슐 × fx_pool_vis · 바닥이 없으면 아래 px3_pool |
//  | px3_pool 독 지대 | 120×90 | 8 (방울이 올라와 터져요) | 웅덩이 폭(116칸) = 충돌체 가로 |
//  | px_drone 드론 (4차: 2차 그림 · 프로펠러 반투명 판 · 날개 1장) | 76 | 32방향 | 한 칸 1단위 · 색(독안개 초록) 그대로 |
//  | px_dbullet 드론 탄 | 36 | 32방향 | 흰 그림에 원래 색 (노랑 · 초록) |
//  | px_beam 360 레이저 | 27×32 | 4 (흐름) | 세로로 이어 붙여요 · 폭 배율만큼 굵게 |
//  | px_meteor_rock 운석 2번 숯돌 (12-04 "2번 좋다", CombatPxMeteor.cs) | 52 | 32방향 × 16 (빙글) | 한 칸 1단위 × 돌 크기 ÷ 0.42 · 꼬리 · 불빛 · 떨어진 자리는 셰이더 (fx_meteor2 0 = 아래 예전 운석) |
//  | px3_rock + px3_tail 운석 (예전) | 40 · 88 | 돌 8 (빙글) · 꼬리 32방향 × 2 (일렁) | 그림 돌 지름(24칸) = 예전 돌 크기 · 경고 원 = px_disc (3단 원) |
//  | px_burst · px_ring (_l) 폭발 · 고리 | 80 · 240 | 8 · 6 | RemasterFx Burst · Ring · Spark (화면 지름이 fx_px_big_at 넘으면 큰 그림) |
//  | px3_burst · px3_ring (_s _m _l) 운석 폭발 · 고리 | 40 · 80 · 160 | 8 · 6 | 운석 떨어진 자리만 (RemasterFx.BurstPx3 · RingPx3) |
//  | px_lock 록온 표식 | 64 | 1 | 고리 반지름(20칸) = 적 크기 × lockon_mark_size |
public static class CombatPx
{
    public static bool On => Tuning.Get("fx_px", 1f) > 0f;

    // 게임 1단위 = 월드 몇 (화면 세로 = 2340단위)
    public static float WorldPerUnit {
        get {
            var cam = Camera.main;
            return cam != null && cam.orthographic ? 2f * cam.orthographicSize / 2340f : 19f / 2340f;
        }
    }

    // 그림 한 칸 = 월드 몇 (fx_px_unit 포함)
    public static float Unit => WorldPerUnit * Tuning.Get("fx_px_unit", 1f);

    // 3차 그림 한 칸 = 게임 2단위 (우주선 · 몬스터 픽셀과 같은 크기)
    public static float Unit2 => Unit * 2f;

    // 그림마다 크기 조정 (Tuning fx_px_size_<이름>, 1 = 그림 그대로)
    public static float Size(string key) => Mathf.Max(0.05f, Tuning.Get(key, 1f));

    static readonly Dictionary<(string, float), Sprite[]> cache = new Dictionary<(string, float), Sprite[]>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => cache.Clear();

    // Resources/CombatPx/<name>.png 를 cell 칸으로 잘라요 (왼쪽 위부터 가로 cols 칸). ppu 1 = 그림 한 칸이 1월드 (크기는 쓰는 쪽에서)
    public static Sprite[] Frames(string name, int cell, int count, int cols, float ppu = 1f) => Frames(name, cell, cell, count, cols, ppu);

    public static Sprite[] Frames(string name, int cw, int ch, int count, int cols, float ppu = 1f)
    {
        var key = (name, ppu);
        if(cache.TryGetValue(key, out var f)) return f;
        var tex = Resources.Load<Texture2D>("CombatPx/" + name);
        if(tex == null) {
            Debug.LogWarning($"[전투 픽셀] 그림이 없어요: Resources/CombatPx/{name}");
            cache[key] = null;
            return null;
        }
        f = new Sprite[count];
        for(int i = 0; i < count; i++) {
            int r = i / cols, c = i % cols;
            f[i] = Sprite.Create(tex, new Rect(c * cw, tex.height - (r + 1) * ch, cw, ch), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        }
        cache[key] = f;
        return f;
    }

    // 32방향 그림 번호 (0번 = 위 · 반시계 11.25°씩)
    public static int Dir32(float zDeg) => ((Mathf.RoundToInt(zDeg / 11.25f) % 32) + 32) % 32;

    // 탄을 풀에서 꺼낼 때 (ObjectPoolBullet.OnTake): 처음 한 번 새 그림을 달아요
    public static void Take(PoolObjectTypeBullet type, GameObject ob)
    {
        if(ob == null) return;
        if(type == PoolObjectTypeBullet.PoisonArea) {
            if(ob.GetComponent<PxPool>() == null) ob.AddComponent<PxPool>();
            return;
        }
        if(ob.GetComponent<PxBullet>() != null) return;
        PxBullet.Kind kind;
        switch(type) {
            case PoolObjectTypeBullet.Main: kind = PxBullet.Kind.Main; break;
            case PoolObjectTypeBullet.Double: kind = PxBullet.Kind.Double; break;
            case PoolObjectTypeBullet.Tracking: kind = PxBullet.Kind.Missile; break;
            case PoolObjectTypeBullet.Bomber: kind = PxBullet.Kind.Bomb; break;
            case PoolObjectTypeBullet.Sniper: kind = PxBullet.Kind.Sniper; break;
            case PoolObjectTypeBullet.BounceBullet: kind = PxBullet.Kind.Bounce; break;
            case PoolObjectTypeBullet.Poison: kind = PxBullet.Kind.Poison; break;
            default: return;
        }
        ob.AddComponent<PxBullet>().Init(kind, type);
    }

    // 블랙홀 (BlackHole.Spawn · Visual): A3 — 가운데 보라 그림 + 지금 행성 바닥을 소용돌이로 비틀기 + 빨려 드는 땅 조각 (PxBlackHole)
    //  fullDiameter = 다 열린 지름 (월드) · 부모 크기 = 지금 지름 (열림 · 닫힘을 부모 크기로 알아요)
    public static void BlackHoleSkin(GameObject go, float fullDiameter, params SpriteRenderer[] old)
    {
        if(go == null) return;
        go.AddComponent<PxBlackHole>().Init(fullDiameter, old);
    }

    // 드론 (Drone.Create) · 드론 탄 (DroneBullet.Create): 방향 그림 (드론 = 2차 그림 · 날개 1장이라 깜빡이지 않아요)
    public static void DroneSkin(GameObject go, SpriteRenderer src)
    {
        if(go != null && src != null) go.AddComponent<PxDir>().Init(src, "px_drone", 76, 1, 0f, "fx_px_size_drone", 1f);
    }
    public static void DroneBulletSkin(GameObject go, SpriteRenderer src)
    {
        if(go != null && src != null) go.AddComponent<PxDir>().Init(src, "px_dbullet", 36, 1, 0f, "fx_px_size_dbullet", 1f);
    }

    // 360 레이저 빔 (BeamRig 만들 때): baseWidth = 처음 빔 가로 크기 (폭 증강 배율을 재요). 추가 갈래는 이 빔을 복제해서 같이 따라가요
    public static void BeamSkin(Transform beam, float baseWidth)
    {
        if(beam == null || beam.GetComponent<PxBeam>() != null) return;
        beam.gameObject.AddComponent<PxBeam>().Init(baseWidth);
    }

    // 운석 (MeteorFall.Build): 돌 · 속불 · 불꽃 꼬리를 숨기고 픽셀 돌(원래 돌이 도는 각도를 따라 8장) + 불꽃 꼬리(날아가는 방향 32장 · 2장 일렁)
    //  spin = 원래 돌 (숨겨도 계속 돌아요 → 그 각도를 따라가요) · 돌아오는 것 = 꺼 줄 물건 (꺼져 있으면 null)
    public const float MeteorRockPx = 24f;   // px3_rock 돌 지름 (칸) = 예전 돌 지름
    public static GameObject MeteorSkin(Transform rockRoot, Transform spin, Vector3 dir, float rockWorld, params Renderer[] old)
    {
        if(rockRoot == null || !On) return null;
        var rockF = Frames("px3_rock", 40, 8, 8);
        var tailF = Frames("px3_tail", 88, 64, 8);
        if(rockF == null || tailF == null) return null;
        foreach(var o in old) if(o != null) o.forceRenderingOff = true;
        var go = new GameObject("PxMeteor");
        go.transform.SetParent(rockRoot, false);
        float s = rockWorld / MeteorRockPx * Size("fx_px_size_meteor");
        go.transform.localScale = new Vector3(s, s, 1f);
        go.AddComponent<PxMeteor>().Init(rockF, tailF, Dir32(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f), spin);
        return go;
    }

    // 운석 2번 「숯돌」 (2026-12-04 사용자 "2번 좋다" · CombatPxMeteor.cs): 각진 검은 돌 (앞쪽 면만 달아오름) + 불 알갱이 꼬리 → 검은 연기 + 땅 불빛
    //  Tuning fx_meteor2 1 = 이 운석 (기본) · 0 = 위 예전 픽셀 운석. 돌 그림이 없으면 null (→ 예전 운석)
    //  rockWorld = 돌 지름 (월드, 기본 0.42 = 미리보기 크기) · target = 떨어질 자리 (적을 따라가요) · radius = 피해 반경 · progress = 떨어진 정도 0~1
    public static bool Meteor2 => On && Tuning.Get("fx_meteor2", 1f) > 0f;
    public static GameObject MeteorSkin2(Transform rockRoot, Transform spin, Vector3 dir, float rockWorld, Transform target, float radius, System.Func<float> progress, params Renderer[] old)
    {
        if(rockRoot == null || !Meteor2 || !PxMeteor2.Ready) return null;
        foreach(var o in old) if(o != null) o.forceRenderingOff = true;
        var go = new GameObject("PxMeteor2");
        go.transform.SetParent(rockRoot, false);
        go.AddComponent<PxMeteor2>().Init(spin, dir, rockWorld / 0.42f * Size("fx_px_size_meteor"), target, radius, progress);
        return go;
    }

    // 운석 2번이 떨어진 자리 (미리보기 A): 바닥 물결 · 분화구 · 땅 조각 · 흙먼지 · 불꽃 — 크기는 피해 반경 그대로 (0.9 = 미리보기)
    //  fallDir = 운석이 날아온 방향 (화면 쿵 · 없으면 아래)
    public static void MeteorBoom(Vector3 at, float radius, Vector3 fallDir = default) => PxMeteorBoom.Spawn(at, radius, fallDir);

    // 경고 원 (운석): 흰 3단 원 (가장자리 진하게, 디더 없음 → 커져도 무늬가 안 떨려요) · 예전 원과 같이 그림 한 장 = 1월드
    public static Sprite DiscSprite {
        get { var f = Frames("px_disc", 128, 1, 1, 128f); return f != null ? f[0] : null; }
    }

    // 록온 표식 (흰색 → LockOnMark 가 빨강) · 고리 반지름 = LockRingPx 칸
    public const float LockRingPx = 20f;
    public static Sprite LockSprite {
        get { var f = Frames("px_lock", 64, 1, 1); return f != null ? f[0] : null; }
    }

    // RemasterFx 폭발 · 고리 (2차 그림): 화면 지름(게임 단위)이 fx_px_big_at 보다 크면 큰 그림 (240칸) · 그림 한 장 = 1월드 (예전 원과 같아요)
    public static Sprite[] FxFrames(bool ring, float radius)
    {
        bool big = 2f * radius / WorldPerUnit > Tuning.Get("fx_px_big_at", 160f);
        if(ring) return big ? Frames("px_ring_l", 240, 6, 3, 240f) : Frames("px_ring", 80, 6, 3, 80f);
        return big ? Frames("px_burst_l", 240, 8, 4, 240f) : Frames("px_burst", 80, 8, 4, 80f);
    }

    // 운석 떨어진 자리 폭발 · 고리 (3차 그림, RemasterFx.BurstPx3 · RingPx3): 화면 지름에 맞는 크기 —
    //  fx_px_fx_m(120) 까지 작은 40칸 · fx_px_fx_l(240) 까지 중간 80칸 · 그 위 큰 160칸 (한 칸이 대략 게임 2단위 · 색을 입혀 써요)
    public static Sprite[] FxFrames3(bool ring, float radius)
    {
        float d = 2f * radius / WorldPerUnit;
        int n = d <= Tuning.Get("fx_px_fx_m", 120f) ? 40 : d <= Tuning.Get("fx_px_fx_l", 240f) ? 80 : 160;
        string sz = n == 40 ? "_s" : n == 80 ? "_m" : "_l";
        // ppu 는 꼭 float 로 (정수로 주면 C# 이 (가로, 세로, 장수, 칸) 판을 골라 가로로 긴 띠를 ppu 1 로 잘라요 → 화면을 덮는 큰 네모 · 12-04 버그)
        return ring ? Frames("px3_ring" + sz, n, 6, 3, (float)n) : Frames("px3_burst" + sz, n, 8, 4, (float)n);
    }
}

// 탄 위 픽셀 그림. 새 그림은 탄의 형제(같은 부모)로 두고 매 프레임 자리만 따라가요
//  (자식으로 두면 쌍발총 탄처럼 가로세로 크기가 다른 탄이 돌 때 그림이 찌그러져요)
public class PxBullet : MonoBehaviour
{
    public enum Kind { Main, Double, Missile, Bomb, Sniper, Bounce, Poison }
    const float BoomRingPx = 147f;    // px_boom 마지막 충격파 고리 지름 (칸) = 폭발 지름
    const float PuffBackPx = 16f;     // 유도탄 연기가 나오는 곳: 가운데에서 뒤로 (칸, 불꽃 끝)
    const float PoisonBlastR = 0.6f;  // 독탄 터짐 반지름 (월드)
    static readonly Color Tox = new Color(0.55f, 1f, 0.4f);

    Kind kind;
    SpriteRenderer src, px;
    SpriteRenderer[] hide;    // 숨길 원래 그림 (보통 src 하나 · 독탄은 나는 그림 + 터지는 그림)
    float baseScale = 1f;     // 프리팹 크기 (탄 크기 증강 배율을 재요)
    float phase;              // 빙글 · 꿈틀 그림이 탄마다 같은 장면이 아니게
    BomberBullet bomb;
    float boomAt = -1f;
    TrackingBullet missile;   // 록온 미사일 연기 (TrailRenderer 대신 픽셀 연기)
    TrailRenderer trail;
    Vector3 lastPuff;
    bool hasPuff;
    SpriteRenderer flySr, blastSr;   // 독탄
    Animator blastAnim;

    public void Init(Kind k, PoolObjectTypeBullet type)
    {
        kind = k;
        src = GetComponent<SpriteRenderer>();
        if(src == null) src = GetComponentInChildren<SpriteRenderer>(true);
        hide = new[] { src };
        bomb = GetComponent<BomberBullet>();
        missile = GetComponent<TrackingBullet>();
        if(k == Kind.Poison) {
            var pb = GetComponent<PoisonBullet>();
            if(pb != null && pb.bulletAni != null) flySr = pb.bulletAni.GetComponentInChildren<SpriteRenderer>(true);
            if(pb != null && pb.BlastAni != null) {
                blastSr = pb.BlastAni.GetComponentInChildren<SpriteRenderer>(true);
                blastAnim = pb.BlastAni.GetComponent<Animator>();
            }
            hide = GetComponentsInChildren<SpriteRenderer>(true);
        }
        var pf = ObjectPoolBullet.Instance != null ? ObjectPoolBullet.Instance.PrefabOf(type) : null;
        baseScale = Mathf.Max(1e-5f, Mathf.Abs(pf != null ? pf.transform.localScale.x : transform.localScale.x));
        phase = Random.Range(0f, 100f);
    }

    SpriteRenderer Px()
    {
        if(px != null) return px;
        var go = new GameObject("PxFx_" + kind);
        go.transform.SetParent(transform.parent, false);
        px = go.AddComponent<SpriteRenderer>();
        px.enabled = false;
        return px;
    }

    void OnEnable()
    {
        phase = Random.Range(0f, 100f);
        hasPuff = false;
    }

    void OnDisable()
    {
        boomAt = -1f;
        hasPuff = false;
        if(px != null) px.enabled = false;
        if(hide != null) foreach(var h in hide) if(h != null) h.forceRenderingOff = false;
        if(trail != null) trail.forceRenderingOff = false;
    }

    void OnDestroy()
    {
        if(px != null) Destroy(px.gameObject);
    }

    int Anim(int n, float fps) => n <= 1 ? 0 : (int)((Time.time + phase) * fps) % n;

    void LateUpdate()
    {
        float unit = CombatPx.Unit;
        float mul = Mathf.Abs(transform.localScale.x) / baseScale;   // 탄 크기 증강 · 룰렛 · 마이크로 미사일
        Sprite[] f; int i; float s;   // s = 그림 한 칸이 월드 몇 (ppu 1 그림) · 그림 한 장이 월드 몇 (ppu = 칸 수 그림)
        SpriteRenderer vis = src;     // 보이는지 · 색 · 그리는 순서를 따라갈 원래 그림
        bool tox = false;
        switch(kind) {
            case Kind.Main:
                f = CombatPx.Frames("px_main", 36, 32, 8);
                i = CombatPx.Dir32(transform.eulerAngles.z); s = unit * mul; break;
            case Kind.Double:
                f = CombatPx.Frames("px_double", 38, 32, 8);
                i = CombatPx.Dir32(transform.eulerAngles.z); s = unit * mul; break;
            case Kind.Missile:
                f = CombatPx.Frames("px_missile", 48, 64, 8);
                i = CombatPx.Dir32(transform.eulerAngles.z) + 32 * (((int)(Time.time * 16f)) & 1); s = unit * mul; break;
            case Kind.Sniper:
                f = CombatPx.Frames("px_sniper", 54, 32, 8);
                i = CombatPx.Dir32(transform.eulerAngles.z); s = unit * mul * CombatPx.Size("fx_px_size_sniper"); break;
            case Kind.Bounce:   // 테니스공 (튕김총 = 테니스 총) · 16장 한 바퀴
                f = CombatPx.Frames("px_tennis", 56, 16, 8);
                i = Anim(16, Tuning.Get("fx_px_tennis_fps", 16f)); s = unit * mul * CombatPx.Size("fx_px_size_bounce"); break;
            case Kind.Poison:   // 날 때 = 꿈틀 덩어리 · 터지면 = 초록 폭발 (터지는 그림의 진행에 맞춰요)
                if(blastSr != null && blastSr.gameObject.activeInHierarchy) {
                    f = CombatPx.FxFrames(false, PoisonBlastR);
                    float nt = blastAnim != null && blastAnim.isActiveAndEnabled ? blastAnim.GetCurrentAnimatorStateInfo(0).normalizedTime : 0f;
                    i = f == null ? 0 : Mathf.Clamp((int)(nt * f.Length), 0, f.Length - 1);
                    s = 2f * PoisonBlastR * CombatPx.Size("fx_px_size_poison");
                    vis = blastSr; tox = true;
                } else if(AugmentManager.Fused(AugmentDefs.FzPlague) && (f = CombatPx.Frames("px_plague", 48, 8, 8)) != null) {
                    // 역병 폭탄 (12-04 사용자 "폭격기 탄에 블랙홀처럼 색깔이 점점 스며들게" → 2번 소용돌이): 폭격기 빛 구슬에 초록 독 줄기 셋이 감기며 스며들어요
                    //  tools/art/plague_bomb3.py · 48칸 8장 · 한 칸 1단위 (크기 = 폭격기 탄과 같아요)
                    i = Anim(8, Tuning.Get("fx_px_bomb_fps", 6f)); s = unit * CombatPx.Size("fx_px_size_plague");
                    vis = flySr;
                } else {
                    f = CombatPx.Frames("px3_poison", 34, 4, 4);
                    i = Anim(4, 6f); s = unit * 2f * CombatPx.Size("fx_px_size_poison");
                    vis = flySr;
                }
                break;
            default:   // 폭격기 탄: 날 때 = 빛 덩이 (예전 노란 빛 공처럼, 천천히 반짝) · 터지면 = 폭발 0.6초
                if(bomb != null && bomb.Exploded) {
                    if(boomAt < 0f) boomAt = Time.time;
                    f = CombatPx.Frames("px_boom", 150, 10, 5);
                    i = f == null ? 0 : Mathf.Clamp((int)((Time.time - boomAt) / BomberBullet.ExplosionShowTime * f.Length), 0, f.Length - 1);
                    s = 2f * bomb.BlastRadius / BoomRingPx;
                } else {
                    boomAt = -1f;
                    f = CombatPx.Frames("px3_bomb", 24, 4, 4);
                    i = Anim(4, Tuning.Get("fx_px_bomb_fps", 6f));
                    s = unit * 2f * (bomb != null ? bomb.FlightMul : 1f) * CombatPx.Size("fx_px_size_bomb");
                }
                break;
        }
        bool on = CombatPx.On && f != null;
        if(hide != null) foreach(var h in hide) if(h != null) h.forceRenderingOff = on;
        if(kind == Kind.Missile) Smoke(on, unit, mul);
        var r = Px();
        r.enabled = on && vis != null && vis.enabled && vis.gameObject.activeInHierarchy;
        if(!r.enabled) return;
        r.sprite = f[Mathf.Clamp(i, 0, f.Length - 1)];
        r.color = tox ? new Color(Tox.r, Tox.g, Tox.b, vis.color.a) : vis.color;   // 치명타 · 분열 색 그대로
        r.sortingLayerID = vis.sortingLayerID;
        r.sortingOrder = vis.sortingOrder;
        var t = r.transform;
        t.position = transform.position;
        t.rotation = Quaternion.identity;   // 방향은 그림으로 (돌리지 않아요)
        Vector3 ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
        t.localScale = new Vector3(s / Mathf.Max(1e-5f, Mathf.Abs(ps.x)), s / Mathf.Max(1e-5f, Mathf.Abs(ps.y)), 1f);
    }

    // 록온 미사일 연기: 하얀 꼬리(TrailRenderer)를 숨기고 불꽃 끝에서 fx_px_puff_gap 마다 픽셀 연기를 하나씩 (lockon_smoke_time 동안 퍼지며 흩어져요)
    void Smoke(bool on, float unit, float mul)
    {
        if(trail == null) {
            trail = GetComponent<TrailRenderer>();   // 록온 미사일을 처음 쏠 때 TrackingBullet 이 달아요
            if(trail == null) return;
        }
        trail.forceRenderingOff = on;
        if(!on || !trail.enabled || !trail.emitting || !gameObject.activeInHierarchy) { hasPuff = false; return; }
        Vector3 tail = transform.position - transform.up * (PuffBackPx * unit * mul);
        tail.z = 0f;
        float sm = missile != null ? missile.smokeMul : 1f;
        float wpp = unit * sm * CombatPx.Size("fx_px_size_puff");
        float life = Tuning.Get("lockon_smoke_time", 0.45f);
        if(!hasPuff) { lastPuff = tail; hasPuff = true; PxPuffs.Emit(tail, wpp, life); return; }
        float gap = Mathf.Max(0.02f, Tuning.Get("fx_px_puff_gap", 0.09f));
        float d = Vector3.Distance(tail, lastPuff);
        if(d < gap) return;
        int n = Mathf.Min(8, Mathf.FloorToInt(d / gap));
        Vector3 dir = (tail - lastPuff) / d;
        for(int k = 1; k <= n; k++) PxPuffs.Emit(lastPuff + dir * (gap * k), wpp, life);
        lastPuff = d > gap * 9f ? tail : lastPuff + dir * (gap * n);   // 너무 멀리 뛰었으면(순간이동 등) 지금 자리부터
    }
}

// 유도탄 연기 알갱이 (픽셀 6장: 작은 흰 덩어리 → 커지며 회색 → 점으로 흩어져요). 한 곳에서 모아 돌려요
public class PxPuffs : MonoBehaviour
{
    const int Max = 600;   // 이보다 많으면 새 연기는 건너뛰어요 (게임 속도 20배 등)
    struct P { public SpriteRenderer r; public float t0, life; }

    static PxPuffs inst;
    readonly List<P> live = new List<P>();
    readonly Stack<SpriteRenderer> free = new Stack<SpriteRenderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => inst = null;

    public static void Emit(Vector3 pos, float wpp, float life)
    {
        var f = CombatPx.Frames("px_puff", 14, 6, 6);
        if(f == null) return;
        if(inst == null) inst = new GameObject("PxPuffs").AddComponent<PxPuffs>();
        if(inst.live.Count >= Max) return;
        SpriteRenderer r = null;
        while(inst.free.Count > 0 && r == null) r = inst.free.Pop();   // 씬이 바뀌어 지워진 것은 건너뛰어요
        if(r == null) {
            var go = new GameObject("puff");
            go.transform.SetParent(inst.transform, false);
            r = go.AddComponent<SpriteRenderer>();
            r.sortingLayerName = RemasterFx.FxLayer;
            r.sortingOrder = 40;   // 예전 연기 꼬리와 같아요 (미사일 아래)
        }
        r.sprite = f[0];
        r.color = new Color(1f, 1f, 1f, 0.9f);
        r.transform.position = new Vector3(pos.x, pos.y, 0f);
        r.transform.localScale = new Vector3(wpp, wpp, 1f);
        r.enabled = true;
        inst.live.Add(new P { r = r, t0 = Time.time, life = Mathf.Max(0.05f, life) });
    }

    void LateUpdate()
    {
        var f = CombatPx.Frames("px_puff", 14, 6, 6);
        for(int i = live.Count - 1; i >= 0; i--) {
            var p = live[i];
            float k = (Time.time - p.t0) / p.life;
            if(p.r == null || k >= 1f || f == null) {
                if(p.r != null) { p.r.enabled = false; free.Push(p.r); }
                live[i] = live[live.Count - 1];
                live.RemoveAt(live.Count - 1);
                continue;
            }
            p.r.sprite = f[Mathf.Min(f.Length - 1, (int)(k * f.Length))];
        }
    }
}

// 독 지대: 원래 그림(본체 + 자식)을 숨기고
//  ① A 「스며듦」 (2026-12-04 사용자 "블랙홀처럼 배경이랑 이어서" → "끝부분이 점점 배경색처럼" → E 를 넣어 봤다가 "그냥 A로 해주라"): 바닥 위에 셰이더 PxPoisonPool
//     타원 = 충돌 캡슐 × fx_pool_vis · 바깥 45% 동안 바닥색으로 서서히 · 바닥 밝기 그대로 초록 독빛 + 물결 + 거품 (초당 7개) · 사라지기 0.6초 전부터 바닥으로
//     독 색만 반투명으로 얹어요 → 겹쳐도 이음매 없이 짙어져요 (12-04 "겹치면 이상한 그래픽 오류")
//     미리보기 previews/used/poison_pool_A · 식은 tools/art/poison_pool_gif.py (A) · Tuning fx_pool2 1 (0 = ②)
//  ② 바닥이 없거나 fx_pool2 0: 반투명 웅덩이 8장 (방울이 천천히 올라와 터져요). 웅덩이 폭 = 충돌체 가로 (크기 배율은 부모 크기로 같이 커져요)
public class PxPool : MonoBehaviour
{
    const float PoolWidthPx = 116f;   // px3_pool 웅덩이 폭 (칸)
    SpriteRenderer main, px, gnd;
    SpriteRenderer[] hide;
    CapsuleCollider2D col;
    PoisonArea area;
    MaterialPropertyBlock mpb;
    float phase, seed, enableAt, nextBub;
    readonly Vector4[] bub = new Vector4[6];      // xy = 가운데에서 칸 (그림 좌표) · z = 진행 0~1 (음수 = 없음) · w = 최대 반지름
    readonly float[] bubT0 = new float[6], bubLife = new float[6];
    static Material poolMat;
    static bool poolTried;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { poolMat = null; poolTried = false; }

    void Awake()
    {
        hide = GetComponentsInChildren<SpriteRenderer>(true);
        main = GetComponent<SpriteRenderer>();
        if(main == null && hide.Length > 0) main = hide[0];
        col = GetComponent<CapsuleCollider2D>();
        area = GetComponent<PoisonArea>();
        mpb = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        phase = Random.Range(0f, 100f);
        seed = Random.Range(0f, 100f);
        enableAt = Time.time;
        nextBub = 0.4f;
        for(int k = 0; k < bub.Length; k++) bub[k] = new Vector4(0f, 0f, -1f, 0f);
    }

    void OnDisable()
    {
        if(px != null) px.enabled = false;
        if(gnd != null) gnd.enabled = false;
        if(hide != null) foreach(var h in hide) if(h != null) h.forceRenderingOff = false;
    }

    void LateUpdate()
    {
        if(CombatPx.On && main != null && Tuning.Get("fx_pool2", 1f) > 0f && GroundPool()) return;
        if(gnd != null) gnd.enabled = false;
        var f = CombatPx.Frames("px3_pool", 120, 90, 8, 4);
        bool on = CombatPx.On && f != null && main != null;
        if(hide != null) foreach(var h in hide) if(h != null) h.forceRenderingOff = on;
        if(px == null) {
            if(!on) return;
            var go = new GameObject("PxPool");
            go.transform.SetParent(transform, false);
            px = go.AddComponent<SpriteRenderer>();
        }
        px.enabled = on && main.enabled;
        if(!px.enabled) return;
        px.sprite = f[(int)((Time.time + phase) * Tuning.Get("fx_px_pool_fps", 8f)) % f.Length];
        px.color = main.color;
        px.sortingLayerID = main.sortingLayerID;
        px.sortingOrder = main.sortingOrder;
        float s = (col != null ? col.size.x : 2.12f) / PoolWidthPx * CombatPx.Size("fx_px_size_pool");
        var t = px.transform;
        t.localPosition = col != null ? (Vector3)col.offset : Vector3.zero;
        t.localRotation = Quaternion.identity;
        t.localScale = new Vector3(s, s, 1f);
    }

    // ① 바닥 독 (바닥 · 셰이더가 있을 때만 true)
    bool GroundPool()
    {
        var g = RemasterUI.GroundNow;
        if(g == null || !g.gameObject.activeInHierarchy || g.sprite == null || g.sprite.texture == null) return false;
        if(!poolTried) {
            poolTried = true;
            var sh = Resources.Load<Shader>("Shaders/PxPoisonPool");
            if(sh != null && sh.isSupported) poolMat = new Material(sh);
            else Debug.LogWarning("[전투 픽셀] 독 지대 셰이더를 못 써요 (Resources/Shaders/PxPoisonPool) — 예전 웅덩이 그림으로 보여요");
        }
        if(poolMat == null) return false;
        if(hide != null) foreach(var h in hide) if(h != null) h.forceRenderingOff = true;
        if(px != null) px.enabled = false;
        if(gnd == null) {
            var go = new GameObject("PxPoolGround");
            go.transform.SetParent(transform, false);
            gnd = go.AddComponent<SpriteRenderer>();
            gnd.sprite = PxMeteorFx.White;
            gnd.sharedMaterial = poolMat;
        }
        gnd.enabled = main.enabled;
        if(!gnd.enabled) return true;
        gnd.sortingLayerID = main.sortingLayerID;
        gnd.sortingOrder = main.sortingOrder;

        // 크기 · 자리 (월드) → 바닥 칸
        Vector3 ls = transform.lossyScale;
        Vector2 size = col != null ? col.size : new Vector2(2.12f, 1.58f);
        float vis = Tuning.Get("fx_pool_vis", 1.15f) * CombatPx.Size("fx_px_size_pool");
        float rxW = Mathf.Abs(size.x * ls.x) * 0.5f * vis, ryW = Mathf.Abs(size.y * ls.y) * 0.5f * vis;
        Vector3 c = transform.TransformPoint(col != null ? (Vector3)col.offset : Vector3.zero);
        c.z = 0f;
        float texel = g.bounds.size.x / g.sprite.texture.width;
        var tr = gnd.transform;
        tr.position = c;
        tr.rotation = Quaternion.identity;
        float qx = rxW * 2.5f, qy = ryW * 2.5f;   // 흔들림 여유
        tr.localScale = new Vector3(qx / Mathf.Max(1e-5f, Mathf.Abs(ls.x)), qy / Mathf.Max(1e-5f, Mathf.Abs(ls.y)), 1f);

        // 시간: 생긴 뒤 · 사라질 때 (0.6초 전부터 바닥으로)
        float now = Time.time;
        float t0 = area != null && area.lifeStart >= enableAt - 0.05f ? area.lifeStart : enableAt;
        float age = now - t0;
        float left = area != null && area.lifeEnd > t0 ? area.lifeEnd - now : 99f;
        float lf = Mathf.Clamp01(left / 0.6f);
        float life = lf * lf * (3f - 2f * lf);

        // 거품 (미리보기 A): 초당 7개 · 가운데 80% 안 · 0.5~0.8초 동안 고리가 커지다 톡 · 반지름 1 (2/3) 또는 2
        float rxT = rxW / texel, ryT = ryW / texel;
        for(int k = 0; k < bub.Length; k++) {
            if(bub[k].z < 0f) continue;
            float u = (now - bubT0[k]) / bubLife[k];
            bub[k].z = u >= 1f ? -1f : u;
        }
        if(age > 0.35f && left > 0.6f) {
            nextBub -= Time.deltaTime;
            while(nextBub <= 0f) {
                nextBub += -Mathf.Log(Mathf.Max(1e-4f, Random.value)) / 7f;
                for(int k = 0; k < bub.Length; k++) {
                    if(bub[k].z >= 0f) continue;
                    float a = Random.Range(0f, Mathf.PI * 2f), d = Mathf.Sqrt(Random.value) * 0.8f;
                    bub[k] = new Vector4(Mathf.Cos(a) * d * rxT, Mathf.Sin(a) * d * ryT, 0f, Random.value < 2f / 3f ? 1f : 2f);
                    bubT0[k] = now; bubLife[k] = Random.Range(0.5f, 0.8f);
                    break;
                }
            }
        }

        gnd.GetPropertyBlock(mpb);
        PxMeteorFx.GroundProps(mpb, true);
        mpb.SetVector("_Pool", new Vector4(c.x, c.y, rxT, ryT));
        mpb.SetVector("_P", new Vector4(age, life, seed, 0f));
        mpb.SetVectorArray("_Bub", bub);
        gnd.SetPropertyBlock(mpb);
        return true;
    }
}

// 방향 그림 (드론 · 드론 탄): 원래 그림을 숨기고 몸이 향한 방향(32방향) 그림 · anim 장이면 fps 로 바꿔요
//  unitMul = 그림 한 칸이 게임 몇 단위 (1차 · 2차 1 · 3차 2)
public class PxDir : MonoBehaviour
{
    SpriteRenderer src, px;
    string sheet, sizeKey;
    int cell, anim;
    float fps, phase, unitMul = 1f;

    public void Init(SpriteRenderer s, string name, int cellPx, int animFrames, float animFps, string sizeTuning, float unitMultiplier)
    {
        src = s; sheet = name; cell = cellPx; anim = Mathf.Max(1, animFrames); fps = animFps; sizeKey = sizeTuning; unitMul = unitMultiplier;
        phase = Random.Range(0f, 10f);
    }

    void OnDisable()
    {
        if(src != null) src.forceRenderingOff = false;
    }

    void LateUpdate()
    {
        if(src == null) return;
        var f = CombatPx.Frames(sheet, cell, 32 * anim, 8);
        bool on = CombatPx.On && f != null;
        src.forceRenderingOff = on;
        if(px == null) {
            if(!on) return;
            var go = new GameObject("PxFx");
            go.transform.SetParent(transform, false);
            px = go.AddComponent<SpriteRenderer>();
        }
        px.enabled = on && src.enabled;
        if(!px.enabled) return;
        int a = anim > 1 ? (int)((Time.time + phase) * fps) % anim : 0;
        px.sprite = f[CombatPx.Dir32(transform.eulerAngles.z) + 32 * a];
        px.color = src.color;
        px.sortingLayerID = src.sortingLayerID;
        px.sortingOrder = src.sortingOrder;
        var t = px.transform;
        t.localPosition = Vector3.zero;
        t.rotation = Quaternion.identity;   // 방향은 그림으로
        float s = CombatPx.Unit * unitMul * CombatPx.Size(sizeKey) / Mathf.Max(1e-5f, Mathf.Abs(transform.lossyScale.x));
        t.localScale = new Vector3(s, s, 1f);
    }
}

// 360 레이저 빔: 원래 빔 그림을 숨기고 27칸 폭 픽셀 빔 칸을 길이만큼 세로로 이어 붙여요 (SpriteRenderer Tiled).
//  빔 GameObject(LaserBim)는 가로 0.3 × 세로 9.65 로 늘린 그림이라 자식 크기로 되돌려 한 칸 = 게임 1단위 × 폭 배율
//  추가 갈래(BeamRig.MakeExtra)는 이 빔을 통째로 복제해요 → 복제된 자식 PxBeamFx 를 이름으로 찾아 다시 써요
public class PxBeam : MonoBehaviour
{
    [SerializeField] float baseX = 0.3f;   // 처음 빔 가로 크기 (복제에도 그대로 복사되게 SerializeField)
    SpriteRenderer src, px;

    public void Init(float baseWidth) { baseX = Mathf.Max(1e-4f, Mathf.Abs(baseWidth)); }

    void OnDisable()
    {
        if(src != null) src.forceRenderingOff = false;
        if(px != null) px.enabled = false;
    }

    void LateUpdate()
    {
        if(src == null) src = GetComponent<SpriteRenderer>();
        if(src == null || src.sprite == null) return;
        var f = CombatPx.Frames("px_beam", 27, 32, 4, 4);
        bool on = CombatPx.On && f != null;
        src.forceRenderingOff = on;
        if(px == null) {
            var old = transform.Find("PxBeamFx");
            if(old != null) px = old.GetComponent<SpriteRenderer>();
        }
        if(px == null) {
            if(!on) return;
            var go = new GameObject("PxBeamFx");
            go.transform.SetParent(transform, false);
            px = go.AddComponent<SpriteRenderer>();
            px.drawMode = SpriteDrawMode.Tiled;
            px.tileMode = SpriteTileMode.Continuous;
        }
        px.enabled = on && src.enabled;
        if(!px.enabled) return;
        px.sprite = f[(int)(Time.time * Tuning.Get("fx_px_beam_fps", 16f)) % f.Length];
        px.color = src.color;
        px.sortingLayerID = src.sortingLayerID;
        px.sortingOrder = src.sortingOrder;
        Bounds b = src.sprite.bounds;   // 원래 그림의 (빔 로컬) 크기 · 가운데
        Vector3 ls = transform.lossyScale;
        float lsx = Mathf.Max(1e-5f, Mathf.Abs(ls.x)), lsy = Mathf.Max(1e-5f, Mathf.Abs(ls.y));
        float wMul = Mathf.Abs(transform.localScale.x) / baseX;   // 폭 증강
        float s = CombatPx.Unit * wMul * CombatPx.Size("fx_px_size_beam");   // 그림 한 칸 = 월드
        float len = b.size.y * lsy;   // 빔 길이 (월드)
        var t = px.transform;
        t.localPosition = b.center;
        t.localRotation = Quaternion.identity;
        t.localScale = new Vector3(s / lsx, s / lsy, 1f);
        px.size = new Vector2(27f, len / s);
    }
}

// 블랙홀 A3 (2026-12-04 사용자 "A3로 넣어 봐" · "경계선이 딱 잘리지 않게 · 멀어질수록 덜 빨려 가게" · "색도 점점 보라색이 되게")
//  ① 바닥 비틀기 (Mine 1): 지금 행성 픽셀 바닥(RemasterUI.GroundNow)을 셰이더 Resources/Shaders/PxBlackHoleGround 로 소용돌이 · 바닥이 없으면 건너뛰어요
//  ② 땅 조각 (Mine 2): 그 자리 땅 색 2~4단위 조각이 돌며 빨려 들어가요 · 가운데로 갈수록 보라 · bh_chunks 개/초
//  ③ 가운데 (Mine 3): A 그림 (원래 밝기 · 디더 없음 · 24장 px_bh_core) · d 24 → 40 에서 투명해지며 ① 과 이어져요 · 부모 크기를 따라가요
//  ① ② 는 부모 크기를 안 따라가게 따로 둬요 (영향 반지름 = 반경 × bh_reach) · e (생김 · 꺼짐 0~1) = 부모 크기 ÷ 다 열린 지름
//  미리보기 previews/new/blackhole_A3b_ground.gif — 식은 tools/art/blackhole_gif.py (a3b) 와 같아요
public class PxBlackHole : MonoBehaviour
{
    const int CoreFrames = 24;
    const float HoleR = 0.217f;    // 땅 조각이 사라지는 반지름 (반경 대비, 구멍 둘레)
    float fullD = 1f, t0, nextChunk;
    SpriteRenderer[] old;
    SpriteRenderer core, ground;
    GameObject fx;
    MaterialPropertyBlock mpb;
    struct Chunk { public SpriteRenderer r; public float rad, ang, size; public Color c; }
    readonly List<Chunk> chunks = new List<Chunk>();
    readonly Stack<SpriteRenderer> freeChunks = new Stack<SpriteRenderer>();

    static Material groundMat;
    static bool matTried;
    static Sprite white;
    static Texture2D cpuGround;
    static Texture cpuSrc;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { groundMat = null; matTried = false; white = null; cpuGround = null; cpuSrc = null; live.Clear(); }

    // 겹친 블랙홀은 바닥을 한 번에 같이 계산해요 (12-04 사용자 "블랙홀이 두 개 겹쳐 있으면 배경이 이상해짐")
    //  예전: 블랙홀마다 원래 바닥을 자기 기준으로만 비틀어 원판을 덮어 그려서, 나중 원판이 앞 소용돌이를 원 모양으로 잘랐어요 (같은 순서 1 이라 앞뒤도 바뀌었어요)
    //  지금: 살아 있는 블랙홀 모두(최대 HoleMax)를 셰이더 전역 배열로 넘겨 원판마다 같은 식으로 다 같이 비틀어요 → 어느 원판이 그려도 같은 색 · 이음매 없음
    //  마지막으로 LateUpdate 를 도는 블랙홀이 모두의 이번 프레임 값으로 다시 넣어요
    const int HoleMax = 8;
    static readonly List<PxBlackHole> live = new List<PxBlackHole>();
    static readonly Vector4[] holeA = new Vector4[HoleMax], holeB = new Vector4[HoleMax];
    static readonly int idHoles = Shader.PropertyToID("_BHHoles"), idParams = Shader.PropertyToID("_BHParams"), idCount = Shader.PropertyToID("_BHCount");
    Vector4 myA, myB;   // 가운데 xy · R · Rin  /  e · 나이 · 팔 각 · 0
    bool inLive;

    static void PushHoles()
    {
        live.RemoveAll(h => h == null);
        int n = 0;
        foreach(var h in live) {
            if(n >= HoleMax) break;
            holeA[n] = h.myA; holeB[n] = h.myB; n++;
        }
        for(int i = n; i < HoleMax; i++) { holeA[i] = Vector4.zero; holeB[i] = Vector4.zero; }
        Shader.SetGlobalVectorArray(idHoles, holeA);
        Shader.SetGlobalVectorArray(idParams, holeB);
        Shader.SetGlobalFloat(idCount, n);
    }

    void SetLive(bool on)
    {
        if(on == inLive) return;
        inLive = on;
        if(on) live.Add(this); else live.Remove(this);
        PushHoles();
    }

    void OnDisable() => SetLive(false);

    static Sprite White => white != null ? white : (white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f));

    public void Init(float fullDiameter, SpriteRenderer[] oldRenderers)
    {
        fullD = Mathf.Max(1e-3f, fullDiameter);
        old = oldRenderers;
        t0 = Time.time;
        mpb = new MaterialPropertyBlock();
        var cg = new GameObject("PxFx");
        cg.transform.SetParent(transform, false);
        core = cg.AddComponent<SpriteRenderer>();
        core.sortingLayerName = "Mine";
        core.sortingOrder = 3;
        core.enabled = false;
        fx = new GameObject("PxBlackHoleGround");
        fx.transform.position = transform.position;
        var gg = new GameObject("Ground");
        gg.transform.SetParent(fx.transform, false);
        ground = gg.AddComponent<SpriteRenderer>();
        ground.sprite = White;
        ground.sortingLayerName = "Mine";
        ground.sortingOrder = 1;
        ground.enabled = false;
        if(!matTried) {
            matTried = true;
            var sh = Resources.Load<Shader>("Shaders/PxBlackHoleGround");
            if(sh != null && sh.isSupported) groundMat = new Material(sh);
            else Debug.LogWarning("[전투 픽셀] 블랙홀 바닥 셰이더를 못 써요 (Resources/Shaders/PxBlackHoleGround) — 바닥 비틀기 없이 보여요");
        }
        if(groundMat != null) ground.sharedMaterial = groundMat;
    }

    void OnDestroy()
    {
        SetLive(false);
        if(fx != null) Destroy(fx);
    }

    void LateUpdate()
    {
        var frames = CombatPx.On ? CombatPx.Frames("px_bh_core", 232, CoreFrames, 6, 368f) : null;
        bool on = frames != null && core != null;
        if(old != null) foreach(var o in old) if(o != null) o.forceRenderingOff = on;
        if(core != null) core.enabled = on;
        if(fx != null) fx.SetActive(on);
        if(!on || fx == null) { SetLive(false); return; }
        float age = Time.time - t0;
        int k = Mathf.Max(0, (int)(age * Tuning.Get("fx_px_bh_fps", 16f))) % CoreFrames;
        core.sprite = frames[k];
        // 다 열린 지름 = 준 값과 지금까지 가장 큰 부모 크기 중 큰 쪽 (운석 중력 우물 · 종결은 Visual(…, 0) 으로 지름을 안 줘요)
        fullD = Mathf.Max(fullD, Mathf.Abs(transform.lossyScale.x));
        float e = Mathf.Clamp01(Mathf.Abs(transform.lossyScale.x) / fullD);
        Vector3 c = transform.position; c.z = 0f;
        fx.transform.position = c;
        float R = fullD * 0.5f, Rin = R * Mathf.Max(1f, Tuning.Get("bh_reach", 1.8f));
        var g = RemasterUI.GroundNow;
        bool hasGround = g != null && g.gameObject.activeInHierarchy && g.sprite != null;

        // ① 바닥 비틀기
        ground.enabled = hasGround && groundMat != null && e > 0.001f && Tuning.Get("bh_ground", 1f) > 0f;
        if(ground.enabled) {
            ground.transform.localScale = new Vector3(Rin * 2f, Rin * 2f, 1f);   // 흰 그림 1장 = 1월드
            var tex = g.sprite.texture;
            Bounds b = g.bounds;
            ground.GetPropertyBlock(mpb);
            mpb.SetTexture("_GroundTex", tex);
            mpb.SetVector("_GroundSize", new Vector4(1f / tex.width, 1f / tex.height, tex.width, tex.height));
            mpb.SetVector("_GroundST", new Vector4(1f / b.size.x, 1f / b.size.y, -b.min.x / b.size.x, -b.min.y / b.size.y));
            mpb.SetColor("_GroundTint", g.color);
            mpb.SetVector("_Center", new Vector4(c.x, c.y, 0f, 0f));
            mpb.SetVector("_P0", new Vector4(R, Rin, e, age));
            mpb.SetVector("_P1", new Vector4(Tuning.Get("bh_tw0", 0.9f), Tuning.Get("bh_twr", 1.4f), Tuning.Get("bh_pull", 0.35f), Tuning.Get("bh_dark", 0.45f)));
            mpb.SetVector("_P2", new Vector4(Tuning.Get("bh_purple", 0.85f), Tuning.Get("bh_arm", 0.45f), k / (float)CoreFrames * 2f * Mathf.PI / 3f, 0f));
            ground.SetPropertyBlock(mpb);
            myA = new Vector4(c.x, c.y, R, Rin);
            myB = new Vector4(e, age, k / (float)CoreFrames * 2f * Mathf.PI / 3f, 0f);
            if(inLive) PushHoles(); else SetLive(true);
        } else SetLive(false);

        // ② 땅 조각
        float dt = Time.deltaTime;
        nextChunk -= dt * Tuning.Get("bh_chunks", 15f) * e;
        while(nextChunk <= 0f) {
            nextChunk += 1f;
            if(chunks.Count >= 60) continue;
            float a0 = Random.Range(0f, Mathf.PI * 2f), r0 = Random.Range(R * 0.95f, Rin * 0.9f);
            Color col = hasGround ? GroundColor(g, c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * r0) : new Color(0.4f, 0.32f, 0.55f);
            col = new Color(Mathf.Clamp01(col.r * 1.3f + 0.03f), Mathf.Clamp01(col.g * 1.3f + 0.03f), Mathf.Clamp01(col.b * 1.3f + 0.03f), 1f);
            var r = freeChunks.Count > 0 ? freeChunks.Pop() : NewChunk();
            chunks.Add(new Chunk { r = r, rad = r0, ang = a0, size = Random.value < 0.34f ? 2f : 4f, c = col });
        }
        float wpu = CombatPx.WorldPerUnit;
        float texel = hasGround ? g.bounds.size.x / g.sprite.texture.width : 2f * wpu;   // 바닥 한 칸 (월드)
        Vector2 org = hasGround ? (Vector2)g.bounds.min : Vector2.zero;
        float purple = Tuning.Get("bh_purple", 0.85f);
        for(int i = chunks.Count - 1; i >= 0; i--) {
            var ch = chunks[i];
            float q = Mathf.Max(0f, 1f - ch.rad / Rin);
            ch.rad -= (0.163f + 2.28f * q * q) * R * dt;     // 안으로 (가운데일수록 빨라요)
            ch.ang += (0.6f + 3f * q * q) * dt;               // 반시계 (바닥 비틀기와 같은 쪽)
            if(ch.rad < R * HoleR || e <= 0.001f || ch.r == null) {
                if(ch.r != null) { ch.r.enabled = false; freeChunks.Push(ch.r); }
                chunks.RemoveAt(i);
                continue;
            }
            chunks[i] = ch;
            float size = (ch.rad > R * 0.6f ? ch.size : 2f) * wpu;
            Vector3 p = c + new Vector3(Mathf.Cos(ch.ang), Mathf.Sin(ch.ang), 0f) * ch.rad;
            // 바닥 칸에 맞춰요 (왼쪽 아래 모서리를 칸 모서리에)
            p.x = org.x + Mathf.Floor((p.x - size * 0.5f - org.x) / texel) * texel + size * 0.5f;
            p.y = org.y + Mathf.Floor((p.y - size * 0.5f - org.y) / texel) * texel + size * 0.5f;
            float x = ch.rad / Rin, fr = Mathf.Max(0f, 1f - x * x); fr *= fr;
            float lum = ch.c.r * 0.3f + ch.c.g * 0.59f + ch.c.b * 0.11f;
            var pc = new Color(Mathf.Clamp01(lum * 1.3f + 0.04f * fr), Mathf.Clamp01(lum * 0.75f), Mathf.Clamp01(lum * 2.1f + 0.1f * fr));
            var col = Color.Lerp(ch.c, pc, purple * e * Mathf.Pow(fr, 1.2f));
            col.a = Mathf.Clamp01((ch.rad - R * HoleR) / (R * 0.163f)) * e;
            ch.r.color = col;
            ch.r.transform.position = p;
            ch.r.transform.localScale = new Vector3(size, size, 1f);
            ch.r.enabled = true;
        }
    }

    SpriteRenderer NewChunk()
    {
        var go = new GameObject("chunk");
        go.transform.SetParent(fx.transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = White;
        r.sortingLayerName = "Mine";
        r.sortingOrder = 2;
        return r;
    }

    // 바닥 그림의 그 자리 색 (바닥 그림을 한 번 반 크기로 읽어 둬요 — 바닥 그림은 읽기 꺼짐이라 화면 복사로) · 운석 땅 조각도 써요 (PxMeteorBoom)
    internal static Color GroundColor(SpriteRenderer g, Vector3 p)
    {
        var tex = g.sprite.texture;
        if(cpuGround == null || cpuSrc != tex) {
            int w = Mathf.Max(1, tex.width / 2), h = Mathf.Max(1, tex.height / 2);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            if(cpuGround == null || cpuGround.width != w || cpuGround.height != h) cpuGround = new Texture2D(w, h, TextureFormat.RGBA32, false);
            cpuGround.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            cpuSrc = tex;
        }
        Bounds b = g.bounds;
        return cpuGround.GetPixelBilinear((p.x - b.min.x) / b.size.x, (p.y - b.min.y) / b.size.y) * g.color;
    }
}

// 운석 그림 (CombatPx.MeteorSkin): 불꽃 꼬리(504, 날아가는 방향 1장 · 2장 일렁) 위에 돌(505, 원래 돌이 도는 각도를 따라 8장).
//  두 그림 모두 가운데 = 돌 가운데 · 부모(Rock)는 돌지 않아요
public class PxMeteor : MonoBehaviour
{
    SpriteRenderer rock, tail;
    Sprite[] rockF, tailF;
    Transform spin;
    int dir;
    float phase;

    public void Init(Sprite[] rockFrames, Sprite[] tailFrames, int dir32, Transform spinFrom)
    {
        rockF = rockFrames; tailF = tailFrames; dir = dir32; spin = spinFrom;
        phase = Random.Range(0f, 10f);
        tail = Make("Tail", 504);
        rock = Make("Rock", 505);
        LateUpdate();
    }

    SpriteRenderer Make(string name, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = RemasterFx.FxLayer;
        sr.sortingOrder = order;
        return sr;
    }

    void LateUpdate()
    {
        if(rock == null || tail == null) return;
        float z = spin != null ? spin.eulerAngles.z : 0f;
        rock.sprite = rockF[((Mathf.RoundToInt(-z / 45f) % 8) + 8) % 8];
        tail.sprite = tailF[dir + 32 * (((int)((Time.time + phase) * Tuning.Get("fx_px_tail_fps", 6f))) & 1)];
    }
}

// 혜성탄 CB 「별가루」 (2026-12-04 사용자 "혜성탄 디자인" → "좀 더 혜성처럼" → "별가루로 해줘") — 미리보기 previews/unused/comet_CB.gif · tools/art/fusion_shots_gif.py (CB)
//  머리 = 흰 핵 · 하늘 빛무리 · 네 갈래 빛 (1단위 칸, 돌지 않아요) · 꼬리 = 지나온 길을 따라 가늘어지는 하늘색 줄 (셰이더 PxCometTail)
//  별가루 = 6단위마다 길 양옆에 2칸 가루 (흰 · 하늘 · 연보라, 20% 는 십자 별) → 0.5~0.9초 동안 천천히 흩어지며 옅어져요 (혜성이 끝나도 남아요, PxCometDust)
//  원래 머리 · 선 꼬리는 숨겨요 (CometShot 이 계속 움직이고 피해를 줘요) · Tuning comet_px 1 (0 = 예전)
public class PxComet : MonoBehaviour
{
    static Material tailMat;
    static bool tried;
    static Sprite headSprite;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { tailMat = null; tried = false; headSprite = null; }

    Renderer[] old;
    SpriteRenderer head, tail;
    MaterialPropertyBlock mpb;
    readonly Vector4[] pts = new Vector4[32];
    Vector3 lastEmit, lastHead;
    Vector2 dir = Vector2.up;
    float toNext, fadeU;
    bool started;

    public static PxComet Attach(GameObject go, params Renderer[] oldRenderers)
    {
        if(go == null || !CombatPx.On || Tuning.Get("comet_px", 1f) <= 0f) return null;
        var c = go.AddComponent<PxComet>();
        c.old = oldRenderers;
        return c;
    }

    // 머리 그림 (미리보기 CB 머리 그대로 · 31칸)
    static Sprite HeadSprite()
    {
        if(headSprite != null) return headSprite;
        const int S = 31; const float c = S / 2f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[S * S];
        Color a0 = new Color(124 / 255f, 200 / 255f, 1f), a1 = new Color(196 / 255f, 236 / 255f, 1f), a2 = Color.white, arm = new Color(246 / 255f, 252 / 255f, 1f);
        for(int y = 0; y < S; y++) for(int x = 0; x < S; x++) {
            float dx = x + 0.5f - c, dy = y + 0.5f - c, d = Mathf.Sqrt(dx * dx + dy * dy);
            Color o = new Color(0, 0, 0, 0);
            if(d < 14f) o = new Color(a0.r, a0.g, a0.b, 0.5f);
            if(d < 10f) o = a1;
            if(d < 6f) o = a2;
            bool v = Mathf.Abs(dx) < 1.2f && Mathf.Abs(Mathf.Abs(dy) - 8.4f) < 5.4f;
            bool h = Mathf.Abs(dy) < 1.2f && Mathf.Abs(Mathf.Abs(dx) - 8.4f) < 5.4f;
            if((v || h) && d >= 6f) o = arm;
            px[y * S + x] = o;
        }
        tex.SetPixels(px); tex.Apply(false);
        return headSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }

    void Start()
    {
        if(old != null) foreach(var o in old) if(o != null) o.forceRenderingOff = true;
        mpb = new MaterialPropertyBlock();
        head = new GameObject("PxCometHead").AddComponent<SpriteRenderer>();
        head.transform.SetParent(transform, false);
        head.sprite = HeadSprite();
        head.sortingLayerName = RemasterFx.FxLayer;
        head.sortingOrder = 502;
        // 12-04 버그 "혜성탄 쏘면 화면이 하얘져": 그림 31칸이 크기 1(= 월드 31칸)로 한 프레임 그려져 화면을 덮었어요 → 크기를 맞춘 뒤에만 보여요
        head.transform.localScale = new Vector3(CombatPx.WorldPerUnit, CombatPx.WorldPerUnit, 1f);
        head.enabled = false;
        if(!tried) {
            tried = true;
            var sh = Resources.Load<Shader>("Shaders/PxCometTail");
            if(sh != null && sh.isSupported) tailMat = new Material(sh);
            else Debug.LogWarning("[전투 픽셀] 혜성 꼬리 셰이더를 못 써요 (Resources/Shaders/PxCometTail)");
        }
        if(tailMat != null) {
            tail = new GameObject("PxCometTail").AddComponent<SpriteRenderer>();
            tail.transform.SetParent(transform, false);
            tail.sprite = PxMeteorFx.White;
            tail.sharedMaterial = tailMat;
            tail.sortingLayerName = RemasterFx.FxLayer;
            tail.sortingOrder = 500;
            tail.enabled = false;
        }
    }

    // CometShot 이 매 프레임: 머리 자리 · 꼬리 점 (0 = 머리) · 피해 꼬리 길이 (월드) · 끝나는 중이면 fade 0~1
    //  12-04 사용자 "너 입맛대로 제일 멋지고 적이 많을 때 어수선하지 않게" (H3 바탕): 머리 · 꼬리를 셰이더 한 장으로 (PxCometTail)
    //   머리 = 흰 불꽃 물방울 (comet_px_head 배율) · 꼬리 = 머리 쪽 넓은 흰 김 → 가는 하늘 줄 · 별가루는 드물게 (comet_dust_gap 16 · 별 없음)
    public void Draw(Vector3 headPos, List<Vector3> trail, float tailLen, float fade)
    {
        if(head == null) return;
        head.enabled = false;   // 머리는 셰이더가 그려요 (그림은 남겨만 둬요)
        PxMeteorFx.Grid(out var org, out float u);
        float wpu = CombatPx.WorldPerUnit;
        // 날아가는 방향
        Vector3 mv = headPos - lastHead;
        if(mv.sqrMagnitude > 1e-10f) dir = ((Vector2)mv).normalized;
        lastHead = headPos;
        // 별가루 (드물게)
        if(fade < 0f) {
            float gap = Mathf.Max(2f, Tuning.Get("comet_dust_gap", 16f)) * wpu;
            if(!started) { started = true; lastEmit = headPos; toNext = gap; }
            Vector3 dv = headPos - lastEmit;
            float L = dv.magnitude;
            if(L > 1e-6f) {
                Vector3 d = dv / L, n = new Vector3(-d.y, d.x, 0f);
                float s = toNext; int guard = 0;
                while(s <= L && guard++ < 200) {
                    Vector3 p = lastEmit + d * s;
                    float lk = Tuning.Get("comet_dust_life", 0.6f);
                    PxCometDust.Emit(p + n * (Random.Range(-7f, 7f) * wpu), (n * Random.Range(-9f, 9f) - d * Random.Range(0f, 15f)) * wpu, Random.Range(0.5f, 0.9f) * lk);
                    s += gap;
                }
                toNext = s - L;
                lastEmit = headPos;
            }
        }
        if(tail == null) return;
        fadeU = fade >= 0f ? fade * 3f : 0f;
        float headA = fade >= 0f ? 1f - Mathf.Clamp01(fade / 0.25f) : 1f;
        float hk = Tuning.Get("comet_px_head", 1.15f);
        // 꼬리 점 (그리는 길이 = 피해 꼬리 × comet_px_tail, 32점까지 고르게)
        int cnt = trail != null ? trail.Count : 0;
        float showLen = Mathf.Max(0.05f, tailLen * Tuning.Get("comet_px_tail", 0.5f));
        float total = 0f;
        for(int i = 1; i < cnt; i++) {
            float sg = Vector3.Distance(trail[i - 1], trail[i]);
            if(total + sg >= showLen) { cnt = i + 1; break; }
            total += sg;
        }
        int m = 0;
        float xmin = headPos.x, xmax = headPos.x, ymin = headPos.y, ymax = headPos.y;
        if(cnt >= 2 && total > 1e-4f && fadeU < 1f) {
            m = Mathf.Min(32, cnt);
            float acc = 0f; int src = 1;
            pts[0] = new Vector4(trail[0].x, trail[0].y, 0f, 0f);
            for(int k = 1; k < m; k++) {
                float want = total * k / (m - 1);
                while(src < cnt - 1 && acc + Vector3.Distance(trail[src - 1], trail[src]) < want) { acc += Vector3.Distance(trail[src - 1], trail[src]); src++; }
                float seg = Vector3.Distance(trail[src - 1], trail[src]);
                Vector3 p = Vector3.Lerp(trail[src - 1], trail[src], seg > 1e-6f ? Mathf.Clamp01((want - acc) / seg) : 1f);
                pts[k] = new Vector4(p.x, p.y, want / wpu, 0f);
                xmin = Mathf.Min(xmin, p.x); xmax = Mathf.Max(xmax, p.x); ymin = Mathf.Min(ymin, p.y); ymax = Mathf.Max(ymax, p.y);
            }
            for(int k = m; k < 32; k++) pts[k] = pts[m - 1];
        }
        if(m == 0 && headA <= 0f) { tail.enabled = false; return; }
        float pad = (13f * 1.9f * hk + 8f) * wpu;
        tail.enabled = true;
        tail.transform.position = new Vector3((xmin + xmax) * 0.5f, (ymin + ymax) * 0.5f, 0f);
        tail.transform.localScale = new Vector3(xmax - xmin + 2f * pad, ymax - ymin + 2f * pad, 1f);
        tail.GetPropertyBlock(mpb);
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVectorArray("_Pts", pts);
        mpb.SetVector("_P", new Vector4(m, fadeU, showLen / wpu, headA));
        mpb.SetVector("_Head", new Vector4(headPos.x, headPos.y, dir.x, dir.y));
        mpb.SetVector("_Q", new Vector4(hk, Tuning.Get("comet_px_width", 1f), 0f, 0f));
        tail.SetPropertyBlock(mpb);
    }
}

// 혜성 별가루 (모든 혜성 같이 · 혜성이 끝나도 남아요): 2칸 네모 (20% 는 십자 별) · 0.5~0.9초 · 반이 지나면 옅어져요
public class PxCometDust : MonoBehaviour
{
    struct Dust { public Vector3 p, v; public float t0, life; public Color c; public bool star; public SpriteRenderer r; }
    static PxCometDust inst;
    static Sprite starSprite;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; starSprite = null; }
    readonly List<Dust> live = new List<Dust>();
    readonly Stack<SpriteRenderer> free = new Stack<SpriteRenderer>();
    static readonly Color[] Cols = { new Color(246 / 255f, 252 / 255f, 1f), new Color(170 / 255f, 226 / 255f, 1f), new Color(200 / 255f, 180 / 255f, 1f) };

    // 십자 별 (6칸: 가운데 2칸 + 네 방향 2칸)
    static Sprite Star()
    {
        if(starSprite != null) return starSprite;
        var tex = new Texture2D(6, 6, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color[36];
        for(int y = 0; y < 6; y++) for(int x = 0; x < 6; x++) px[y * 6 + x] = ((x == 2 || x == 3) || (y == 2 || y == 3)) ? Color.white : new Color(0, 0, 0, 0);
        tex.SetPixels(px); tex.Apply(false);
        return starSprite = Sprite.Create(tex, new Rect(0, 0, 6, 6), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }

    public static void Emit(Vector3 p, Vector3 v, float life)
    {
        if(inst == null) inst = new GameObject("PxCometDust").AddComponent<PxCometDust>();
        if(inst.live.Count >= 400) return;
        var r = inst.free.Count > 0 ? inst.free.Pop() : inst.NewR();
        inst.live.Add(new Dust { p = p, v = v, t0 = Time.time, life = life, c = Cols[Random.Range(0, 3)], star = Random.value < Tuning.Get("comet_dust_star", 0f), r = r });
    }

    SpriteRenderer NewR()
    {
        var go = new GameObject("dust");
        go.transform.SetParent(transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sortingLayerName = RemasterFx.FxLayer;
        r.sortingOrder = 501;
        return r;
    }

    void OnDestroy() { if(inst == this) inst = null; }

    void LateUpdate()
    {
        float now = Time.time, wpu = CombatPx.WorldPerUnit;
        PxMeteorFx.Grid(out var org, out float u);
        for(int i = live.Count - 1; i >= 0; i--) {
            var d = live[i];
            float age = now - d.t0, k = age / d.life;
            if(k >= 1f || d.r == null) {
                if(d.r != null) { d.r.enabled = false; free.Push(d.r); }
                live.RemoveAt(i);
                continue;
            }
            Vector3 p = d.p + d.v * age;
            bool star = d.star && k < 0.6f;
            d.r.sprite = star ? Star() : PxMeteorFx.White;
            float sz = star ? wpu : 2f * wpu;   // 별은 6칸 그림 (1칸 = 1단위) · 가루는 흰 그림 1장 = 2단위
            d.r.transform.localScale = new Vector3(sz, sz, 1f);
            // 왼쪽 아래 모서리를 1단위 칸에 (미리보기 int(x), int(y) 에서 2칸)
            float gx = org.x + Mathf.Floor((p.x - org.x) / u) * u, gy = org.y + Mathf.Floor((p.y - org.y) / u) * u;
            d.r.transform.position = new Vector3(gx + u, gy + u, 0f);
            float a = (1f - 0.5f * Mathf.Max(0f, (k - 0.5f) / 0.5f)) * Tuning.Get("comet_dust_alpha", 0.6f);   // 12-04 옅게
            d.r.color = new Color(d.c.r, d.c.g, d.c.b, a);
            d.r.enabled = true;
        }
    }
}
