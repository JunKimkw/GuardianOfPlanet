using UnityEngine;

// 새 픽셀 적 (2026-11-30 사용자: "베헤모스 그린 거 적용시켜 봐") — 1 베헤모스 행성 일반 적에 '베헤모스 새끼 짐승'
//  그림: Resources/PixelMob/mob_behemoth.png — 88×88 걷기 8장 가로 한 줄 (작업 폴더 tools/art/mob_behemoth.py). 머리가 아래
//  원래 적 프리팹은 그대로: 원래 그림(Body)은 끄고 새 그림을 얹어요. 매 프레임 Body 의 색(맞음·얼음·죽음 흐려짐)·그리는 순서를 따라가요
//  크기 = 우주선과 같은 픽셀 크기 (화면 세로 780칸 × pixel_mob_scale, 기본 2/3 → 그림 한 칸 = 게임 2단위). 바닥 그림자 · 마리마다 걸음 박자 다르게
//  pixel_mob 0 이면 원래 그림. 지금은 1 베헤모스 행성만 (테스트실 O 에서 배경을 베헤모스로 바꿔도 돼요)
public class PixelMob : MonoBehaviour
{
    const int Frames = 8, Cell = 88, Dirs = 16;   // 16방향 (반시계 22.5°씩, 0번 = 아래를 봄) × 8장 — 2026-11-30 "밑에서 올라오는 적이 뒤로 걷는 것 같아"
    const float ArtPpu = 780f / 19f;
    static Sprite[] walk, die;
    static int dieN = Frames;   // 죽는 모션 장수 (그림 폭 ÷ 88)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { walk = null; die = null; }

    SpriteRenderer body, art, shadow;
    Enemy enemy;
    float offset;
    bool dying;

    static bool Load()
    {
        if(walk != null && walk[0] != null) return true;
        var tex = Resources.Load<Texture2D>("PixelMob/mob_behemoth");
        if(tex == null) return false;
        tex.filterMode = FilterMode.Point;
        walk = Cut(tex);
        // 죽는 모션 Y = 사용자 타임라인 + 다듬기 (tools/art/mob_death_v5.py 의 frames_Y, 11장 · 25장/초 = 0.44초)
        //  0~40ms 온몸 하양 (+ 밀림) → 40~120ms 납작 → 튕겨 늘어나며 몸 색 돌아옴
        //  → 120~250ms 몸 색 픽셀 72개 (대부분 1칸) 가 몸 둘레로 튀었다 떨어짐 + 가운데 작은 회색 연기 → 250~440ms 반투명 잔상이 줄며 사라짐
        //  2026-11-30 사용자: 회색 연기 → 타임라인 (ChatGPT 표) → "네 방식대로" → "더 작게 더 많이, 범위 줄여". 장수는 그림 폭에서 읽어요. 화면 흔들림은 끔 (KillShake)
        var dt = Resources.Load<Texture2D>("PixelMob/mob_behemoth_die");
        if(dt != null) {
            dt.filterMode = FilterMode.Point;
            dieN = Mathf.Max(1, dt.width / Cell);
            die = Cut(dt, dieN);
        }
        return true;
    }

    // 줄 k(위에서부터) = 방향, 칸 i = 장 → [k * 8 + i]
    static Sprite[] Cut(Texture2D t, int n = Frames)
    {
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
        if(walk.Length < Dirs * Frames) return 0;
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
        if(body == null || !Load()) { Destroy(this); return; }
        enemy = GetComponent<Enemy>();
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
        float sc = worldPerArt * ArtPpu / parent;
        Vector3 c = body.bounds.center;
        art.transform.position = c;
        shadow.transform.position = c + new Vector3(4f, -5f, 0f) * worldPerArt;
        art.transform.rotation = shadow.transform.rotation = Quaternion.identity;
        art.transform.localScale = shadow.transform.localScale = new Vector3(sc, sc, 1f);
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
        bool on = Tuning.Get("pixel_mob", 1f) > 0f && PgPlanet() == 0;
        foreach(var e in em.enemyData) {
            if(e == null || e.IsBoss) continue;
            var m = e.GetComponent<PixelMob>();
            if(on && m == null) e.gameObject.AddComponent<PixelMob>();
            else if(!on && m != null) m.Off();
        }
    }
}
