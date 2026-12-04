using System.Collections.Generic;
using UnityEngine;

// 운석 2번 「숯돌」 + 떨어진 자리 A (2026-12-04 사용자 "땅에 떨어지는 효과는 좋은데 운석 자체 디자인이 너무 별로야" → 미리보기 3개 중 "2번 좋다")
//  미리보기 previews/new/meteor2_2_charcoal.gif — 식은 tools/art/meteor_gif2.py (D["2"]) · 떨어진 자리는 tools/art/meteor_gif.py (V["A"]) 와 같아요. 숫자를 바꾸면 둘 다 바꿔요
//  | 무엇 | 그리는 곳 | 어떻게 |
//  | 돌 (PxMeteor2) | Bullets 505 | px_meteor_rock 52칸 · 날아가는 방향 32 × 돌기 16장 (각진 검은 돌 · 면마다 한 색 · 앞쪽 면만 달아오름) · 1단위 칸에 맞춰요 |
//  | 꼬리 (PxMeteorFx) | Bullets 504 | 돌이 4단위 갈 때마다 양옆에 불 알갱이 2개 → 0.3초 동안 식으며 커지고 돌 뒤 한 줄로 모여요 → 검은 연기 |
//  |   〃 | | 모든 운석 알갱이를 열 · 연기 지도 하나(RenderTexture, 한 칸 2단위)에 더해서 색 띠를 한 번만 (셰이더 PxMeteorSplat → PxMeteorTrail) |
//  | 불빛 (PxMeteor2) | Mine 2 | 돌 밑 땅 + 떨어질 자리가 주황으로 밝아져요 (PxGroundLight · 바닥 칸 그대로) |
//  | 바닥 (PxMeteorBoom) | Mine 0 | 바닥 물결 + 분화구 + 분화구 속 달아오름 (PxMeteorGround · 겹친 운석은 같이 계산) |
//  | 땅 조각 · 흙먼지 · 불꽃 (PxMeteorBoom) | Bullets 503 | 땅 조각 12 (그 자리 땅 색) · 흙먼지 6 · 불꽃 덩이 8개가 피었다 식어 연기 (PxMeteorBoom 셰이더) |
//  크기: 돌 · 꼬리 = 돌 크기 ÷ 0.42 (기본 운석 = 미리보기 그대로) · 떨어진 자리 = 피해 반경 (0.9 = 미리보기 그대로, 111단위)
//  Tuning fx_meteor2 1 = 이 운석 · 0 = 예전 픽셀 운석 (px3_rock · px3_tail · 3차 폭발) — 새로 떨어지는 운석부터 바뀌어요

// 떨어지는 돌 하나 (MeteorFall 의 Rock 아래): 돌 그림 · 꼬리 알갱이 뿌리기 · 불빛 2개
public class PxMeteor2 : MonoBehaviour
{
    const int Spins = 16, Cell = 52;
    static Texture2D sheet;
    static Sprite[] frames;
    static bool sheetTried;
    static Material lightMat;
    static bool lightTried;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { sheet = null; frames = null; sheetTried = false; lightMat = null; lightTried = false; }

    // px_meteor_rock: 행 = 날아가는 방향 32 (0 = 위 · 반시계 11.25°, CombatPx.Dir32) · 열 = 돌기 16 (오를수록 반시계 22.5°) — tools/art/meteor_gif2.py rock_sheet
    //  512장을 한 번에 자르지 않고 쓰는 장만 그때 잘라요
    static Sprite Frame(int dir, int spin)
    {
        if(!sheetTried) {
            sheetTried = true;
            sheet = Resources.Load<Texture2D>("CombatPx/px_meteor_rock");
            if(sheet != null) frames = new Sprite[32 * Spins];
            else Debug.LogWarning("[전투 픽셀] 운석 돌 그림이 없어요: Resources/CombatPx/px_meteor_rock — 예전 운석으로 보여요");
        }
        if(sheet == null) return null;
        int i = dir * Spins + spin;
        if(frames[i] == null)
            frames[i] = Sprite.Create(sheet, new Rect(spin * Cell, sheet.height - (dir + 1) * Cell, Cell, Cell), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        return frames[i];
    }
    internal static bool Ready => Frame(0, 0) != null;

    // 땅 불빛 재료 (셰이더 PxGroundLight · 바닥 칸 그대로 밝아져요). 운석 · 종결 일점 폭격이 같이 써요 · 못 쓰면 null
    internal static Material LightMat()
    {
        if(!lightTried) {
            lightTried = true;
            var sh = Resources.Load<Shader>("Shaders/PxGroundLight");
            if(sh != null && sh.isSupported) lightMat = new Material(sh);
            else Debug.LogWarning("[전투 픽셀] 운석 불빛 셰이더를 못 써요 (Resources/Shaders/PxGroundLight) — 땅 불빛 없이 보여요");
        }
        return lightMat;
    }

    SpriteRenderer rock, lightHead, lightTarget;
    Transform spin, target;
    System.Func<float> progress;
    PxMeteorFx.Trail trail;
    MaterialPropertyBlock mpb;
    int dir;
    float sK, radius, dsp, toNext, lastT, trailMax;
    Vector2 lastP;
    bool started;

    // spinFrom = 원래 돌 (숨겨도 계속 돌아요 → 그 각도를 따라가요) · dirWorld = 하늘 → 떨어질 자리
    // sizeK = 돌 크기 배율 (기본 운석 = 1) · targetT = 떨어질 자리 (MeteorFall, 적을 따라가요) · prog = 떨어진 정도 0~1
    public void Init(Transform spinFrom, Vector3 dirWorld, float sizeK, Transform targetT, float radiusWorld, System.Func<float> prog)
    {
        spin = spinFrom; target = targetT; radius = radiusWorld; progress = prog;
        sK = Mathf.Max(0.2f, sizeK);
        Vector2 d = (Vector2)dirWorld;
        d = d.sqrMagnitude > 1e-10f ? d.normalized : Vector2.down;
        dir = CombatPx.Dir32(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
        float wpu = CombatPx.WorldPerUnit;
        dsp = Mathf.Max(1f, Tuning.Get("meteor_trail_dsp", 4f)) * sK * wpu;
        trail = PxMeteorFx.AddTrail();
        trail.d = d;
        trail.perp = new Vector2(-d.y, d.x);
        trail.Rh = 22f * sK * wpu;                 // 미리보기 HEAD_R rock
        trail.ring = 7f * sK * wpu;                // 앞 불 테 두께
        trail.wNum = dsp / 1.07f * 1.6f;           // 알갱이 무게 = dsp / (1.07 r) × wk 1.6 (한 줄로 이어진 가운데 ≈ 열 × 1.6)
        trail.head = true;
        trail.hp = transform.position;
        mpb = new MaterialPropertyBlock();
        rock = Make("Rock", RemasterFx.FxLayer, 505);
        rock.transform.localScale = new Vector3(sK * wpu, sK * wpu, 1f);   // 그림 한 칸 = 1단위 × 크기 배율
        if(LightMat() != null) {
            lightHead = Make("LightHead", "Mine", 2);
            lightTarget = Make("LightTarget", "Mine", 2);
            lightHead.sprite = lightTarget.sprite = PxMeteorFx.White;
            lightHead.sharedMaterial = lightTarget.sharedMaterial = lightMat;
            lightHead.enabled = lightTarget.enabled = false;
        }
        LateUpdate();
    }

    SpriteRenderer Make(string name, string layer, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sortingLayerName = layer;
        r.sortingOrder = order;
        return r;
    }

    // 땅에 닿으면 MeteorFall 이 꺼요 → 꼬리는 남은 알갱이가 식을 때까지 PxMeteorFx 가 그려요
    void OnDisable() { if(trail != null) trail.head = false; }
    void OnDestroy() { if(trail != null) trail.head = false; }

    void LateUpdate()
    {
        if(trail == null || rock == null) return;
        Vector2 hp = transform.position;
        float now = Time.time, wpu = CombatPx.WorldPerUnit;
        trailMax = Tuning.Get("meteor_trail_max", 420f);

        // 꼬리 알갱이: 돌이 dsp 갈 때마다 (한 프레임에 여러 번이면 그 사이 자리 · 시각으로 나눠요)
        if(!started) { started = true; lastP = hp; lastT = now; toNext = dsp; }
        else {
            float L = Vector2.Distance(lastP, hp), dt = now - lastT;
            if(L > 1e-7f) {
                float v = dt > 1e-5f ? L / dt / wpu : 300f;   // 빠르기 (단위/초)
                float s = toNext;
                int guard = 0;
                while(s <= L && guard++ < 400) {
                    float f = s / L;
                    Emit(Vector2.Lerp(lastP, hp, f), lastT + f * dt, v);
                    s += dsp;
                }
                if(s <= L) s = L + dsp;   // 한 프레임에 너무 멀리 뛰었으면 (끊김) 나머지는 건너뛰어요
                toNext = s - L;
            }
            lastP = hp; lastT = now;
        }
        trail.head = true;
        trail.hp = hp;

        // 돌: 원래 돌이 도는 각도 → 16장 중 하나 · 1단위 칸에 맞춰요 (미리보기 int(round(hp)))
        PxMeteorFx.Grid(out var org, out float u);
        float z = spin != null ? spin.eulerAngles.z : 0f;
        rock.sprite = Frame(dir, ((Mathf.RoundToInt(z / 22.5f) % Spins) + Spins) % Spins);
        rock.transform.position = new Vector3(org.x + Mathf.Round((hp.x - org.x) / u) * u, org.y + Mathf.Round((hp.y - org.y) / u) * u, 0f);

        // 불빛: 돌 밑 땅 (반지름 80단위 · 0.45 × 진행²) · 떨어질 자리 (0.85 × 반경 · 0.55 × 진행³)
        float k = progress != null ? Mathf.Clamp01(progress()) : 0f;
        if(lightHead != null) SetLight(lightHead, mpb, hp, 80f * sK * wpu, 0.45f * k * k, new Color(1f, 0.55f, 0.2f));
        if(lightTarget != null) {
            if(target != null) SetLight(lightTarget, mpb, target.position, 0.85f * radius, 0.55f * k * k * k, new Color(0.95f, 0.5f, 0.16f));
            else lightTarget.enabled = false;
        }
    }

    // 미리보기 make_puffs (rock): 돌 양옆 둘 → 안쪽으로 모여 돌 뒤에서 한 줄로 만나요 (빠를수록 빨리 모여요)
    void Emit(Vector2 hp, float tb, float v)
    {
        if(trail.puffs.Count >= 1500) return;
        float un = sK * CombatPx.WorldPerUnit;
        float Rh = 22f * un;
        float lm = Mathf.Min(1f, trailMax * sK / Mathf.Max(1f, v * 0.3f));   // 꼬리 길이 ≤ meteor_trail_max
        for(int side = -1; side <= 1; side += 2) {
            float ph = side * Random.Range(1.3f, 1.55f);
            trail.puffs.Add(new PxMeteorFx.Puff {
                tb = tb,
                cl = hp + trail.d * (Rh * 0.5f * Mathf.Cos(ph)),
                vel = -trail.d * (Random.Range(0f, 20f) * un),
                r0 = Random.Range(9f, 12f) * un,
                life = 0.3f * lm * Random.Range(0.85f, 1.1f),
                hm = Random.Range(0.9f, 1.08f),
                lat0 = Rh * 0.9f * Mathf.Sin(ph),
                kc = Mathf.Max(4f, v / (48f * sK)) * Random.Range(0.85f, 1.15f),
            });
        }
    }

    // r = 흰 그림(PxMeteorFx.White) + LightMat() 을 단 그림 · c 가운데 · R 반지름 (월드) · I 밝기 (0 이면 꺼요)
    internal static void SetLight(SpriteRenderer r, MaterialPropertyBlock mpb, Vector2 c, float R, float I, Color warm)
    {
        r.enabled = I > 0.002f && R > 0f;
        if(!r.enabled) return;
        r.transform.position = new Vector3(c.x, c.y, 0f);
        r.transform.localScale = new Vector3(R * 2f, R * 2f, 1f);   // 흰 그림 1장 = 1월드
        r.GetPropertyBlock(mpb);
        PxMeteorFx.GroundProps(mpb, false);
        mpb.SetVector("_Light", new Vector4(c.x, c.y, R, I));
        mpb.SetVector("_Warm", new Vector4(warm.r, warm.g, warm.b, 0f));
        r.SetPropertyBlock(mpb);
    }
}

// 운석 꼬리 (모든 운석 같이) + 떨어진 자리 바닥 계산 모으기. 처음 운석이 떨어질 때 생겨요
//  꼬리: 살아 있는 알갱이를 사각형으로 열 · 연기 지도(RenderTexture, 한 칸 = 2단위, 바닥 칸에 맞춰요)에 더함 → 돌 앞 불 테는 큰 값으로
//   → 화면에 사각형 하나(Bullets 504)로 지도를 1단위 칸마다 읽어 색 띠 (미리보기와 같이 여러 운석 꼬리가 한 덩이로 이어져요)
//  지도는 꼬리가 있는 곳(화면 안)만 · 3초 동안 운석이 없으면 반납해요
[DefaultExecutionOrder(1000)]   // 운석들이 알갱이를 다 뿌린 뒤 (모든 LateUpdate 의 끝)
public class PxMeteorFx : MonoBehaviour
{
    public struct Puff { public float tb, life, r0, hm, kc, lat0; public Vector2 cl, vel; }   // 모두 월드 단위 · tb = 태어난 시각 (Time.time)
    public class Trail
    {
        public Vector2 d, perp;      // 날아가는 방향 · 옆 (길이 1)
        public float wNum;           // 알갱이 무게 = wNum / 반지름
        public float Rh, ring;       // 돌 반지름 · 앞 불 테 두께 (월드)
        public bool head;            // 돌이 아직 떨어지는 중 (앞 불 테)
        public Vector2 hp;           // 돌 가운데 (월드)
        public readonly List<Puff> puffs = new List<Puff>();
    }

    const int MaxQuads = 12000;
    static PxMeteorFx inst;
    static int[] quadIdx;
    static Sprite white;
    internal static readonly List<PxMeteorBoom> booms = new List<PxMeteorBoom>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; white = null; booms.Clear(); }

    internal static Sprite White => white != null ? white : (white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f));

    readonly List<Trail> trails = new List<Trail>();
    readonly List<Vector3> pv = new List<Vector3>(), hv = new List<Vector3>();
    readonly List<Vector4> pu = new List<Vector4>(), hu = new List<Vector4>(), hu2 = new List<Vector4>();
    readonly Vector4[] impA = new Vector4[16], impB = new Vector4[16];
    Mesh puffMesh, headMesh;
    Material splat, comp;
    RenderTexture field;
    SpriteRenderer compR;
    MaterialPropertyBlock mpb;
    float idle;

    static PxMeteorFx Get()
    {
        if(inst == null) inst = new GameObject("PxMeteorFx").AddComponent<PxMeteorFx>();
        return inst;
    }

    public static Trail AddTrail()
    {
        var t = new Trail();
        Get().trails.Add(t);
        return t;
    }

    internal static void AddBoom(PxMeteorBoom b)
    {
        Get();
        if(!booms.Contains(b)) booms.Add(b);
    }

    // 1단위 칸 = 바닥 칸(2단위)의 반 · 원점 = 바닥 그림 왼쪽 아래 (바닥이 없으면 월드 0 · 게임 1단위)
    internal static void Grid(out Vector2 org, out float u)
    {
        org = Vector2.zero; u = 0f;
        var g = RemasterUI.GroundNow;
        if(g != null && g.gameObject.activeInHierarchy && g.sprite != null && g.sprite.texture != null) {
            org = g.bounds.min;
            u = g.bounds.size.x / g.sprite.texture.width * 0.5f;
        }
        if(!(u > 1e-6f)) { org = Vector2.zero; u = CombatPx.WorldPerUnit; }
    }

    // 바닥 칸 맞추기 값 (PxBlackHoleGround 와 같아요). 바닥이 없으면 월드 0 에서 2단위 칸 · false
    internal static bool GroundProps(MaterialPropertyBlock m, bool withTex)
    {
        var g = RemasterUI.GroundNow;
        if(g != null && g.gameObject.activeInHierarchy && g.sprite != null && g.sprite.texture != null) {
            var tex = g.sprite.texture;
            Bounds b = g.bounds;
            if(withTex) m.SetTexture("_GroundTex", tex);
            m.SetVector("_GroundSize", new Vector4(1f / tex.width, 1f / tex.height, tex.width, tex.height));
            m.SetVector("_GroundST", new Vector4(1f / b.size.x, 1f / b.size.y, -b.min.x / b.size.x, -b.min.y / b.size.y));
            m.SetColor("_GroundTint", g.color);
            return true;
        }
        float cell = 2f * CombatPx.WorldPerUnit;
        m.SetVector("_GroundSize", Vector4.one);
        m.SetVector("_GroundST", new Vector4(1f / cell, 1f / cell, 0f, 0f));
        m.SetColor("_GroundTint", Color.white);
        return false;
    }

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        var sp = Resources.Load<Shader>("Shaders/PxMeteorSplat");
        var sc = Resources.Load<Shader>("Shaders/PxMeteorTrail");
        if(sp != null && sp.isSupported) splat = new Material(sp);
        if(sc != null && sc.isSupported) comp = new Material(sc);
        if(splat == null || comp == null) Debug.LogWarning("[전투 픽셀] 운석 꼬리 셰이더를 못 써요 (Resources/Shaders/PxMeteorSplat · PxMeteorTrail) — 꼬리 없이 돌만 보여요");
        puffMesh = new Mesh { name = "MeteorPuffs" };
        puffMesh.MarkDynamic();
        headMesh = new Mesh { name = "MeteorHeads" };
        headMesh.MarkDynamic();
        if(quadIdx == null) {
            quadIdx = new int[MaxQuads * 6];
            for(int q = 0; q < MaxQuads; q++) {
                int v = q * 4, i = q * 6;
                quadIdx[i] = v; quadIdx[i + 1] = v + 1; quadIdx[i + 2] = v + 2;
                quadIdx[i + 3] = v; quadIdx[i + 4] = v + 2; quadIdx[i + 5] = v + 3;
            }
        }
        var go = new GameObject("Trail");
        go.transform.SetParent(transform, false);
        compR = go.AddComponent<SpriteRenderer>();
        compR.sprite = White;
        compR.sortingLayerName = RemasterFx.FxLayer;
        compR.sortingOrder = 504;
        if(comp != null) compR.sharedMaterial = comp;
        compR.enabled = false;
    }

    void OnDestroy()
    {
        if(inst == this) inst = null;
        if(field != null) { field.Release(); Destroy(field); field = null; }
        if(puffMesh != null) Destroy(puffMesh);
        if(headMesh != null) Destroy(headMesh);
        if(splat != null) Destroy(splat);
        if(comp != null) Destroy(comp);
    }

    void LateUpdate()
    {
        float now = Time.time;
        Grid(out var org, out float u);

        // 떨어진 자리 바닥: 모든 운석 값을 한 번에 (PxMeteorGround 가 겹친 운석을 같이 계산해요)
        for(int i = booms.Count - 1; i >= 0; i--) if(booms[i] == null) booms.RemoveAt(i);
        int n = 0;
        foreach(var b in booms) {
            if(n >= impA.Length) break;
            impA[n] = new Vector4(b.at.x, b.at.y, now - b.t0, b.rdG);
            impB[n] = new Vector4(b.sR, b.seed, 0f, 0f);
            n++;
        }
        for(int i = n; i < impA.Length; i++) { impA[i] = Vector4.zero; impB[i] = Vector4.zero; }
        Shader.SetGlobalVectorArray("_MetImpA", impA);
        Shader.SetGlobalVectorArray("_MetImpB", impB);
        Shader.SetGlobalFloat("_MetImpN", n);
        Shader.SetGlobalFloat("_MetUnit", u);

        DrawTrails(now, org, u);

        if(trails.Count == 0 && booms.Count == 0) {
            idle += Time.unscaledDeltaTime;
            if(idle > 3f && field != null) { field.Release(); Destroy(field); field = null; }
        } else idle = 0f;
    }

    void DrawTrails(float now, Vector2 org, float u)
    {
        pv.Clear(); pu.Clear(); hv.Clear(); hu.Clear(); hu2.Clear();
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for(int ti = trails.Count - 1; ti >= 0; ti--) {
            var t = trails[ti];
            var ps = t.puffs;
            int keep = 0;
            for(int i = 0; i < ps.Count; i++) {
                var q = ps[i];
                float age = now - q.tb;
                if(age >= q.life) continue;   // 다 식었어요 (지워요)
                ps[keep++] = q;
                if(age < 0f || pv.Count >= MaxQuads * 4) continue;
                // 미리보기 field_puffs: 열 (1 − u)^1.45 · 반지름 × (1 + 0.3u) · 연기는 u 0.3~0.6 에서 생겨 (1 − u)^0.5
                float uu = age / q.life;
                float r = q.r0 * (1f + 0.3f * uu);
                float wgt = t.wNum / r;
                float hW = Mathf.Pow(1f - uu, 1.45f) * q.hm * wgt;
                float sW = Mathf.Clamp01((uu - 0.3f) / 0.3f) * Mathf.Sqrt(1f - uu) * wgt;
                if(hW < 1e-4f && sW < 1e-4f) continue;
                Vector2 p = q.cl + t.perp * (q.lat0 * Mathf.Exp(-age * q.kc)) + q.vel * age;
                pv.Add(new Vector3(p.x - r, p.y - r, 0f)); pu.Add(new Vector4(-1f, -1f, hW, sW));
                pv.Add(new Vector3(p.x - r, p.y + r, 0f)); pu.Add(new Vector4(-1f, 1f, hW, sW));
                pv.Add(new Vector3(p.x + r, p.y + r, 0f)); pu.Add(new Vector4(1f, 1f, hW, sW));
                pv.Add(new Vector3(p.x + r, p.y - r, 0f)); pu.Add(new Vector4(1f, -1f, hW, sW));
                if(p.x - r < x0) x0 = p.x - r;
                if(p.x + r > x1) x1 = p.x + r;
                if(p.y - r < y0) y0 = p.y - r;
                if(p.y + r > y1) y1 = p.y + r;
            }
            ps.RemoveRange(keep, ps.Count - keep);
            if(t.head && hv.Count < MaxQuads * 4) {
                float hs = t.Rh + t.ring + u;
                Vector2 c = t.hp;
                var info = new Vector4(t.Rh, t.ring, 0f, 0f);
                hv.Add(new Vector3(c.x - hs, c.y - hs, 0f)); hu.Add(new Vector4(-hs, -hs, t.d.x, t.d.y)); hu2.Add(info);
                hv.Add(new Vector3(c.x - hs, c.y + hs, 0f)); hu.Add(new Vector4(-hs, hs, t.d.x, t.d.y)); hu2.Add(info);
                hv.Add(new Vector3(c.x + hs, c.y + hs, 0f)); hu.Add(new Vector4(hs, hs, t.d.x, t.d.y)); hu2.Add(info);
                hv.Add(new Vector3(c.x + hs, c.y - hs, 0f)); hu.Add(new Vector4(hs, -hs, t.d.x, t.d.y)); hu2.Add(info);
                x0 = Mathf.Min(x0, c.x - hs); x1 = Mathf.Max(x1, c.x + hs);
                y0 = Mathf.Min(y0, c.y - hs); y1 = Mathf.Max(y1, c.y + hs);
            }
            if(!t.head && ps.Count == 0) trails.RemoveAt(ti);
        }
        if(compR == null) return;
        if((pv.Count == 0 && hv.Count == 0) || splat == null || comp == null) { compR.enabled = false; return; }

        // 지도 범위 = 꼬리가 있는 곳 ∩ 화면 (+ 여유) · 바닥 칸(2단위)에 맞춰요 (지도가 옮겨 가도 칸이 같은 자리 → 떨리지 않아요)
        var cam = Camera.main;
        if(cam != null && cam.orthographic) {
            Vector3 cp = cam.transform.position;
            float hh = cam.orthographicSize, hw = hh * cam.aspect, m = 30f * u;
            x0 = Mathf.Max(x0, cp.x - hw - m); x1 = Mathf.Min(x1, cp.x + hw + m);
            y0 = Mathf.Max(y0, cp.y - hh - m); y1 = Mathf.Min(y1, cp.y + hh + m);
        }
        if(x1 <= x0 || y1 <= y0) { compR.enabled = false; return; }
        float tw = 2f * u;
        x0 = org.x + Mathf.Floor((x0 - org.x) / tw) * tw;
        y0 = org.y + Mathf.Floor((y0 - org.y) / tw) * tw;
        int nw = Mathf.Clamp(Mathf.CeilToInt((x1 - x0) / tw), 1, 2048), nh = Mathf.Clamp(Mathf.CeilToInt((y1 - y0) / tw), 1, 2048);
        x1 = x0 + nw * tw; y1 = y0 + nh * tw;
        if(!EnsureField(nw, nh)) { compR.enabled = false; return; }
        float rx1 = x0 + field.width * tw, ry1 = y0 + field.height * tw;

        int nq = pv.Count / 4, nhd = hv.Count / 4;
        var big = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        puffMesh.Clear();
        if(nq > 0) {
            puffMesh.SetVertices(pv);
            puffMesh.SetUVs(0, pu);
            puffMesh.SetIndices(quadIdx, 0, nq * 6, MeshTopology.Triangles, 0, false);
            puffMesh.bounds = big;
        }
        headMesh.Clear();
        if(nhd > 0) {
            headMesh.SetVertices(hv);
            headMesh.SetUVs(0, hu);
            headMesh.SetUVs(1, hu2);
            headMesh.SetIndices(quadIdx, 0, nhd * 6, MeshTopology.Triangles, 0, false);
            headMesh.bounds = big;
        }

        // 지도 그리기 (꼭짓점 = 월드 좌표 · 지도 안 자리는 셰이더가 _SplatRect 로 직접 · 0번 = 알갱이 더하기 · 1번 = 돌 앞 불 테 큰 값)
        //  (12-04 GL 행렬에 맡겼을 때 알갱이 하나가 지도 전체를 덮어 꼬리 자리가 큰 네모로 보였어요)
        splat.SetVector("_SplatRect", new Vector4(x0, y0, 1f / (rx1 - x0), 1f / (ry1 - y0)));
        var prev = RenderTexture.active;
        RenderTexture.active = field;
        GL.Clear(false, true, Color.clear);
        if(nq > 0 && splat.SetPass(0)) Graphics.DrawMeshNow(puffMesh, Matrix4x4.identity);
        if(nhd > 0 && splat.SetPass(1)) Graphics.DrawMeshNow(headMesh, Matrix4x4.identity);
        RenderTexture.active = prev;

        // 화면에: 꼬리가 있는 곳만 덮는 사각형 하나
        compR.enabled = true;
        compR.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
        compR.transform.localScale = new Vector3(x1 - x0, y1 - y0, 1f);   // 흰 그림 1장 = 1월드
        compR.GetPropertyBlock(mpb);
        mpb.SetTexture("_FieldTex", field);
        mpb.SetVector("_FieldRect", new Vector4(x0, y0, 1f / (rx1 - x0), 1f / (ry1 - y0)));
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, Tuning.Get("meteor_field_flip", 0f) > 0f ? 1f : 0f));
        mpb.SetVector("_Smoke", new Vector4(58f / 255f, 52f / 255f, 64f / 255f, 1f));
        compR.SetPropertyBlock(mpb);
    }

    // 열 · 연기 지도 (두 값만 · 더하기가 되는 반정밀도가 좋아요, 안 되면 8비트)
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
            name = "MeteorField", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, autoGenerateMips = false,
        };
        if(field.Create()) return true;
        Destroy(field);
        field = null;
        return false;
    }
}

// 운석 떨어진 자리 A (미리보기 tools/art/meteor_gif.py V["A"]): 바닥 물결 · 분화구 (Mine 0) + 땅 조각 · 흙먼지 · 불꽃 (Bullets 503) · 1.15초 뒤 지워져요
//  숫자는 미리보기 단위 그대로 (1단위 = 바닥 칸의 반) · 피해 반경이 111단위(0.9칸)가 아니면 거리 · 빠르기 · 크기를 sR = 반경 ÷ 111 배 (조각 크기는 2단위 칸으로 반올림)
//  임팩트 (12-04 사용자 "운석이 떨어질 때 너무 임팩트가 없어" — 그림은 그대로, 닿는 순간만 세게 · Tuning meteor_impact 1 · 0 = 위 그대로):
//   | 무엇 | 예전 | 지금 |
//   | 닿는 순간 땅 | 떨어질 자리 불빛이 닿자마자 꺼짐 | 땅이 번쩍 달아올랐다 식어요 (PxGroundLight · 반경 × meteor_flash_r · 세기 meteor_flash · meteor_flash_time 초) |
//   | 불꽃 | 0.09초에 피어요 · 가운데 번쩍 0.05초 반경 × 0.07 | meteor_pop_fast 배 빨리 피고 처음엔 1 + meteor_pop 배 크게 · 덩이 크기 × meteor_fire_size · 퍼짐 × meteor_fire_spread · 가운데 번쩍 meteor_core_t 초 · 반경 × meteor_core_r |
//   | 땅 조각 · 흙먼지 | 그대로 | 조각 빠르기 × meteor_debris_speed (높이는 √) · 흙먼지 크기 × meteor_dust_size |
//   | 바닥 물결 | 밀림 7 · 밝기 +20% · 1.15 × 반경까지 | 밀림 × meteor_wave · 밝기 × meteor_wave_bright · 거리 × meteor_wave_reach (셰이더 전역 _MetWave) |
//   | 화면 | 그대로 | 흔들림은 꺼 둠 (사용자 "화면 흔들리는 건 빼고" · meteor_shake 를 올리면 PxCamShake 로 쿵) |
//  쿵 B (12-04 사용자 "쿵 하고 떨어지는 느낌이 안 나" → 미리보기 previews/used/thud_B_땅쿵_큰불 · tools/art/meteor_thud_gif.py V["B"] 그대로 · meteor_impact 0 = 예전):
//   | 무엇 | 위 2차 | 쿵 B (Tuning) |
//   | 불꽃 | 크기 × 1.35 · 퍼짐 × 1.3 · 0.2초에 식음 · 연기 0.7초 | 크기 × 1.75 · 퍼짐 × 1.9 · 0.15초 (meteor_fire_decay) · 연기 0.5초 (meteor_smoke_life) · 가장자리 식음 0.45 (meteor_fire_rad) · 큰 얼룩 0.5 (meteor_fire_rag) |
//   | 땅 조각 | 4 · 4 · 6단위 · 빠르기 170~340 × 1.35 · 높이 110~250 | 8 · 8 · 10단위 (왼쪽 위 테 · 오른쪽 아래 그늘) · 250~460 · 높이 250~400 (meteor_debris_big 1) · × meteor_debris_speed 1 |
//   | 흙먼지 | 둥근 덩이 6 | 흙먼지 벽 (meteor_wall_alpha 0.85): 반경 × 0.3 → meteor_wall_reach 1.9 (meteor_wall_time 0.45초 · 폭 × 0.14 → 0.3) · meteor_wall_life 0.8초에 사라져요 · 덩이 6 은 꺼요 (meteor_dust 0) |
//   | 바닥 | 물결 2.4 | 물결 2.8 + 충격파 (반경 × 2.3 · 0.24초 · 폭 11 · 밀림 13 · 밝기 + 100%) · 분화구 반지름 0.52 · 어둡기 0.58 · 0.015초에 파여요 |
public class PxMeteorBoom : MonoBehaviour
{
    internal Vector2 at;
    internal float t0, rdG, sR, seed;
    static Material groundMat, boomMat;
    static bool tried;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { groundMat = null; boomMat = null; tried = false; }

    struct Deb { public float a, v, vz, r0, tb, sz; public Color c; }
    readonly Deb[] deb = new Deb[12];
    readonly float[] dA = new float[6], dD = new float[6], dR = new float[6];
    readonly Vector4[] puf = new Vector4[8];   // 불꽃 덩이: 각 · 거리 배율 (가운데 0) · 크기 배율 · 열
    readonly Vector4[] debV = new Vector4[12], debC = new Vector4[12], dustV = new Vector4[6], pufV = new Vector4[8];
    Color dustC, smokeC;
    SpriteRenderer groundR, boomR, flashR;
    MaterialPropertyBlock mpbG, mpbB, mpbL;
    float radiusW;
    Color wallC;   // 흙먼지 벽 색 = 땅 색 × 0.7 + (0.58, 0.52, 0.46) × 0.45

    static bool Impact => Tuning.Get("meteor_impact", 1f) > 0f;
    static float Imp(string key, float on, float off = 1f) => Impact ? Tuning.Get(key, on) : off;

    // 바닥 물결 세기 (전역 · 모든 운석 같이): x = 밀림 배율 · y = 밝기 배율 · z = 거리 배율 · w = 1 (넣었음)
    static Vector4 Wave => new Vector4(Imp("meteor_wave", 2.8f), Imp("meteor_wave_bright", 2.2f), Imp("meteor_wave_reach", 1.45f), 1f);
    // 충격파 (쿵 B · 전역): x = 거리 (× 반경) · y = 시간 (0 = 없음) · z = 폭 (× sR) · w = 밝기
    static Vector4 Shock => new Vector4(Imp("meteor_shock_reach", 2.3f), Imp("meteor_shock_time", 0.24f, 0f), Imp("meteor_shock_width", 11f), Imp("meteor_shock_bright", 1f));
    // 분화구 (쿵 B · 전역): x = 반지름 · y = 어둡기 · z = 파이는 시간 · w = 충격파 밀림
    static Vector4 Crater => new Vector4(Imp("meteor_crater_r", 0.52f, 0.36f), Imp("meteor_crater_dark", 0.58f, 0.3f), Mathf.Max(0.005f, Imp("meteor_crater_in", 0.015f, 0.05f)), Imp("meteor_shock_push", 13f, 0f));
    static bool BigDebris => Imp("meteor_debris_big", 1f, 0f) > 0f;
    static void SetGroundGlobals() { Shader.SetGlobalVector("_MetWave", Wave); Shader.SetGlobalVector("_MetShock", Shock); Shader.SetGlobalVector("_MetCrater", Crater); }

    // fallDir = 운석이 날아온 방향 (화면 흔들림이 그쪽으로 쿵) · 없으면 아래
    public static void Spawn(Vector3 at, float radius, Vector3 fallDir = default)
    {
        var go = new GameObject("PxMeteorBoom");
        go.transform.position = new Vector3(at.x, at.y, 0f);
        go.AddComponent<PxMeteorBoom>().Init(radius);
        if(Impact) PxCamShake.Kick(Tuning.Get("meteor_shake", 0f) * Mathf.Clamp(radius / 0.9f, 0.5f, 2.5f), Tuning.Get("meteor_shake_time", 0.18f), fallDir);
    }

    static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }

    static Color GroundAt(SpriteRenderer g, bool has, Vector2 p) => has ? PxBlackHole.GroundColor(g, p) : new Color(0.36f, 0.31f, 0.34f, 1f);

    void Init(float radius)
    {
        at = transform.position;
        t0 = Time.time;
        PxMeteorFx.Grid(out _, out float u);
        rdG = Mathf.Max(8f, radius / u);
        sR = rdG / 111f;
        seed = Random.Range(0f, 50f);
        var g = RemasterUI.GroundNow;
        bool hasG = g != null && g.gameObject.activeInHierarchy && g.sprite != null;

        // 땅 조각 12 (미리보기 Met.debris): 튀었다가 떨어져 0.3초에 사라져요 · 색 = 처음 자리 땅 색 × 1.55 + 0.07
        bool big = BigDebris;   // 쿵 B: 큰 조각 8 · 8 · 10 · 더 멀리 · 더 높이
        for(int k = 0; k < deb.Length; k++) {
            float a = Random.Range(0f, Mathf.PI * 2f);
            var d = new Deb { a = a, v = big ? Random.Range(250f, 460f) : Random.Range(170f, 340f), vz = big ? Random.Range(250f, 400f) : Random.Range(110f, 250f), r0 = Random.Range(0.12f, 0.3f) * rdG, tb = Random.Range(0f, 0.04f) };
            float sz = Random.value < 2f / 3f ? (big ? 8f : 4f) : (big ? 10f : 6f);
            d.sz = Mathf.Max(2f, Mathf.Round(sz * sR * 0.5f) * 2f);
            Color gc = GroundAt(g, hasG, at + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * (d.r0 * u));   // 그림 좌표 (y 아래) → 월드
            d.c = new Color(Mathf.Clamp01(gc.r * 1.55f + 0.07f), Mathf.Clamp01(gc.g * 1.55f + 0.07f), Mathf.Clamp01(gc.b * 1.55f + 0.07f), 1f);
            deb[k] = d;
        }
        // 흙먼지 6 · 불꽃 덩이 (가운데 1 + 둘레 7)
        for(int k = 0; k < 6; k++) { dA[k] = 2f * Mathf.PI * k / 6f + Random.Range(-0.4f, 0.4f); dD[k] = Random.Range(0.7f, 1f); dR[k] = Random.Range(0.6f, 1.25f); }
        float baseA = Random.Range(0f, Mathf.PI * 2f);
        puf[0] = new Vector4(0f, 0f, 1f, 1f);
        for(int k = 0; k < 7; k++) puf[k + 1] = new Vector4(baseA + 2f * Mathf.PI * k / 7f + Random.Range(-0.3f, 0.3f), 1f, Random.Range(0.8f, 1f), Random.Range(0.85f, 1f));
        Color c0 = GroundAt(g, hasG, at);
        dustC = new Color(Mathf.Clamp01(c0.r * 0.65f + 0.26f), Mathf.Clamp01(c0.g * 0.65f + 0.25f), Mathf.Clamp01(c0.b * 0.65f + 0.26f), 1f);
        smokeC = new Color(Mathf.Clamp01(c0.r * 0.4f + 0.372f), Mathf.Clamp01(c0.g * 0.4f + 0.36f), Mathf.Clamp01(c0.b * 0.4f + 0.384f), 1f);
        wallC = new Color(Mathf.Clamp01(c0.r * 0.7f + 0.261f), Mathf.Clamp01(c0.g * 0.7f + 0.234f), Mathf.Clamp01(c0.b * 0.7f + 0.207f), 1f);

        if(!tried) {
            tried = true;
            var sg = Resources.Load<Shader>("Shaders/PxMeteorGround");
            var sb = Resources.Load<Shader>("Shaders/PxMeteorBoom");
            if(sg != null && sg.isSupported) groundMat = new Material(sg);
            if(sb != null && sb.isSupported) boomMat = new Material(sb);
            if(groundMat == null || boomMat == null) Debug.LogWarning("[전투 픽셀] 운석 떨어진 자리 셰이더를 못 써요 (Resources/Shaders/PxMeteorGround · PxMeteorBoom)");
        }
        mpbG = new MaterialPropertyBlock();
        mpbB = new MaterialPropertyBlock();
        mpbL = new MaterialPropertyBlock();
        radiusW = radius;
        SetGroundGlobals();
        if(groundMat != null) {
            groundR = Quad("Ground", "Mine", 0, groundMat);
            // 물결 1.15 × 반경 × 거리 배율 + 폭 16 × sR · 충격파 거리 × 반경 + 폭 × sR (+ 밀림 여유)
            var sh = Shock;
            float s = 2f * Mathf.Max(Mathf.Max(1.3f * rdG + 6f, 1.15f * Mathf.Max(1f, Wave.z) * rdG + 16f * sR + 8f), sh.y > 0f ? sh.x * rdG + sh.z * sR + 8f : 0f) * u;
            groundR.transform.localScale = new Vector3(s, s, 1f);
        }
        if(Impact && PxMeteor2.LightMat() != null) {   // 닿는 순간 땅 번쩍 (떨어질 자리 불빛을 이어받아요)
            flashR = Quad("Flash", "Mine", 2, PxMeteor2.LightMat());
            flashR.enabled = false;
        }
        if(boomMat != null) {
            boomR = Quad("Boom", RemasterFx.FxLayer, 503, boomMat);
            // 땅 조각이 가장 멀리: 처음 자리 0.3 + 미끄러짐 (빠르기 × 0.7 ÷ 2.2) + 튀는 높이 (높이² ÷ 3000) · 흙먼지 벽 끝 (거리 + 폭)
            float dbs0 = Mathf.Max(1f, Imp("meteor_debris_speed", 1f, 1f)), vmax = big ? 460f : 340f, vzmax = big ? 400f : 250f;
            float reach = 0.3f + (vmax * dbs0 * 0.7f / 2.2f + vzmax * vzmax * dbs0 / 3000f) / 111f;
            if(Imp("meteor_wall_alpha", 0.85f, 0f) > 0f) reach = Mathf.Max(reach, Imp("meteor_wall_reach", 1.9f) + Imp("meteor_wall_w1", 0.3f));
            float s = 2f * (Mathf.Max(1.3f * rdG, reach * rdG) + 12f * Mathf.Max(1f, sR) + 4f) * u;
            boomR.transform.localScale = new Vector3(s, s, 1f);
        }
        PxMeteorFx.AddBoom(this);
        LateUpdate();
    }

    SpriteRenderer Quad(string name, string layer, int order, Material m)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = PxMeteorFx.White;
        r.sortingLayerName = layer;
        r.sortingOrder = order;
        r.sharedMaterial = m;
        return r;
    }

    void OnDestroy() { PxMeteorFx.booms.Remove(this); }

    void LateUpdate()
    {
        float tau = Time.time - t0;
        if(tau > 1.15f) { Destroy(gameObject); return; }
        PxMeteorFx.Grid(out var org, out float u);

        // ① 바닥 (물결 · 충격파 · 분화구는 셰이더가 _MetImpA 로 계산 · 여기선 바닥 그림만)
        SetGroundGlobals();
        if(groundR != null) {
            groundR.GetPropertyBlock(mpbG);
            bool has = PxMeteorFx.GroundProps(mpbG, true);
            groundR.enabled = has;
            if(has) groundR.SetPropertyBlock(mpbG);
        }
        // 땅 번쩍: (1 − t/T)² 로 식어요
        if(flashR != null) {
            float ft = Mathf.Max(0.02f, Tuning.Get("meteor_flash_time", 0.3f));
            float fk = Mathf.Max(0f, 1f - tau / ft);
            PxMeteor2.SetLight(flashR, mpbL, at, radiusW * Tuning.Get("meteor_flash_r", 1.8f), Tuning.Get("meteor_flash", 1.5f) * fk * fk, new Color(1f, 0.62f, 0.28f));
        }
        if(boomR == null) return;

        // ② 미리보기 그림 좌표: 1단위 칸 · y 아래 · 가운데 C = 떨어진 자리를 1단위로 내린 곳 (미리보기 int(at))
        Vector2 ai = new Vector2((at.x - org.x) / u, -(at.y - org.y) / u);
        Vector2 C = new Vector2(Mathf.Floor(ai.x), Mathf.Floor(ai.y));
        bool any = false;
        // 임팩트 크기 (12-04 "땅에 닿아서 터지는 임팩트를 좀 더 키워봐"): 땅 조각 빠르기 · 흙먼지 크기 · 불꽃 크기 · 불꽃 퍼짐 (meteor_impact 0 이면 모두 1)
        float dbs = Imp("meteor_debris_speed", 1f), dsz = Imp("meteor_dust_size", 1.3f), fsz = Imp("meteor_fire_size", 1.75f), fsp = Imp("meteor_fire_spread", 1.9f);

        // 땅 조각: 바깥으로 (1 − e^(−2.2t)) 미끄러지며 위로 튀었다 (중력 1500) 떨어져요 · 2단위 칸에 맞춰요 · 그림자는 2단위 아래
        for(int k = 0; k < deb.Length; k++) {
            var d = deb[k];
            debV[k] = Vector4.zero;
            debC[k] = Vector4.zero;
            float tt = tau - d.tb;
            if(tt < 0f) continue;
            float vz = d.vz * sR * Mathf.Sqrt(dbs), gz = 1500f * sR, tland = 2f * vz / gz;
            float ta = Mathf.Min(tt, tland);
            float dist = d.r0 + d.v * sR * dbs * (1f - Mathf.Exp(-ta * 2.2f)) / 2.2f;
            float z = Mathf.Max(0f, vz * ta - 0.5f * gz * ta * ta);
            float fade = tt < tland ? 1f : Mathf.Max(0f, 1f - (tt - tland) / 0.3f);
            if(fade <= 0f) continue;
            float x = ai.x + Mathf.Cos(d.a) * dist, y = ai.y + Mathf.Sin(d.a) * dist * 0.85f;
            float X0 = Mathf.Floor(x / 2f) * 2f, Y0 = Mathf.Floor(y / 2f) * 2f, Yb = Mathf.Floor((y - z) / 2f) * 2f;
            debV[k] = new Vector4(X0 - C.x, Yb - C.y, Y0 + 2f - C.y, d.sz);
            debC[k] = new Vector4(d.c.r, d.c.g, d.c.b, fade);
            any = true;
        }

        // 흙먼지 (0.65초): 가운데에서 0.28 → 0.88 × 반경으로 퍼지며 커지고 옅어져요
        float dustA = 0f, dustOn = Imp("meteor_dust", 0f);   // 쿵 B 는 흙먼지 벽으로 바꿔서 0
        if(tau <= 0.65f && dustOn > 0f) {
            dustA = 0.62f * dustOn * Mathf.Pow(Mathf.Max(0f, 1f - tau / 0.65f), 1.3f);
            float e55 = EaseOut(tau / 0.55f), e45 = EaseOut(tau / 0.45f);
            for(int k = 0; k < 6; k++) {
                float dist = (0.28f * rdG + 0.6f * rdG * e55 * dD[k]) * Mathf.Sqrt(dsz);
                float rr = (6f + 12f * e45) * dR[k] * sR * dsz;
                dustV[k] = new Vector4(Mathf.Floor(ai.x + Mathf.Cos(dA[k]) * dist) - C.x, Mathf.Floor(ai.y + Mathf.Sin(dA[k]) * dist * 0.85f) - C.y, Mathf.Max(0.5f, rr), 0f);
            }
            any = true;
        }

        // 흙먼지 벽 (쿵 B): 반경 × 0.3 → 거리까지 빨리 → 느리게 · 두꺼워지며 옅어져요
        Vector4 wallV = Vector4.zero;
        float wAl = Imp("meteor_wall_alpha", 0.85f, 0f), wLife = Mathf.Max(0.05f, Tuning.Get("meteor_wall_life", 0.8f));
        if(wAl > 0f && tau <= wLife) {
            float we = EaseOut(tau / Mathf.Max(0.02f, Tuning.Get("meteor_wall_time", 0.45f)));
            float w0 = Tuning.Get("meteor_wall_w0", 0.14f), w1 = Tuning.Get("meteor_wall_w1", 0.3f);
            float wr = rdG * (0.3f + (Tuning.Get("meteor_wall_reach", 1.9f) - 0.3f) * we);
            float ww = Mathf.Max(0.5f, rdG * (w0 + (w1 - w0) * we));
            wallV = new Vector4(wr, ww, wAl * Mathf.Pow(Mathf.Max(0f, 1f - tau / wLife), 1.2f), Mathf.Max(1f, 0.35f * rdG));
            any = true;
        }

        // 불꽃: 덩이가 0.09초에 피고 0.14초에 둘레로 벌어져 위로 떠오르며 식어 연기 (연기 meteor_smoke_life 초 + 0.05)
        float smokeL = Mathf.Max(0.1f, Imp("meteor_smoke_life", 0.5f, 0.7f));
        bool fb = tau <= smokeL + 0.05f;
        float rise = 36f * sR;
        Vector4 fb3 = Vector4.zero;
        if(fb) {
            // 임팩트: meteor_pop_fast 배 빨리 피고 처음엔 1 + meteor_pop 배 크게 (0.08초에 1/e)
            float popF = Mathf.Max(0.2f, Imp("meteor_pop_fast", 2f)), pop = Imp("meteor_pop", 1f, 0f) * Mathf.Exp(-tau / 0.08f);
            float e9 = EaseOut(tau * popF / 0.09f), e14 = EaseOut(tau * Mathf.Sqrt(popF) / 0.14f), shrink = (1f - 0.22f * Mathf.Min(1f, tau / 0.7f)) * (1f + pop);
            // 쿵 B: 불 반지름 Rf 로 가장자리를 식히고 (0.05초에 다 켜져요) 큰 얼룩을 빼요 (0.04초)
            float rad = Imp("meteor_fire_rad", 0.45f, 0f), rag = Imp("meteor_fire_rag", 0.5f, 0f);
            if(rad > 0f || rag > 0f) {
                float Rf = rdG * (0.2f * fsp * e14 + 0.21f * fsz * (0.35f + 0.65f * e9) * shrink) + 1e-3f;
                fb3 = new Vector4(rad * Mathf.Min(1f, tau / 0.05f), rag * Mathf.Min(1f, tau / 0.04f), rise * tau * 0.85f, 1f / Rf);
            }
            for(int j = 0; j < 8; j++) {
                var P = puf[j];
                float dm = P.y;
                float dk = rdG * 0.2f * dm * e14 * fsp;
                float rk = rdG * (0.13f + 0.08f * P.z) * (0.35f + 0.65f * e9) * shrink * fsz;
                if(dm == 0f) rk *= 0.9f;
                float cx = Mathf.Cos(P.x) * dk, cy = Mathf.Sin(P.x) * dk * 0.8f - rise * tau * (dm != 0f ? 1f : 0.7f);
                pufV[j] = new Vector4(cx, cy, rk, P.w);
            }
            any = true;
        }

        boomR.enabled = any;
        if(!any) return;
        boomR.GetPropertyBlock(mpbB);
        mpbB.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpbB.SetVector("_C", new Vector4(C.x, C.y, ai.x - C.x, ai.y - C.y));   // zw = 떨어진 자리 소수 (흙먼지 벽 칸 맞춤)
        mpbB.SetVectorArray("_Deb", debV);
        mpbB.SetVectorArray("_DebC", debC);
        mpbB.SetVectorArray("_Dust", dustV);
        mpbB.SetVector("_DustC", new Vector4(dustC.r, dustC.g, dustC.b, dustA));
        mpbB.SetVectorArray("_Puf", pufV);
        float sl = Mathf.Max(0f, 1f - tau / smokeL);
        float cool = Mathf.Pow(1f - Mathf.Exp(-tau / Mathf.Max(0.02f, Imp("meteor_fire_decay", 0.15f, 0.2f))), 0.8f) * 0.95f;
        float coreT = Imp("meteor_core_t", 0.1f, 0.05f), coreR = Imp("meteor_core_r", 0.18f, 0.07f);   // 가운데 번쩍 (예전 0.05초 · 0.07)
        mpbB.SetVector("_FB", new Vector4(tau, sl, cool, tau < coreT ? rdG * coreR : 0f));
        mpbB.SetVector("_FB2", new Vector4(rise * tau, 0f, fb ? 1f : 0f, 0f));
        mpbB.SetVector("_SmokeC", new Vector4(smokeC.r, smokeC.g, smokeC.b, 1f));
        mpbB.SetVector("_FB3", fb3);
        mpbB.SetVector("_Wall", wallV);
        mpbB.SetVector("_WallC", new Vector4(wallC.r, wallC.g, wallC.b, tau));
        // 큰 조각 테: 8단위를 sR 로 줄인 크기 이상 (최소 6)
        mpbB.SetVector("_Imp", new Vector4(Mathf.Max(0.2f, sR), seed, BigDebris ? Mathf.Max(6f, Mathf.Round(8f * sR * 0.5f) * 2f) : 0f, 0f));
        boomR.SetPropertyBlock(mpbB);
    }
}

// 화면 쿵 (운석 떨어진 자리 · 12-04 사용자 "운석이 떨어질 때 너무 임팩트가 없어"): 화면이 운석이 날아온 방향으로 잠깐 밀렸다가 몇 번 출렁이며 제자리로
//  흔들림은 게임 1단위 칸에 맞춰요 (픽셀이 번지지 않게) · 겹치면 남은 세기가 큰 쪽 · 흔드는 동안 다른 코드가 카메라를 옮겨도 그 자리를 따라가요
//  Tuning meteor_shake 0 = 안 흔들어요 (meteor_shake_hz 출렁임 빠르기)
[DefaultExecutionOrder(2000)]
public class PxCamShake : MonoBehaviour
{
    static PxCamShake inst;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => inst = null;

    Transform cam;
    Vector3 applied, dir = Vector3.down;
    float amp, t0, dur;

    // units = 처음 밀림 (게임 단위) · time = 흔들리는 시간 (초) · fallDir = 운석이 날아온 방향 (없으면 아래)
    public static void Kick(float units, float time, Vector3 fallDir = default)
    {
        if(!(units > 0f) || !(time > 0f)) return;
        var c = GameManager.instance != null && GameManager.instance.mainCamera != null ? GameManager.instance.mainCamera : Camera.main;
        if(c == null) return;
        if(inst == null) inst = new GameObject("PxCamShake").AddComponent<PxCamShake>();
        if(inst.cam != c.transform) { inst.Restore(); inst.cam = c.transform; }
        if(units < inst.amp * inst.Left()) return;   // 지금 흔들림이 더 세요
        inst.amp = units;
        inst.t0 = Time.time;
        inst.dur = time;
        fallDir.z = 0f;
        inst.dir = fallDir.sqrMagnitude > 1e-8f ? fallDir.normalized : Vector3.down;
    }

    float Left() => dur > 0f ? Mathf.Clamp01(1f - (Time.time - t0) / dur) : 0f;

    void Restore()
    {
        if(cam != null) cam.position -= applied;
        applied = Vector3.zero;
    }

    void OnDisable() => Restore();

    void LateUpdate()
    {
        if(cam == null) { applied = Vector3.zero; return; }
        Vector3 basePos = cam.position - applied;   // 지난 프레임에 더한 만큼 빼요
        Vector3 off = Vector3.zero;
        float k = Left();
        if(k > 0f) {
            float wpu = CombatPx.WorldPerUnit;
            float tt = Time.time - t0;
            // 처음엔 화면 속 물건이 날아온 방향으로 쿵 밀리고 (카메라는 반대로 · cos 1) 줄어들며 출렁여요
            float s = amp * k * k * Mathf.Cos(2f * Mathf.PI * Tuning.Get("meteor_shake_hz", 14f) * tt);
            Vector3 v = -dir * (s * wpu);
            off = new Vector3(Mathf.Round(v.x / wpu) * wpu, Mathf.Round(v.y / wpu) * wpu, 0f);
        }
        cam.position = basePos + off;
        applied = off;
    }
}
