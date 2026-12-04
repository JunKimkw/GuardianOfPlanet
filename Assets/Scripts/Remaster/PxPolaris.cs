using System.Collections.Generic;
using UnityEngine;

// 종결 8 「북극성」(별빛 섬광 합체 FzStarlight) 픽셀판 A 「별빛 십자」 그림 (2026-12-05 사용자 "다음 무기하자" → 지금 / A 별빛 십자 / B 금빛 오로라 중 "A로 가자")
//  미리보기 previews/used/고르기_북극성.html (A) · 식 tools/art/polaris_gif.py (A) — 숫자를 바꾸면 둘 다 바꿔요
//  한 칸 = 게임 2단위 (미리보기 1px) · 시간 · 멈춤 · 피해 · 밤하늘은 Ultimates.PolarisPx (예전 Polaris 와 같아요) · 여기는 그리기만
//  화면 흰 번쩍 · 화면 흔들림 · 흰 폭발 · 고리 셋 · 점무늬 폭발은 뺐어요 (대신 땅 빛 · 땅 충격파)
//  | 무엇 | 예전 | 픽셀판 A | 그리는 곳 |
//  | 작은 별 26 | 매끈한 별 그림 (빨리 깜빡) | 1칸 점 · 0.16월드 넘으면 + 1칸 갈래 · 0.24 넘으면 + 2칸 갈래 (세 단으로 천천히) · 모을 때 빛 꼬리 14칸 | Map 101 (칸 메시) |
//  | 북극성 | 매끈한 흰 별 + 하늘색 원판 | 네 갈래 별 (하늘 → 옅은 하늘 → 흰) + 45° 작은 별 0.42 · 빛무리 세 단 (밝히기) · 모을 때 세 단으로 금빛으로 달아올라요 (떨림 없음) | 538 (PxPolarisGlow) · 540 · 541 (PxPolarisStar) |
//  | 빛 조각 | 가는 선 | 9칸 점선이 북극성으로 날아 들어가요 (0.15초) | 542 (칸 메시) |
//  | 빛살 | 가우스 빛 띠 | 픽셀 빛 띠 (바깥 0.4 · 가운데 0.9 · 1칸 심이 끝까지) · 끝으로 갈수록 가늘게 · 세 단으로 사라져요 | 545 (PxPolarisRay) |
//  |  |  | 빛살 밑 땅이 밝아져요 (세 단 · 0.32) | Mine 2 (PxPolarisRay 땅 빛) |
//  | 가운데 번쩍 | 매끈한 별 | 가는 네 갈래 (pw 0.33) + 45° (마지막은 금색 0.55) | 547 · 548 |
//  | 고리 | 픽셀 고리 | 2.2칸 고리 (옅은 하늘 · 0.3초) | 549 |
//  | 마지막 | 흰 폭발 4.8 + 고리 셋 + 화면 번쩍 · 흔들림 | 빛 덩이 (세 단 밝히기 · 0.3초) + 땅 빛 13월드 (0.7초) + 땅 충격파 고리 셋 (흰 · 금 · 하늘) | 550 · Mine 2 (PxStarGround) |
//  | 적 위 별빛 | 매끈한 별 (+ 금 45°) | 픽셀 네 갈래 별 (+ 금 45° 0.75) · 밑 땅 빛 (0.6 · 마지막 0.9월드) | 536 · 537 · Mine 2 |
//  | 연타 | 흰 · 금 점무늬 폭발 0.3 | 작은 네 갈래 별 9칸 (0.16초) + 불티 4 | 551 · 552 (칸 메시) |
//  Tuning ult_polaris_px 1 (0 = 예전 그림)
public static class PxPolaris
{
    static Material star, glow, ray, rayGround, ground, dots;
    static bool warned;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { star = glow = ray = rayGround = ground = dots = null; warned = false; }

    internal static Material Star => star;
    internal static Material Glow => glow;
    internal static Material Ray => ray;
    internal static Material RayGround => rayGround;
    internal static Material Ground => ground;
    internal static Material Dots => dots;

    // 미리보기 색 (COOL = 흰 → 옅은 하늘 → 하늘 · GOLD = 흰 → 옅은 노랑 → 금 · GLOW = StarFlash.Glow)
    internal static readonly Color C0 = new Color32(255, 255, 255, 255), C1 = new Color32(214, 232, 255, 255), C2 = new Color32(150, 190, 255, 255);
    internal static readonly Color G0 = new Color32(255, 252, 236, 255), G1 = new Color32(255, 232, 150, 255), G2 = new Color32(255, 196, 90, 255);
    internal static readonly Color Mid = new Color32(200, 200, 240, 255), GlowC = new Color32(158, 209, 255, 255);

    static Material Load(ref Material m, string name)
    {
        if(m != null) return m;
        var sh = Resources.Load<Shader>("Shaders/" + name);
        if(sh != null && sh.isSupported) m = new Material(sh);
        return m;
    }

    // 픽셀판을 쓸 수 있는지 (전투 픽셀 켬 · Tuning ult_polaris_px 1 · 셰이더 넷 · 칸 그림)
    public static bool Ready()
    {
        if(!CombatPx.On || Tuning.Get("ult_polaris_px", 1f) <= 0f) return false;
        Load(ref star, "PxPolarisStar");
        Load(ref glow, "PxPolarisGlow");
        Load(ref ground, "PxStarGround");
        if(ray == null) {
            var sh = Resources.Load<Shader>("Shaders/PxPolarisRay");
            if(sh != null && sh.isSupported) {
                ray = new Material(sh);
                ray.SetFloat("_SrcB", (float)UnityEngine.Rendering.BlendMode.One);
                ray.SetFloat("_DstB", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                rayGround = new Material(sh);
                rayGround.SetFloat("_SrcB", (float)UnityEngine.Rendering.BlendMode.DstColor);
                rayGround.SetFloat("_DstB", (float)UnityEngine.Rendering.BlendMode.One);
            }
        }
        if(dots == null) {
            var sh = Shader.Find("Sprites/Default");
            if(sh != null) dots = new Material(sh) { mainTexture = Texture2D.whiteTexture };
        }
        bool ok = star != null && glow != null && ground != null && ray != null && rayGround != null && dots != null;
        if(!ok && !warned) {
            warned = true;
            Debug.LogWarning("[전투 픽셀] 북극성 픽셀판 셰이더를 못 써요 (Resources/Shaders/PxPolaris* · PxStarGround) — 예전 그림으로 보여요");
        }
        return ok;
    }
}

// 북극성 한 번 (종결 하나에 하나) — Ultimates.PolarisPx 가 떠오름 · 반짝 · 모으기 · 마지막 · 걷힘을 알려 주면 그려요
[DefaultExecutionOrder(1000)]
public class PxPolarisFx : MonoBehaviour
{
    class Sky { public Vector2 p; public float s; public int i; }
    class Sliver { public Vector2 a, b; public float t0; }
    class Flash { public float t0, ang, thick, diag, life, fsz; public bool last; }
    class Twinkle { public List<Vector2> pts; public float t0, size, dur; public bool eight; }
    class Pop { public Vector2 p; public float t0; public bool gold; public float[] a = new float[4], v = new float[4]; }

    const int MaxQuads = 8000;
    static int[] quadIdx;
    static readonly Vector4 CoolBands = new Vector4(1f, 0.78f, 0.5f, -1f);
    static readonly Color LightCool = new Color(0.7f, 0.88f, 1f), LightWarm = new Color(1f, 0.85f, 0.5f), LightWhite = Color.white;

    Vector2 top;
    float size, reach, gap = 0.5f, rise = 0.6f, charge = 0.7f, fadeDur = 0.45f, total = 6f, startT;
    float riseT0 = -1f, lastTwT = -1f, chargeT0 = -1f, finalT = -1f, fadeT0 = -1f;
    bool skyOn = true;
    readonly List<Sky> sky = new List<Sky>();
    readonly List<Sliver> slivers = new List<Sliver>();
    readonly List<Flash> flashes = new List<Flash>();
    readonly List<Twinkle> twinkles = new List<Twinkle>();
    readonly List<Pop> pops = new List<Pop>();

    // 그리는 것들 (프레임마다 앞에서부터 다시 써요)
    readonly List<SpriteRenderer> starR = new List<SpriteRenderer>(), glowR = new List<SpriteRenderer>(), rayR = new List<SpriteRenderer>(), groundR = new List<SpriteRenderer>(), lightR = new List<SpriteRenderer>();
    int nStar, nGlow, nRay, nGround, nLight;
    MaterialPropertyBlock mpb;
    Mesh skyMesh, sliverMesh, sparkMesh;
    MeshRenderer skyR, sliverR, sparkR;
    readonly List<Vector3> dv = new List<Vector3>();
    readonly List<Color> dc = new List<Color>();
    readonly List<Vector2> duv = new List<Vector2>();
    Vector2 org;
    float u, cell;

    public static PxPolarisFx Begin(Vector3 top, float size, float reach, float rise, float gap, float total)
    {
        var fx = new GameObject("PxPolaris").AddComponent<PxPolarisFx>();
        fx.top = top;
        fx.size = size;
        fx.reach = reach;
        fx.rise = Mathf.Max(0.01f, rise);
        fx.gap = Mathf.Max(0.01f, gap);
        fx.total = total;
        fx.startT = fx.riseT0 = Time.time;
        return fx;
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }
    static float Step3(float a) => Mathf.Ceil(Mathf.Clamp01(a) * 3f - 1e-4f) / 3f;   // 세 단 (0 · ⅓ · ⅔ · 1)

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        if(quadIdx == null) {
            quadIdx = new int[MaxQuads * 6];
            for(int q = 0; q < MaxQuads; q++) {
                int v = q * 4, i = q * 6;
                quadIdx[i] = v; quadIdx[i + 1] = v + 1; quadIdx[i + 2] = v + 2;
                quadIdx[i + 3] = v; quadIdx[i + 4] = v + 2; quadIdx[i + 5] = v + 3;
            }
        }
        skyR = MeshR("Sky", ref skyMesh, "Map", 101);
        sliverR = MeshR("Slivers", ref sliverMesh, RemasterFx.FxLayer, 542);
        sparkR = MeshR("Sparks", ref sparkMesh, RemasterFx.FxLayer, 552);
        PxMeteorFx.Grid(out org, out u);
        cell = 2f * u;
    }

    MeshRenderer MeshR(string name, ref Mesh mesh, string layer, int order)
    {
        mesh = new Mesh { name = "Polaris" + name };
        mesh.MarkDynamic();
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = PxPolaris.Dots;
        r.sortingLayerName = layer;
        r.sortingOrder = order;
        r.enabled = false;
        return r;
    }

    void OnDestroy()
    {
        if(skyMesh != null) Destroy(skyMesh);
        if(sliverMesh != null) Destroy(sliverMesh);
        if(sparkMesh != null) Destroy(sparkMesh);
    }

    // ---- 코드가 부르는 것 ----
    public void AddSky(Vector3 p, float s) => sky.Add(new Sky { p = p, s = s, i = sky.Count });
    public void Charge(float dur) { charge = Mathf.Max(0.01f, dur); chargeT0 = Time.time; }
    public void EndSky() => skyOn = false;
    public void AddSliver(Vector3 a, Vector3 b) => slivers.Add(new Sliver { a = a, b = b, t0 = Time.time });
    public void Fade(float dur) { fadeDur = Mathf.Max(0.01f, dur); fadeT0 = Time.time; }

    // 반짝 (빛살 · 가운데 번쩍 · 고리 · 마지막이면 빛 덩이 · 땅 빛 · 충격파)
    public void AddFlash(float ang, float thick, float diag, float life, float flareSize, bool last)
    {
        flashes.Add(new Flash { t0 = Time.time, ang = ang, thick = thick, diag = diag, life = Mathf.Max(0.19f, life), fsz = flareSize, last = last });
        if(last) finalT = Time.time; else lastTwT = Time.time;
    }

    // 적 위 별빛 (pts 는 그 순간 적 자리 · 적은 멈춰 있어요)
    public void AddTwinkles(List<Vector3> pts, float sz, bool eight, float dur)
    {
        var l = new List<Vector2>(pts.Count);
        foreach(var p in pts) l.Add(p);
        twinkles.Add(new Twinkle { pts = l, t0 = Time.time, size = sz, eight = eight, dur = Mathf.Max(0.01f, dur) });
    }

    // 연타 한 번 (작은 별 + 불티 4 · gold = 금색)
    public void AddPop(Vector3 p, bool gold)
    {
        var pp = new Pop { p = p, t0 = Time.time, gold = gold };
        for(int i = 0; i < 4; i++) { pp.a[i] = Random.Range(0f, 2f * Mathf.PI); pp.v[i] = Random.Range(40f, 80f); }
        pops.Add(pp);
    }

    void LateUpdate()
    {
        float now = Time.time;
        if((fadeT0 >= 0f && now - fadeT0 >= fadeDur + 0.05f) || now - startT > total + 3f) { Destroy(gameObject); return; }
        PxMeteorFx.Grid(out org, out u);
        cell = 2f * u;
        nStar = nGlow = nRay = nGround = nLight = 0;
        DrawSky(now);
        DrawPolaris(now);
        DrawSlivers(now);
        DrawFlashes(now);
        DrawTwinkles(now);
        DrawPops(now);
        Hide(starR, nStar); Hide(glowR, nGlow); Hide(rayR, nRay); Hide(groundR, nGround); Hide(lightR, nLight);
    }

    static void Hide(List<SpriteRenderer> l, int from) { for(int i = from; i < l.Count; i++) if(l[i] != null) l[i].enabled = false; }

    SpriteRenderer Take(List<SpriteRenderer> l, ref int n, string name, string layer, Material m)
    {
        if(n >= l.Count) l.Add(PxOrbital.Quad(transform, name, layer, 0, m));
        return l[n++];
    }

    // ---- 북극성 상태 (미리보기 polaris_state) ----
    void PolarisState(float now, out float sc, out float hs, out float ha, out float sa, out float ck)
    {
        sa = 1f; ck = -1f;
        if(fadeT0 >= 0f) {
            float k = Mathf.Clamp01(1f - (now - fadeT0) / fadeDur);
            sc = k; hs = 1.4f; ha = 0.35f * k; sa = k;
        } else if(finalT >= 0f) {
            float kk = Mathf.Max(0f, 1f - (now - finalT) / gap);
            sc = 1f + 1.6f * kk * kk; hs = Mathf.Lerp(1.4f, 3.5f, kk); ha = 0.8f;
        } else if(chargeT0 >= 0f) {
            float k = Mathf.Clamp01((now - chargeT0) / charge), e = k * k;
            sc = Mathf.Lerp(1f, 0.45f, e); hs = Mathf.Lerp(1.4f, 3.5f, e); ha = Mathf.Lerp(0.35f, 0.8f, k); ck = k;
        } else if(lastTwT >= 0f) {
            float kk = Mathf.Max(0f, 1f - (now - lastTwT) / gap);
            sc = 1f + 0.45f * kk * kk; hs = 1.4f; ha = 0.35f;
        } else {
            float k = Mathf.Clamp01((now - riseT0) / rise), e = Ease(k);
            sc = 0.1f + 0.9f * e; hs = 1.4f * e; ha = 0.35f * k;
        }
    }

    void DrawPolaris(float now)
    {
        PolarisState(now, out float sc, out float hs, out float ha, out float sa, out float ck);
        // 빛무리 세 단 (밝히기 · 0.15 · 0.3 · 0.5)
        GlowDisc(top, hs * size / 2f / cell, PxPolaris.GlowC, new Vector4(1f, 0.66f, 0.36f, 0f), new Vector4(0.15f, 0.3f, 0.5f, 0f) * ha, 538);
        float r = sc * size / 2f / cell;
        Color e0 = PxPolaris.C2, m0 = PxPolaris.C1;
        Vector4 f = CoolBands;
        if(ck >= 0f) {   // 모으기: 세 단으로 달아올라요 (가장자리 하늘 → 연보라 → 금)
            int lvl = Mathf.Min(2, (int)(ck * 3f));
            e0 = lvl == 0 ? PxPolaris.C2 : (lvl == 1 ? PxPolaris.Mid : PxPolaris.G2);
            m0 = lvl < 2 ? PxPolaris.C1 : PxPolaris.G1;
            f = new Vector4(1f, 0.78f, 0.5f - 0.1f * lvl, -1f);
        }
        float aq = Step3(sa);
        StarQuad(top, r, 0f, 0.5f, f, A(e0, 0.85f * aq), A(m0, aq), A(PxPolaris.C0, aq), default, 540);
        StarQuad(top, r * 0.42f, Mathf.PI / 4f, 0.5f, f, A(e0, 0.85f * aq), A(m0, aq), A(PxPolaris.C0, aq), default, 541);
    }

    static Color A(Color c, float a) { c.a = a; return c; }

    // ---- 작은 별 26 (모으기 끝까지 · 미리보기 sky) ----
    void DrawSky(float now)
    {
        dv.Clear(); dc.Clear(); duv.Clear();
        if(skyOn) {
            foreach(var st in sky) {
                Vector2 p;
                float a;
                Vector2? trail = null;
                if(chargeT0 < 0f) {
                    float k = Mathf.Clamp01((now - riseT0) / rise);
                    a = Step3(k * (0.6f + 0.4f * Mathf.Sin(now * 0.5f * (3 + st.i % 5) + st.i * 1.7f)));
                    p = st.p;
                } else {
                    float k = Mathf.Clamp01((now - chargeT0) / charge), e = k * k;
                    p = st.p + (top - st.p) * e;
                    a = 0.9f * (1f - 0.5f * k);
                    float kt = Mathf.Max(0f, k - 0.08f);
                    trail = st.p + (top - st.p) * (kt * kt);
                }
                Vector2 P = (p - org) / cell;
                if(trail.HasValue) {   // 빛 꼬리 (14칸까지: 4칸 옅은 하늘 0.9 · 나머지 하늘 0.5)
                    Vector2 T = (trail.Value - org) / cell, v = P - T;
                    float L = v.magnitude;
                    if(L > 1f) {
                        Vector2 d = v / L;
                        int n = Mathf.Min(14, (int)L);
                        for(int q = 1; q <= n; q++) { Vector2 c = P - d * q; Put(c.x, c.y, q < 5 ? PxPolaris.C1 : PxPolaris.C2, a * (q < 5 ? 0.9f : 0.5f)); }
                    }
                }
                Put(P.x, P.y, PxPolaris.C0, a);
                if(st.s >= 0.16f) { Put(P.x + 1f, P.y, PxPolaris.C1, a * 0.85f); Put(P.x - 1f, P.y, PxPolaris.C1, a * 0.85f); Put(P.x, P.y + 1f, PxPolaris.C1, a * 0.85f); Put(P.x, P.y - 1f, PxPolaris.C1, a * 0.85f); }
                if(st.s >= 0.24f) { Put(P.x + 2f, P.y, PxPolaris.C2, a * 0.6f); Put(P.x - 2f, P.y, PxPolaris.C2, a * 0.6f); Put(P.x, P.y + 2f, PxPolaris.C2, a * 0.6f); Put(P.x, P.y - 2f, PxPolaris.C2, a * 0.6f); }
            }
        }
        Flush(skyMesh, skyR);
    }

    // ---- 모으기 빛 조각: 9칸 점선이 북극성 쪽으로 (0.15초 · 0.18초에 사라져요) ----
    void DrawSlivers(float now)
    {
        dv.Clear(); dc.Clear(); duv.Clear();
        for(int i = slivers.Count - 1; i >= 0; i--) if(now - slivers[i].t0 >= 0.18f) slivers.RemoveAt(i);
        foreach(var s in slivers) {
            float e = Ease((now - s.t0) / 0.15f);
            Vector2 A0 = (s.a - org) / cell, B0 = (s.b - org) / cell;
            Vector2 v = B0 - A0;
            float L = Mathf.Max(v.magnitude, 1e-3f);
            Vector2 d = v / L, hd = A0 + v * e;
            for(int q = 0; q < 9; q++) {
                Vector2 c = hd - d * q;
                if(Vector2.Dot(c - A0, d) < 0f) break;
                Put(c.x, c.y, q < 2 ? PxPolaris.C0 : (q < 5 ? PxPolaris.C1 : PxPolaris.C2), q < 5 ? 1f : 0.6f);
            }
        }
        Flush(sliverMesh, sliverR);
    }

    // ---- 빛살 · 가운데 번쩍 · 고리 · 마지막 빛 덩이 · 땅 빛 ----
    void DrawFlashes(float now)
    {
        var camC = GameManager.instance != null ? GameManager.instance.mainCamera : null;   // 빛살 사각형 = 화면 전체
        Vector3 cam = camC != null ? camC.transform.position : (Vector3)top;
        float halfH = camC != null ? camC.orthographicSize : 12f, halfW = halfH * (camC != null ? camC.aspect : 0.5f);
        for(int i = flashes.Count - 1; i >= 0; i--) {
            var fl = flashes[i];
            float tau = now - fl.t0;
            if(tau >= Mathf.Max(fl.life, fl.last ? 0.7f : 0.3f)) { flashes.RemoveAt(i); continue; }
            if(tau < fl.life) {
                float g = Ease(tau / 0.06f);
                float f = tau <= 0.14f ? 1f : 1f - (tau - 0.14f) / (fl.life - 0.14f);
                float fq = Step3(f);
                float ho = fl.thick * 0.17f * (0.55f + 0.45f * f) / cell;
                float Lh = reach * g * (1f + 0.08f * (1f - f)) / cell;
                float Ld = fl.diag * g * (1f + 0.08f * (1f - f)) / cell;
                float rad = fl.ang * Mathf.Deg2Rad;
                // 빛살 (화면 전체 사각형 하나)
                var rr = Take(rayR, ref nRay, "Rays", RemasterFx.FxLayer, PxPolaris.Ray);
                RayQuad(rr, cam, halfW, halfH, Lh, Ld, ho, fq, rad, 0f, 0f, 545);
                var gr = Take(groundR, ref nGround, "RayGround", "Mine", PxPolaris.RayGround);
                RayQuad(gr, cam, halfW, halfH, Lh, Ld, ho, fq, rad, 1f, 0.32f * fq, 2);
                // 가운데 번쩍 (가는 네 갈래 pw 0.33)
                float rf = fl.fsz * (0.5f + 0.8f * g) * (0.55f + 0.45f * f) / 2f / cell;
                var fc = new Vector4(1f, 0.85f, 0.7f, -1f);
                StarQuad(top, rf, 0f, 0.33f, fc, A(PxPolaris.C2, 0.6f * fq), A(PxPolaris.C1, fq), A(PxPolaris.C0, fq), default, 547);
                if(fl.diag > 0f) StarQuad(top, rf * 0.55f, Mathf.PI / 4f, 0.33f, fc, A(PxPolaris.G2, 0.6f * fq), A(PxPolaris.G1, fq), A(PxPolaris.G0, fq), default, 548);
                else StarQuad(top, rf * 0.4f, Mathf.PI / 4f, 0.33f, fc, A(PxPolaris.C2, 0.6f * fq), A(PxPolaris.C1, fq), A(PxPolaris.C0, fq), default, 548);
            }
            // 고리 (2.2칸 · 옅은 하늘 · 0.3초)
            if(tau < 0.3f) {
                float ringR = size * (fl.last ? 2.5f : 1.4f) * Ease(tau / 0.3f) / cell;
                RingQuad(top, ringR, 1.1f, A(PxPolaris.C1, Step3(1f - tau / 0.3f)), 549);
            }
            if(!fl.last) continue;
            // 마지막 빛 덩이 (세 단 밝히기 · 0.3초)
            if(tau < 0.3f) {
                float R = size * 1.2f * Ease(tau / 0.05f) * Mathf.Pow(1f - tau / 0.3f, 0.8f) / cell;
                GlowDisc(top, R, PxPolaris.C1, new Vector4(1f, 0.7f, 0.4f, 0f), new Vector4(0.45f, 0.75f, 1f, 0f), 550);
            }
            // 땅 빛 13월드 + 땅 충격파 고리 셋 (흰 · 금 · 하늘)
            if(tau < 0.7f) {
                GroundLight(top, 13f, 0.55f * Step3(1f - tau / 0.7f), 0f, 0f, 0f, LightCool);
                if(tau < 0.6f) GroundLight(top, 0f, 0f, reach * 0.55f * Ease(tau / 0.6f), 12f * cell, 0.9f * (1f - tau / 0.6f), LightWhite);
                if(tau < 0.5f) GroundLight(top, 0f, 0f, reach * 0.4f * Ease(tau / 0.5f), 10f * cell, 0.9f * (1f - tau / 0.5f), LightWarm);
                if(tau < 0.4f) GroundLight(top, 0f, 0f, reach * 0.28f * Ease(tau / 0.4f), 8f * cell, 0.9f * (1f - tau / 0.4f), LightCool);
            }
        }
    }

    void RayQuad(SpriteRenderer r, Vector3 cam, float halfW, float halfH, float Lh, float Ld, float ho, float fq, float rad, float mode, float I, int order)
    {
        r.sortingOrder = order;
        r.transform.position = new Vector3(cam.x, cam.y, 0f);
        r.transform.localScale = new Vector3(2f * halfW + 4f, 2f * halfH + 4f, 1f);
        r.GetPropertyBlock(mpb);
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVector("_O", new Vector4(top.x, top.y, 0f, 0f));
        mpb.SetVector("_R", new Vector4(Lh, Ld, ho, fq));
        mpb.SetVector("_A", new Vector4(rad, 0f, mode, I));
        r.SetPropertyBlock(mpb);
        r.enabled = true;
    }

    // ---- 적 위 별빛 (미리보기: 금 45° 0.75 먼저 · 하늘 별 · 밑 땅 빛) ----
    void DrawTwinkles(float now)
    {
        for(int i = twinkles.Count - 1; i >= 0; i--) {
            var tw = twinkles[i];
            float tau = now - tw.t0;
            if(tau >= tw.dur) { twinkles.RemoveAt(i); continue; }
            float k = tau / tw.dur;
            float s = tw.size * Mathf.Sin(Mathf.Min(1f, k * 1.6f) * Mathf.PI / 2f) * (1f - 0.3f * k);
            float aq = Step3(1f - k * k);
            float r = s / 2f / cell;
            float I = 0.5f * aq;
            foreach(var p in tw.pts) {
                GroundLight(p, tw.eight ? 0.9f : 0.6f, I, 0f, 0f, 0f, LightCool);
                if(tw.eight) StarQuad(p, r * 0.75f, Mathf.PI / 4f, 0.5f, CoolBands, A(PxPolaris.G2, 0.85f * aq), A(PxPolaris.G1, aq), A(PxPolaris.G0, aq), default, 536);
                StarQuad(p, r, 0f, 0.5f, CoolBands, A(PxPolaris.C2, 0.85f * aq), A(PxPolaris.C1, aq), A(PxPolaris.C0, aq), default, 537);
            }
        }
    }

    // ---- 연타: 작은 네 갈래 별 9칸 (0.03초에 피고 0.16초) + 불티 4 ----
    void DrawPops(float now)
    {
        dv.Clear(); dc.Clear(); duv.Clear();
        for(int i = pops.Count - 1; i >= 0; i--) if(now - pops[i].t0 >= 0.16f) pops.RemoveAt(i);
        foreach(var pp in pops) {
            float t = now - pp.t0;
            float r = 9f * Ease(t / 0.03f) * Mathf.Pow(1f - t / 0.16f, 0.6f);
            if(pp.gold) StarQuad(pp.p, r, 0f, 0.5f, CoolBands, A(PxPolaris.G2, 0.85f), A(PxPolaris.G1, 1f), A(PxPolaris.G0, 1f), default, 551);
            else StarQuad(pp.p, r, 0f, 0.5f, CoolBands, A(PxPolaris.C2, 0.85f), A(PxPolaris.C1, 1f), A(PxPolaris.C0, 1f), default, 551);
            Vector2 P = (pp.p - org) / cell;
            for(int j = 0; j < 4; j++) {
                float x = P.x + Mathf.Cos(pp.a[j]) * pp.v[j] * t, y = P.y + Mathf.Sin(pp.a[j]) * pp.v[j] * t * 0.85f;
                Put(x, y, pp.gold ? PxPolaris.G1 : PxPolaris.C1, t < 0.1f ? 1f : 0.6f);
            }
        }
        Flush(sparkMesh, sparkR);
    }

    // ---- 그림 조각 ----
    void StarQuad(Vector2 c, float r, float rot, float pw, Vector4 f, Color c0, Color c1, Color c2, Color c3, int order)
    {
        if(r < 1f || PxPolaris.Star == null) return;
        var s = Take(starR, ref nStar, "Star", RemasterFx.FxLayer, PxPolaris.Star);
        s.sortingOrder = order;
        float ext = 2f * (r + 2f) * cell;
        s.transform.position = new Vector3(c.x, c.y, 0f);
        s.transform.localScale = new Vector3(ext, ext, 1f);
        s.GetPropertyBlock(mpb);
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVector("_C", new Vector4(c.x, c.y, r, rot));
        mpb.SetVector("_S", new Vector4(pw, 0f, 0f, 0f));
        mpb.SetVector("_F", f);
        mpb.SetColor("_C0", c0); mpb.SetColor("_C1", c1); mpb.SetColor("_C2", c2); mpb.SetColor("_C3", c3);
        s.SetPropertyBlock(mpb);
        s.enabled = true;
    }

    void RingQuad(Vector2 c, float r, float halfW, Color col, int order)
    {
        if(r < 1f || col.a <= 0.003f || PxPolaris.Star == null) return;
        var s = Take(starR, ref nStar, "Star", RemasterFx.FxLayer, PxPolaris.Star);
        s.sortingOrder = order;
        float ext = 2f * (r + halfW + 2f) * cell;
        s.transform.position = new Vector3(c.x, c.y, 0f);
        s.transform.localScale = new Vector3(ext, ext, 1f);
        s.GetPropertyBlock(mpb);
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVector("_C", new Vector4(c.x, c.y, r, 0f));
        mpb.SetVector("_S", new Vector4(0.5f, 1f, halfW, 0f));
        mpb.SetVector("_F", new Vector4(1f, -1f, -1f, -1f));
        mpb.SetColor("_C0", col); mpb.SetColor("_C1", default); mpb.SetColor("_C2", default); mpb.SetColor("_C3", default);
        s.SetPropertyBlock(mpb);
        s.enabled = true;
    }

    void GlowDisc(Vector2 c, float R, Color col, Vector4 steps, Vector4 alphas, int order)
    {
        if(R < 1f || alphas.z <= 0.002f || PxPolaris.Glow == null) return;
        var s = Take(glowR, ref nGlow, "Glow", RemasterFx.FxLayer, PxPolaris.Glow);
        s.sortingOrder = order;
        float ext = 2f * (R + 2f) * cell;
        s.transform.position = new Vector3(c.x, c.y, 0f);
        s.transform.localScale = new Vector3(ext, ext, 1f);
        s.GetPropertyBlock(mpb);
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVector("_C", new Vector4(c.x, c.y, R, 0f));
        mpb.SetVector("_St", steps);
        mpb.SetVector("_Al", alphas);
        mpb.SetVector("_Col", new Vector4(col.r, col.g, col.b, 0f));
        s.SetPropertyBlock(mpb);
        s.enabled = true;
    }

    // 땅 빛 (PxStarGround: 반지름 R 월드 · 세기 I) + 땅 고리 (반지름 · 폭 · 세기, 월드)
    void GroundLight(Vector2 c, float R, float I, float ringR, float ringW, float ringI, Color tint)
    {
        if(I <= 0.003f && ringI <= 0.003f) return;
        var s = Take(lightR, ref nLight, "GroundLight", "Mine", PxPolaris.Ground);
        s.sortingOrder = 2;
        float ext = Mathf.Max(R, ringI > 0.003f ? ringR + ringW : 0f) + cell;
        s.transform.position = new Vector3(c.x, c.y, 0f);
        s.transform.localScale = new Vector3(2f * ext, 2f * ext, 1f);
        s.GetPropertyBlock(mpb);
        PxMeteorFx.GroundProps(mpb, false);
        mpb.SetVector("_Light", new Vector4(c.x, c.y, Mathf.Max(R, 1e-3f), I > 0.003f ? I : 0f));
        mpb.SetVector("_Ring", new Vector4(ringR, ringW, ringI > 0.003f ? ringI : 0f, 0f));
        mpb.SetVector("_Star", Vector4.zero);
        mpb.SetVector("_Warm", new Vector4(tint.r, tint.g, tint.b, 0f));
        s.SetPropertyBlock(mpb);
        s.enabled = true;
    }

    // ---- 칸 메시 ----
    void Put(float x, float y, Color col, float a)
    {
        if(a <= 0.003f || dv.Count >= MaxQuads * 4) return;
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float px = org.x + ix * cell, py = org.y + iy * cell;
        dv.Add(new Vector3(px, py, 0f)); dv.Add(new Vector3(px, py + cell, 0f)); dv.Add(new Vector3(px + cell, py + cell, 0f)); dv.Add(new Vector3(px + cell, py, 0f));
        col.a = a;
        dc.Add(col); dc.Add(col); dc.Add(col); dc.Add(col);
        duv.Add(new Vector2(0f, 0f)); duv.Add(new Vector2(0f, 1f)); duv.Add(new Vector2(1f, 1f)); duv.Add(new Vector2(1f, 0f));
    }

    void Flush(Mesh mesh, MeshRenderer r)
    {
        mesh.Clear();
        int n = dv.Count / 4;
        if(n == 0 || r == null) { if(r != null) r.enabled = false; return; }
        mesh.SetVertices(dv);
        mesh.SetColors(dc);
        mesh.SetUVs(0, duv);
        mesh.SetIndices(quadIdx, 0, Mathf.Min(n, MaxQuads) * 6, MeshTopology.Triangles, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        r.enabled = true;
    }
}
