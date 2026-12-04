using System.Collections.Generic;
using UnityEngine;

// 종결 10 「중력 대폭격」(중력 폭탄 합체 FzGravBomb) 픽셀판 B2 「불꽃 대폭발 (디테일)」 그림 (2026-12-05 사용자 "다음 무기해줘" → 1차 A 빛 / B 불꽃
//  → "음 폭발에 좀 더 디테일 넣어서 해줘" → 2차 A2 / B2 중 "B2로해줘")
//  미리보기 previews/used/고르기_중력대폭격2.html (B2) · 식 tools/art/gravbomb2_gif.py (B) + star_shower_gif.py (bloom · paint · scorch · fire_extra B, 한방 P1 숫자)
//  한 칸 = 게임 2단위 (미리보기 1px) · 블랙홀 · 끌어오기 · 피해 · 시간 · 밀어내기는 Ultimates.GravityCollapsePx (예전 GravityCollapse 와 같아요) · 여기는 그리기만
//  | 무엇 | 예전 | 픽셀판 B2 | 그리는 곳 |
//  | 모으기 끝 | 블랙홀이 바로 사라짐 | 마지막 0.3초 땅 조각 (그 자리 땅 색 × 1.3 + 20) · 빛 줄기 30개가 돌며 빨려 들어요 · 블랙홀 0.12초에 오그라듦 · 닫히는 순간 흰 원 (0.15R · 0.06초) | Mine 10 · 549 |
//  | 터짐 | 주황 점무늬 폭발 (가운데 1 + 둘레 6) | 불덩이 (덩이 18 / 7 · 0.1초에 피고 식으며 연기 · 위로 떠요) — 소용돌이 무늬 · 연기 결 · 그늘 | 540 (PxGravSplat 지도 → PxGravFire) |
//  |  |  | 튀는 불똥 40 / 14 (포물선) + 가운데 번쩍 (0.05초) | 549 (칸 메시) |
//  |  |  | 땅 그을음 (들쭉날쭉 · 테가 0.5초 달아올라요 · 0.8초부터 세 단으로) | Mine 3 (PxGravScorch) |
//  |  |  | 땅 빛 + 땅 충격파 (가운데 2.6R · 0.5초 · 폭 10칸) / 땅 고리 (둘레) | Mine 4 (PxStarGround · 빛 색 0.95, 0.5, 0.16) |
//  |  |  | 땅 조각 18 / 6 (그 자리 땅 색 · 위 밝게 아래 어둡게 · 그림자 · 포물선 · 처음 0.2초 테가 주황) — 12-05 사용자 "360도로 돌 튀기는 연출은 빼주라"로 기본 끔 (ult_gravbomb_chunks) | 548 (PxGravDots) |
//  |  |  | 가운데만: 흙먼지 벽 22 (0.35R → 1.5R · 그늘 · 세 단으로 옅어짐) · 땅 금 8줄 (어둡게 + 금 속이 주황 → 빨강으로 식어요 · 1.6초) | Mine 11 · Mine 1 · 2 |
//  Tuning ult_gravbomb_px 1 (0 = 예전 그림)
public static class PxGrav
{
    static Material splat, fire, scorch, dotsA, dotsMul, ground;
    static bool warned;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { splat = fire = scorch = dotsA = dotsMul = ground = null; warned = false; }

    internal static Material Splat => splat;
    internal static Material Fire => fire;
    internal static Material Scorch => scorch;
    internal static Material DotsA => dotsA;
    internal static Material DotsMul => dotsMul;
    internal static Material Ground => ground;

    static Material Load(ref Material m, string name)
    {
        if(m != null) return m;
        var sh = Resources.Load<Shader>("Shaders/" + name);
        if(sh != null && sh.isSupported) m = new Material(sh);
        return m;
    }

    // 픽셀판을 쓸 수 있는지 (전투 픽셀 켬 · Tuning ult_gravbomb_px 1 · 셰이더 다섯)
    public static bool Ready()
    {
        if(!CombatPx.On || Tuning.Get("ult_gravbomb_px", 1f) <= 0f) return false;
        Load(ref splat, "PxGravSplat");
        Load(ref fire, "PxGravFire");
        Load(ref scorch, "PxGravScorch");
        Load(ref ground, "PxStarGround");
        if(dotsA == null) {
            var sh = Resources.Load<Shader>("Shaders/PxGravDots");
            if(sh != null && sh.isSupported) {
                dotsA = new Material(sh);
                dotsA.SetFloat("_SrcB", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                dotsA.SetFloat("_DstB", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                dotsMul = new Material(sh);
                dotsMul.SetFloat("_SrcB", (float)UnityEngine.Rendering.BlendMode.DstColor);
                dotsMul.SetFloat("_DstB", (float)UnityEngine.Rendering.BlendMode.Zero);
            }
        }
        bool ok = splat != null && fire != null && scorch != null && ground != null && dotsA != null && dotsMul != null;
        if(!ok && !warned) {
            warned = true;
            Debug.LogWarning("[전투 픽셀] 중력 대폭격 픽셀판 셰이더를 못 써요 (Resources/Shaders/PxGrav* · PxStarGround) — 예전 그림으로 보여요");
        }
        return ok;
    }
}

// 칸 메시 하나 (PxGravDots: 꼭짓점 색 = 더할 색 + 투명도 · uv0 = 바닥 읽을 자리 · uv1 = 바닥 색 곱 + 밝기 쓰기)
class PxGravMesh
{
    public readonly List<Vector3> v = new List<Vector3>();
    readonly List<Color> c = new List<Color>();
    readonly List<Vector4> u0 = new List<Vector4>(), u1 = new List<Vector4>();
    readonly Mesh mesh;
    public readonly MeshRenderer r;
    static int[] idx;
    const int Max = 40000;

    public PxGravMesh(Transform parent, string name, Material m, string layer, int order)
    {
        mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.MarkDynamic();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.sortingLayerName = layer;
        r.sortingOrder = order;
        r.enabled = false;
        if(idx == null) {
            idx = new int[Max * 6];
            for(int q = 0; q < Max; q++) {
                int a = q * 4, i = q * 6;
                idx[i] = a; idx[i + 1] = a + 1; idx[i + 2] = a + 2; idx[i + 3] = a; idx[i + 4] = a + 2; idx[i + 5] = a + 3;
            }
        }
    }

    public void Clear() { v.Clear(); c.Clear(); u0.Clear(); u1.Clear(); }

    // 칸 (ix, iy) · add = 더할 색 (a = 투명도) · sample = 바닥 읽을 자리 (월드) · mul = 바닥 색 곱 (w ≥ 0.5 = 밝기)
    public void Add(Vector2 org, float cell, int ix, int iy, Color add, Vector2 sample, Vector4 mul)
    {
        if(v.Count >= Max * 4 || add.a <= 0.003f) return;
        float x = org.x + ix * cell, y = org.y + iy * cell;
        v.Add(new Vector3(x, y, 0f)); v.Add(new Vector3(x, y + cell, 0f)); v.Add(new Vector3(x + cell, y + cell, 0f)); v.Add(new Vector3(x + cell, y, 0f));
        var s = new Vector4(sample.x, sample.y, 0f, 0f);
        for(int k = 0; k < 4; k++) { c.Add(add); u0.Add(s); u1.Add(mul); }
    }

    public void Flush(MaterialPropertyBlock mpb, bool has)
    {
        mesh.Clear();
        int n = v.Count / 4;
        if(n == 0) { r.enabled = false; return; }
        mesh.SetVertices(v);
        mesh.SetColors(c);
        mesh.SetUVs(0, u0);
        mesh.SetUVs(1, u1);
        mesh.SetIndices(idx, 0, n * 6, MeshTopology.Triangles, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        r.SetPropertyBlock(mpb);
        r.enabled = true;
    }

    public void Destroy() { if(mesh != null) Object.Destroy(mesh); }
}

[DefaultExecutionOrder(1000)]
public class PxGravFx : MonoBehaviour
{
    class Lobe { public float a, dist, r, dl, rise; }
    class Spk { public float a, v, vz, life; public bool big; }
    class Chunk { public Vector2 p0, v; public float vz; public int sz; }
    class Clump { public float a, kd, sz, dl; }
    class Boom
    {
        public bool giant; public Vector2 at; public float R, t0, seed, T;
        public Lobe[] lobes; public Spk[] sparks; public Chunk[] chunks; public Clump[] dust; public List<List<Vector2>> cracks;
        public SpriteRenderer scorchR, lightR;
    }
    class Suck { public float a, r0, t0; public bool streak; public Vector2 sample; }
    class Mark { public Vector2 p; public float R0, R, t0, tf; }   // 착탄 표시 (12-05 사용자 "종결증강에 표시 안되는데")

    static readonly Color F0 = new Color32(255, 250, 226, 255), F1 = new Color32(255, 226, 128, 255), F2 = new Color32(255, 174, 66, 255),
        F3 = new Color32(242, 112, 46, 255), F4 = new Color32(178, 58, 46, 255);
    static readonly Color Hot = new Color32(255, 170, 70, 255), L0 = new Color32(255, 240, 200, 255), L1 = new Color32(255, 170, 80, 255);
    static readonly Color G0 = new Color32(255, 230, 150, 255), G1 = new Color32(255, 140, 50, 255), G2 = new Color32(170, 50, 30, 255);
    static readonly Vector4 NoGround = Vector4.zero;

    Vector2 c;
    float holeR, rMain, tb, startT;
    float flashT0 = -1f;
    readonly List<Boom> booms = new List<Boom>();
    readonly List<Suck> sucks = new List<Suck>();
    readonly List<Mark> marks = new List<Mark>();
    readonly HashSet<long> markCells = new HashSet<long>();
    static readonly Color MarkCol = new Color(1f, 0.62f, 0.22f, 0.9f);   // 중력 폭탄 일반 폭탄 표시와 같은 주황
    PxGravMesh crackDark, crackGlow, suckM, dustM, chunkM, sparkM, markM;
    SpriteRenderer fireR;
    MaterialPropertyBlock mpb, gmpb;
    Mesh lobeMesh;
    RenderTexture field;
    readonly List<Vector3> lv = new List<Vector3>();
    readonly List<Vector4> lu = new List<Vector4>(), lu2 = new List<Vector4>();
    static int[] quadIdx;
    Vector2 org;
    float u, cell;

    // c = 블랙홀 (월드) · holeDiam = 블랙홀 지름 · rMain = 가운데 터짐 반경 · gatherEnd = 터지는 시각 (Time.time)
    public static PxGravFx Begin(Vector3 c, float holeDiam, float rMain, float gatherEnd)
    {
        var fx = new GameObject("PxGrav").AddComponent<PxGravFx>();
        fx.c = c;
        fx.holeR = holeDiam * 0.5f;
        fx.rMain = rMain;
        fx.tb = gatherEnd;
        fx.startT = Time.time;
        for(int i = 0; i < 30; i++) {   // ① 빨려 드는 조각 (마지막 0.3초)
            float a = Random.Range(0f, 2f * Mathf.PI), r0 = Random.Range(1f, 1.9f) * fx.holeR;
            fx.sucks.Add(new Suck { a = a, r0 = r0, t0 = gatherEnd - 0.3f + Random.Range(0f, 0.2f), streak = Random.value < 0.4f,
                                    sample = (Vector2)c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r0 });
        }
        return fx;
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }
    static float Step3(float a) => Mathf.Ceil(Mathf.Clamp01(a) * 3f - 1e-4f) / 3f;

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        gmpb = new MaterialPropertyBlock();
        crackDark = new PxGravMesh(transform, "CrackDark", PxGrav.DotsMul, "Mine", 1);
        crackGlow = new PxGravMesh(transform, "CrackGlow", PxGrav.DotsA, "Mine", 2);
        suckM = new PxGravMesh(transform, "Suck", PxGrav.DotsA, "Mine", 10);
        dustM = new PxGravMesh(transform, "Dust", PxGrav.DotsA, "Mine", 11);
        chunkM = new PxGravMesh(transform, "Chunks", PxGrav.DotsA, RemasterFx.FxLayer, 548);
        sparkM = new PxGravMesh(transform, "Sparks", PxGrav.DotsA, RemasterFx.FxLayer, 549);
        markM = new PxGravMesh(transform, "Marks", PxGrav.DotsA, RemasterFx.FxLayer, 545);
        fireR = PxOrbital.Quad(transform, "Fire", RemasterFx.FxLayer, 540, PxGrav.Fire);
        lobeMesh = new Mesh { name = "GravLobes" };
        lobeMesh.MarkDynamic();
        if(quadIdx == null) {
            quadIdx = new int[4000 * 6];
            for(int q = 0; q < 4000; q++) {
                int a = q * 4, i = q * 6;
                quadIdx[i] = a; quadIdx[i + 1] = a + 1; quadIdx[i + 2] = a + 2; quadIdx[i + 3] = a; quadIdx[i + 4] = a + 2; quadIdx[i + 5] = a + 3;
            }
        }
    }

    void OnDestroy()
    {
        crackDark?.Destroy(); crackGlow?.Destroy(); suckM?.Destroy(); dustM?.Destroy(); chunkM?.Destroy(); sparkM?.Destroy(); markM?.Destroy();
        if(lobeMesh != null) Destroy(lobeMesh);
        if(field != null) { field.Release(); Destroy(field); }
    }

    // ---- 코드가 부르는 것 ----
    public void Flash() => flashT0 = Time.time;

    // 착탄 표시 하나 (p = 터질 자리 · rStart → rEnd 반지름 월드 · tAppear 에 찍혀 tFire 까지 조여 들고 사라져요, Time.time)
    public void AddMark(Vector3 p, float rStart, float rEnd, float tAppear, float tFire) => marks.Add(new Mark { p = p, R0 = rStart, R = rEnd, t0 = tAppear, tf = tFire });

    // 터짐 하나 (giant = 가운데 · R = 피해 반경 월드)
    public void AddBoom(bool giant, Vector3 at, float R)
    {
        PxMeteorFx.Grid(out org, out u);
        cell = 2f * u;
        var b = new Boom { giant = giant, at = at, R = R, t0 = Time.time, seed = Random.Range(0f, 50f), T = giant ? 2.2f : 1.6f };
        int nl = giant ? 18 : 7;
        b.lobes = new Lobe[nl];
        for(int i = 0; i < nl; i++) b.lobes[i] = new Lobe { a = Random.Range(0f, 2f * Mathf.PI), dist = Random.Range(0.08f, 0.42f), r = Random.Range(0.26f, 0.4f), dl = Random.Range(0f, 0.05f), rise = Random.Range(18f, 34f) };
        int ns = giant ? 40 : 14;
        b.sparks = new Spk[ns];
        for(int i = 0; i < ns; i++) b.sparks[i] = new Spk { a = Random.Range(0f, 2f * Mathf.PI), v = R * Random.Range(1.2f, 2.4f), vz = Random.Range(90f, 200f) * (giant ? 1.6f : 1f), life = Random.Range(0.35f, 0.55f), big = Random.value < 0.3f };
        int nc = giant ? 18 : 6;
        b.chunks = new Chunk[nc];
        int[] szs = giant ? new[] { 2, 3, 3, 4 } : new[] { 2, 2, 3 };
        for(int i = 0; i < nc; i++) {
            float a = Random.Range(0f, 2f * Mathf.PI);
            b.chunks[i] = new Chunk {
                p0 = (Vector2)at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R * Random.Range(0.1f, 0.35f),
                v = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.85f) * R * Random.Range(1.1f, 2.2f) * (giant ? 1f : 1.3f),
                vz = Random.Range(120f, 260f) * (giant ? 1f : 0.8f), sz = szs[Random.Range(0, szs.Length)] };
        }
        if(giant) {
            b.dust = new Clump[22];
            for(int i = 0; i < 22; i++) b.dust[i] = new Clump { a = i * 2f * Mathf.PI / 22f + Random.Range(-0.12f, 0.12f), kd = Random.Range(0.85f, 1.15f), sz = Random.Range(6f, 10f), dl = Random.Range(0f, 0.06f) };
            b.cracks = new List<List<Vector2>>();
            for(int i = 0; i < 8; i++) {
                float a = i * 2f * Mathf.PI / 8f + Random.Range(-0.25f, 0.25f), L = R * Random.Range(0.5f, 0.9f), ang = a, dist = 0f;
                var pts = new List<Vector2> { at };
                while(dist < L) {
                    ang += Random.Range(-0.45f, 0.45f);
                    ang = a + Mathf.Clamp(ang - a, -0.6f, 0.6f);
                    float step = Random.Range(5f, 9f) * cell;
                    pts.Add(pts[pts.Count - 1] + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.85f) * step);
                    dist += step;
                }
                b.cracks.Add(pts);
            }
        }
        b.scorchR = PxOrbital.Quad(transform, "Scorch", "Mine", 3, PxGrav.Scorch);
        b.lightR = PxOrbital.Quad(transform, "Light", "Mine", 4, PxGrav.Ground);
        booms.Add(b);
    }

    void LateUpdate()
    {
        float now = Time.time;
        float last = booms.Count > 0 ? booms[booms.Count - 1].t0 : -1f;
        if((last >= 0f && now - last > 2.3f) || (booms.Count == 0 && now > tb + 2f) || now - startT > 12f) { Destroy(gameObject); return; }
        PxMeteorFx.Grid(out org, out u);
        cell = 2f * u;
        gmpb.Clear();
        bool has = PxMeteorFx.GroundProps(gmpb, true);
        gmpb.SetVector("_HasGround", new Vector4(has ? 1f : 0f, 0f, 0f, 0f));
        crackDark.Clear(); crackGlow.Clear(); suckM.Clear(); dustM.Clear(); chunkM.Clear(); sparkM.Clear(); markM.Clear();
        DrawMarks(now);
        DrawSuck(now);
        foreach(var b in booms) DrawBoomGround(b, now);
        DrawField(now);
        foreach(var b in booms) DrawBoomDots(b, now);
        if(flashT0 >= 0f && now - flashT0 < 0.06f) Disc(sparkM, c, 0.15f * rMain / cell, -1f, PxGrav_White, PxGrav_White, 1f, 1f);
        crackDark.Flush(gmpb, has); crackGlow.Flush(gmpb, has); suckM.Flush(gmpb, has); dustM.Flush(gmpb, has); chunkM.Flush(gmpb, has); sparkM.Flush(gmpb, has); markM.Flush(gmpb, has);
    }

    static readonly Color PxGrav_White = Color.white;

    Vector2Int CellOf(Vector2 w) => new Vector2Int(Mathf.FloorToInt((w.x - org.x) / cell), Mathf.FloorToInt((w.y - org.y) / cell));

    void Put(PxGravMesh m, Vector2 w, Color col, float a) { var k = CellOf(w); col.a = a; m.Add(org, cell, k.x, k.y, col, Vector2.zero, NoGround); }
    void PutC(PxGravMesh m, int ix, int iy, Color col, float a) { col.a = a; m.Add(org, cell, ix, iy, col, Vector2.zero, NoGround); }

    // 원 (cell 칸 반지름 r1 · 안쪽 r2 는 다른 색) — 번쩍
    void Disc(PxGravMesh m, Vector2 at, float r1, float r2, Color c1, Color c2, float a1, float a2)
    {
        if(r1 < 0.5f) return;
        Vector2 P = (at - org) / cell;
        int x0 = Mathf.FloorToInt(P.x - r1 - 1), x1 = Mathf.CeilToInt(P.x + r1 + 1), y0 = Mathf.FloorToInt(P.y - r1 - 1), y1 = Mathf.CeilToInt(P.y + r1 + 1);
        for(int iy = y0; iy <= y1; iy++)
            for(int ix = x0; ix <= x1; ix++) {
                float d = Mathf.Sqrt((ix + 0.5f - P.x) * (ix + 0.5f - P.x) + (iy + 0.5f - P.y) * (iy + 0.5f - P.y));
                if(d < r2) PutC(m, ix, iy, c2, a2);
                else if(d < r1) PutC(m, ix, iy, c1, a1);
            }
    }

    // ---- 착탄 표시: 록온 표식 모양 (3칸 고리 + 네 눈금 · 주황 0.9 · 떨림 없음)
    //  사건의 지평선 조준 고리처럼 찍힌 때부터 터질 때까지 바깥 반지름에서 안쪽 반지름으로 조여 들어요 (12-05 사용자 "특이점 저격처럼 조준점이 작아지는 연출 · 선을 조금만 더 굵게") ----
    void DrawMarks(float now)
    {
        foreach(var m in marks) {
            if(now < m.t0 || now >= m.tf) continue;
            float k = Mathf.Clamp01((now - m.t0) / Mathf.Max(0.01f, m.tf - m.t0));
            float r = Mathf.Lerp(m.R0, m.R, Ease(k)) / cell;
            Vector2 P = (m.p - org) / cell;
            markCells.Clear();
            float step = 0.5f / Mathf.Max(r, 1f);
            for(float a = 0f; a < 2f * Mathf.PI; a += step) {
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                for(int w = -1; w < 2; w++) {   // 고리 3칸
                    int ix = Mathf.FloorToInt(P.x + cs * (r + w)), iy = Mathf.FloorToInt(P.y + sn * (r + w));
                    if(markCells.Add(((long)ix << 32) ^ (uint)iy)) PutC(markM, ix, iy, MarkCol, MarkCol.a);
                }
            }
            for(int d = 0; d < 4; d++) {   // 네 눈금 (고리 안 4칸 → 밖 10칸 · 3칸 굵기)
                int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dy = d == 2 ? 1 : d == 3 ? -1 : 0;
                for(float q = r - 4f; q <= r + 10f; q += 1f)
                    for(int w = -1; w < 2; w++) {
                        int ix = Mathf.FloorToInt(P.x + dx * q + (dx == 0 ? w : 0f)), iy = Mathf.FloorToInt(P.y + dy * q + (dy == 0 ? w : 0f));
                        if(markCells.Add(((long)ix << 32) ^ (uint)iy)) PutC(markM, ix, iy, MarkCol, MarkCol.a);
                    }
            }
        }
    }

    // ---- ① 빨려 드는 조각 ----
    void DrawSuck(float now)
    {
        if(now >= tb) return;
        foreach(var s in sucks) {
            float k = (now - s.t0) / Mathf.Max(0.05f, tb - s.t0);
            if(k < 0f || k >= 1f) continue;
            float r = s.r0 * (1f - Mathf.Pow(Ease(k), 1.5f)), aa = s.a + 1.2f * k;
            if(s.streak) {
                for(int q = 0; q < 6; q++) {
                    Vector2 p = c + new Vector2(Mathf.Cos(aa - 0.02f * q), Mathf.Sin(aa - 0.02f * q)) * (r + q * 3f * cell);
                    Put(suckM, p, q < 2 ? L0 : L1, q < 3 ? 1f : 0.6f);
                }
            } else {
                var kc = CellOf(c + new Vector2(Mathf.Cos(aa), Mathf.Sin(aa)) * r);
                var add = new Color(20f / 255f, 20f / 255f, 20f / 255f, 1f);
                var mul = new Vector4(1.3f, 1.3f, 1.3f, 0f);
                suckM.Add(org, cell, kc.x, kc.y, add, s.sample, mul); suckM.Add(org, cell, kc.x + 1, kc.y, add, s.sample, mul);
                suckM.Add(org, cell, kc.x, kc.y - 1, add, s.sample, mul); suckM.Add(org, cell, kc.x + 1, kc.y - 1, add, s.sample, mul);
            }
        }
    }

    // ---- 땅: 그을음 · 땅 빛 · 충격파 / 고리 · 땅 금 · 흙먼지 벽 ----
    void DrawBoomGround(Boom b, float now)
    {
        float tau = now - b.t0;
        // 그을음 (PxGravScorch)
        float r0 = b.R * 0.5f;
        bool sOn = tau >= 0f && tau < b.T;
        b.scorchR.enabled = sOn;
        if(sOn) {
            float ext = 2f * (r0 * 1.25f + 3f * cell);
            b.scorchR.transform.position = new Vector3(b.at.x, b.at.y, 0f);
            b.scorchR.transform.localScale = new Vector3(ext, ext, 1f);
            b.scorchR.GetPropertyBlock(mpb);
            mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
            mpb.SetVector("_C", new Vector4(b.at.x, b.at.y, r0 / cell, b.seed));
            mpb.SetVector("_P", new Vector4(tau, b.T, 0f, 0f));
            b.scorchR.SetPropertyBlock(mpb);
        }
        // 땅 빛 + 충격파 (가운데) / 고리 (둘레) — PxStarGround
        float TL = b.giant ? 0.7f : 0.5f, I = 0f, rr = 0f, rw = 0f, ri = 0f, LR = b.R * (b.giant ? 1.4f : 1.05f);
        if(tau >= 0f && tau < TL) I = (b.giant ? 0.6f : 0.85f) * Mathf.Pow(1f - tau / TL, 1.5f);
        if(b.giant) { if(tau >= 0f && tau <= 0.55f) { rr = b.R * (0.3f + 2.3f * Ease(tau / 0.5f)); rw = 10f * cell; ri = 0.9f * (1f - tau / 0.55f); } }
        else if(tau >= 0f && tau < 0.25f) { rr = b.R * (0.3f + 0.9f * Ease(tau / 0.22f)); rw = 4f * cell; ri = 0.5f * (1f - tau / 0.25f); }
        bool lOn = I > 0.003f || ri > 0.003f;
        b.lightR.enabled = lOn;
        if(lOn) {
            float ext = Mathf.Max(LR, rr + rw) + cell;
            b.lightR.transform.position = new Vector3(b.at.x, b.at.y, 0f);
            b.lightR.transform.localScale = new Vector3(2f * ext, 2f * ext, 1f);
            b.lightR.GetPropertyBlock(mpb);
            PxMeteorFx.GroundProps(mpb, false);
            mpb.SetVector("_Light", new Vector4(b.at.x, b.at.y, LR, I > 0.003f ? I : 0f));
            mpb.SetVector("_Ring", new Vector4(rr, rw, ri > 0.003f ? ri : 0f, 0f));
            mpb.SetVector("_Star", Vector4.zero);
            mpb.SetVector("_Warm", new Vector4(0.95f, 0.5f, 0.16f, 0f));
            b.lightR.SetPropertyBlock(mpb);
        }
        if(!b.giant || tau < 0f) return;
        // ⑤ 땅 금 (0.12초에 뻗고 · 어두운 금 0.6초부터 1초 동안 · 빛나는 속 1.2초 · 세 단)
        if(tau < 1.6f && b.cracks != null) {
            float grow = Ease(tau / 0.12f);
            float darkA = Step3(1f - Mathf.Max(0f, tau - 0.6f) / 1f), gq = Step3(1f - tau / 1.2f);
            Color gc = tau < 0.4f ? G0 : (tau < 0.8f ? G1 : G2);
            foreach(var pts in b.cracks) {
                int n = Mathf.Max(1, (int)((pts.Count - 1) * grow));
                for(int j = 0; j < n && j + 1 < pts.Count; j++) {
                    Vector2 a = pts[j], bb = pts[j + 1];
                    int L = (int)((bb - a).magnitude / cell) + 1;
                    bool thick = j < pts.Count * 0.5f, glow = gq > 0f && j < pts.Count * 0.75f;
                    for(int q = 0; q < L; q++) {
                        var k = CellOf(a + (bb - a) * q / L);
                        float f1 = 1f - 0.65f * darkA, f2 = 1f - 0.5f * darkA;
                        crackDark.Add(org, cell, k.x, k.y, new Color(f1, f1, f1, 1f), Vector2.zero, NoGround);
                        if(thick) crackDark.Add(org, cell, k.x + 1, k.y, new Color(f2, f2, f2, 1f), Vector2.zero, NoGround);
                        if(glow) PutC(crackGlow, k.x, k.y, gc, gq);
                    }
                }
            }
        }
        // ④ 흙먼지 벽 (그 자리 땅 밝기 · 왼쪽 위 밝게 · 오른쪽 아래 그늘)
        if(tau < 0.95f && b.dust != null && Tuning.Get("ult_gravbomb_dust", 0f) > 0f) {   // 12-05 사용자 "사방으로 돌 튀기는 거 아직 안 없어졌어" → 흙먼지 벽도 기본 끔 (1 = 다시 켜요)
            foreach(var cl in b.dust) {
                float k = tau - cl.dl;
                if(k < 0f) continue;
                float rrr = b.R * (0.35f + 1.15f * cl.kd * Ease(k / 0.55f));
                float r = cl.sz * (0.6f + 0.6f * Ease(k / 0.5f));
                float al = 0.85f * Step3(1f - Mathf.Max(0f, k - 0.45f) / 0.45f);
                if(al <= 0f) continue;
                Vector2 cc = b.at + new Vector2(Mathf.Cos(cl.a), Mathf.Sin(cl.a) * 0.85f) * rrr;
                Vector2 P = (cc - org) / cell;
                int x0 = Mathf.FloorToInt(P.x - r - 1), x1 = Mathf.CeilToInt(P.x + r + 1), y0 = Mathf.FloorToInt(P.y - r - 1), y1 = Mathf.CeilToInt(P.y + r + 1);
                for(int iy = y0; iy <= y1; iy++)
                    for(int ix = x0; ix <= x1; ix++) {
                        float lx = ix + 0.5f - P.x, ly = -(iy + 0.5f - P.y);   // 미리보기 좌표 (y 아래)
                        if(lx * lx + ly * ly >= r * r) continue;
                        // 바탕 = 밝기 × (1.1, 1.0, 0.95) + (30, 24, 22) · 밝게 × 1.25 + 18 · 그늘 × 0.62
                        float s = 1f, addk = 0f;
                        if(lx + ly < -r * 0.35f) { s = 1.25f; addk = 18f; }
                        if(lx + ly > r * 0.55f) { s = 0.62f; addk = 0f; }
                        var add = new Color((30f * s + addk) / 255f, (24f * s + addk) / 255f, (22f * s + addk) / 255f, al);
                        dustM.Add(org, cell, ix, iy, add, b.at, new Vector4(1.1f * s, 1.0f * s, 0.95f * s, 1f));
                    }
            }
        }
    }

    // ---- 불 · 연기 지도 (PxGravSplat → PxGravFire) ----
    void DrawField(float now)
    {
        lv.Clear(); lu.Clear(); lu2.Clear();
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach(var b in booms) {
            float tau = now - b.t0;
            if(tau < 0f || tau >= 1f) continue;
            float Th = b.giant ? 0.42f : 0.3f, lk = b.giant ? 1.25f : 1.15f, Ts = b.giant ? 0.95f : 0.7f;
            foreach(var l in b.lobes) {
                float tt = tau - l.dl;
                if(tt < 0f || tt > Ts || lv.Count >= 4000 * 4) continue;
                float spread = Ease(tt / 0.12f);
                float k = l.dist * b.R * (0.45f + 0.85f * spread);
                Vector2 cc = b.at + new Vector2(Mathf.Cos(l.a) * k, Mathf.Sin(l.a) * k * 0.85f + l.rise * tt * cell);
                float r = l.r * b.R * lk * (0.5f + 0.55f * Ease(tt / 0.1f) + 0.3f * tt);
                float hot = 1f - 0.45f * l.dist / 0.42f, Tb = Th * (0.6f + 0.4f * hot);
                float heat = tt < Tb ? (0.75f + 0.5f * hot) * Mathf.Pow(1f - tt / Tb, 1.1f) : 0f;
                float sm = Mathf.Clamp01((tt - Tb * 0.5f) / 0.12f) * Mathf.Pow(Mathf.Max(0f, 1f - tt / Ts), 0.7f);
                if(heat <= 0f && sm <= 0f) continue;
                float e = 1.15f + 2f * cell / Mathf.Max(r, 1e-4f), h = r * e;
                lv.Add(new Vector3(cc.x - h, cc.y - h, 0f)); lu.Add(new Vector4(-e, -e, heat, sm));
                lv.Add(new Vector3(cc.x - h, cc.y + h, 0f)); lu.Add(new Vector4(-e, e, heat, sm));
                lv.Add(new Vector3(cc.x + h, cc.y + h, 0f)); lu.Add(new Vector4(e, e, heat, sm));
                lv.Add(new Vector3(cc.x + h, cc.y - h, 0f)); lu.Add(new Vector4(e, -e, heat, sm));
                var i2 = new Vector4(l.a, b.seed, 0f, 0f);
                lu2.Add(i2); lu2.Add(i2); lu2.Add(i2); lu2.Add(i2);
                x0 = Mathf.Min(x0, cc.x - h); y0 = Mathf.Min(y0, cc.y - h); x1 = Mathf.Max(x1, cc.x + h); y1 = Mathf.Max(y1, cc.y + h);
            }
        }
        if(lv.Count == 0) { fireR.enabled = false; return; }
        float mg = 4f * cell;   // 이웃 칸 (결 · 그늘) 여유
        x0 -= mg; y0 -= mg; x1 += mg; y1 += mg;
        var camC = GameManager.instance != null ? GameManager.instance.mainCamera : null;
        if(camC != null && camC.orthographic) {
            Vector3 cp = camC.transform.position;
            float hh = camC.orthographicSize, hw = hh * camC.aspect, m2 = 30f * u;
            x0 = Mathf.Max(x0, cp.x - hw - m2); x1 = Mathf.Min(x1, cp.x + hw + m2);
            y0 = Mathf.Max(y0, cp.y - hh - m2); y1 = Mathf.Min(y1, cp.y + hh + m2);
        }
        if(x1 <= x0 || y1 <= y0) { fireR.enabled = false; return; }
        x0 = org.x + Mathf.Floor((x0 - org.x) / cell) * cell;
        y0 = org.y + Mathf.Floor((y0 - org.y) / cell) * cell;
        int nw = Mathf.Clamp(Mathf.CeilToInt((x1 - x0) / cell), 1, 2048), nh = Mathf.Clamp(Mathf.CeilToInt((y1 - y0) / cell), 1, 2048);
        x1 = x0 + nw * cell; y1 = y0 + nh * cell;
        if(!EnsureField(nw, nh)) { fireR.enabled = false; return; }
        float rx1 = x0 + field.width * cell, ry1 = y0 + field.height * cell;
        lobeMesh.Clear();
        lobeMesh.SetVertices(lv);
        lobeMesh.SetUVs(0, lu);
        lobeMesh.SetUVs(1, lu2);
        lobeMesh.SetIndices(quadIdx, 0, lv.Count / 4 * 6, MeshTopology.Triangles, 0, false);
        lobeMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        var splat = PxGrav.Splat;
        splat.SetVector("_SplatRect", new Vector4(x0, y0, 1f / (rx1 - x0), 1f / (ry1 - y0)));
        var prev = RenderTexture.active;
        RenderTexture.active = field;
        GL.Clear(false, true, Color.clear);
        if(splat.SetPass(0)) Graphics.DrawMeshNow(lobeMesh, Matrix4x4.identity);
        RenderTexture.active = prev;
        fireR.enabled = true;
        fireR.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
        fireR.transform.localScale = new Vector3(x1 - x0, y1 - y0, 1f);
        fireR.GetPropertyBlock(mpb);
        mpb.SetTexture("_FieldTex", field);
        mpb.SetVector("_FieldRect", new Vector4(x0, y0, 1f / (rx1 - x0), 1f / (ry1 - y0)));
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, Tuning.Get("meteor_field_flip", 0f) > 0f ? 1f : 0f));
        mpb.SetVector("_T", new Vector4(now, 0f, 0f, 0f));
        fireR.SetPropertyBlock(mpb);
    }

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
            name = "GravField", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, autoGenerateMips = false,
        };
        if(field.Create()) return true;
        Destroy(field);
        field = null;
        return false;
    }

    // ---- 위 그림: 땅 조각 · 불똥 · 가운데 번쩍 ----
    void DrawBoomDots(Boom b, float now)
    {
        float tau = now - b.t0;
        if(tau < 0f) return;
        // ③ 땅 조각 (g = 700칸/초²) — 12-05 사용자 "마지막 폭발할 때 360도로 돌 튀기는 연출은 빼주라" → 기본 끔 (Tuning ult_gravbomb_chunks 1 = 다시 켜요)
        if(Tuning.Get("ult_gravbomb_chunks", 0f) > 0f)
        foreach(var ch in b.chunks) {
            float tl = 2f * ch.vz / 700f, tt = Mathf.Min(tau, tl);
            float z = Mathf.Max(0f, ch.vz * tt - 350f * tt * tt);
            Vector2 p = ch.p0 + ch.v * tt * (1f - 0.25f * tt / Mathf.Max(tl, 1e-3f));
            bool landed = tau >= tl;
            if(landed && tau - tl > 0.45f) continue;
            float a = landed ? Step3(1f - (tau - tl) / 0.45f) : 1f;
            int n = ch.sz;
            var k = CellOf(p);
            if(!landed) for(int i = 0; i < n; i++) PutC(chunkM, k.x + i + 1, k.y - (n - 1) - 2, Color.black, 0.35f * a);
            int ky = k.y + Mathf.FloorToInt(z);
            for(int j = 0; j < n; j++)
                for(int i = 0; i < n; i++) {
                    // 바닥 색 × 1.15 + 12 · 위 줄 × 1.5 + 30 · 아래 줄 × 0.55 · 처음 0.2초 테 = × 0.4 + 주황 × 0.6
                    float m = j == 0 ? 1.5f : (j == n - 1 ? 0.55f : 1.15f), add = j == 0 ? 30f : (j == n - 1 ? 0f : 12f);
                    var addC = new Color(add / 255f, add / 255f, add / 255f, a);
                    if(tau < 0.2f && (i == 0 || i == n - 1 || j == 0 || j == n - 1)) { m *= 0.4f; addC = new Color(add * 0.4f / 255f + Hot.r * 0.6f, add * 0.4f / 255f + Hot.g * 0.6f, add * 0.4f / 255f + Hot.b * 0.6f, a); }
                    chunkM.Add(org, cell, k.x + i, ky - j, addC, ch.p0, new Vector4(m, m, m, 0f));
                }
        }
        // 가운데 번쩍 (0.05초 · 0.18R 옅은 노랑 0.9 · 0.1R 흰)
        if(tau < 0.05f) Disc(sparkM, b.at, b.R * 0.18f * (1f - tau / 0.1f) / cell, b.R * 0.1f * (1f - tau / 0.1f) / cell, F1, F0, 0.9f, 1f);
        // 튀는 불똥 (포물선 · 흰 → 옅은 노랑 → 주황 → 빨강)
        foreach(var s in b.sparks) {
            if(tau >= s.life) continue;
            float k = tau / s.life;
            float dist = s.v * (1f - Mathf.Exp(-3f * tau)) / 3f + b.R * 0.12f;
            float z = Mathf.Max(0f, s.vz * tau - 350f * tau * tau);
            Vector2 p = b.at + new Vector2(Mathf.Cos(s.a) * dist, Mathf.Sin(s.a) * dist * 0.85f + z * cell);
            Color col = k < 0.25f ? F0 : (k < 0.5f ? F1 : (k < 0.75f ? F2 : F4));
            var kc = CellOf(p);
            PutC(sparkM, kc.x, kc.y, col, 1f);
            if(s.big && k < 0.5f) { PutC(sparkM, kc.x + 1, kc.y, col, 1f); PutC(sparkM, kc.x, kc.y - 1, col, 1f); PutC(sparkM, kc.x + 1, kc.y - 1, col, 1f); }
        }
    }
}
