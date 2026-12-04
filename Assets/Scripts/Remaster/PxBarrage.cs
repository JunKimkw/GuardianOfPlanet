using System.Collections.Generic;
using UnityEngine;

// 종결 6 「전탄 발사」(마이크로 미사일 합체) 픽셀판 B 「레이더 · 빛 폭발」 그림 (2026-12-05 사용자 "종결 6 「전탄 발사」 픽셀판 하자" → 지금 / A 불꽃 융단 / B 중 "B좋다")
//  미리보기 previews/used/고르기_전탄발사.html (B) · 식 tools/art/lockon_barrage_gif.py (B) — 숫자를 바꾸면 둘 다 바꿔요
//  한 칸 = 게임 2단위 (미리보기 1px · 바닥 칸) · 움직임 · 피해는 Ultimates.LockOnBarragePx · TrackingGun.Salvo · TrackingBullet (예전과 같아요) · 여기는 그리기만
//  미사일 · 픽셀 연기 · 록온 표식(px_lock)은 예전 그대로예요
//  | 무엇 | 예전 | 픽셀판 B | 그리는 곳 |
//  | 록온 | 0.6초 동안 가까운 순으로 같은 간격 | 우주선에서 빨간 레이더 고리가 0.6초 동안 퍼지며 닿는 적마다 (가장 먼 적 + 10칸까지) · 다 퍼지면 0.15초에 사라져요 | Mine 3 (PxBarrageRadar) |
//  | 조준선 | 없음 | 표식이 찍히면 우주선 → 적 빨간 점선 (4칸 그림 · 3칸 빔 · 0.5 · 0.06초에 뻗어요 · 우주선 34칸 밖부터 표식 고리까지) · 발사 0.1초 뒤 0.25초에 사라져요 | Bullets 39 (연기 밑) |
//  | 발사 | 우주선 흰 폭발 0.4 | 우주선 코에 작은 빛 별 (1.1R · 0.2초) + 빛 덩이 4 (R 0.5) + 땅 빛 0.45 | 아래 같음 |
//  | 꽂힘 | 점무늬 폭발 주황 0.45 + 흰 0.18 | 빛 덩이 7 (R 0.42 · 0.28초에 식음 · 흰 → 노랑 → 주황 → 붉게 · 연기 없음) | Bullets 546 (PxStarSplat 지도 → PxBarrageFlash) |
//  |  |  | 네 갈래 빛 별 1.5R (0.26초 · 작은 별 0.55 를 45° 돌려 겹쳐요) | Bullets 547 (PxStarFlare) |
//  |  |  | 불티 14 (짧은 꼬리 3칸 · 흰 → 옅은 노랑 → 주황) | Bullets 548 (칸 메시) |
//  |  |  | 땅 빛 0.6 (1.1R · 0.45초) + 땅 고리 (0.4R → 1.8R · 0.22초 · 폭 4칸 · 0.7 → 0 · 0.25초) | Mine 2 (PxStarGround · 빛 색 1, 0.8, 0.45) |
//  고폭 탄두(lk_blast)의 예전 고리 그림은 픽셀판에선 빼요 (땅 고리가 대신 · 피해는 그대로)
//  Tuning ult_lockon_px 1 (0 = 예전) · ult_lockon_px_size (빛 폭발 크기 배율) · ult_lockon_px_light (땅 빛 · 땅 고리 세기 배율)
public static class PxBarrage
{
    static Material splat, flash, flare, ground, radar, dots;
    static bool warned;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { splat = flash = flare = ground = radar = dots = null; warned = false; }

    internal static Material Splat => splat;
    internal static Material Flash => flash;
    internal static Material Flare => flare;
    internal static Material Ground => ground;
    internal static Material Radar => radar;

    // 미리보기 색 (흰 · 옅은 노랑 · 주황 · 불 2 · 불 3 · 레이더 빨강)
    internal static readonly Color White = new Color32(255, 252, 236, 255), Pale = new Color32(255, 232, 150, 255), Orange = new Color32(255, 184, 90, 255),
        Fire2 = new Color32(255, 174, 66, 255), Fire3 = new Color32(242, 112, 46, 255), Red = new Color32(255, 64, 76, 255);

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

    // 픽셀판을 쓸 수 있는지 (전투 픽셀 켬 · Tuning ult_lockon_px 1 · 셰이더 다섯)
    public static bool Ready()
    {
        if(!CombatPx.On || Tuning.Get("ult_lockon_px", 1f) <= 0f) return false;
        bool ok = (Load(ref splat, "PxStarSplat") != null) & (Load(ref flash, "PxBarrageFlash") != null) & (Load(ref flare, "PxStarFlare") != null)
                  & (Load(ref ground, "PxStarGround") != null) & (Load(ref radar, "PxBarrageRadar") != null) & (Dots != null);
        if(!ok && !warned) {
            warned = true;
            Debug.LogWarning("[전투 픽셀] 전탄 발사 픽셀판 셰이더를 못 써요 (Resources/Shaders/PxBarrage* · PxStar*) — 예전 그림으로 보여요");
        }
        return ok;
    }

    // 한 칸 (게임 2단위 · 월드)
    public static float Cell {
        get { PxMeteorFx.Grid(out _, out float u); return 2f * u; }
    }

    // 록온 시작: 레이더 고리 (from = 우주선 자리 · rmax 까지 time 초) · 조준선은 Lock 으로 하나씩
    public static void Begin(System.Func<Vector3> from, float rmax, float time) => PxBarrageFx.Get().Begin(from, rmax, time);
    public static void Lock(Enemy e) => PxBarrageFx.Get().Lock(e);
    // 발사: 조준선이 0.1초 뒤부터 0.25초 동안 사라져요
    public static void Fire() => PxBarrageFx.Get().Fire();
    // 우주선 코 빛 별 (TrackingGun.Salvo 의 흰 폭발 대신)
    public static void Muzzle(Vector3 at) => PxBarrageFx.Get().Boom(at, true);
    // 미사일 꽂힘 빛 폭발 (TrackingBullet · flashFx)
    public static void Hit(Vector3 at) => PxBarrageFx.Get().Boom(at, false);
}

[DefaultExecutionOrder(1000)]   // 미사일 · 적이 다 움직인 뒤 (모든 LateUpdate 의 끝)
public class PxBarrageFx : MonoBehaviour
{
    const int MaxQuads = 16000;
    const float RMain = 0.42f, RMuzzle = 0.5f;   // 빛 덩이 반경 (월드 · 미리보기 0.42 · 0.5 × 61.6px)

    struct Lobe { public float a, dist, r, dl; }
    struct Spark { public float a, v, life; public bool big; }
    class BoomFx
    {
        public bool muzzle;
        public Vector2 at;
        public float R, t0, rot, seed;
        public Lobe[] lobes;
        public Spark[] sparks;
    }
    class Aim { public Enemy e; public Collider2D body; public float t0; }

    static PxBarrageFx inst;
    static int[] quadIdx;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; }

    readonly List<BoomFx> booms = new List<BoomFx>();
    readonly List<Aim> aims = new List<Aim>();
    readonly List<Vector3> lv = new List<Vector3>(), dv = new List<Vector3>(), sv = new List<Vector3>();
    readonly List<Vector4> lu = new List<Vector4>(), lu2 = new List<Vector4>();
    readonly List<Color> dc = new List<Color>(), sc = new List<Color>();
    readonly List<Vector2> duv = new List<Vector2>(), suv = new List<Vector2>();
    readonly List<SpriteRenderer> lights = new List<SpriteRenderer>(), flares = new List<SpriteRenderer>();
    readonly List<MaterialPropertyBlock> lightM = new List<MaterialPropertyBlock>(), flareM = new List<MaterialPropertyBlock>();
    System.Func<Vector3> origin;
    float radarT0 = -99f, radarRmax, radarTime = 0.6f, fireT = -1f;
    Mesh lobeMesh, dotMesh, lineMesh;
    RenderTexture field;
    SpriteRenderer compR, radarR;
    MeshRenderer dotR, lineR;
    MaterialPropertyBlock mpb, radarM;
    Vector2 org;
    float u, cell, idle;
    int nL, nF;

    internal static PxBarrageFx Get()
    {
        if(inst == null) inst = new GameObject("PxBarrageFx").AddComponent<PxBarrageFx>();
        return inst;
    }

    internal void Begin(System.Func<Vector3> from, float rmax, float time)
    {
        origin = from;
        radarT0 = Time.time;
        radarRmax = rmax;
        radarTime = Mathf.Max(0.05f, time);
        fireT = -1f;
        aims.Clear();
    }

    internal void Lock(Enemy e)
    {
        if(e == null) return;
        aims.Add(new Aim { e = e, body = e.GetComponent<Collider2D>(), t0 = Time.time });
    }

    internal void Fire() => fireT = Time.time;

    internal void Boom(Vector3 at, bool muzzle)
    {
        float R = (muzzle ? RMuzzle : RMain) * Mathf.Max(0.1f, Tuning.Get("ult_lockon_px_size", 1f));
        var b = new BoomFx {
            muzzle = muzzle, at = at, R = R, t0 = Time.time,
            rot = Random.Range(0, 4) * Mathf.PI / 16f, seed = Random.Range(0f, 50f),
        };
        int nl = muzzle ? 4 : 7;
        b.lobes = new Lobe[nl];
        for(int i = 0; i < nl; i++)
            b.lobes[i] = new Lobe { a = Random.Range(0f, 2f * Mathf.PI), dist = Random.Range(0.08f, 0.42f), r = Random.Range(0.26f, 0.4f), dl = Random.Range(0f, 0.05f) };
        int ns = muzzle ? 0 : 14;   // 발사 빛 별엔 불티가 없어요 (미리보기 flash_sparks 는 꽂힘만)
        b.sparks = new Spark[ns];
        for(int i = 0; i < ns; i++)
            b.sparks[i] = new Spark { a = Random.Range(0f, 2f * Mathf.PI), v = R * Random.Range(1.6f, 2.8f), life = Random.Range(0.3f, 0.5f), big = Random.value < 0.35f };
        booms.Add(b);
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        radarM = new MaterialPropertyBlock();
        lobeMesh = new Mesh { name = "BarrageLobes" }; lobeMesh.MarkDynamic();
        dotMesh = new Mesh { name = "BarrageDots" }; dotMesh.MarkDynamic();
        lineMesh = new Mesh { name = "BarrageLines" }; lineMesh.MarkDynamic();
        if(quadIdx == null) {
            quadIdx = new int[MaxQuads * 6];
            for(int q = 0; q < MaxQuads; q++) {
                int v = q * 4, i = q * 6;
                quadIdx[i] = v; quadIdx[i + 1] = v + 1; quadIdx[i + 2] = v + 2;
                quadIdx[i + 3] = v; quadIdx[i + 4] = v + 2; quadIdx[i + 5] = v + 3;
            }
        }
        compR = PxOrbital.Quad(transform, "Flash", RemasterFx.FxLayer, 546, PxBarrage.Flash);
        radarR = PxOrbital.Quad(transform, "Radar", "Mine", 3, PxBarrage.Radar);
        dotR = MeshR("Dots", dotMesh, RemasterFx.FxLayer, 548);
        lineR = MeshR("Lines", lineMesh, RemasterFx.FxLayer, 39);
    }

    MeshRenderer MeshR(string name, Mesh mesh, string layer, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = PxBarrage.Dots;
        r.sortingLayerName = layer;
        r.sortingOrder = order;
        r.enabled = false;
        return r;
    }

    void OnDestroy()
    {
        if(inst == this) inst = null;
        if(field != null) { field.Release(); Destroy(field); field = null; }
        if(lobeMesh != null) Destroy(lobeMesh);
        if(dotMesh != null) Destroy(dotMesh);
        if(lineMesh != null) Destroy(lineMesh);
    }

    void LateUpdate()
    {
        float now = Time.time;
        PxMeteorFx.Grid(out org, out u);
        cell = 2f * u;
        for(int i = booms.Count - 1; i >= 0; i--) if(now - booms[i].t0 > 0.8f) booms.RemoveAt(i);

        nL = 0; nF = 0;
        DrawRadar(now);
        DrawLights(now);
        DrawField(now);
        DrawFlares(now);
        DrawSparks(now);
        DrawLines(now);
        for(int i = nL; i < lights.Count; i++) lights[i].enabled = false;
        for(int i = nF; i < flares.Count; i++) flares[i].enabled = false;

        if(booms.Count == 0 && aims.Count == 0 && now - radarT0 > radarTime * 1.25f) {
            idle += Time.unscaledDeltaTime;
            if(idle > 3f && field != null) { field.Release(); Destroy(field); field = null; }
        } else idle = 0f;
    }

    Vector2 Origin()
    {
        if(origin == null) return Vector2.zero;
        Vector3 o = origin();
        return new Vector2(o.x, o.y);
    }

    // ---- 레이더 고리 (미리보기 radar) — 0.6초 동안 0 → rmax · 다 퍼지면 0.15초 (× 0.25) 동안 사라져요 ----
    void DrawRadar(float now)
    {
        if(radarR == null || PxBarrage.Radar == null) return;
        float k = (now - radarT0) / radarTime;
        if(origin == null || k < 0f || k > 1.25f) { radarR.enabled = false; return; }
        float rr = radarRmax * Mathf.Min(1f, k);
        float fade = k <= 1f ? 1f : 1f - (k - 1f) / 0.25f;
        Vector2 c = Origin();
        radarR.transform.position = new Vector3(c.x, c.y, 0f);
        radarR.transform.localScale = new Vector3(2f * (rr + 3f * cell), 2f * (rr + 3f * cell), 1f);
        radarR.GetPropertyBlock(radarM);
        radarM.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        radarM.SetVector("_C", new Vector4(c.x, c.y, rr, fade));
        radarR.SetPropertyBlock(radarM);
        radarR.enabled = true;
    }

    // ---- 땅 빛 · 땅 고리 (미리보기 ground_light · ground_ring) ----
    void DrawLights(float now)
    {
        if(PxBarrage.Ground == null) return;
        float mul = Mathf.Max(0f, Tuning.Get("ult_lockon_px_light", 1f));
        foreach(var b in booms) {
            float tau = now - b.t0;
            const float TL = 0.45f;
            float I = tau < TL ? (b.muzzle ? 0.45f : 0.6f) * Mathf.Pow(1f - tau / TL, 1.5f) : 0f;
            float rr = 0f, rw = 4f * cell, ri = 0f;
            if(!b.muzzle && tau < 0.25f) {   // 땅 고리: 0.4R → 1.8R (0.22초) · 폭 4칸 · 0.7 → 0 (0.25초)
                rr = b.R * (0.4f + 1.4f * Ease(tau / 0.22f));
                ri = 0.7f * (1f - tau / 0.25f);
            }
            Light(b.at, b.R * 1.1f, I * mul, rr, rw, ri * mul);
        }
    }

    void Light(Vector2 c, float R, float I, float ringR, float ringW, float ringI)
    {
        if(I <= 0.003f && ringI <= 0.003f) return;
        if(nL >= lights.Count) {
            lights.Add(PxOrbital.Quad(transform, "BarrageLight", "Mine", 2, PxBarrage.Ground));
            lightM.Add(new MaterialPropertyBlock());
        }
        var r = lights[nL];
        var m = lightM[nL];
        nL++;
        float ext = Mathf.Max(R, ringI > 0.003f ? ringR + ringW : 0f) + cell;
        r.transform.position = new Vector3(c.x, c.y, 0f);
        r.transform.localScale = new Vector3(2f * ext, 2f * ext, 1f);
        r.GetPropertyBlock(m);
        PxMeteorFx.GroundProps(m, false);
        m.SetVector("_Light", new Vector4(c.x, c.y, R, I));
        m.SetVector("_Ring", new Vector4(ringR, ringW, ringI > 0.003f ? ringI : 0f, 0f));
        m.SetVector("_Star", Vector4.zero);
        m.SetVector("_Warm", new Vector4(1f, 0.8f, 0.45f, 0f));
        r.SetPropertyBlock(m);
        r.enabled = true;
    }

    // ---- 빛 덩이 → 지도 → 색 띠 (미리보기 SS.bloom (A) → FLASH_T) ----
    void DrawField(float now)
    {
        lv.Clear(); lu.Clear(); lu2.Clear();
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        // 0.07초에 피고 (가운데 덩이일수록 뜨겁고 오래) 0.28초 (발사 × 0.75) 에 식어 붉게
        foreach(var b in booms) {
            float tau = now - b.t0;
            float Th = b.muzzle ? 0.28f * 0.75f : 0.28f;
            foreach(var l in b.lobes) {
                float tt = tau - l.dl;
                if(tt < 0f || tt > Th || lv.Count >= MaxQuads * 4) continue;
                float spread = Ease(tt / 0.12f);
                float k = l.dist * b.R * (0.45f + 0.85f * spread);
                Vector2 c = b.at + new Vector2(Mathf.Cos(l.a) * k, Mathf.Sin(l.a) * k * 0.85f);
                float r = l.r * b.R * (0.5f + 0.55f * Ease(tt / 0.1f));
                float hot = 1f - 0.45f * l.dist / 0.42f;
                float Tb = Th * (0.6f + 0.4f * hot);
                if(tt >= Tb) continue;
                float heat = (0.75f + 0.5f * hot) * Mathf.Pow(1f - tt / Tb, 1.1f);
                AddQuad(lv, lu, lu2, c, r, 1.15f, new Vector4(0f, 0f, heat, 0f), new Vector4(l.a, b.seed, 0f, 0f));
                Bound(ref x0, ref y0, ref x1, ref y1, c, r * 1.15f);
            }
        }
        if(compR == null) return;
        if(lv.Count == 0 || PxBarrage.Splat == null || PxBarrage.Flash == null) { compR.enabled = false; return; }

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

        int nl = lv.Count / 4;
        lobeMesh.Clear();
        lobeMesh.SetVertices(lv);
        lobeMesh.SetUVs(0, lu);
        lobeMesh.SetUVs(1, lu2);
        lobeMesh.SetIndices(quadIdx, 0, nl * 6, MeshTopology.Triangles, 0, false);
        lobeMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        var splat = PxBarrage.Splat;
        splat.SetVector("_SplatRect", new Vector4(x0, y0, 1f / (rx1 - x0), 1f / (ry1 - y0)));
        var prev = RenderTexture.active;
        RenderTexture.active = field;
        GL.Clear(false, true, Color.clear);
        if(splat.SetPass(1)) Graphics.DrawMeshNow(lobeMesh, Matrix4x4.identity);   // 두 번째 판 = 큰 값 (덩이끼리 겹쳐도 더해지지 않아요)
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

    // 사각형 하나 (가운데 c · 반지름 r · uv.xy = ±e (반지름 = 1)) — PxStarFx 와 같아요
    static void AddQuad(List<Vector3> v, List<Vector4> uv, List<Vector4> uv2, Vector2 c, float r, float e, Vector4 info, Vector4 info2)
    {
        float h = r * e;
        v.Add(new Vector3(c.x - h, c.y - h, 0f)); uv.Add(new Vector4(-e, -e, info.z, info.w));
        v.Add(new Vector3(c.x - h, c.y + h, 0f)); uv.Add(new Vector4(-e, e, info.z, info.w));
        v.Add(new Vector3(c.x + h, c.y + h, 0f)); uv.Add(new Vector4(e, e, info.z, info.w));
        v.Add(new Vector3(c.x + h, c.y - h, 0f)); uv.Add(new Vector4(e, -e, info.z, info.w));
        uv2.Add(info2); uv2.Add(info2); uv2.Add(info2); uv2.Add(info2);
    }

    static void Bound(ref float x0, ref float y0, ref float x1, ref float y1, Vector2 p, float r)
    {
        if(p.x - r < x0) x0 = p.x - r;
        if(p.x + r > x1) x1 = p.x + r;
        if(p.y - r < y0) y0 = p.y - r;
        if(p.y + r > y1) y1 = p.y + r;
    }

    // 지도 (두 값 · 더하기가 되는 반정밀도가 좋아요, 안 되면 8비트) — PxStarFx 와 같아요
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
            name = "BarrageField", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, autoGenerateMips = false,
        };
        if(field.Create()) return true;
        Destroy(field);
        field = null;
        return false;
    }

    // ---- 네 갈래 빛 별 (미리보기 flash_star · 꽂힘 1.5R · 0.26초 / 발사 1.1R · 0.2초 · 작은 별 0.55 를 45° 돌려 겹쳐요) ----
    void DrawFlares(float now)
    {
        if(PxBarrage.Flare == null) return;
        foreach(var b in booms) {
            float tau = now - b.t0;
            float T = b.muzzle ? 0.2f : 0.26f;
            if(tau >= T) continue;
            float k = tau / T;
            float r = b.R * (b.muzzle ? 1.1f : 1.5f) * Ease(tau / 0.05f) * Mathf.Pow(1f - k, 0.8f);
            if(r < cell) continue;
            if(nF >= flares.Count) {
                flares.Add(PxOrbital.Quad(transform, "BarrageFlare", RemasterFx.FxLayer, 547, PxBarrage.Flare));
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
            m.SetVector("_C2", new Vector4(r * 0.55f, b.rot + Mathf.PI / 4f, 0f, 0f));
            fr.SetPropertyBlock(m);
            fr.enabled = true;
        }
    }

    // ---- 불티 (미리보기 flash_sparks): 퍼지며 느려지고 (e^−4t) · 짧은 꼬리 3칸 (0.012초 간격 · 옅은 노랑 → 주황 → 불 3) · 머리 흰 → 옅은 노랑 → 불 2 ----
    void DrawSparks(float now)
    {
        sv.Clear(); sc.Clear(); suv.Clear();
        foreach(var b in booms) {
            float tau = now - b.t0;
            foreach(var sp in b.sparks) {
                if(tau >= sp.life) continue;
                float t = tau / sp.life;
                if(t < 0.6f) {
                    for(int j = 1; j <= 3; j++) {
                        Color tc = j == 1 ? PxBarrage.Pale : j == 2 ? PxBarrage.Orange : PxBarrage.Fire3;
                        DotW(sv, sc, suv, SparkAt(b, sp, Mathf.Max(0f, tau - 0.012f * j)), tc, 0.9f - 0.25f * (j - 1));
                    }
                }
                Vector2 p = SparkAt(b, sp, tau);
                Color col = t < 0.35f ? PxBarrage.White : t < 0.7f ? PxBarrage.Pale : PxBarrage.Fire2;
                DotW(sv, sc, suv, p, col, t < 0.7f ? 1f : 0.8f);
                if(sp.big && t < 0.45f) {
                    int ix = Mathf.FloorToInt((p.x - org.x) / cell), iy = Mathf.FloorToInt((p.y - org.y) / cell);
                    Dot(sv, sc, suv, ix + 1, iy, PxBarrage.Pale, 0.8f); Dot(sv, sc, suv, ix - 1, iy, PxBarrage.Pale, 0.8f);
                    Dot(sv, sc, suv, ix, iy + 1, PxBarrage.Pale, 0.8f); Dot(sv, sc, suv, ix, iy - 1, PxBarrage.Pale, 0.8f);
                }
            }
        }
        Flush(dotMesh, dotR, sv, sc, suv);
    }

    static Vector2 SparkAt(BoomFx b, Spark sp, float tau)
    {
        float dist = sp.v * (1f - Mathf.Exp(-4f * tau)) / 4f + b.R * 0.12f;
        return b.at + new Vector2(Mathf.Cos(sp.a) * dist, Mathf.Sin(sp.a) * dist * 0.85f);
    }

    // ---- 조준선 (미리보기 dashed): 우주선 34칸 밖 → 표식 고리 · 4칸 그림 3칸 빔 · 0.5 · 표식이 찍히고 0.06초에 뻗어요 · 발사 0.1초 뒤 0.25초 동안 사라져요 ----
    void DrawLines(float now)
    {
        dv.Clear(); dc.Clear(); duv.Clear();
        float fa = 1f;
        if(fireT >= 0f) fa = now < fireT + 0.1f ? 1f : Mathf.Max(0f, 1f - (now - fireT - 0.1f) / 0.25f);
        if(now - radarT0 > radarTime + 3f) fa = 0f;   // 발사를 못 하고 끝났으면 (장면 바뀜 등) 남지 않게
        if(fa <= 0f) aims.Clear();
        if(aims.Count > 0 && origin != null) {
            Vector2 o = Origin();
            float markK = Tuning.Get("lockon_mark_size", 1.25f);
            foreach(var a in aims) {
                var e = a.e;
                if(e == null || e._state == Enemy.EnemyState.dead || !e.gameObject.activeInHierarchy) continue;
                Vector2 c; float rb;
                if(a.body != null && a.body.enabled) { var bb = a.body.bounds; c = bb.center; rb = Mathf.Max(bb.extents.x, bb.extents.y); }
                else { c = e.transform.position; rb = 0.3f; }
                rb = Mathf.Clamp(rb * markK, 0.1f, 4f);   // 표식 고리 반지름 (LockOnMark 와 같아요)
                Vector2 v = c - o;
                float L = v.magnitude;
                if(L < 40f * cell) continue;
                Vector2 dir = v / L;
                Vector2 s = o + dir * (34f * cell);
                Vector2 end = c - dir * rb;
                float grow = Mathf.Clamp01((now - a.t0) / 0.06f);
                Vector2 b2 = s + (end - s) * grow;
                int n = Mathf.FloorToInt((b2 - s).magnitude / cell);
                for(int i = 0; i < n; i++)
                    if(i % 7 < 4) DotW(dv, dc, duv, s + dir * (i * cell), PxBarrage.Red, 0.5f * fa);
            }
        }
        Flush(lineMesh, lineR, dv, dc, duv);
    }

    static void Flush(Mesh mesh, MeshRenderer r, List<Vector3> v, List<Color> c, List<Vector2> uv)
    {
        mesh.Clear();
        int n = v.Count / 4;
        if(n == 0 || r == null) { if(r != null) r.enabled = false; return; }
        mesh.SetVertices(v);
        mesh.SetColors(c);
        mesh.SetUVs(0, uv);
        mesh.SetIndices(quadIdx, 0, Mathf.Min(n, MaxQuads) * 6, MeshTopology.Triangles, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        r.enabled = true;
    }

    void DotW(List<Vector3> v, List<Color> c, List<Vector2> uv, Vector2 p, Color col, float a)
        => Dot(v, c, uv, Mathf.FloorToInt((p.x - org.x) / cell), Mathf.FloorToInt((p.y - org.y) / cell), col, a);

    void Dot(List<Vector3> v, List<Color> c, List<Vector2> uv, int ix, int iy, Color col, float a)
    {
        if(v.Count >= MaxQuads * 4) return;
        float x = org.x + ix * cell, y = org.y + iy * cell;
        v.Add(new Vector3(x, y, 0f)); v.Add(new Vector3(x, y + cell, 0f)); v.Add(new Vector3(x + cell, y + cell, 0f)); v.Add(new Vector3(x + cell, y, 0f));
        col.a = a;
        c.Add(col); c.Add(col); c.Add(col); c.Add(col);
        uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f));
    }
}
