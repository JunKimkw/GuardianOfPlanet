using System.Collections.Generic;
using UnityEngine;

// 종결 4 「역병의 비」 픽셀판 그림 (2026-12-05 사용자 "종결 4 「역병의 비」 픽셀판 하자")
//  1차 (previews/unused/고르기_역병의비.html) → "둘다 마음에 안들어 독 터지는 효과가 너무 디테일이 없어"
//  → 터짐 2차 previews/used/고르기_역병의비_터짐.html "B좋다" (독가스 폭발) → 하늘 previews/used/고르기_역병의비_하늘.html "A로하자" (구름 그림자)
//  식: tools/art/plague_rain_gif.py (A: 흐림 · 구름 그림자 · 빗줄기 · 물보라 · 젖은 땅) · tools/art/plague_burst_gif.py (GasB: 독가스 폭발)
//  한 칸 = 게임 2단위 (미리보기 1px) · 움직임 · 피해는 Ultimates.cs PlagueRainPx (예전 PlagueRain 과 같아요) · 여기는 그리기만
//  셰이더: PxPlagueSky (흐림 + 구름 그림자, 곱하기) · PxPlagueGround (빗방울 젖은 자국 · 독가스 땅 자국) · PxPlagueGas (독가스 폭발)
//  빗줄기 · 물보라 = 코드로 찍은 칸 그림 한 장 (아틀라스) 을 메시 하나로 그려요 (PxPlagueRain)
public static class PxPlague
{
    static Material skyMat, groundMat, gasMat, rainMat;
    static Texture2D atlas;
    static bool warned;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { skyMat = groundMat = gasMat = rainMat = null; atlas = null; warned = false; }

    public static Material SkyMat => skyMat;
    public static Material GroundMat => groundMat;
    public static Material GasMat => gasMat;

    // 미리보기 색 (G = 독 초록 다섯 단)
    public static readonly Color G3 = new Color32(118, 206, 78, 255), G4 = new Color32(186, 244, 128, 255), G5 = new Color32(232, 255, 196, 255);

    static Material Load(ref Material m, string name)
    {
        if(m != null) return m;
        var sh = Resources.Load<Shader>("Shaders/" + name);
        if(sh != null && sh.isSupported) m = new Material(sh);
        return m;
    }

    // 픽셀판을 쓸 수 있는지 (전투 픽셀 켬 · Tuning ult_plague_px 1 · 셰이더 셋 · 빗줄기 그림)
    public static bool Ready()
    {
        if(!CombatPx.On || Tuning.Get("ult_plague_px", 1f) <= 0f) return false;
        bool ok = (Load(ref skyMat, "PxPlagueSky") != null) & (Load(ref groundMat, "PxPlagueGround") != null)
                  & (Load(ref gasMat, "PxPlagueGas") != null) & (Rain != null);
        if(!ok && !warned) {
            warned = true;
            Debug.LogWarning("[전투 픽셀] 역병의 비 픽셀판 셰이더를 못 써요 (Resources/Shaders/PxPlague*) — 예전 그림으로 보여요");
        }
        return ok;
    }

    // 독가스 폭발(PxPlagueGas)만 쓸 수 있는지 (독의 그물 픽셀판도 써요 · 역병의 비 Tuning 과 상관없이)
    public static bool GasReady() => (Load(ref groundMat, "PxPlagueGround") != null) & (Load(ref gasMat, "PxPlagueGas") != null);

    // ---- 빗줄기 · 물보라 그림 (아틀라스 256 × 64, 한 텍셀 = 한 칸) ----
    //  빗방울 (0, 0) 6 × 20 · 옅은 빗줄기 (8, 0) 4 × 12 · 물보라 (16 + 장 × 32, 가지 × 20) 32 × 20 × 6장 (0.04초씩) × 3가지
    public const int TexW = 256, TexH = 64;
    public const int DropW = 6, DropL = 20, MistW = 4, MistL = 12, SplW = 32, SplH = 20, SplFrames = 6, SplVars = 3;

    public static Material Rain {
        get {
            if(rainMat != null) return rainMat;
            var sh = Shader.Find("Sprites/Default");
            if(sh == null) return null;
            atlas = BuildAtlas();
            rainMat = new Material(sh) { mainTexture = atlas };
            return rainMat;
        }
    }

    static Texture2D BuildAtlas()
    {
        var px = new Color[TexW * TexH];   // 모두 투명
        // 위에 얹기 (미리보기 over 와 같아요 · 곧은 알파)
        void Over(int x, int y, Color c, float a)
        {
            if(x < 0 || y < 0 || x >= TexW || y >= TexH || a <= 0f) return;
            Color d = px[y * TexW + x];
            float oa = a + d.a * (1f - a);
            Color o = (c * a + d * (d.a * (1f - a))) / Mathf.Max(oa, 1e-5f);
            o.a = oa;
            px[y * TexW + x] = o;
        }
        // 빗줄기 (미리보기 streak): 줄 i (머리 0) → 텍셀 (floor(0.25 i), i) 꼬리는 오른쪽 위로
        //  머리 2칸 흰 연두 · 40% 까지 연두 0.95 · 꼬리 초록 0.75 → 0.2 · 빗방울은 머리 3칸 옆에 연두 0.8 (2칸 폭)
        void Streak(int ox, int L, bool wide)
        {
            for(int i = 0; i < L; i++) {
                int x = ox + Mathf.FloorToInt(0.25f * i);
                if(i < 2) Over(x, i, G5, 1f);
                else if(i < L * 0.4f) Over(x, i, G4, 0.95f);
                else Over(x, i, G3, 0.55f * (1f - (i - L * 0.4f) / (L * 0.6f)) + 0.2f);
                if(wide && i < 3) Over(x + 1, i, G4, 0.8f);
            }
        }
        Streak(0, DropL, true);
        Streak(8, MistL, false);
        // 물보라 (미리보기 splash): 가운데 = 칸 꼭짓점 (16, 12) (y 아래 좌표)
        //  0.05초 전 2 × 2 흰 연두 · 납작한 고리 rx = 1.5 + 5 ease(u/0.22) · ry = rx/2 (연두 → 0.45 부터 초록, 0.9 → 옅어짐) · 방울 2~3개가 튀었다 떨어짐 (0.2초)
        var rnd = new System.Random(5);
        for(int v = 0; v < SplVars; v++) {
            int nd = v == 1 ? 3 : 2;
            var dv = new Vector2[nd];
            for(int j = 0; j < nd; j++) dv[j] = new Vector2(-60f + 120f * (float)rnd.NextDouble(), -90f + 35f * (float)rnd.NextDouble());
            for(int f = 0; f < SplFrames; f++) {
                float u = f * 0.04f;
                int ox = 16 + f * SplW, oy = v * SplH;
                void P(int lx, int ly, Color c, float a) { if(lx >= 0 && lx < SplW && ly >= 0 && ly < SplH) Over(ox + lx, oy + SplH - 1 - ly, c, a); }
                const float cx = 16f, cy = 12f;
                if(u < 0.05f) { P(16, 12, G5, 1f); P(17, 12, G5, 1f); P(16, 13, G5, 1f); P(17, 13, G5, 1f); }
                float k = u / 0.22f;
                if(k < 1f) {
                    float e = 1f - (1f - k) * (1f - k);
                    float rx = 1.5f + 5f * e, ry = rx * 0.5f;
                    float tol = 0.9f / ry * 0.9f + 0.12f;
                    Color rc = k < 0.45f ? G4 : G3;
                    for(int ly = 0; ly < SplH; ly++)
                        for(int lx = 0; lx < SplW; lx++) {
                            float dx = (lx + 0.5f - cx) / rx, dy = (ly + 0.5f - cy) / ry;
                            if(Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 1f) < tol) P(lx, ly, rc, 0.9f * (1f - 0.6f * k));
                        }
                }
                if(u < 0.2f)
                    foreach(var d in dv)
                        P(Mathf.FloorToInt(cx + d.x * u), Mathf.FloorToInt(cy + d.y * u + 350f * u * u - 1f), u < 0.1f ? G5 : G4, 0.95f);
            }
        }
        var tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "PxPlagueRain" };
        tex.SetPixels(px);
        tex.Apply(false, true);
        return tex;
    }
}

// 빗줄기 · 물보라 · 젖은 땅 자국 (메시 하나 + 땅 자국 칸 여러 장)
//  빗줄기는 부르는 쪽이 매 프레임 SetStreaks (머리 자리 · z 1 = 옅은 빗줄기) · 물보라 · 자국은 AddSplash 하면 스스로 시간이 흘러요
//  Finish 뒤엔 남은 물보라 · 자국이 다 사라지면 스스로 지워져요
public class PxPlagueRain : MonoBehaviour
{
    struct Spl { public Vector2 p; public float t0, seed; public int v; }
    readonly List<Spl> spl = new List<Spl>();
    readonly List<Vector3> heads = new List<Vector3>();
    readonly List<Vector3> vs = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<Color> cols = new List<Color>();
    readonly List<int> tris = new List<int>();
    readonly List<SpriteRenderer> stains = new List<SpriteRenderer>();
    readonly List<MaterialPropertyBlock> stainMpb = new List<MaterialPropertyBlock>();
    Mesh mesh;
    float clock;
    bool finishing;
    Vector2 org;
    float cell;

    public static PxPlagueRain Make()
    {
        var go = new GameObject("ultPlagueRain");
        var r = go.AddComponent<PxPlagueRain>();
        r.mesh = new Mesh { name = "PlagueRain" };
        r.mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = r.mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = PxPlague.Rain;
        mr.sortingLayerName = RemasterFx.FxLayer;
        mr.sortingOrder = 530;
        return r;
    }

    float lastSet;
    public void SetStreaks(List<Vector3> h) { heads.Clear(); lastSet = clock; if(!finishing) heads.AddRange(h); }
    public void AddSplash(Vector2 p) { spl.Add(new Spl { p = p, t0 = clock, seed = Random.Range(0f, 50f), v = Random.Range(0, PxPlague.SplVars) }); }
    public void Finish() { finishing = true; heads.Clear(); }

    // 젖은 땅 자국 세기: e^(−나이 / 1.1) 를 세 단으로 (처음 2/3 → 0.45초 1/3 → 1.2초 사라짐)
    static float StainQ(float age) => Mathf.Floor(Mathf.Min(Mathf.Exp(-age / 1.1f), 0.999f) * 3f) / 3f;

    void LateUpdate()
    {
        clock += Time.deltaTime;
        if(!finishing && clock - lastSet > 0.5f) Finish();   // 부르는 쪽이 멈췄으면 (장면 바뀜 등) 빗줄기가 굳지 않게
        PxMeteorFx.Grid(out org, out float u);
        cell = 2f * u;
        vs.Clear(); uvs.Clear(); cols.Clear(); tris.Clear();
        int used = 0;
        for(int i = spl.Count - 1; i >= 0; i--) if(StainQ(clock - spl[i].t0) <= 0f) spl.RemoveAt(i);
        // 땅 자국 (Mine 레이어) → 물보라 → 옅은 빗줄기 → 빗방울 (미리보기 그리는 순서)
        foreach(var s in spl) {
            float age = clock - s.t0;
            if(PxPlague.GroundMat != null) used = Stain(used, s.p, StainQ(age), s.seed);
            int f = Mathf.FloorToInt(age / 0.04f);
            if(f < PxPlague.SplFrames) {
                // 떨어진 자리 = 가까운 칸 꼭짓점 (그림의 (16, 12))
                Vector2 P = org + new Vector2(Mathf.Round((s.p.x - org.x) / cell), Mathf.Round((s.p.y - org.y) / cell)) * cell;
                Quad(P + new Vector2(-16f, -8f) * cell, PxPlague.SplW, PxPlague.SplH, 16 + f * PxPlague.SplW, s.v * PxPlague.SplH, PxPlague.SplW, PxPlague.SplH, Color.white);
            }
        }
        for(int pass = 1; pass >= 0; pass--)
            foreach(var h in heads) {
                bool mist = h.z > 0.5f;
                if(mist != (pass == 1)) continue;
                Vector2 c = org + new Vector2(Mathf.Floor((h.x - org.x) / cell), Mathf.Floor((h.y - org.y) / cell)) * cell;
                if(mist) Quad(c, PxPlague.MistW, PxPlague.MistL, 8, 0, PxPlague.MistW, PxPlague.MistL, new Color(1f, 1f, 1f, 0.38f));
                else Quad(c, PxPlague.DropW, PxPlague.DropL, 0, 0, PxPlague.DropW, PxPlague.DropL, Color.white);
            }
        for(int i = used; i < stains.Count; i++) stains[i].enabled = false;
        mesh.Clear();
        mesh.SetVertices(vs);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        if(finishing && spl.Count == 0) Destroy(gameObject);
    }

    void Quad(Vector2 min, int wc, int hc, int tx, int ty, int tw, int th, Color c)
    {
        int b = vs.Count;
        float x1 = min.x + wc * cell, y1 = min.y + hc * cell;
        vs.Add(new Vector3(min.x, min.y, 0f)); vs.Add(new Vector3(min.x, y1, 0f)); vs.Add(new Vector3(x1, y1, 0f)); vs.Add(new Vector3(x1, min.y, 0f));
        float U0 = (float)tx / PxPlague.TexW, V0 = (float)ty / PxPlague.TexH, U1 = (float)(tx + tw) / PxPlague.TexW, V1 = (float)(ty + th) / PxPlague.TexH;
        uvs.Add(new Vector2(U0, V0)); uvs.Add(new Vector2(U0, V1)); uvs.Add(new Vector2(U1, V1)); uvs.Add(new Vector2(U1, V0));
        cols.Add(c); cols.Add(c); cols.Add(c); cols.Add(c);
        tris.Add(b); tris.Add(b + 1); tris.Add(b + 2); tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
    }

    int Stain(int used, Vector2 at, float q, float seed)
    {
        if(q <= 0f) return used;
        if(used >= stains.Count) {
            stains.Add(PxOrbital.Quad(transform, "Stain", "Mine", 1, PxPlague.GroundMat));
            stainMpb.Add(new MaterialPropertyBlock());
        }
        var r = stains[used];
        var m = stainMpb[used];
        r.transform.position = new Vector3(at.x, at.y, 0f);
        r.transform.localScale = new Vector3(12f * cell, 12f * cell, 1f);
        r.GetPropertyBlock(m);
        if(!PxMeteorFx.GroundProps(m, true)) { r.enabled = false; return used + 1; }
        m.SetVector("_C", new Vector4(at.x, at.y, 0f, seed));
        m.SetVector("_P", new Vector4(q, 0f, 0f, 0f));
        r.SetPropertyBlock(m);
        r.enabled = true;
        return used + 1;
    }

    void OnDestroy() { if(mesh != null) Destroy(mesh); }
}

// 독가스 폭발 하나 (역병 개화 · 독 걸린 채 죽은 적) — 피해는 부르는 쪽 · 1.12초 뒤 스스로 사라져요
//  미리보기 plague_burst_gif.py GasB: 독 방울 (0.07초) → 톡 (속도선) · 덩이 10개 구름이 굴러 퍼지고 (0.16초) → 0.3초부터 구멍이 번지며 흩어짐 (0.7초)
//  포자 12 (꼬리 · 돌며 퍼짐) · 땅 독 자국 (들쭉날쭉 · 세 단, 0.75초부터 0.3초 동안 사라짐)
public class PxPlagueGas : MonoBehaviour
{
    SpriteRenderer gas, gnd;
    MaterialPropertyBlock mG, mS;
    Vector3 at;
    float R, seed, u;
    readonly Vector4[] lob = new Vector4[10];
    readonly Vector4[] sp = new Vector4[12];
    readonly float[] spA = new float[12];
    readonly float[] la = new float[10], lr0 = new float[10], lsz = new float[10], ldl = new float[10];
    readonly float[] sa = new float[12], sd = new float[12], sdl = new float[12];

    // rWorld = 반경 (월드) · 미리보기 R
    public static void Spawn(Vector3 p, float rWorld)
    {
        var go = new GameObject("PxPlagueGas");
        go.transform.position = new Vector3(p.x, p.y, 0f);
        go.AddComponent<PxPlagueGas>().Init(rWorld * Tuning.Get("ult_plague_px_gas_size", 1f));
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }
    static float Ease3(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

    void Init(float rWorld)
    {
        at = transform.position;
        PxMeteorFx.Grid(out _, out float u0);
        R = rWorld / (2f * u0);
        seed = Random.Range(0f, 40f);
        for(int k = 0; k < 9; k++) {
            la[k] = k * 2f * Mathf.PI / 9f + Random.Range(-0.2f, 0.2f);
            lr0[k] = Random.Range(0.26f, 0.44f);
            lsz[k] = Random.Range(0.27f, 0.36f);
            ldl[k] = Random.Range(0f, 0.1f);
        }
        la[9] = 0f; lr0[9] = 0f; lsz[9] = 0.42f; ldl[9] = 0f;
        for(int j = 0; j < 12; j++) { sa[j] = Random.Range(0f, 2f * Mathf.PI); sd[j] = Random.Range(0.9f, 1.5f); sdl[j] = Random.Range(0f, 0.08f); }
        gas = PxOrbital.Quad(transform, "Gas", RemasterFx.FxLayer, 541, PxPlague.GasMat);
        gnd = PxOrbital.Quad(transform, "GasStain", "Mine", 1, PxPlague.GroundMat);
        mG = new MaterialPropertyBlock();
        mS = new MaterialPropertyBlock();
        Draw();
    }

    void Update()
    {
        u += Time.deltaTime;
        if(u >= 1.12f) { Destroy(gameObject); return; }
        Draw();
    }

    void Draw()
    {
        PxMeteorFx.Grid(out var org, out float u0);
        float un = 2f * u0;
        float k = u - 0.07f;
        // 구름 덩이 (미리보기 좌표: 칸 · y 아래)
        for(int j = 0; j < 10; j++) {
            float grow = Ease3((k - ldl[j] * 0.5f) / 0.16f);
            float roll = R * (lr0[j] + 0.2f * Ease(k / 0.5f));
            float rise = 8f * Ease(k / 0.6f);
            lob[j] = new Vector4(Mathf.Cos(la[j]) * roll * grow, Mathf.Sin(la[j]) * roll * grow * 0.85f - rise, R * lsz[j] * (0.4f + 0.6f * grow + 0.15f * Ease(k / 0.6f)), 0f);
        }
        // 포자 (월드 칸 번호)
        for(int j = 0; j < 12; j++) {
            float kk = (k - 0.05f - sdl[j]) / 0.6f;
            if(kk < 0f || kk >= 1f) { spA[j] = 0f; continue; }
            float rr = R * (0.4f + sd[j] * Ease(kk)), aa = sa[j] + 0.9f * kk;
            Vector2 head = (Vector2)at + new Vector2(Mathf.Cos(aa) * rr, -(Mathf.Sin(aa) * rr * 0.85f - 6f * kk)) * un;
            Vector2 tail = (Vector2)at + new Vector2(Mathf.Cos(aa - 0.12f) * (rr - 3f), -(Mathf.Sin(aa - 0.12f) * (rr - 3f) * 0.85f - 6f * kk)) * un;
            sp[j] = new Vector4(Mathf.Floor((head.x - org.x) / un), Mathf.Floor((head.y - org.y) / un), Mathf.Floor((tail.x - org.x) / un), Mathf.Floor((tail.y - org.y) / un));
            spA[j] = kk < 0.65f ? 1f : 0.5f;
        }
        float a = k < 0.4f ? 0.82f : (k < 0.55f ? 0.55f : 0.28f);
        float er = Mathf.Clamp01((k - 0.3f) / 0.38f);
        float ext = (1.95f * R + 10f) * un;
        gas.transform.position = at;
        gas.transform.localScale = new Vector3(2f * ext, 2f * ext, 1f);
        gas.enabled = true;
        gas.GetPropertyBlock(mG);
        mG.SetVector("_Grid", new Vector4(org.x, org.y, u0, 0f));
        mG.SetVector("_C", new Vector4(at.x, at.y, R, seed));
        mG.SetVector("_P", new Vector4(u, a, er, 0f));
        mG.SetVectorArray("_L", lob);
        mG.SetVectorArray("_Sp", sp);
        mG.SetFloatArray("_SpA", spA);
        gas.SetPropertyBlock(mG);
        // 땅 독 자국 (Mine 레이어 · 바닥이 없으면 안 그려요)
        if(k > 0f && k < 1.05f && PxPlague.GroundMat != null) {
            float r0 = R * 0.85f;
            float s = 2f * (r0 * 1.4f + 3f) * un;
            gnd.transform.position = at;
            gnd.transform.localScale = new Vector3(s, s, 1f);
            gnd.GetPropertyBlock(mS);
            bool has = PxMeteorFx.GroundProps(mS, true);
            mS.SetVector("_C", new Vector4(at.x, at.y, 1f, seed));
            mS.SetVector("_P", new Vector4(Ease(k / 0.15f), 1f - Mathf.Clamp01((k - 0.75f) / 0.3f), r0, 0f));
            gnd.SetPropertyBlock(mS);
            gnd.enabled = has;
        } else gnd.enabled = false;
    }
}
