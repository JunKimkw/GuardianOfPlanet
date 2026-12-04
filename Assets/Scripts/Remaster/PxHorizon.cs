using System.Collections.Generic;
using UnityEngine;

// 종결 9 「사건의 지평선」(특이점 저격 합체 FzSingularity) 픽셀판 B 「보라 중력선」 그림 (2026-12-05 사용자 "이제 다음 무기하자" → 지금 / A 나선 레이저 · 초전자포 / B 중 "B로해줘")
//  미리보기 previews/used/고르기_사건의지평선.html (B) · 식 tools/art/event_horizon_gif.py (B) — 숫자를 바꾸면 둘 다 바꿔요
//  한 칸 = 게임 2단위 (미리보기 1px) · 블랙홀 · 끌어오기 · 피해 · 시간은 Ultimates.EventHorizonPx (예전 EventHorizon 과 같아요) · 여기는 그리기만
//  | 무엇 | 예전 | 픽셀판 B | 그리는 곳 |
//  | 레이저 (2초) | 매끈한 하늘색 선 (굵기 0.08 → 0.5 · 1초 50번 떨림) | 보라 띠 빔 (짙은 보라 0.3 · 보라 0.8 · 연보라 · 분홍 테 · 흰 심 · 떨림 없음) · 빛 알갱이가 앞 · 뒤 모두 블랙홀로 흘러요 (320칸/초 · 48칸마다) | 530 (PxHorizon 색) |
//  |  |  | 블랙홀 둘레 빛 고리 (반지름 × 0.52 · 세 단으로 밝아져요) · 가운데 빛 매듭 (4 → 12칸) · 맞은 적 불티 2 × 2 | 530 · 547 (칸 메시) |
//  |  |  | 빔 밑 땅이 보랏빛으로 (세 단 · 0.3 → 0.6) | Mine 2 (PxHorizon 땅) |
//  | 조준 (0.7초) | 빨간 선 깜빡임 | 보라 점선 (4칸 그림 · 3칸 빔 · 0.55 · 깜빡임 없음) + 조이는 고리 (블랙홀 반지름 × 1.2 → 0.55 · 네 눈금) | 530 |
//  | 저격 | 총구 금색 폭발 · 매끈한 금색 빔 + 흰 심 · 금색 폭발 · 보라 고리 | 흰 → 분홍 → 보라 띠 빔 (바깥부터 한 겹씩 꺼짐 · 0.42초) + 자기 고리 5 + 총구 번쩍 · 블랙홀 자리 별 | 530 |
//  |  | 블랙홀이 바로 사라짐 | 블랙홀이 0.12초에 한 점으로 오그라들었다 번쩍 (별 26칸) · 보라 땅 충격파 (0.5초) + 땅 빛 · 빔 자리 땅 달아오름 → 그을음 (1.1초) | 530 · Mine 2 (PxStarGround · PxHorizon 땅) |
//  Tuning ult_singularity_px 1 (0 = 예전 그림)
public static class PxHorizon
{
    static Material col, gnd, ground, dots;
    static bool warned;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { col = gnd = ground = dots = null; warned = false; }

    internal static Material Col => col;
    internal static Material Gnd => gnd;
    internal static Material Ground => ground;
    internal static Material Dots => dots;

    // 미리보기 VIO (흰 분홍 → 분홍 → 연보라 → 보라 → 짙은 보라)
    internal static readonly Color V0 = new Color32(255, 236, 250, 255), V2 = new Color32(196, 120, 240, 255);

    // 픽셀판을 쓸 수 있는지 (전투 픽셀 켬 · Tuning ult_singularity_px 1 · 셰이더 둘 · 칸 그림)
    public static bool Ready()
    {
        if(!CombatPx.On || Tuning.Get("ult_singularity_px", 1f) <= 0f) return false;
        if(col == null) {
            var sh = Resources.Load<Shader>("Shaders/PxHorizon");
            if(sh != null && sh.isSupported) {
                col = new Material(sh);
                col.SetFloat("_SrcB", (float)UnityEngine.Rendering.BlendMode.One);
                col.SetFloat("_DstB", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                gnd = new Material(sh);
                gnd.SetFloat("_SrcB", (float)UnityEngine.Rendering.BlendMode.DstColor);
                gnd.SetFloat("_DstB", (float)UnityEngine.Rendering.BlendMode.SrcColor);
            }
        }
        if(ground == null) {
            var sh = Resources.Load<Shader>("Shaders/PxStarGround");
            if(sh != null && sh.isSupported) ground = new Material(sh);
        }
        if(dots == null) {
            var sh = Shader.Find("Sprites/Default");
            if(sh != null) dots = new Material(sh) { mainTexture = Texture2D.whiteTexture };
        }
        bool ok = col != null && gnd != null && ground != null && dots != null;
        if(!ok && !warned) {
            warned = true;
            Debug.LogWarning("[전투 픽셀] 사건의 지평선 픽셀판 셰이더를 못 써요 (Resources/Shaders/PxHorizon · PxStarGround) — 예전 그림으로 보여요");
        }
        return ok;
    }
}

// 사건의 지평선 한 번 — Ultimates.EventHorizonPx 가 레이저 · 조준을 프레임마다, 저격을 한 번 알려 주면 그려요 · 저격 1.15초 뒤 스스로 지워져요
[DefaultExecutionOrder(1000)]
public class PxHorizonFx : MonoBehaviour
{
    struct Spark { public Vector2 p, v; public float t0; }

    const int MaxQuads = 2000;
    static int[] quadIdx;
    static readonly Color Tint = new Color(0.9f, 0.6f, 1f);

    Vector2 c, ship, sDir;
    float rb, lastSet;
    float laserK = -1f, laserW, aimK = -1f, snipeT0 = -1f, snipeHw;
    readonly List<Spark> sparks = new List<Spark>();
    SpriteRenderer colR, gndR, shockR;
    MaterialPropertyBlock mpb;
    Mesh mesh;
    MeshRenderer dotR;
    readonly List<Vector3> dv = new List<Vector3>();
    readonly List<Color> dc = new List<Color>();
    readonly List<Vector2> duv = new List<Vector2>();

    // c = 블랙홀 (월드) · rbWorld = 블랙홀 반지름 (월드, 그림 지름의 반)
    public static PxHorizonFx Begin(Vector3 c, float rbWorld)
    {
        var fx = new GameObject("PxHorizon").AddComponent<PxHorizonFx>();
        fx.c = c;
        fx.rb = rbWorld;
        fx.lastSet = Time.time;
        return fx;
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        colR = PxOrbital.Quad(transform, "Horizon", RemasterFx.FxLayer, 530, PxHorizon.Col);
        gndR = PxOrbital.Quad(transform, "HorizonGround", "Mine", 2, PxHorizon.Gnd);
        shockR = PxOrbital.Quad(transform, "HorizonShock", "Mine", 2, PxHorizon.Ground);
        if(quadIdx == null) {
            quadIdx = new int[MaxQuads * 6];
            for(int q = 0; q < MaxQuads; q++) {
                int v = q * 4, i = q * 6;
                quadIdx[i] = v; quadIdx[i + 1] = v + 1; quadIdx[i + 2] = v + 2;
                quadIdx[i + 3] = v; quadIdx[i + 4] = v + 2; quadIdx[i + 5] = v + 3;
            }
        }
        mesh = new Mesh { name = "HorizonSparks" };
        mesh.MarkDynamic();
        var go = new GameObject("Sparks");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        dotR = go.AddComponent<MeshRenderer>();
        dotR.sharedMaterial = PxHorizon.Dots;
        dotR.sortingLayerName = RemasterFx.FxLayer;
        dotR.sortingOrder = 547;
        dotR.enabled = false;
    }

    void OnDestroy() { if(mesh != null) Destroy(mesh); }

    // ---- 코드가 부르는 것 ----
    public void Laser(Vector3 from, float k, float widthWorld) { ship = from; laserK = Mathf.Clamp01(k); laserW = widthWorld; lastSet = Time.time; }
    public void Touch() => lastSet = Time.time;
    public void LaserOff() => laserK = -1f;
    public void Aim(Vector3 from, float k) { ship = from; aimK = Mathf.Clamp01(k); lastSet = Time.time; }
    public void AimOff() => aimK = -1f;
    public void Snipe(Vector3 from, float hwWorld)
    {
        ship = from;
        Vector2 d = c - (Vector2)from;
        sDir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.up;
        snipeHw = hwWorld;
        snipeT0 = Time.time;
        laserK = aimK = -1f;
    }
    public void AddSpark(Vector3 p)
    {
        float a = Random.Range(0f, 2f * Mathf.PI);
        sparks.Add(new Spark { p = p, v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(50f, 90f), t0 = Time.time });
    }

    void LateUpdate()
    {
        float now = Time.time;
        if(snipeT0 >= 0f ? now - snipeT0 > 1.15f : now - lastSet > 1f) { Destroy(gameObject); return; }
        PxMeteorFx.Grid(out var org, out float u);
        float cell = 2f * u;
        var camC = GameManager.instance != null ? GameManager.instance.mainCamera : null;
        Vector3 cam = camC != null ? camC.transform.position : (Vector3)c;
        float halfH = camC != null ? camC.orthographicSize : 12f, halfW = halfH * (camC != null ? camC.aspect : 0.5f);
        float tau = snipeT0 >= 0f ? now - snipeT0 : -1f;
        Vector2 dir = snipeT0 >= 0f ? sDir : ((c - ship).sqrMagnitude > 1e-6f ? (c - ship).normalized : Vector2.up);
        var grid = new Vector4(org.x, org.y, u, 0f);
        var O = new Vector4(ship.x, ship.y, dir.x, dir.y);
        var C = new Vector4(c.x, c.y, rb / cell, (c - ship).magnitude / cell);
        var L = new Vector4(laserW / cell, Mathf.Max(0f, laserK), now, laserK >= 0f ? 1f : 0f);
        var A = new Vector4(Mathf.Max(0f, aimK), aimK >= 0f ? 1f : 0f, 0f, 0f);
        var S = new Vector4(Mathf.Max(0f, tau), snipeHw / cell, tau >= 0f ? 1f : 0f, 0f);
        bool any = laserK >= 0f || aimK >= 0f || (tau >= 0f && tau < 1.15f);
        Screen(colR, cam, halfW, halfH, grid, O, C, L, A, S, 0f, any);
        Screen(gndR, cam, halfW, halfH, grid, O, C, L, A, S, 1f, laserK >= 0f || (tau >= 0f && tau <= 1.1f));
        // 땅 충격파 (블랙홀이 닫힌 뒤 0.5초 · 보라) + 땅 빛
        float t2 = tau - 0.12f;
        if(tau >= 0f && t2 >= 0f && t2 < 0.5f) {
            float rr = rb * (0.3f + 1.9f * Ease(t2 / 0.5f)), rw = 9f * cell, R = rb * 1.4f;
            float ext = Mathf.Max(R, rr + rw) + cell;
            shockR.transform.position = new Vector3(c.x, c.y, 0f);
            shockR.transform.localScale = new Vector3(2f * ext, 2f * ext, 1f);
            shockR.GetPropertyBlock(mpb);
            PxMeteorFx.GroundProps(mpb, false);
            mpb.SetVector("_Light", new Vector4(c.x, c.y, R, 0.6f * (1f - t2 / 0.5f)));
            mpb.SetVector("_Ring", new Vector4(rr, rw, 0.9f * (1f - t2 / 0.5f), 0f));
            mpb.SetVector("_Star", Vector4.zero);
            mpb.SetVector("_Warm", new Vector4(Tint.r, Tint.g, Tint.b, 0f));
            shockR.SetPropertyBlock(mpb);
            shockR.enabled = true;
        } else shockR.enabled = false;
        // 맞은 적 불티 (2 × 2 · 0.22초)
        dv.Clear(); dc.Clear(); duv.Clear();
        for(int i = sparks.Count - 1; i >= 0; i--) if(now - sparks[i].t0 >= 0.22f) sparks.RemoveAt(i);
        foreach(var s in sparks) {
            float k = now - s.t0;
            Vector2 P = (s.p - org) / cell + s.v * k;
            Color col = k < 0.1f ? PxHorizon.V0 : PxHorizon.V2;
            int ix = Mathf.FloorToInt(P.x), iy = Mathf.FloorToInt(P.y);
            Dot(org, cell, ix, iy, col); Dot(org, cell, ix + 1, iy, col); Dot(org, cell, ix, iy - 1, col); Dot(org, cell, ix + 1, iy - 1, col);
        }
        Flush();
    }

    void Screen(SpriteRenderer r, Vector3 cam, float halfW, float halfH, Vector4 grid, Vector4 O, Vector4 C, Vector4 L, Vector4 A, Vector4 S, float mode, bool on)
    {
        r.enabled = on;
        if(!on) return;
        r.transform.position = new Vector3(cam.x, cam.y, 0f);
        r.transform.localScale = new Vector3(2f * halfW + 4f, 2f * halfH + 4f, 1f);
        r.GetPropertyBlock(mpb);
        mpb.SetVector("_Grid", grid);
        mpb.SetVector("_O", O);
        mpb.SetVector("_C", C);
        mpb.SetVector("_L", L);
        mpb.SetVector("_A", A);
        mpb.SetVector("_S", S);
        mpb.SetVector("_M", new Vector4(mode, 0f, 0f, 0f));
        r.SetPropertyBlock(mpb);
    }

    void Dot(Vector2 org, float cell, int ix, int iy, Color col)
    {
        if(dv.Count >= MaxQuads * 4) return;
        float x = org.x + ix * cell, y = org.y + iy * cell;
        dv.Add(new Vector3(x, y, 0f)); dv.Add(new Vector3(x, y + cell, 0f)); dv.Add(new Vector3(x + cell, y + cell, 0f)); dv.Add(new Vector3(x + cell, y, 0f));
        dc.Add(col); dc.Add(col); dc.Add(col); dc.Add(col);
        duv.Add(new Vector2(0f, 0f)); duv.Add(new Vector2(0f, 1f)); duv.Add(new Vector2(1f, 1f)); duv.Add(new Vector2(1f, 0f));
    }

    void Flush()
    {
        mesh.Clear();
        int n = dv.Count / 4;
        if(n == 0) { dotR.enabled = false; return; }
        mesh.SetVertices(dv);
        mesh.SetColors(dc);
        mesh.SetUVs(0, duv);
        mesh.SetIndices(quadIdx, 0, Mathf.Min(n, MaxQuads) * 6, MeshTopology.Triangles, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        dotR.enabled = true;
    }
}
