using System.Collections.Generic;
using UnityEngine;

// 종결 7 「독의 그물」(독안개 드론 합체 FzToxSat) 픽셀판 A 「독거미줄」 그림 (2026-12-05 사용자 "다음 독의 그물하자" → 지금 / A 독거미줄 / B 독 균사 중 "A로해줘")
//  미리보기 previews/used/고르기_독의그물.html (A) · 식 tools/art/toxic_web_gif.py (A) — 숫자를 바꾸면 둘 다 바꿔요
//  한 칸 = 게임 2단위 (미리보기 1px) · 번짐 · 피해 · 독 · 둔화는 Ultimates.ToxicVeilPx (예전 ToxicVeil 과 같아요) · 여기는 그리기만
//  | 무엇 | 예전 | 픽셀판 A | 그리는 곳 |
//  | 줄 | 매끈한 초록 선 (굵기 0.05 · 0.75) | 1칸 독 실 G4 + 오른쪽 아래 그늘 G1 0.8 · 실 끝은 몸 가장자리 (몸 반지름 × 0.55 · 우주선 12칸) | Bullets 538 (칸 메시) |
//  |  |  | 독 이슬 2 × 3칸 (12칸마다) · 뻗는 끝 2 × 2 반짝 | 〃 |
//  | 옮음 | 초록 점무늬 폭발 0.45 | 독 방울 톡 (0.07초 · 반지름 3 → 7칸) → 방울 6개가 튀어 떨어져요 (0.35초) | 〃 |
//  |  |  | 밑 땅이 독으로 젖어요 (반경 0.42 · 0.15초에 퍼짐 · 세기 0.7 · 겹치면 진한 쪽 하나만) | Mine 0 (PxToxicGround) |
//  | 맥동 2번 | 선 굵기 0.2 → 0.05 · 점무늬 폭발 0.6 | 실이 밝아지고 (G5) 독 구슬이 실을 타고 흘러 들어가 (0.25초) 닿으면 독가스 폭발 (역병의 비 B · 반경 0.38 → 0.55) | 칸 메시 · PxPlagueGas |
//  | 끝 | 0.3초에 옅어짐 | 실 0.1초마다 0.66 → 0.33 → 사라짐 · 땅 독 자국은 0.8초 동안 세 단으로 | |
//  Tuning ult_toxsat_px 1 (0 = 예전 그림)
public static class PxToxicWeb
{
    static Material dots, ground;
    static bool warned;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { dots = ground = null; warned = false; }

    internal static Material Ground => ground;

    // 미리보기 색 (plague_rain_gif.py G = 독 초록 여섯 단, 어두운 → 밝은)
    internal static readonly Color[] G = {
        new Color32(18, 48, 30, 255), new Color32(34, 92, 44, 255), new Color32(64, 150, 58, 255),
        new Color32(118, 206, 78, 255), new Color32(186, 244, 128, 255), new Color32(232, 255, 196, 255) };

    internal static Material Dots {
        get {
            if(dots != null) return dots;
            var sh = Shader.Find("Sprites/Default");
            if(sh == null) return null;
            dots = new Material(sh) { mainTexture = Texture2D.whiteTexture };
            return dots;
        }
    }

    // 픽셀판을 쓸 수 있는지 (전투 픽셀 켬 · Tuning ult_toxsat_px 1 · 땅 자국 셰이더 · 칸 그림 · 독가스 폭발)
    public static bool Ready()
    {
        if(!CombatPx.On || Tuning.Get("ult_toxsat_px", 1f) <= 0f) return false;
        if(ground == null) {
            var sh = Resources.Load<Shader>("Shaders/PxToxicGround");
            if(sh != null && sh.isSupported) ground = new Material(sh);
        }
        bool ok = ground != null & Dots != null & PxPlague.GasReady();
        if(!ok && !warned) {
            warned = true;
            Debug.LogWarning("[전투 픽셀] 독의 그물 픽셀판 셰이더를 못 써요 (Resources/Shaders/PxToxicGround · PxPlague*) — 예전 그림으로 보여요");
        }
        return ok;
    }
}

// 독의 그물 한 번 (종결 하나에 하나) — Ultimates.ToxicVeilPx 가 줄 · 옮음 · 맥동 · 끝을 알려 주면 그려요
//  실은 적을 따라 움직여요 (posOf: 죽은 적은 죽은 자리 · 없으면 우주선) · 끝나고 0.8초 뒤 (땅 자국까지 사라지면) 스스로 지워져요
[DefaultExecutionOrder(1000)]   // 적이 움직인 뒤에 그려요
public class PxToxicWebFx : MonoBehaviour
{
    public class Strand { public Enemy src, dst; public float t0, dew0, ra, rb; public bool full; }
    class Splash { public Vector2 p; public float t0; public readonly float[] a = new float[6], v = new float[6], vz = new float[6]; }
    class Stain { public Vector2 p; public float t0, seed; public SpriteRenderer r; public readonly List<int> nb = new List<int>(); }

    const float StainR = 0.42f;      // 땅 독 자국 반경 (월드 · 미리보기 0.42 UW)
    const float StainVal = 0.7f;     // 땅 독 자국 세기
    const int MaxNb = 12;            // 셰이더 _N 개수
    const int MaxQuads = 40000;
    static int[] quadIdx;

    readonly List<Strand> strands = new List<Strand>();
    readonly List<Splash> splashes = new List<Splash>();
    readonly List<Stain> stains = new List<Stain>();
    readonly Dictionary<Enemy, float> bodyR = new Dictionary<Enemy, float>();
    readonly List<Vector3> dv = new List<Vector3>();
    readonly List<Color> dc = new List<Color>();
    readonly List<Vector2> duv = new List<Vector2>();
    readonly List<Vector2> cellBuf = new List<Vector2>();
    readonly Vector4[] nbv = new Vector4[MaxNb];
    readonly float[] nbi = new float[MaxNb];
    System.Func<Enemy, Vector3> posOf;
    float hop = 0.1f, limit = 3f, startT, pulseT0 = -1f, fadeT0 = -1f;
    Mesh mesh;
    MeshRenderer dotR;
    MaterialPropertyBlock mpb;
    Vector2 org;
    float u, cell;

    public static PxToxicWebFx Begin(System.Func<Enemy, Vector3> posOf, float hop, float limit)
    {
        var fx = new GameObject("PxToxicWeb").AddComponent<PxToxicWebFx>();
        fx.posOf = posOf;
        fx.hop = Mathf.Max(0.01f, hop);
        fx.limit = limit;
        fx.startT = Time.time;
        return fx;
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        mesh = new Mesh { name = "ToxicWebDots", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.MarkDynamic();
        if(quadIdx == null) {
            quadIdx = new int[MaxQuads * 6];
            for(int q = 0; q < MaxQuads; q++) {
                int v = q * 4, i = q * 6;
                quadIdx[i] = v; quadIdx[i + 1] = v + 1; quadIdx[i + 2] = v + 2;
                quadIdx[i + 3] = v; quadIdx[i + 4] = v + 2; quadIdx[i + 5] = v + 3;
            }
        }
        var go = new GameObject("Dots");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        dotR = go.AddComponent<MeshRenderer>();
        dotR.sharedMaterial = PxToxicWeb.Dots;
        dotR.sortingLayerName = RemasterFx.FxLayer;
        dotR.sortingOrder = 538;   // 적 위 · 독가스 폭발(541) 밑
        dotR.enabled = false;
        PxMeteorFx.Grid(out org, out u);
        cell = 2f * u;
    }

    void OnDestroy() { if(mesh != null) Destroy(mesh); }

    // 적 몸 반지름 (월드 · 충돌체 크기 · 처음 잰 값을 써요)
    float Body(Enemy e)
    {
        if(e == null) return 0f;
        if(bodyR.TryGetValue(e, out float r)) return r;
        var c = e.GetComponent<Collider2D>();
        r = c != null && c.enabled ? Mathf.Max(c.bounds.extents.x, c.bounds.extents.y) : 0.3f;
        r = Mathf.Clamp(r, 0.05f, 4f);
        bodyR[e] = r;
        return r;
    }

    // ---- 코드가 부르는 것 ----
    // 줄이 뻗기 시작 (src 없으면 우주선에서) — hop 초에 다 뻗어요
    public Strand AddStrand(Enemy src, Enemy dst)
    {
        var s = new Strand { src = src, dst = dst, t0 = Time.time, dew0 = Random.Range(0f, 14f), ra = src == null ? -1f : Body(src) * 0.55f, rb = Body(dst) * 0.55f };
        strands.Add(s);
        return s;
    }

    public void Arrive(Strand s) { if(s != null) s.full = true; }

    // 옮음: 독 방울 톡 + 밑 땅 독 자국
    public void Infect(Vector3 p)
    {
        var sp = new Splash { p = p, t0 = Time.time };
        for(int i = 0; i < 6; i++) { sp.a[i] = Random.Range(0f, 2f * Mathf.PI); sp.v[i] = Random.Range(30f, 60f); sp.vz[i] = Random.Range(50f, 90f); }
        splashes.Add(sp);
        var st = new Stain { p = p, t0 = Time.time, seed = Random.Range(0f, 40f) };
        st.r = PxOrbital.Quad(transform, "Stain", "Mine", 0, PxToxicWeb.Ground);
        int idx = stains.Count;
        float near = 2f * StainR * 1.2f + 4f * cell;
        for(int j = 0; j < idx; j++) {
            float d = (stains[j].p - st.p).magnitude;
            if(d >= near) continue;
            AddNb(st, j, d);
            AddNb(stains[j], idx, d);
        }
        stains.Add(st);
    }

    // 둘레 자국 (가까운 MaxNb 개)
    void AddNb(Stain s, int j, float d)
    {
        if(s.nb.Count < MaxNb) { s.nb.Add(j); return; }
        int far = -1; float fd = d;
        for(int i = 0; i < s.nb.Count; i++) {
            float di = (stains[s.nb[i]].p - s.p).magnitude;
            if(di > fd) { fd = di; far = i; }
        }
        if(far >= 0) s.nb[far] = j;
    }

    public void Pulse() { if(pulseT0 < 0f) pulseT0 = Time.time; }
    public void Fade() { if(fadeT0 < 0f) fadeT0 = Time.time; }

    void LateUpdate()
    {
        float now = Time.time;
        if(fadeT0 < 0f && now - startT > limit + 3f) fadeT0 = now;   // 코루틴이 멈췄으면 (장면 바뀜 등) 남지 않게
        if(fadeT0 >= 0f && now - fadeT0 >= 0.8f) { Destroy(gameObject); return; }
        PxMeteorFx.Grid(out org, out u);
        cell = 2f * u;
        DrawStains(now);
        DrawDots(now);
    }

    // ---- 땅 독 자국 (미리보기 stain_blob · poison_ground: 끝나면 0.8초 동안 세 단으로 옅어져요) ----
    void DrawStains(float now)
    {
        float sv = fadeT0 < 0f ? 1f : Mathf.Max(0f, 1f - Mathf.Floor(Mathf.Clamp01((now - fadeT0) / 0.8f) * 3f) / 3f);
        float val = StainVal * sv;
        float R0 = StainR / cell;
        float s = 2f * (R0 * 1.4f + 3f) * cell;
        for(int i = 0; i < stains.Count; i++) {
            var st = stains[i];
            if(st.r == null) continue;
            if(val <= 0f) { st.r.enabled = false; continue; }
            st.r.transform.position = new Vector3(st.p.x, st.p.y, 0f);
            st.r.transform.localScale = new Vector3(s, s, 1f);
            st.r.GetPropertyBlock(mpb);
            bool has = PxMeteorFx.GroundProps(mpb, true);
            mpb.SetVector("_C", new Vector4(st.p.x, st.p.y, Ease((now - st.t0) / 0.15f), st.seed));
            mpb.SetVector("_P", new Vector4(val, R0, i, st.nb.Count));
            for(int j = 0; j < MaxNb; j++) {
                if(j < st.nb.Count) {
                    var o = stains[st.nb[j]];
                    nbv[j] = new Vector4(o.p.x, o.p.y, Ease((now - o.t0) / 0.15f), o.seed);
                    nbi[j] = st.nb[j];
                } else { nbv[j] = Vector4.zero; nbi[j] = 1e6f; }
            }
            mpb.SetVectorArray("_N", nbv);
            mpb.SetFloatArray("_NI", nbi);
            st.r.SetPropertyBlock(mpb);
            st.r.enabled = has;
        }
    }

    // ---- 실 · 이슬 · 뻗는 끝 · 독 구슬 · 독 방울 (칸 메시 하나 · 미리보기 순서대로) ----
    void DrawDots(float now)
    {
        dv.Clear(); dc.Clear(); duv.Clear();
        var G = PxToxicWeb.G;
        int dark = fadeT0 < 0f ? 0 : Mathf.Min(3, 1 + (int)((now - fadeT0) / 0.1f));
        bool glow = pulseT0 >= 0f && fadeT0 < 0f;
        float pk = glow ? ((now - pulseT0) % 0.25f) / 0.25f : 0f;
        if(dark < 3) {
            float alpha = dark == 0 ? 1f : (dark == 1 ? 0.66f : 0.33f);
            foreach(var s in strands) {
                if(now < s.t0) continue;
                Ends(s, out var a, out var b);
                float k = s.full ? 1f : Mathf.Clamp01((now - s.t0) / hop);
                Silk(s, a, a + (b - a) * k, s.full, glow, alpha, G);
            }
            if(glow)
                foreach(var s in strands) {
                    if(!s.full) continue;
                    Ends(s, out var a, out var b);
                    Bead(a, b, pk, G);
                }
        }
        for(int i = splashes.Count - 1; i >= 0; i--) if(now - splashes[i].t0 > 0.42f) splashes.RemoveAt(i);
        foreach(var sp in splashes) DrawSplash(sp, now, G);
        Flush();
    }

    // 실 양 끝 (칸 좌표 · y 위) — 몸 가장자리까지만 (미리보기 trim: 짧으면 그대로)
    void Ends(Strand s, out Vector2 a, out Vector2 b)
    {
        Vector2 wa = posOf != null ? (Vector2)posOf(s.src) : Vector2.zero, wb = posOf != null ? (Vector2)posOf(s.dst) : Vector2.zero;
        float ra = s.ra < 0f ? 12f * cell : s.ra, rb = s.rb;
        Vector2 v = wb - wa;
        float L = v.magnitude;
        if(L >= ra + rb + 4f * cell) { Vector2 d = v / L; wa += d * ra; wb -= d * rb; }
        a = (wa - org) / cell;
        b = (wb - org) / cell;
    }

    // 미리보기 line_cells: a → b 1칸씩 (끝 포함)
    void LineCells(Vector2 a, Vector2 b)
    {
        cellBuf.Clear();
        Vector2 v = b - a;
        float L = v.magnitude;
        int n = (int)L;
        if(n <= 0) return;
        Vector2 d = v / L;
        for(int i = 0; i <= n; i++) cellBuf.Add(a + d * i);
    }

    // 1칸 실 (G4 · 맥동 땐 G5) + 오른쪽 아래 그늘 (G1 0.8) · 독 이슬 (12칸마다 2 × 3) · 뻗는 끝 반짝
    void Silk(Strand s, Vector2 a, Vector2 tip, bool full, bool glow, float alpha, Color[] G)
    {
        LineCells(a, tip);
        int L = cellBuf.Count;
        if(L == 0) return;
        Color core = glow ? G[5] : G[4];
        foreach(var c in cellBuf) Put(c.x + 1f, c.y - 1f, G[1], 0.8f * alpha);
        foreach(var c in cellBuf) Put(c.x, c.y, core, alpha);
        for(int i = (int)s.dew0 + 5; i < L - 5; i += 12) {
            Vector2 c = cellBuf[i];
            Put(c.x, c.y - 1f, G[5], alpha); Put(c.x + 1f, c.y - 1f, G[4], alpha);
            Put(c.x, c.y - 2f, G[4], alpha); Put(c.x + 1f, c.y - 2f, G[3], alpha);
            Put(c.x, c.y - 3f, G[2], alpha); Put(c.x + 1f, c.y - 3f, G[1], alpha);
        }
        if(!full) {
            Vector2 c = cellBuf[L - 1];
            Put(c.x, c.y, G[5], 1f); Put(c.x + 1f, c.y, G[5], 1f); Put(c.x, c.y - 1f, G[5], 1f); Put(c.x + 1f, c.y - 1f, G[5], 1f);
            Put(c.x - 1f, c.y, G[4], 0.8f); Put(c.x + 2f, c.y, G[4], 0.8f); Put(c.x, c.y + 1f, G[4], 0.8f); Put(c.x + 1f, c.y - 2f, G[4], 0.8f);
        }
    }

    // 맥동 독 구슬: 실을 타고 a → b (앞 2 × 2 G5 + 둘레 G4 · 뒤로 5칸 G4 → G3)
    void Bead(Vector2 a, Vector2 b, float k, Color[] G)
    {
        Vector2 v = b - a;
        float L = v.magnitude;
        if(L < 1f) return;
        Vector2 d = v / L;
        float f = Ease(k);
        for(int j = 5; j >= 1; j--) {
            float q = Mathf.Max(0f, f * L - j * 1.6f);
            Vector2 c = a + d * q;
            Put(c.x, c.y, j < 3 ? G[4] : G[3], 1f - 0.12f * j);
        }
        Vector2 h = a + d * (f * L);
        Put(h.x, h.y, G[5], 1f); Put(h.x + 1f, h.y, G[5], 1f); Put(h.x, h.y - 1f, G[5], 1f); Put(h.x + 1f, h.y - 1f, G[5], 1f);
        Put(h.x - 1f, h.y, G[4], 0.85f); Put(h.x + 2f, h.y, G[4], 0.85f); Put(h.x, h.y + 1f, G[4], 0.85f); Put(h.x + 1f, h.y - 2f, G[4], 0.85f);
        Put(h.x - 1f, h.y - 1f, G[4], 0.85f); Put(h.x + 2f, h.y - 1f, G[4], 0.85f); Put(h.x, h.y - 2f, G[4], 0.85f); Put(h.x + 1f, h.y + 1f, G[4], 0.85f);
    }

    // 독 방울 톡: 0.07초 작은 방울 (반지름 3 → 7칸 · 왼쪽 위 밝게 · 테 G1) → 방울 6개가 튀어 떨어져요 (0.35초)
    void DrawSplash(Splash s, float now, Color[] G)
    {
        float t = now - s.t0;
        if(t < 0f || t > 0.42f) return;
        Vector2 P = (s.p - org) / cell;
        if(t < 0.07f) {
            float r = 3f + 4f * Ease(t / 0.07f);
            int x0 = Mathf.FloorToInt(P.x - r - 2f), x1 = Mathf.FloorToInt(P.x + r + 2f);
            int y0 = Mathf.FloorToInt(P.y - r - 2f), y1 = Mathf.FloorToInt(P.y + r + 2f);
            for(int pass = 0; pass < 3; pass++)
                for(int iy = y0; iy <= y1; iy++)
                    for(int ix = x0; ix <= x1; ix++) {
                        float lx = ix + 0.5f - P.x, ly = -(iy + 0.5f - P.y);   // 미리보기 좌표 (y 아래)
                        float d = Mathf.Sqrt(lx * lx + ly * ly);
                        if(pass == 0) { if(d < r) Dot(ix, iy, G[3], 0.95f); }
                        else if(pass == 1) { if(d < r && lx + ly < -r * 0.4f) Dot(ix, iy, G[4], 0.95f); }
                        else if(Mathf.Abs(d - r) < 0.7f) Dot(ix, iy, G[1], 0.9f);
                    }
            return;
        }
        float k = t - 0.07f;
        Color col = k < 0.1f ? G[5] : (k < 0.22f ? G[4] : G[3]);
        for(int i = 0; i < 6; i++) {
            float x = P.x + Mathf.Cos(s.a[i]) * s.v[i] * k;
            float y = P.y - (Mathf.Sin(s.a[i]) * s.v[i] * k * 0.85f - (s.vz[i] * k - 0.5f * 420f * k * k));
            Put(x, y, col, 1f); Put(x + 1f, y, G[3], 0.9f); Put(x, y - 1f, G[2], 0.9f);
        }
    }

    void Put(float x, float y, Color col, float a) => Dot(Mathf.FloorToInt(x), Mathf.FloorToInt(y), col, a);

    void Dot(int ix, int iy, Color col, float a)
    {
        if(dv.Count >= MaxQuads * 4) return;
        float x = org.x + ix * cell, y = org.y + iy * cell;
        dv.Add(new Vector3(x, y, 0f)); dv.Add(new Vector3(x, y + cell, 0f)); dv.Add(new Vector3(x + cell, y + cell, 0f)); dv.Add(new Vector3(x + cell, y, 0f));
        col.a = a;
        dc.Add(col); dc.Add(col); dc.Add(col); dc.Add(col);
        duv.Add(new Vector2(0f, 0f)); duv.Add(new Vector2(0f, 1f)); duv.Add(new Vector2(1f, 1f)); duv.Add(new Vector2(1f, 0f));
    }

    void Flush()
    {
        mesh.Clear();
        int n = dv.Count / 4;
        if(n == 0 || dotR == null) { if(dotR != null) dotR.enabled = false; return; }
        mesh.SetVertices(dv);
        mesh.SetColors(dc);
        mesh.SetUVs(0, duv);
        mesh.SetIndices(quadIdx, 0, Mathf.Min(n, MaxQuads) * 6, MeshTopology.Triangles, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        dotR.enabled = true;
    }
}
