using System.Collections.Generic;
using UnityEngine;

// 종결 5 「별똥별 폭풍」(분열 쌍발 합체) 픽셀판 A 「별똥별」 그림 (2026-12-05 사용자 "다음 분열쌍발 해줘" → 미리보기 A 별똥별 · B 불꽃 유성 중 "a로 해줘")
//  미리보기 previews/used/고르기_별똥별폭풍.html (A) · 식 tools/art/star_shower_gif.py (A) — 숫자를 바꾸면 둘 다 바꿔요
//  한 칸 = 게임 2단위 (미리보기 1px · 바닥 칸) · 움직임 · 피해는 Ultimates.cs StarShowerPx · MeteorPx (예전 StarShower · Meteor 와 같아요) · 여기는 그리기만
//  | 무엇 | 그리는 곳 | 어떻게 |
//  | 꼬리 · 머리 · 터짐 빛 덩이 | Bullets 546 | 지도(RenderTexture, 한 칸 2단위) r = 꼬리 알갱이 더하기 · g = 머리 · 빛 덩이 큰 값 → 별빛 색 띠 (셰이더 PxStarSplat → PxStarTrail) |
//  | 네 갈래 빛 별 | Bullets 547 | 닿을 때 번쩍 컸다 줄어요 (PxStarFlare · 돌지 않음) |
//  | 머리 십자 반짝 · 반짝 가루 · 반짝 불티 | Bullets 548 | 칸 하나짜리 네모를 메시 하나로 (Sprites/Default · 꼭짓점 색) |
//  | 땅 빛 · 충격파 | Mine 2 | 떨어질 자리 · 머리 밑 · 터진 자리 · 거대 유성 땅 충격파 띠 (PxStarGround) |
//  예전 그림 (빙글 도는 흰 별 · 매끈한 꼬리 · 원 · 화면 번쩍 · 고리) 은 안 써요 · Tuning ult_splitdbl_px 0 = 예전
//  한방 P1 (12-05 사용자 "너무 한방이 없는 느낌이야" → 미리보기 previews/used/고르기_별똥별_한방.html P1 쿵 → "p1으로해줘")
//   그림은 그대로 · 크기 · 세기 · 대비만 (미리보기 PUNCH["P1"]) · Tuning ult_splitdbl_px_punch 0 = 한방 전 (A)
//  | 무엇 | 한방 전 (A) | 한방 (P1) |
//  | 유성 네 갈래 별 | 0.7R · 0.22초 | 0.9R · 0.26초 |
//  | 유성 빛 덩이 · 식는 시간 | × 1 · 0.28초 | × 1.15 · 0.34초 |
//  | 유성 땅 빛 | 0.55 · 0.45초 | 0.85 · 0.5초 + 땅 고리 (0.3R → 1.2R · 0.22초 · 폭 4칸 · 0.5) |
//  | 거대 유성 떨어질 때 | 떨어질 자리 빛 0.5 | 0.8 + 좁혀 드는 땅 고리 (1.6R → 0.3R · 폭 5칸 · 0.35) · 화면 어둡게 (아래) · 머리 × 1.25 |
//  | 거대 유성 터질 때 | 별 0.95R · 0.3초 · 덩이 14 · 0.4초 · 불티 28 | 별 1.35R · 0.4초 · 덩이 18 × 1.25 · 0.55초 · 불티 40 |
//  | 거대 유성 충격파 | 1.6R · 0.35초 · 폭 7칸 · 0.7 | 2.6R · 0.5초 · 폭 10칸 · 0.9 + 땅 별 자국 (1.1R · 0.6 · 1.2초 세 단으로 식음) |
//  | 화면 어둡게 | 없음 | 거대 유성 떨어지는 0.6초 동안 22% (ult_splitdbl_px_dim) → 터지고 0.2초 뒤 0.7초 동안 돌아와요 · Bullets 545 (PxStarDim) |
public static class PxStar
{
    static Material splat, trail, flare, ground, dots, dim;
    static bool warned;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { splat = trail = flare = ground = dots = dim = null; warned = false; }

    internal static Material Splat => splat;
    internal static Material Trail => trail;
    internal static Material Flare => flare;
    internal static Material Ground => ground;
    internal static Material Dim => dim;   // 없어도 돼요 (화면 어둡게만 빠져요)

    // 한방 P1 켬 (12-05) — 0 = 한방 전 A
    internal static bool Punch => Tuning.Get("ult_splitdbl_px_punch", 1f) > 0f;

    // 미리보기 색 (흰 · 옅은 노랑 · 주황 · 분홍 · 연보라)
    internal static readonly Color White = new Color32(255, 252, 236, 255), Pale = new Color32(255, 232, 150, 255), Orange = new Color32(255, 184, 90, 255),
        Pink = new Color32(246, 112, 96, 255), Lav = new Color32(200, 150, 230, 255);

    static Material Load(ref Material m, string name)
    {
        if(m != null) return m;
        var sh = Resources.Load<Shader>("Shaders/" + name);
        if(sh != null && sh.isSupported) m = new Material(sh);
        return m;
    }

    internal static Material Dots {
        get {
            if(dots != null) return dots;
            var sh = Shader.Find("Sprites/Default");
            if(sh == null) return null;
            dots = new Material(sh) { mainTexture = Texture2D.whiteTexture };
            return dots;
        }
    }

    // 픽셀판을 쓸 수 있는지 (전투 픽셀 켬 · Tuning ult_splitdbl_px 1 · 셰이더 넷)
    public static bool Ready()
    {
        if(!CombatPx.On || Tuning.Get("ult_splitdbl_px", 1f) <= 0f) return false;
        bool ok = (Load(ref splat, "PxStarSplat") != null) & (Load(ref trail, "PxStarTrail") != null)
                  & (Load(ref flare, "PxStarFlare") != null) & (Load(ref ground, "PxStarGround") != null) & (Dots != null);
        Load(ref dim, "PxStarDim");
        if(!ok && !warned) {
            warned = true;
            Debug.LogWarning("[전투 픽셀] 별똥별 폭풍 픽셀판 셰이더를 못 써요 (Resources/Shaders/PxStar*) — 예전 그림으로 보여요");
        }
        return ok;
    }
}

[DefaultExecutionOrder(1000)]   // 유성들이 다 움직인 뒤 (모든 LateUpdate 의 끝)
public class PxStarFx : MonoBehaviour
{
    public const int Main = 0, Frag = 1, Giant = 2;
    static readonly float[] CapCells = { 150f, 45f, 260f };   // 꼬리 길이 최대 (칸)
    const int MaxQuads = 12000;

    // 날아가는 것 하나 (유성 · 조각 · 거대 유성) — 부르는 쪽이 매 프레임 Move · 유성 · 거대 유성은 Aim (땅 빛)
    public class Shot
    {
        internal int kind;
        internal float rhC;                 // 머리 반지름 (칸)
        internal bool arms;                 // 머리 십자 반짝 (유성 · 거대 유성 · 큰 조각)
        internal bool alive = true, started;
        internal Vector2 hp, d = Vector2.down, lastP, target;
        internal float lastT, toPuff, toDust, lastMove, tR, prog = -1f;

        public void Move(Vector3 p) { if(inst != null && alive) inst.Emit(this, p); }
        public void Aim(Vector3 to, float radius, float k) { target = to; tR = radius; prog = Mathf.Clamp01(k); }
        public void End() { alive = false; }
    }

    struct Puff { public float tb, life, r0, hm, wd; public Vector2 pos, vel; }
    struct Dust { public float tb, life; public Vector2 pos, vel; public bool big; }
    struct Lobe { public float a, dist, r, dl; }
    struct Spark { public float a, v, life; public bool big; }
    class Boom
    {
        public int kind;
        public Vector2 at;
        public float R, t0, rot, seed;
        public bool punch;   // 터질 때 한방 P1 이었는지 (끝까지 같은 숫자로)
        public Lobe[] lobes;
        public Spark[] sparks;
    }

    static PxStarFx inst;
    static int[] quadIdx;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; }

    readonly List<Shot> shots = new List<Shot>();
    readonly List<Puff> puffs = new List<Puff>();
    readonly List<Dust> dust = new List<Dust>();
    readonly List<Boom> booms = new List<Boom>();
    readonly List<Vector3> pv = new List<Vector3>(), lv = new List<Vector3>(), dv = new List<Vector3>();
    readonly List<Vector4> pu = new List<Vector4>(), lu = new List<Vector4>(), lu2 = new List<Vector4>();
    readonly List<Color> dc = new List<Color>();
    readonly List<Vector2> duv = new List<Vector2>();
    readonly List<SpriteRenderer> lights = new List<SpriteRenderer>(), flares = new List<SpriteRenderer>();
    readonly List<MaterialPropertyBlock> lightM = new List<MaterialPropertyBlock>(), flareM = new List<MaterialPropertyBlock>();
    Mesh puffMesh, lobeMesh, dotMesh;
    RenderTexture field;
    SpriteRenderer compR, dimR;
    MeshRenderer dotR;
    MaterialPropertyBlock mpb;
    Vector2 org;
    float u, cell, idle;
    int nL, nF;

    static PxStarFx Get()
    {
        if(inst == null) inst = new GameObject("PxStarFx").AddComponent<PxStarFx>();
        return inst;
    }

    // kind = Main · Frag · Giant · size = 예전 머리 크기 (유성 0.9 · 조각 0.3~0.55 · 거대 2.2) · dir = 날아가는 쪽
    public static Shot Launch(int kind, float size, Vector3 dir)
    {
        var fx = Get();
        var s = new Shot {
            kind = kind,
            rhC = Mathf.Max(2f, 6.5f * size / 0.9f) * Mathf.Max(0.2f, Tuning.Get("ult_splitdbl_px_head", 1f)) * (kind == Giant && PxStar.Punch ? 1.25f : 1f),
            arms = kind != Frag || size >= 0.5f,
            lastMove = Time.time,
        };
        Vector2 d = dir;
        if(d.sqrMagnitude > 1e-10f) s.d = d.normalized;
        fx.shots.Add(s);
        return s;
    }

    // 닿은 자리 터짐 (R = 피해 반경 · 월드) — 빛 덩이 · 네 갈래 빛 별 · 반짝 불티 · 땅 빛 (거대 = 땅 충격파도)
    public static void Burst(int kind, Vector3 at, float R)
    {
        var b = new Boom {
            kind = kind, at = at, R = R, t0 = Time.time,
            rot = Random.Range(0, 4) * Mathf.PI / 16f, seed = Random.Range(0f, 50f), punch = PxStar.Punch,
        };
        int nl = kind == Giant ? (b.punch ? 18 : 14) : kind == Main ? 7 : 4;
        b.lobes = new Lobe[nl];
        for(int i = 0; i < nl; i++)
            b.lobes[i] = new Lobe { a = Random.Range(0f, 2f * Mathf.PI), dist = Random.Range(0.08f, 0.42f), r = Random.Range(0.26f, 0.4f), dl = Random.Range(0f, 0.05f) };
        int ns = kind == Giant ? (b.punch ? 40 : 28) : kind == Main ? 14 : 5;
        b.sparks = new Spark[ns];
        for(int i = 0; i < ns; i++)
            b.sparks[i] = new Spark { a = Random.Range(0f, 2f * Mathf.PI), v = R * Random.Range(1.6f, 2.8f), life = Random.Range(0.3f, 0.5f), big = Random.value < 0.35f };
        Get().booms.Add(b);
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }
    static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        puffMesh = new Mesh { name = "StarPuffs" }; puffMesh.MarkDynamic();
        lobeMesh = new Mesh { name = "StarLobes" }; lobeMesh.MarkDynamic();
        dotMesh = new Mesh { name = "StarDots" }; dotMesh.MarkDynamic();
        if(quadIdx == null) {
            quadIdx = new int[MaxQuads * 6];
            for(int q = 0; q < MaxQuads; q++) {
                int v = q * 4, i = q * 6;
                quadIdx[i] = v; quadIdx[i + 1] = v + 1; quadIdx[i + 2] = v + 2;
                quadIdx[i + 3] = v; quadIdx[i + 4] = v + 2; quadIdx[i + 5] = v + 3;
            }
        }
        compR = PxOrbital.Quad(transform, "Trail", RemasterFx.FxLayer, 546, PxStar.Trail);
        if(PxStar.Dim != null) dimR = PxOrbital.Quad(transform, "Dim", RemasterFx.FxLayer, 545, PxStar.Dim);
        var go = new GameObject("Dots");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = dotMesh;
        dotR = go.AddComponent<MeshRenderer>();
        dotR.sharedMaterial = PxStar.Dots;
        dotR.sortingLayerName = RemasterFx.FxLayer;
        dotR.sortingOrder = 548;
    }

    void OnDestroy()
    {
        if(inst == this) inst = null;
        if(field != null) { field.Release(); Destroy(field); field = null; }
        if(puffMesh != null) Destroy(puffMesh);
        if(lobeMesh != null) Destroy(lobeMesh);
        if(dotMesh != null) Destroy(dotMesh);
    }

    // 지난 자리 → 지금 자리 사이에 꼬리 알갱이 (머리 반지름 × 0.25 칸마다) · 반짝 가루 (8칸 · 조각 11칸마다) — 미리보기 emit
    void Emit(Shot s, Vector3 p3)
    {
        Vector2 p = p3;
        float now = Time.time;
        s.lastMove = now;
        PxMeteorFx.Grid(out org, out u);
        cell = 2f * u;
        float rh = s.rhC * cell;
        float dsp = Mathf.Max(1f, 0.25f * s.rhC) * cell;
        float every = (s.kind == Frag ? 11f : 8f) * cell;
        if(!s.started) { s.started = true; s.hp = s.lastP = p; s.lastT = now; s.toPuff = dsp; s.toDust = every; return; }
        Vector2 seg = p - s.lastP;
        float L = seg.magnitude, dt = now - s.lastT;
        if(L > 1e-7f) {
            s.d = seg / L;
            Vector2 side = new Vector2(-s.d.y, s.d.x);
            float v = dt > 1e-5f ? L / dt / cell : 300f;   // 빠르기 (칸/초)
            float lm = Mathf.Min(1f, CapCells[s.kind] / Mathf.Max(1f, v * 0.2f));   // 꼬리 길이 ≤ 최대
            float x = s.toPuff;
            int guard = 0;
            while(x <= L && guard++ < 400) {
                float f = x / L;
                Vector2 hp = Vector2.Lerp(s.lastP, p, f);
                if(puffs.Count < MaxQuads)
                    puffs.Add(new Puff {
                        tb = s.lastT + f * dt,
                        pos = hp - s.d * (rh * 0.3f) + side * (Random.Range(-0.35f, 0.35f) * rh),
                        vel = (side * Random.Range(-4f, 4f) - s.d * Random.Range(0f, 2.5f * s.rhC)) * cell,
                        r0 = Random.Range(0.72f, 0.86f) * rh,
                        life = 0.2f * lm * Random.Range(0.8f, 1.15f),
                        hm = Random.Range(0.85f, 1.1f),
                        wd = dsp,
                    });
                x += dsp;
            }
            if(x <= L) x = L + dsp;
            s.toPuff = x - L;
            x = s.toDust;
            guard = 0;
            while(x <= L && guard++ < 100) {
                float f = x / L;
                Vector2 hp = Vector2.Lerp(s.lastP, p, f);
                bool frag = s.kind == Frag;
                dust.Add(new Dust {
                    tb = s.lastT + f * dt,
                    pos = hp - s.d * (rh * 1.3f) + side * (Random.Range(-1.4f, 1.4f) * rh),
                    vel = (side * Random.Range(-14f, 14f) + s.d * Random.Range(-10f, 10f) + new Vector2(0f, -10f)) * cell,
                    life = frag ? Random.Range(0.25f, 0.45f) : Random.Range(0.35f, 0.7f),
                    big = Random.value < (frag ? 0.1f : 0.25f),
                });
                x += every;
            }
            if(x <= L) x = L + every;
            s.toDust = x - L;
        }
        s.hp = p; s.lastP = p; s.lastT = now;
    }

    void LateUpdate()
    {
        float now = Time.time;
        PxMeteorFx.Grid(out org, out u);
        cell = 2f * u;
        for(int i = shots.Count - 1; i >= 0; i--) {
            var s = shots[i];
            if(s.alive && now - s.lastMove > 0.5f) s.alive = false;   // 부르는 쪽이 멈췄으면 (장면 바뀜 등) 머리가 굳지 않게
            if(!s.alive) shots.RemoveAt(i);
        }
        for(int i = booms.Count - 1; i >= 0; i--) if(now - booms[i].t0 > (booms[i].kind == Giant && booms[i].punch ? 1.3f : 0.8f)) booms.RemoveAt(i);

        nL = 0; nF = 0;
        DrawDim(now);
        DrawLights(now);
        DrawField(now);
        DrawFlares(now);
        DrawDots(now);
        for(int i = nL; i < lights.Count; i++) lights[i].enabled = false;
        for(int i = nF; i < flares.Count; i++) flares[i].enabled = false;

        if(shots.Count == 0 && booms.Count == 0 && puffs.Count == 0 && dust.Count == 0) {
            idle += Time.unscaledDeltaTime;
            if(idle > 3f && field != null) { field.Release(); Destroy(field); field = null; }
        } else idle = 0f;
    }

    // ---- 화면 어둡게 (한방 P1 · 미리보기 g_dim) — 거대 유성 떨어지는 동안 0 → 1 · 터지고 0.2초 뒤 0.7초 동안 1 → 0 ----
    void DrawDim(float now)
    {
        if(dimR == null) return;
        float kd = 0f;
        foreach(var s in shots) if(s.kind == Giant && s.prog >= 0f && PxStar.Punch) kd = Mathf.Max(kd, Ease(s.prog));
        foreach(var b in booms) if(b.kind == Giant && b.punch) kd = Mathf.Max(kd, 1f - Smooth((now - b.t0 - 0.2f) / 0.7f));
        float a = Mathf.Clamp01(Tuning.Get("ult_splitdbl_px_dim", 0.22f)) * kd;
        var cam = Camera.main;
        if(a <= 0.002f || cam == null || !cam.orthographic) { dimR.enabled = false; return; }
        Vector3 cp = cam.transform.position;
        float hh = cam.orthographicSize + 2f, hw = cam.orthographicSize * cam.aspect + 2f;
        dimR.transform.position = new Vector3(cp.x, cp.y, 0f);
        dimR.transform.localScale = new Vector3(2f * hw, 2f * hh, 1f);
        PxStar.Dim.SetColor("_Mul", new Color(1f - a, 1f - 0.9f * a, 1f - 0.5f * a, 1f));
        dimR.enabled = true;
    }

    // ---- 땅 빛 (미리보기 ground_light · shock_wave) ----
    void DrawLights(float now)
    {
        if(PxStar.Ground == null) return;
        float mul = Mathf.Max(0f, Tuning.Get("ult_splitdbl_px_light", 1f));
        bool punch = PxStar.Punch;
        foreach(var s in shots) {
            if(s.kind == Frag || s.prog < 0f) continue;
            float k = s.prog;
            bool gp = s.kind == Giant && punch;
            // 떨어질 자리 (한방 거대 = 더 밝게 + 좁혀 드는 땅 고리 1.6R → 0.3R · 폭 5칸 · 0.35)
            Light(s.target, 0.85f * s.tR, (gp ? 0.8f : 0.5f) * k * k * k * mul,
                  gp ? s.tR * (1.6f - 1.3f * k) : 0f, 5f * cell, gp ? 0.35f * Mathf.Min(1f, 1.5f * k) * mul : 0f);
            Light(s.hp, 1.3f * (s.kind == Giant ? 1.6f : 1f), 0.3f * k * k * mul, 0f, 0f, 0f);                // 머리 밑
        }
        foreach(var b in booms) {
            float tau = now - b.t0;
            bool mp = b.kind == Main && b.punch;
            float TL = b.kind == Giant ? 0.7f : b.kind == Main ? (mp ? 0.5f : 0.45f) : 0.3f;
            float I = tau < TL ? (b.kind == Giant ? 0.6f : b.kind == Main ? (mp ? 0.85f : 0.55f) : 0.35f) * Mathf.Pow(1f - tau / TL, 1.5f) : 0f;
            float rr = 0f, rw = 7f * cell, ri = 0f, sr = 0f, si = 0f;
            if(b.kind == Giant && !b.punch && tau < 0.4f) {   // 땅 충격파: 0.3R → 1.6R (0.35초) · 폭 7칸 · 세기 0.7 → 0
                rr = b.R * (0.3f + 1.3f * Ease(tau / 0.35f));
                ri = 0.7f * (1f - tau / 0.4f);
            } else if(b.kind == Giant && b.punch) {
                if(tau < 0.55f) {   // 한방: 0.3R → 2.6R (0.5초) · 폭 10칸 · 세기 0.9 → 0
                    rr = b.R * (0.3f + 2.3f * Ease(tau / 0.5f));
                    rw = 10f * cell;
                    ri = 0.9f * (1f - tau / 0.55f);
                }
                sr = 1.1f * b.R;   // 땅 별 자국: 0.6 → 세 단으로 1.2초에 식어요
                si = 0.6f * Mathf.Floor(Mathf.Max(0f, 1f - tau / 1.2f) * 3f) / 3f;
            } else if(mp && tau < 0.25f) {   // 한방 유성 땅 고리: 0.3R → 1.2R (0.22초) · 폭 4칸 · 0.5 → 0
                rr = b.R * (0.3f + 0.9f * Ease(tau / 0.22f));
                rw = 4f * cell;
                ri = 0.5f * (1f - tau / 0.25f);
            }
            Light(b.at, b.R * (b.kind == Giant ? 1.4f : 1.05f), I * mul, rr, rw, ri * mul, sr, si * mul, b.rot);
        }
    }

    void Light(Vector2 c, float R, float I, float ringR, float ringW, float ringI, float starR = 0f, float starI = 0f, float starRot = 0f)
    {
        if(I <= 0.003f && ringI <= 0.003f && starI <= 0.003f) return;
        if(nL >= lights.Count) {
            lights.Add(PxOrbital.Quad(transform, "StarLight", "Mine", 2, PxStar.Ground));
            lightM.Add(new MaterialPropertyBlock());
        }
        var r = lights[nL];
        var m = lightM[nL];
        nL++;
        float ext = Mathf.Max(Mathf.Max(R, ringI > 0.003f ? ringR + ringW : 0f), starI > 0.003f ? starR : 0f) + cell;
        r.transform.position = new Vector3(c.x, c.y, 0f);
        r.transform.localScale = new Vector3(2f * ext, 2f * ext, 1f);
        r.GetPropertyBlock(m);
        PxMeteorFx.GroundProps(m, false);
        m.SetVector("_Light", new Vector4(c.x, c.y, R, I));
        m.SetVector("_Ring", new Vector4(ringR, ringW, ringI, 0f));
        m.SetVector("_Star", new Vector4(starR, starRot, starI > 0.003f ? starI : 0f, 0f));
        m.SetVector("_Warm", new Vector4(1f, 0.85f, 0.45f, 0f));
        r.SetPropertyBlock(m);
        r.enabled = true;
    }

    // ---- 꼬리 · 머리 · 빛 덩이 → 지도 → 색 띠 (미리보기 field_puffs · field_head · bloom · paint) ----
    void DrawField(float now)
    {
        pv.Clear(); pu.Clear(); lv.Clear(); lu.Clear(); lu2.Clear();
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        // 꼬리 알갱이: 열 (1 − t)^1.0 · 반지름 × (1 − 0.88 t) · 무게 = 간격 / (1.07 r) × 1.3
        int keep = 0;
        for(int i = 0; i < puffs.Count; i++) {
            var q = puffs[i];
            float age = now - q.tb;
            if(age >= q.life) continue;
            puffs[keep++] = q;
            if(age < 0f || pv.Count >= MaxQuads * 4) continue;
            float t = age / q.life;
            float r = q.r0 * (1f - 0.88f * t);
            if(r < 0.6f * cell) continue;
            float hW = (1f - t) * q.hm * q.wd / (1.07f * r) * 1.3f;
            Vector2 p = q.pos + q.vel * age;
            AddQuad(pv, pu, null, p, r, 1f, new Vector4(0f, 0f, hW, 0f), Vector4.zero);
            Bound(ref x0, ref y0, ref x1, ref y1, p, r);
        }
        puffs.RemoveRange(keep, puffs.Count - keep);
        // 머리: 열 1.35 × (1 − d / 머리 반지름)
        foreach(var s in shots) {
            if(!s.started || lv.Count >= MaxQuads * 4) continue;
            float rh = s.rhC * cell;
            AddQuad(lv, lu, lu2, s.hp, rh, 1f, new Vector4(0f, 0f, 1.35f, 1f), Vector4.zero);
            Bound(ref x0, ref y0, ref x1, ref y1, s.hp, rh);
        }
        // 터짐 빛 덩이: 0.07초에 피고 (가운데 덩이일수록 뜨겁고 오래) 0.28초 (거대 0.4 · 조각 × 0.75) 에 식어 분홍 · 보라로
        foreach(var b in booms) {
            float tau = now - b.t0;
            float Th = (b.kind == Giant ? (b.punch ? 0.55f : 0.4f) : b.kind == Main && b.punch ? 0.34f : 0.28f) * (b.kind == Frag ? 0.75f : 1f);
            float lk = !b.punch ? 1f : b.kind == Giant ? 1.25f : b.kind == Main ? 1.15f : 1f;   // 한방 덩이 크기
            foreach(var l in b.lobes) {
                float tt = tau - l.dl;
                if(tt < 0f || tt > Th || lv.Count >= MaxQuads * 4) continue;
                float spread = Ease(tt / 0.12f);
                float k = l.dist * b.R * (0.45f + 0.85f * spread);
                Vector2 c = b.at + new Vector2(Mathf.Cos(l.a) * k, Mathf.Sin(l.a) * k * 0.85f);
                float r = l.r * b.R * lk * (0.5f + 0.55f * Ease(tt / 0.1f));
                float hot = 1f - 0.45f * l.dist / 0.42f;
                float Tb = Th * (0.6f + 0.4f * hot);
                if(tt >= Tb) continue;
                float heat = (0.75f + 0.5f * hot) * Mathf.Pow(1f - tt / Tb, 1.1f);
                AddQuad(lv, lu, lu2, c, r, 1.15f, new Vector4(0f, 0f, heat, 0f), new Vector4(l.a, b.seed, 0f, 0f));
                Bound(ref x0, ref y0, ref x1, ref y1, c, r * 1.15f);
            }
        }
        if(compR == null) return;
        if((pv.Count == 0 && lv.Count == 0) || PxStar.Splat == null || PxStar.Trail == null) { compR.enabled = false; return; }

        // 지도 범위 = 그릴 것이 있는 곳 ∩ 화면 (+ 여유) · 바닥 칸(2단위)에 맞춰요
        var cam = Camera.main;
        if(cam != null && cam.orthographic) {
            Vector3 cp = cam.transform.position;
            float hh = cam.orthographicSize, hw = hh * cam.aspect, mg = 30f * u;
            x0 = Mathf.Max(x0, cp.x - hw - mg); x1 = Mathf.Min(x1, cp.x + hw + mg);
            y0 = Mathf.Max(y0, cp.y - hh - mg); y1 = Mathf.Min(y1, cp.y + hh + mg);
        }
        if(x1 <= x0 || y1 <= y0) { compR.enabled = false; return; }
        float tw = cell;
        x0 = org.x + Mathf.Floor((x0 - org.x) / tw) * tw;
        y0 = org.y + Mathf.Floor((y0 - org.y) / tw) * tw;
        int nw = Mathf.Clamp(Mathf.CeilToInt((x1 - x0) / tw), 1, 2048), nh = Mathf.Clamp(Mathf.CeilToInt((y1 - y0) / tw), 1, 2048);
        x1 = x0 + nw * tw; y1 = y0 + nh * tw;
        if(!EnsureField(nw, nh)) { compR.enabled = false; return; }
        float rx1 = x0 + field.width * tw, ry1 = y0 + field.height * tw;

        var big = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        int nq = pv.Count / 4, nl = lv.Count / 4;
        puffMesh.Clear();
        if(nq > 0) {
            puffMesh.SetVertices(pv);
            puffMesh.SetUVs(0, pu);
            puffMesh.SetIndices(quadIdx, 0, nq * 6, MeshTopology.Triangles, 0, false);
            puffMesh.bounds = big;
        }
        lobeMesh.Clear();
        if(nl > 0) {
            lobeMesh.SetVertices(lv);
            lobeMesh.SetUVs(0, lu);
            lobeMesh.SetUVs(1, lu2);
            lobeMesh.SetIndices(quadIdx, 0, nl * 6, MeshTopology.Triangles, 0, false);
            lobeMesh.bounds = big;
        }
        var splat = PxStar.Splat;
        splat.SetVector("_SplatRect", new Vector4(x0, y0, 1f / (rx1 - x0), 1f / (ry1 - y0)));
        var prev = RenderTexture.active;
        RenderTexture.active = field;
        GL.Clear(false, true, Color.clear);
        if(nq > 0 && splat.SetPass(0)) Graphics.DrawMeshNow(puffMesh, Matrix4x4.identity);
        if(nl > 0 && splat.SetPass(1)) Graphics.DrawMeshNow(lobeMesh, Matrix4x4.identity);
        RenderTexture.active = prev;

        compR.enabled = true;
        compR.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
        compR.transform.localScale = new Vector3(x1 - x0, y1 - y0, 1f);   // 흰 그림 1장 = 1월드
        compR.GetPropertyBlock(mpb);
        mpb.SetTexture("_FieldTex", field);
        mpb.SetVector("_FieldRect", new Vector4(x0, y0, 1f / (rx1 - x0), 1f / (ry1 - y0)));
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, Tuning.Get("meteor_field_flip", 0f) > 0f ? 1f : 0f));
        compR.SetPropertyBlock(mpb);
    }

    // 사각형 하나 (가운데 c · 반지름 r · uv.xy = ±e (반지름 = 1))
    static void AddQuad(List<Vector3> v, List<Vector4> uv, List<Vector4> uv2, Vector2 c, float r, float e, Vector4 info, Vector4 info2)
    {
        float h = r * e;
        v.Add(new Vector3(c.x - h, c.y - h, 0f)); uv.Add(new Vector4(-e, -e, info.z, info.w));
        v.Add(new Vector3(c.x - h, c.y + h, 0f)); uv.Add(new Vector4(-e, e, info.z, info.w));
        v.Add(new Vector3(c.x + h, c.y + h, 0f)); uv.Add(new Vector4(e, e, info.z, info.w));
        v.Add(new Vector3(c.x + h, c.y - h, 0f)); uv.Add(new Vector4(e, -e, info.z, info.w));
        if(uv2 != null) { uv2.Add(info2); uv2.Add(info2); uv2.Add(info2); uv2.Add(info2); }
    }

    static void Bound(ref float x0, ref float y0, ref float x1, ref float y1, Vector2 p, float r)
    {
        if(p.x - r < x0) x0 = p.x - r;
        if(p.x + r > x1) x1 = p.x + r;
        if(p.y - r < y0) y0 = p.y - r;
        if(p.y + r > y1) y1 = p.y + r;
    }

    // 지도 (두 값 · 더하기가 되는 반정밀도가 좋아요, 안 되면 8비트) — PxMeteorFx 와 같아요
    bool EnsureField(int w, int h)
    {
        if(field != null && field.IsCreated() && field.width >= w && field.height >= h) return true;
        int nw = Mathf.Max(w, field != null ? field.width : 0), nh = Mathf.Max(h, field != null ? field.height : 0);
        nw = Mathf.Min(2048, (nw + 63) / 64 * 64);
        nh = Mathf.Min(2048, (nh + 63) / 64 * 64);
        if(field != null) { field.Release(); Destroy(field); field = null; }
        var fmt = RenderTextureFormat.ARGB32;
        if(SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf) && SystemInfo.SupportsBlendingOnRenderTextureFormat(RenderTextureFormat.RGHalf)) fmt = RenderTextureFormat.RGHalf;
        else if(SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) && SystemInfo.SupportsBlendingOnRenderTextureFormat(RenderTextureFormat.ARGBHalf)) fmt = RenderTextureFormat.ARGBHalf;
        field = new RenderTexture(nw, nh, 0, fmt, RenderTextureReadWrite.Linear) {
            name = "StarField", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, autoGenerateMips = false,
        };
        if(field.Create()) return true;
        Destroy(field);
        field = null;
        return false;
    }

    // ---- 네 갈래 빛 별 (미리보기 star_burst 의 astroid) ----
    void DrawFlares(float now)
    {
        if(PxStar.Flare == null) return;
        foreach(var b in booms) {
            float tau = now - b.t0;
            float T = b.kind == Giant ? (b.punch ? 0.4f : 0.3f) : b.kind == Main ? (b.punch ? 0.26f : 0.22f) : 0.16f;
            if(tau >= T) continue;
            float k = tau / T;
            float r = b.R * (b.kind == Giant ? (b.punch ? 1.35f : 0.95f) : b.kind == Main ? (b.punch ? 0.9f : 0.7f) : 0.6f) * Ease(tau / 0.05f) * Mathf.Pow(1f - k, 0.8f);
            if(r < cell) continue;
            if(nF >= flares.Count) {
                flares.Add(PxOrbital.Quad(transform, "StarFlare", RemasterFx.FxLayer, 547, PxStar.Flare));
                flareM.Add(new MaterialPropertyBlock());
            }
            var fr = flares[nF];
            var m = flareM[nF];
            nF++;
            fr.transform.position = new Vector3(b.at.x, b.at.y, 0f);
            fr.transform.localScale = new Vector3(2f * r + 4f * cell, 2f * r + 4f * cell, 1f);
            fr.GetPropertyBlock(m);
            m.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
            m.SetVector("_C", new Vector4(b.at.x, b.at.y, r, b.rot));
            m.SetVector("_C2", b.kind == Frag ? Vector4.zero : new Vector4(r * 0.55f, b.rot + Mathf.PI / 4f, 0f, 0f));
            fr.SetPropertyBlock(m);
            fr.enabled = true;
        }
    }

    // ---- 칸 하나짜리 점 (머리 십자 반짝 · 반짝 가루 · 반짝 불티) — 미리보기 star_arms · draw_dust · star_burst 불티 ----
    void DrawDots(float now)
    {
        dv.Clear(); dc.Clear(); duv.Clear();
        // 머리 십자 반짝: 가운데 칸에서 위아래 · 양옆 (머리 반지름 × 2.3 · 거대 × 3) · 안쪽 60% 옅은 노랑 · 바깥 주황 (0.8)
        foreach(var s in shots) {
            if(!s.started || !s.arms) continue;
            int cx = Mathf.FloorToInt((s.hp.x - org.x) / cell), cy = Mathf.FloorToInt((s.hp.y - org.y) / cell);
            bool big = s.kind == Giant;
            int L = (int)(s.rhC * (big ? 3f : 2.3f));
            for(int j = -L; j <= L; j++) {
                if(Mathf.Abs(j) < s.rhC * 0.55f) continue;
                float f = Mathf.Abs(j) / (float)Mathf.Max(1, L);
                Color col = f < 0.6f ? PxStar.Pale : PxStar.Orange;
                float a = f < 0.6f ? 1f : 0.8f;
                Dot(cx + j, cy, col, a); Dot(cx, cy + j, col, a);
                if(big && f < 0.45f) { Dot(cx + j, cy - 1, col, 0.55f); Dot(cx + 1, cy + j, col, 0.55f); }
            }
            if(big) {   // 대각선 짧은 빛
                int Ld = (int)(s.rhC * 1.7f);
                for(int j = (int)(s.rhC * 0.6f); j <= Ld; j++) {
                    float f = j / (float)Mathf.Max(1, Ld);
                    Color col = f < 0.6f ? PxStar.Pale : PxStar.Orange;
                    float a = f < 0.6f ? 0.85f : 0.6f;
                    Dot(cx + j, cy + j, col, a); Dot(cx + j, cy - j, col, a); Dot(cx - j, cy + j, col, a); Dot(cx - j, cy - j, col, a);
                }
            }
        }
        // 반짝 가루: 흰 (0.3) → 옅은 노랑 0.9 (0.65) → 연보라 0.6 · 큰 가루는 반까지 + 꼴
        int keep = 0;
        for(int i = 0; i < dust.Count; i++) {
            var q = dust[i];
            float age = now - q.tb;
            if(age >= q.life) continue;
            dust[keep++] = q;
            if(age < 0f) continue;
            float t = age / q.life;
            Vector2 p = q.pos + q.vel * age;
            Color col = t < 0.3f ? PxStar.White : t < 0.65f ? PxStar.Pale : PxStar.Lav;
            float a = t < 0.3f ? 1f : t < 0.65f ? 0.9f : 0.6f;
            DotW(p, col, a);
            if(q.big && t < 0.5f) Plus(p, PxStar.Pale, 0.85f);
        }
        dust.RemoveRange(keep, dust.Count - keep);
        // 반짝 불티: 퍼지며 느려지고 (e^−4t) · 짧은 빛 꼬리 3칸 (0.012초 간격 · 옅은 노랑 → 주황 → 분홍) · 머리 흰 → 옅은 노랑 → 연보라
        foreach(var b in booms) {
            float tau = now - b.t0;
            foreach(var sp in b.sparks) {
                if(tau >= sp.life) continue;
                float t = tau / sp.life;
                if(t < 0.6f) {
                    for(int j = 1; j <= 3; j++) {
                        Color tc = j == 1 ? PxStar.Pale : j == 2 ? PxStar.Orange : PxStar.Pink;
                        DotW(SparkAt(b, sp, Mathf.Max(0f, tau - 0.012f * j)), tc, 0.9f - 0.25f * (j - 1));
                    }
                }
                Vector2 p = SparkAt(b, sp, tau);
                Color col = t < 0.35f ? PxStar.White : t < 0.7f ? PxStar.Pale : PxStar.Lav;
                float a = t < 0.35f ? 1f : t < 0.7f ? 0.9f : 0.6f;
                DotW(p, col, a);
                if(sp.big && t < 0.45f) Plus(p, PxStar.Pale, 0.8f);
            }
        }
        dotMesh.Clear();
        int n = dv.Count / 4;
        if(n == 0) { dotR.enabled = false; return; }
        dotMesh.SetVertices(dv);
        dotMesh.SetColors(dc);
        dotMesh.SetUVs(0, duv);
        dotMesh.SetIndices(quadIdx, 0, Mathf.Min(n, MaxQuads) * 6, MeshTopology.Triangles, 0, false);
        dotMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        dotR.enabled = true;
    }

    static Vector2 SparkAt(Boom b, Spark sp, float tau)
    {
        float dist = sp.v * (1f - Mathf.Exp(-4f * tau)) / 4f + b.R * 0.12f;
        return b.at + new Vector2(Mathf.Cos(sp.a) * dist, Mathf.Sin(sp.a) * dist * 0.85f);
    }

    void DotW(Vector2 p, Color c, float a) => Dot(Mathf.FloorToInt((p.x - org.x) / cell), Mathf.FloorToInt((p.y - org.y) / cell), c, a);

    void Plus(Vector2 p, Color c, float a)
    {
        int ix = Mathf.FloorToInt((p.x - org.x) / cell), iy = Mathf.FloorToInt((p.y - org.y) / cell);
        Dot(ix + 1, iy, c, a); Dot(ix - 1, iy, c, a); Dot(ix, iy + 1, c, a); Dot(ix, iy - 1, c, a);
    }

    void Dot(int ix, int iy, Color c, float a)
    {
        if(dv.Count >= MaxQuads * 4) return;
        float x = org.x + ix * cell, y = org.y + iy * cell;
        dv.Add(new Vector3(x, y, 0f)); dv.Add(new Vector3(x, y + cell, 0f)); dv.Add(new Vector3(x + cell, y + cell, 0f)); dv.Add(new Vector3(x + cell, y, 0f));
        c.a = a;
        dc.Add(c); dc.Add(c); dc.Add(c); dc.Add(c);
        duv.Add(new Vector2(0f, 0f)); duv.Add(new Vector2(0f, 1f)); duv.Add(new Vector2(1f, 1f)); duv.Add(new Vector2(1f, 0f));
    }
}
