using System.Collections.Generic;
using UnityEngine;

// 합체 레일건 픽셀판 (2026-12-05 사용자 "합체 레일건 그림(빔 · 상시 번개)을 픽셀판으로 바꾸자"
//  → "B의 번개 C의 땅지지기랑 A의 띠빔 다 합쳐줘" → "번개는 좀 더 굵은 디자인이면 좋겠어" → "3번으로 해줘")
//  미리보기 previews/used/railgun_ABC3_번개빛기둥.gif — 식은 tools/art/railgun_gif.py (ABC3) 와 같아요 (숫자는 모두 단위 · 1단위 = 바닥 칸의 반)
//  ① 빔 (셰이더 PxRailBeam · 탄 레이어 41): A 띠 빔 — 파랑 반투명 · 파랑 · 밝은 하늘 · 하늘 · 흰 심 띠가 바깥부터 한 겹씩 꺼지며 가늘어져요 (0.34초 · 초전자포 0.42초 금색)
//     총구에서 퍼져요 (반폭 35% → 반폭 × 2.2 거리에서 다 열림) · 자기 고리 5개가 총구에서 빔을 따라 날아가요 · 총구 번쩍 0.14초 · 맞은 적마다 작은 별 0.22초
//  ② 땅 (셰이더 PxRailGround · Mine 레이어 1, 운석 바닥 0 과 땅 번쩍 2 사이): C 땅 지지기 — 빔 둘레 땅이 빔 색으로 달아올랐다가 (땅 무늬 그대로)
//     들쭉날쭉한 그을린 자국 + 불씨가 1.1초 동안 식어요. 바닥 그림(RemasterUI.GroundNow)이 없으면 건너뛰어요
//  ③ 번개 (셰이더 PxRailBolt · 탄 레이어 42): ③ 빛 기둥 — 2단위 칸 (바닥 칸과 같은 칸). 하늘 몸통 안에서 흰 지그재그 심이 따로 꿈틀 · 가지 2 · 0.3초 동안 세 단계로 식어요 · 맞은 자리 고리
//     번개 모양은 쏠 때 한 번 칸 그림(R8)으로 찍어요: 길(1칸)에서 거리 d 로 띠 번호 (d ≤ 4 · 3 · 2 · 1) · 가지 (d ≤ 1.5 · 0.5) · 지그재그 심
//  종결 「천공」 픽셀판 (12-05 사용자 "얘도 그리고 종결증강 보여줘 이제" → "다 좋은데 마지막 360도 쏘는게 좀 마음에 안들어" → "C로해줘")
//   미리보기 previews/used/piercing_ult_px.gif (전체 1안) + previews/used/piercing_fin_C_뇌전방사.gif (마지막 한 방 C) — 식은 tools/art/piercing_ult_gif.py
//   연사 = 위 ① ② (별 1.8배) · 충전 = PxRailCharge (띠 구슬 · 조이는 고리 · 빨려 드는 번개 · 둘레 땅 달아오름)
//   마지막 = 빛 기둥 번개 16줄 (거칠기 0.1 · 0.4초) + 땅 줄 16 (반폭 12) + 가운데 터짐 (PxRailSpot Burst) · 여파 = 전기 팍 (Pop) · 처형 = X 칼날 (Slash)
//  Tuning rail_px 1 = 이 그림 · 0 = 예전 (매끈한 선 · RemasterFx). fx_px 0 이어도 예전이에요
public static class PxRailgun
{
    public static bool On => CombatPx.On && Tuning.Get("rail_px", 1f) > 0f && Ready;

    static Material beamMat, groundMat, boltMat, spotMat;
    static bool tried;
    static Transform root;
    static readonly List<PxRailShot> shots = new List<PxRailShot>();
    static readonly List<PxRailBoltFx> bolts = new List<PxRailBoltFx>();
    static readonly List<PxRailSpot> spots = new List<PxRailSpot>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { tried = false; beamMat = groundMat = boltMat = spotMat = null; root = null; shots.Clear(); bolts.Clear(); spots.Clear(); }

    static bool Ready {
        get {
            if(!tried) {
                tried = true;
                beamMat = Load("PxRailBeam");
                groundMat = Load("PxRailGround");
                boltMat = Load("PxRailBolt");
                spotMat = Load("PxRailSpot");
                if(beamMat == null || boltMat == null) Debug.LogWarning("[전투 픽셀] 레일건 셰이더를 못 써요 (Resources/Shaders/PxRailBeam · PxRailBolt) — 예전 그림으로 보여요");
            }
            return beamMat != null && boltMat != null;
        }
    }

    static Material Load(string n)
    {
        var sh = Resources.Load<Shader>("Shaders/" + n);
        return sh != null && sh.isSupported ? new Material(sh) : null;
    }

    static Transform Root {
        get {
            if(root == null) root = new GameObject("PxRailgun").transform;
            return root;
        }
    }

    // 1단위 (월드)
    internal static float Unit { get { PxMeteorFx.Grid(out _, out float u); return u; } }

    static T Take<T>(List<T> pool, int max, string name, System.Action<T> build) where T : MonoBehaviour
    {
        pool.RemoveAll(x => x == null);
        foreach(var x in pool) if(!x.gameObject.activeSelf) return x;
        if(pool.Count >= max) return null;   // 게임 속도 20배 등으로 너무 많으면 그림만 건너뛰어요 (피해는 그대로)
        var t = new GameObject(name).AddComponent<T>();
        t.transform.SetParent(Root, false);
        build(t);
        pool.Add(t);
        return t;
    }

    static PxRailShot TakeShot() => Take(shots, 40, "RailShot", s => s.Build(beamMat, groundMat));
    static PxRailSpot TakeSpot() => spotMat == null ? null : Take(spots, 200, "RailSpot", s => s.Build(spotMat));

    // 빔 한 발: from = 총구 · dir = 방향 · width = 판정 폭 (월드) · len = 길이 (월드) · mega = 초전자포 (금색) · hits = 맞은 적 자리 (작은 별, 16개까지)
    //  starBig = 별 크기 배율 (0 = 보통 1.6 · 초전자포 2.2)
    public static void Beam(Vector3 from, Vector3 dir, float width, float len, bool mega, List<Vector3> hits, float starBig = 0f)
    {
        if(!Ready) return;
        TakeShot()?.Fire(from, dir, width * 0.5f / Unit, len, mega, hits, true, 0f, mega ? 7f : 0f, mega ? 50f : 0f, starBig);
    }

    // 땅 줄만 (천공 마지막 뇌전 방사): hwUnits = 반폭 (단위) · dur = 달아오르는 시간 · seed = 들쭉날쭉 · 불씨 씨앗
    public static void GroundRay(Vector3 from, Vector3 dir, float hwUnits, float len, float dur, float seed)
    {
        if(!Ready) return;
        TakeShot()?.Fire(from, dir, hwUnits, len, false, null, false, dur, seed, seed * 10f, 0f);
    }

    // 번개 한 줄기: from → to · life = 초 · rough = 꺾임 (길이 비율) · depth = 나누기 횟수 · ring = 맞은 자리 고리
    public static void Bolt(Vector3 from, Vector3 to, float life = PxRailBoltFx.Life, float rough = 0.26f, int depth = 4, bool ring = true)
    {
        if(!Ready) return;
        Take(bolts, 60, "RailBolt", b => b.Build(boltMat))?.Fire(from, to, life, rough, depth, ring);
    }

    // 천공 조각 (PxRailSpot)
    public static void Pop(Vector3 p) { if(Ready) TakeSpot()?.Fire(PxRailSpot.Kind.Pop, p, 0f); }                 // 여파 전기 팍
    public static void Star(Vector3 p, float big) { if(Ready) TakeSpot()?.Fire(PxRailSpot.Kind.Star, p, big); }   // 맞은 자리 별
    public static void Slash(Vector3 p) { if(Ready) TakeSpot()?.Fire(PxRailSpot.Kind.Slash, p, 0f); }             // 처형 X 칼날
    public static void Burst(Vector3 c) { if(Ready) TakeSpot()?.Fire(PxRailSpot.Kind.Burst, c, 0f); }             // 마지막 한 방 가운데 터짐 + 고리

    // 충전 (at = 우주선 자리, 매 프레임 따라가요 · dur = 충전 시간)
    public static void Charge(System.Func<Vector3> at, float dur)
    {
        if(!Ready || spotMat == null) return;
        var c = new GameObject("RailCharge").AddComponent<PxRailCharge>();
        c.transform.SetParent(Root, false);
        c.Init(spotMat, groundMat, at, dur);
    }

    internal static SpriteRenderer Quad(Transform parent, string name, string layer, int order, Material m)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = PxMeteorFx.White;   // 한 변 1월드 흰 네모 (가운데 기준)
        r.sortingLayerName = layer;
        r.sortingOrder = order;
        r.sharedMaterial = m;
        return r;
    }

    // 1단위 칸 가운데로 (별 · 고리 가운데가 칸에 맞아야 팔이 1칸 굵기로 고르게 보여요)
    internal static Vector2 Snap(Vector2 p, Vector2 org, float u) =>
        new Vector2((Mathf.Floor((p.x - org.x) / u) + 0.5f) * u + org.x, (Mathf.Floor((p.y - org.y) / u) + 0.5f) * u + org.y);

    internal static readonly Color CY0 = new Color(150f / 255f, 240f / 255f, 1f), CY1 = new Color(70f / 255f, 200f / 255f, 1f),
        CY2 = new Color(40f / 255f, 120f / 255f, 230f / 255f), CY3 = new Color(30f / 255f, 70f / 255f, 170f / 255f), HOT = new Color(1f, 246f / 255f, 220f / 255f);
}

// 빔 한 발 (① 빔 + ② 땅). 쏜 자리에 그대로 남아요 (예전 선과 같아요). 땅만 쓸 수도 있어요 (천공 마지막)
public class PxRailShot : MonoBehaviour
{
    SpriteRenderer beamR, groundR;
    MaterialPropertyBlock mpbB, mpbG;
    readonly Vector4[] hitArr = new Vector4[16];
    Vector2 from, dir;
    float hwU, t0, groundDur, seedJag, seedEmber, starBig;
    bool mega, drawBeam;
    int hitN;

    const float GroundEnd = 1.1f;   // 그을음이 다 식는 때 (초)

    public void Build(Material beam, Material ground)
    {
        beamR = PxRailgun.Quad(transform, "Beam", RemasterFx.FxLayer, 41, beam);
        if(ground != null) groundR = PxRailgun.Quad(transform, "Ground", "Mine", 1, ground);
        mpbB = new MaterialPropertyBlock();
        mpbG = new MaterialPropertyBlock();
    }

    public void Fire(Vector3 f, Vector3 d, float hwUnits, float len, bool big, List<Vector3> hits, bool beam, float gDur, float sJag, float sEmber, float sBig)
    {
        PxMeteorFx.Grid(out var org, out float u);
        from = f;
        dir = ((Vector2)d).sqrMagnitude > 1e-8f ? ((Vector2)d).normalized : Vector2.up;
        mega = big;
        drawBeam = beam;
        groundDur = gDur; seedJag = sJag; seedEmber = sEmber; starBig = sBig;
        t0 = Time.time;
        hwU = hwUnits;
        hitN = 0;
        if(hits != null) foreach(var h in hits) { if(hitN >= 16) break; var g = PxRailgun.Snap(h, org, u); hitArr[hitN++] = new Vector4(g.x, g.y, 0f, 0f); }
        for(int i = hitN; i < 16; i++) hitArr[i] = Vector4.zero;
        gameObject.SetActive(true);

        // 그림 네모: 빔 방향이 네모의 위 (y) · 빔 = 총구 뒤 100단위(총구 번쩍)부터 끝까지 · 옆은 고리 · 별까지
        float rot = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        float back = 100f * u;
        float halfB = (Mathf.Max(hwU * 1.9f, hwU + 45f, 55f) + 2f) * u;
        Place(beamR.transform, from + dir * ((len - back) * 0.5f), rot, 2f * halfB, len + back);
        if(groundR != null) Place(groundR.transform, from + dir * (len * 0.5f), rot, 2f * (hwU * 1.6f + 3f) * u, len);
        LateUpdate();
    }

    static void Place(Transform t, Vector2 c, float rot, float w, float h)
    {
        t.position = new Vector3(c.x, c.y, 0f);
        t.rotation = Quaternion.Euler(0f, 0f, rot);
        t.localScale = new Vector3(w, h, 1f);
    }

    void LateUpdate()
    {
        float tau = Time.time - t0;
        float beamEnd = drawBeam ? Mathf.Max(mega ? 0.42f : 0.34f, 0.35f) : 0f;   // 띠 · 고리 (0.022 × 4 + 0.26)
        if(tau >= beamEnd && tau >= GroundEnd) { gameObject.SetActive(false); return; }
        PxMeteorFx.Grid(out var org, out float u);
        var grid = new Vector4(org.x, org.y, u, 0f);
        var beam = new Vector4(from.x, from.y, dir.x, dir.y);
        var p = new Vector4(tau, hwU, mega ? 1f : 0f, 0f);

        beamR.enabled = tau < beamEnd;
        if(beamR.enabled) {
            mpbB.SetVector("_Grid", grid);
            mpbB.SetVector("_Beam", beam);
            mpbB.SetVector("_P", p);
            mpbB.SetVector("_Q", new Vector4(starBig, 0f, 0f, 0f));
            mpbB.SetVectorArray("_Hits", hitArr);
            mpbB.SetFloat("_HitN", hitN);
            beamR.SetPropertyBlock(mpbB);
        }
        if(groundR != null) {
            bool on = tau < GroundEnd && PxMeteorFx.GroundProps(mpbG, true);
            groundR.enabled = on;
            if(on) {
                mpbG.SetVector("_Grid", grid);
                mpbG.SetVector("_Beam", beam);
                mpbG.SetVector("_P", p);
                mpbG.SetVector("_Q", new Vector4(groundDur, seedJag, seedEmber, 0f));
                groundR.SetPropertyBlock(mpbG);
            }
        }
    }
}

// 번개 한 줄기 (③ 빛 기둥). 쏠 때 번개 모양을 2단위 칸 그림 (R8: 띠 번호 · 가지 · 심) 으로 한 번 찍고, 셰이더가 시간에 따라 색을 골라요
public class PxRailBoltFx : MonoBehaviour
{
    public const float Life = 0.30f;   // 미리보기 BOLT_LIFE 0.18 + 0.12 (잔빛)
    const int MaxCells = 1024;         // 천공 마지막 번개는 화면 끝까지 (세로 1170단위 = 585칸)

    SpriteRenderer r;
    MaterialPropertyBlock mpb;
    Texture2D tex;
    byte[] buf;
    bool r8, ring;
    int texW, texH, w, h;
    float t0, life;
    Vector2 target, texOrg;
    float cellW;

    // 칸 거리 → 띠 번호 (길에서 가장 가까운 거리 d 로: d ≤ 1 → 4 · ≤ 2 → 3 · ≤ 3 → 2 · ≤ 4 → 1) · 가지 (≤ 0.5 → 2 · ≤ 1.5 → 1)
    static readonly List<Vector3Int> mainOff = new List<Vector3Int>(), brOff = new List<Vector3Int>();

    static void Offsets()
    {
        if(mainOff.Count > 0) return;
        for(int dy = -4; dy <= 4; dy++)
            for(int dx = -4; dx <= 4; dx++) {
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if(d <= 4.01f) mainOff.Add(new Vector3Int(dx, dy, d <= 1.01f ? 4 : d <= 2.01f ? 3 : d <= 3.01f ? 2 : 1));
                if(d <= 1.51f) brOff.Add(new Vector3Int(dx, dy, d <= 0.51f ? 2 : 1));
            }
    }

    public void Build(Material m)
    {
        r = gameObject.AddComponent<SpriteRenderer>();
        r.sprite = PxMeteorFx.White;
        r.sortingLayerName = RemasterFx.FxLayer;
        r.sortingOrder = 42;
        r.sharedMaterial = m;
        mpb = new MaterialPropertyBlock();
        r8 = SystemInfo.SupportsTextureFormat(TextureFormat.R8);
        Offsets();
    }

    void OnDestroy() { if(tex != null) Destroy(tex); }

    public void Fire(Vector3 a3, Vector3 b3, float lifeSec, float rough, int depth, bool withRing)
    {
        PxMeteorFx.Grid(out var org, out float u);
        // 단위 좌표 (바닥 원점에서) — 2단위 칸 = 바닥 칸
        Vector2 A = ((Vector2)a3 - org) / u, B = ((Vector2)b3 - org) / u;
        var main = Path(A, B, depth, rough);                   // 굵을수록 더 각지게 꺾여야 번개 같아요 (상시 번개 0.26 · 천공 마지막 긴 번개 0.1)
        var br1 = Branch(main);
        var br2 = Branch(main);
        var zig = Zig(main);
        int margin = withRing ? 14 : 6;                        // 맞은 자리 고리 (반지름 24단위 = 12칸) + 여유 · 고리 없으면 띠 (4칸) + 여유

        // 칸 범위
        Vector2 mn = A, mx = A;
        foreach(var l in new[] { main, br1, br2, zig }) foreach(var q in l) { mn = Vector2.Min(mn, q); mx = Vector2.Max(mx, q); }
        int c0x = Mathf.FloorToInt(mn.x / 2f) - margin, c0y = Mathf.FloorToInt(mn.y / 2f) - margin;
        w = Mathf.Min(MaxCells, Mathf.FloorToInt(mx.x / 2f) + margin - c0x + 1);
        h = Mathf.Min(MaxCells, Mathf.FloorToInt(mx.y / 2f) + margin - c0y + 1);
        if(tex == null || texW < w || texH < h) {
            if(tex != null) Destroy(tex);
            texW = Mathf.Max(w, texW); texH = Mathf.Max(h, texH);
            tex = new Texture2D(texW, texH, r8 ? TextureFormat.R8 : TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            buf = new byte[texW * texH * (r8 ? 1 : 4)];
        }
        System.Array.Clear(buf, 0, buf.Length);

        // 길 · 가지 · 심을 칸에 찍어요 (번호는 큰 쪽이 남아요)
        foreach(var c in Cells(main, c0x, c0y)) Stamp(c, mainOff, 0, 7);
        foreach(var c in Cells(br1, c0x, c0y)) Stamp(c, brOff, 3, 3);
        foreach(var c in Cells(br2, c0x, c0y)) Stamp(c, brOff, 3, 3);
        foreach(var c in Cells(zig, c0x, c0y)) Put(c.x, c.y, 5, 1, 1);
        if(r8) tex.LoadRawTextureData(buf);
        else tex.SetPixelData(buf, 0);
        tex.Apply(false, false);

        cellW = 2f * u;
        texOrg = org + new Vector2(c0x, c0y) * cellW;
        target = b3;
        ring = withRing;
        life = Mathf.Max(0.05f, lifeSec);
        t0 = Time.time;
        transform.position = new Vector3(texOrg.x + w * cellW * 0.5f, texOrg.y + h * cellW * 0.5f, 0f);
        transform.rotation = Quaternion.identity;
        transform.localScale = new Vector3(w * cellW, h * cellW, 1f);
        gameObject.SetActive(true);
        LateUpdate();
    }

    void LateUpdate()
    {
        float k = (Time.time - t0) / life;
        if(k >= 1f) { gameObject.SetActive(false); return; }
        PxMeteorFx.Grid(out var org, out float u);
        mpb.SetTexture("_BoltTex", tex);
        mpb.SetVector("_BoltST", new Vector4(texOrg.x, texOrg.y, cellW, 0f));
        mpb.SetVector("_BoltSize", new Vector4(texW, texH, w, h));
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVector("_P", new Vector4(k, target.x, target.y, ring ? 1f : 0f));
        r.SetPropertyBlock(mpb);
    }

    // 칸 (x, y) 의 bit 자리에 값 v (mask 안에서 큰 값이 남아요)
    void Put(int x, int y, int bit, int v, int mask)
    {
        if(x < 0 || y < 0 || x >= w || y >= h) return;
        int i = (y * texW + x) * (r8 ? 1 : 4);
        int cur = buf[i];
        int old = (cur >> bit) & mask;
        if(v > old) buf[i] = (byte)((cur & ~(mask << bit)) | (v << bit));
    }

    void Stamp(Vector2Int c, List<Vector3Int> off, int bit, int mask)
    {
        foreach(var o in off) Put(c.x + o.x, c.y + o.y, bit, o.z, mask);
    }

    // 꺾은선이 지나는 칸 (미리보기 raster: 마디마다 칸 길이 × 3 번 나눠 찍어요)
    static readonly HashSet<Vector2Int> cellSet = new HashSet<Vector2Int>();
    static readonly List<Vector2Int> cellList = new List<Vector2Int>();
    static List<Vector2Int> Cells(List<Vector2> pts, int c0x, int c0y)
    {
        cellSet.Clear(); cellList.Clear();
        for(int i = 0; i + 1 < pts.Count; i++) {
            Vector2 p = pts[i], q = pts[i + 1];
            int n = Mathf.Max(2, (int)((q - p).magnitude / 2f * 3f));
            for(int j = 0; j <= n; j++) {
                Vector2 s = Vector2.Lerp(p, q, j / (float)n) / 2f;
                var c = new Vector2Int(Mathf.FloorToInt(s.x) - c0x, Mathf.FloorToInt(s.y) - c0y);
                if(cellSet.Add(c)) cellList.Add(c);
            }
        }
        return cellList;
    }

    // 가운데를 옆으로 흔들며 나누기 (depth 번 · 흔들림은 길이 × rough 에서 0.55 배씩)
    static List<Vector2> Path(Vector2 a, Vector2 b, int depth, float rough)
    {
        var pts = new List<Vector2> { a, b };
        float disp = (b - a).magnitude * rough;
        for(int k = 0; k < depth; k++) {
            var nw = new List<Vector2>(pts.Count * 2) { pts[0] };
            for(int i = 0; i + 1 < pts.Count; i++) {
                Vector2 p = pts[i], q = pts[i + 1], d = q - p;
                float L = d.magnitude + 1e-6f;
                Vector2 n = new Vector2(-d.y, d.x) / L;
                nw.Add((p + q) * 0.5f + n * Random.Range(-disp, disp));
                nw.Add(q);
            }
            pts = nw;
            disp *= 0.55f;
        }
        return pts;
    }

    // 가지: 길 30~65% 자리에서 25~45° 비껴 길이 18~30%
    static List<Vector2> Branch(List<Vector2> pts)
    {
        int n = pts.Count;
        int i = Random.Range((int)(n * 0.3f), (int)(n * 0.65f) + 1);
        i = Mathf.Clamp(i, 0, n - 1);
        Vector2 d = (pts[Mathf.Min(n - 1, i + 2)] - pts[i]).normalized;
        float a = (Random.value < 0.5f ? -1f : 1f) * Random.Range(25f, 45f) * Mathf.Deg2Rad;
        var r = new Vector2(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a));
        float total = 0f;
        for(int k = 0; k + 1 < n; k++) total += (pts[k + 1] - pts[k]).magnitude;
        return Path(pts[i], pts[i] + r * total * Random.Range(0.18f, 0.3f), 3, 0.25f);
    }

    // 몸통 안에서 따로 꿈틀대는 흰 심: 마디마다 가운데를 옆으로 ±3.2단위
    static List<Vector2> Zig(List<Vector2> pts)
    {
        var z = new List<Vector2>(pts.Count * 2) { pts[0] };
        for(int i = 0; i + 1 < pts.Count; i++) {
            Vector2 a = pts[i], b = pts[i + 1], d = b - a;
            float L = d.magnitude + 1e-6f;
            z.Add((a + b) * 0.5f + new Vector2(-d.y, d.x) / L * Random.Range(-3.2f, 3.2f));
            z.Add(b);
        }
        return z;
    }
}

// 천공 작은 조각 (셰이더 PxRailSpot · 탄 레이어 43): 가운데 하나에 원판 4 · 고리 4 · 별 · X 칼날 (식은 tools/art/piercing_ult_gif.py)
//  Pop   = 여파 전기 팍 (0.25초): 하늘 고리 반지름 6 → 26 (두께 2) + 가운데 별 1.2배
//  Star  = 맞은 자리 별 (0.22초)
//  Slash = 처형 X (0.42초): 왼쪽 위 → 오른쪽 아래 · 오른쪽 위 → 왼쪽 아래 (± 0.45월드) 0.06초에 그어지고 흰 칼날 → 하늘 → 파랑으로 식어요 (가운데가 굵은 칼날)
//  Burst = 마지막 한 방 가운데 (0.3초): 하늘 · 흰 원판 (반지름 41 → 20) + 하늘 고리 반지름 2월드까지 (두께 3)
public class PxRailSpot : MonoBehaviour
{
    public enum Kind { Pop, Star, Slash, Burst }
    Kind kind;
    float t0, life, big;
    Vector2 c;
    SpriteRenderer r;
    MaterialPropertyBlock mpb;
    readonly Vector4[] disc = new Vector4[4], discCol = new Vector4[4], ring = new Vector4[4], ringCol = new Vector4[4];

    public void Build(Material m)
    {
        r = gameObject.AddComponent<SpriteRenderer>();
        r.sprite = PxMeteorFx.White;
        r.sortingLayerName = RemasterFx.FxLayer;
        r.sortingOrder = 43;
        r.sharedMaterial = m;
        mpb = new MaterialPropertyBlock();
    }

    public void Fire(Kind k, Vector3 at, float b)
    {
        PxMeteorFx.Grid(out var org, out float u);
        kind = k;
        c = PxRailgun.Snap(at, org, u);
        big = b;
        life = k == Kind.Pop ? 0.25f : k == Kind.Star ? 0.22f : k == Kind.Slash ? 0.42f : 0.3f;
        t0 = Time.time;
        gameObject.SetActive(true);
        LateUpdate();
    }

    void LateUpdate()
    {
        float tau = Time.time - t0;
        if(tau >= life) { gameObject.SetActive(false); return; }
        PxMeteorFx.Grid(out var org, out float u);
        for(int i = 0; i < 4; i++) { disc[i] = ring[i] = Vector4.zero; }
        var star = Vector4.zero;
        var slash = Vector4.zero;
        float half = 30f;   // 그림 네모 반 (단위)
        switch(kind) {
            case Kind.Pop: {
                float k = tau / life;
                SetRing(0, 6f + 20f * Mathf.Min(1f, k / 0.6f), 2f, k < 0.5f ? 1f : 0.55f, k < 0.5f ? PxRailgun.CY0 : PxRailgun.CY2);
                star = new Vector4(k, 1.2f, 1f, 0f);
                half = 32f;
                break;
            }
            case Kind.Star:
                star = new Vector4(tau / life, big, 1f, 0f);
                half = 13f * big + 4f;
                break;
            case Kind.Slash: {
                float hl = 0.45f / u;
                slash = new Vector4(tau, hl, 1f, 0f);
                half = hl + 10f;
                break;
            }
            case Kind.Burst: {
                if(tau < 0.22f) {
                    float k = tau / 0.22f, R = 41f * (1f - 0.5f * k);   // min(반폭 50 × 0.7 + 6, 44)
                    SetDisc(0, R * 1.5f, 0.45f, PxRailgun.CY1);
                    SetDisc(1, R, 1f, PxRailgun.CY0);
                    SetDisc(2, R * 0.55f, 1f, Color.white);
                }
                float kk = tau / 0.3f;
                SetRing(0, 2f / u * (0.15f + 0.85f * (1f - (1f - kk) * (1f - kk))), 3f, kk < 0.5f ? 1f : 0.55f, kk < 0.5f ? PxRailgun.CY0 : PxRailgun.CY1);
                half = 2f / u + 6f;
                break;
            }
        }
        var t = transform;
        t.position = new Vector3(c.x, c.y, 0f);
        t.rotation = Quaternion.identity;
        t.localScale = new Vector3(2f * half * u, 2f * half * u, 1f);
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVector("_C", new Vector4(c.x, c.y, 0f, 0f));
        mpb.SetVectorArray("_Disc", disc);
        mpb.SetVectorArray("_DiscCol", discCol);
        mpb.SetVectorArray("_Ring", ring);
        mpb.SetVectorArray("_RingCol", ringCol);
        mpb.SetVector("_Star", star);
        mpb.SetVector("_Slash", slash);
        r.SetPropertyBlock(mpb);
    }

    void SetDisc(int i, float rad, float a, Color col) { disc[i] = new Vector4(rad, a, 0f, 0f); discCol[i] = col; }
    void SetRing(int i, float rad, float th, float a, Color col) { ring[i] = new Vector4(rad, th, a, 0f); ringCol[i] = col; }

    internal static void Fill(SpriteRenderer r, MaterialPropertyBlock mpb, Vector2 c, float half, Vector4[] disc, Vector4[] discCol, Vector4[] ring, Vector4[] ringCol)
    {
        PxMeteorFx.Grid(out var org, out float u);
        var t = r.transform;
        t.position = new Vector3(c.x, c.y, 0f);
        t.rotation = Quaternion.identity;
        t.localScale = new Vector3(2f * half * u, 2f * half * u, 1f);
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVector("_C", new Vector4(c.x, c.y, 0f, 0f));
        mpb.SetVectorArray("_Disc", disc);
        mpb.SetVectorArray("_DiscCol", discCol);
        mpb.SetVectorArray("_Ring", ring);
        mpb.SetVectorArray("_RingCol", ringCol);
        mpb.SetVector("_Star", Vector4.zero);
        mpb.SetVector("_Slash", Vector4.zero);
        r.SetPropertyBlock(mpb);
    }
}

// 천공 충전 (미리보기 piercing_ult_gif.py 2) 충전 · 0.7초): 우주선을 따라가요
//  띠 구슬: 반지름 (18 + 80 k²) × (1 + 0.05 sin(초 × 12), 천천히 숨쉬기) — 바깥부터 파랑 반투명 · 하늘 · 밝은 하늘 · 흰 (k 만큼 한 단계씩 하얘져요)
//  조이는 고리: 0.1 · 0.3 · 0.5초에 하나씩 0.2초 동안 반지름 189 → 59 (+20) · 두께 2
//  빨려 드는 번개: 0.06초마다 1.8 ~ 3.2월드 밖에서 우주선으로 빛 기둥 번개 (0.3초 · 고리 없음)
//  둘레 땅: 반지름 구슬 × 2.2 안 땅이 하늘색으로 두 단계 (세기 0.35k · 0.7k) · 끝나고 0.25 × 충전 시간 동안 식어요
public class PxRailCharge : MonoBehaviour
{
    System.Func<Vector3> at;
    float t0, dur, nextBolt;
    SpriteRenderer spotR, groundR;
    MaterialPropertyBlock mpbS, mpbG;
    readonly Vector4[] disc = new Vector4[4], discCol = new Vector4[4], ring = new Vector4[4], ringCol = new Vector4[4];

    public void Init(Material spot, Material ground, System.Func<Vector3> follow, float d)
    {
        at = follow;
        dur = Mathf.Max(0.05f, d);
        t0 = Time.time;
        spotR = PxRailgun.Quad(transform, "Orb", RemasterFx.FxLayer, 43, spot);
        if(ground != null) groundR = PxRailgun.Quad(transform, "Ground", "Mine", 1, ground);
        mpbS = new MaterialPropertyBlock();
        mpbG = new MaterialPropertyBlock();
        LateUpdate();
    }

    void LateUpdate()
    {
        float sec = Time.time - t0, ck = sec / dur;
        if(ck >= 1.25f) { Destroy(gameObject); return; }
        Vector3 c3 = at != null ? at() : Vector3.zero;
        Vector2 c = c3;
        PxMeteorFx.Grid(out var org, out float u);

        // 빨려 드는 번개
        while(ck < 1f && sec >= nextBolt && nextBolt < dur - 0.08f) {
            nextBolt += 0.06f;
            Vector2 a = c + Random.insideUnitCircle.normalized * Random.Range(1.8f, 3.2f);
            PxRailgun.Bolt(a, c, PxRailBoltFx.Life, 0.26f, 4, false);
        }

        // 둘레 땅
        if(groundR != null) {
            float kk = Mathf.Min(1f, ck), fade = ck < 1f ? 1f : Mathf.Max(0f, 1f - (ck - 1f) / 0.25f);
            float rr = (18f + 80f * kk * kk) * 2.2f;
            bool on = fade > 0f && PxMeteorFx.GroundProps(mpbG, true);
            groundR.enabled = on;
            if(on) {
                var t = groundR.transform;
                t.position = new Vector3(c.x, c.y, 0f);
                t.rotation = Quaternion.identity;
                t.localScale = new Vector3(2f * (rr + 2f) * u, 2f * (rr + 2f) * u, 1f);
                mpbG.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
                mpbG.SetVector("_Beam", new Vector4(c.x, c.y, 0f, 1f));
                mpbG.SetVector("_P", new Vector4(kk * fade, rr, 0f, 0f));
                mpbG.SetVector("_Q", new Vector4(0f, 0f, 0f, 1f));   // w 1 = 둥근 땅 빛
                groundR.SetPropertyBlock(mpbG);
            }
        }

        // 구슬 · 조이는 고리
        spotR.enabled = ck < 1f;
        if(!spotR.enabled) return;
        float r = (18f + 80f * ck * ck) * (1f + 0.05f * Mathf.Sin(sec * 12f));
        float w = ck;
        SetDisc(0, r * 1.3f, 0.45f, Color.Lerp(PxRailgun.CY3, PxRailgun.CY1, w));
        SetDisc(1, r, 1f, Color.Lerp(PxRailgun.CY1, PxRailgun.CY0, w));
        SetDisc(2, r * 0.7f, 1f, Color.Lerp(PxRailgun.CY0, Color.white, w));
        SetDisc(3, r * 0.42f, 1f, Color.Lerp(Color.white, PxRailgun.HOT, w));
        float[] rts = { 0.1f, 0.3f, 0.5f };
        for(int i = 0; i < 4; i++) ring[i] = Vector4.zero;
        for(int i = 0; i < 3; i++) {
            float kr = (sec - rts[i] * dur / 0.7f) / 0.2f;
            if(kr < 0f || kr >= 1f) continue;
            ring[i] = new Vector4((2.5f - 1.7f * kr) * 67.65f + 20f, 2f, kr < 0.6f ? 1f : 0.6f, 0f);
            ringCol[i] = kr < 0.6f ? PxRailgun.CY0 : PxRailgun.CY1;
        }
        PxRailSpot.Fill(spotR, mpbS, PxRailgun.Snap(c, org, u), 215f, disc, discCol, ring, ringCol);
    }

    void SetDisc(int i, float rad, float a, Color col) { disc[i] = new Vector4(rad, a, 0f, 0f); discCol[i] = col; }
}
