using System.Collections.Generic;
using UnityEngine;

// 종결 2 「궤도 포격」 픽셀판 A 「나선 광선 · 빛 폭발」 그림 (2026-12-04 사용자 "궤도 포격 픽셀판 디자인하자" → 미리보기 A · B 중 "A로 해줘")
//  미리보기 previews/used/고르기_궤도포격.html · 식 tools/art/orbital_strike_gif.py (A) — 한 칸 = 게임 2단위 (미리보기 1px)
//  움직임 · 피해는 Ultimates.cs OrbitalStrikePx (예전 OrbitalStrike 와 같아요) · 여기는 그리기만 (두 대화 동시 작업 규칙: 새 그림 코드는 새 파일)
//  셰이더: PxOrbBeam (나선 빔 · 렌즈 빛) · PxOrbFx (빛 구슬 · 빛 고리) · PxOrbGround (땅 충격파) · PxOrbLight (땅 빛) · 위성 그림 CombatPx/px_sat (tools/art/orbital_sat.py)
public static class PxOrbital
{
    static Material beamMat, fxMat, groundMat, lightMat;
    static bool warned;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { beamMat = fxMat = groundMat = lightMat = null; warned = false; }

    public static readonly Color C0 = new Color(190f / 255f, 248f / 255f, 1f), C1 = new Color(110f / 255f, 226f / 255f, 1f);
    // 땅 빛 색: 미리보기 '바닥 × (1 + a·L) + 파랑 × b·L' 을 곱하기 빛으로 (바닥 평균 색 기준) · 빔 밑 · 모으는 자리 (a 0.55 · b 0.16) / 대폭발 자리 (a 0.8 · b 0.25)
    public static readonly Color WarmBeam = new Color(0.71f, 1.04f, 1.07f), WarmBlast = new Color(1.05f, 1.57f, 1.61f);

    public static Material BeamMat => beamMat;
    public static Material FxMat => fxMat;
    public static Material LightMat => lightMat;

    static Material Load(ref Material m, string name)
    {
        if(m != null) return m;
        var sh = Resources.Load<Shader>("Shaders/" + name);
        if(sh != null && sh.isSupported) m = new Material(sh);
        return m;
    }

    // 픽셀판을 쓸 수 있는지 (전투 픽셀 켬 · Tuning ult_satlaser_px 1 · 셰이더 넷 · 위성 그림)
    public static bool Ready()
    {
        if(!CombatPx.On || Tuning.Get("ult_satlaser_px", 1f) <= 0f) return false;
        bool ok = (Load(ref beamMat, "PxOrbBeam") != null) & (Load(ref fxMat, "PxOrbFx") != null)
                  & (Load(ref groundMat, "PxOrbGround") != null) & (Load(ref lightMat, "PxOrbLight") != null)
                  & (SatFrames != null);
        if(!ok && !warned) {
            warned = true;
            Debug.LogWarning("[전투 픽셀] 궤도 포격 픽셀판 셰이더 · 그림을 못 써요 (Resources/Shaders/PxOrb* · CombatPx/px_sat) — 예전 그림으로 보여요");
        }
        return ok;
    }

    // 픽셀 위성 32방향 (64칸 · 0번 = 위 · 반시계 11.25°)
    public static Sprite[] SatFrames => CombatPx.Frames("px_sat", 64, 32, 8);

    public static SpriteRenderer Quad(Transform parent, string name, string layer, int order, Material m)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        if(parent != null) sr.transform.SetParent(parent, false);
        sr.sprite = PxMeteorFx.White;   // 흰 그림 1장 = 1월드
        sr.sharedMaterial = m;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        sr.enabled = false;
        return sr;
    }

    // 빔 (lens false: 렌즈 → 끝, 반폭 hw 월드, k = 모으기 0~1) · 렌즈 빛 (lens true: 렌즈 둘레 7칸)
    public static void Beam(SpriteRenderer r, MaterialPropertyBlock mpb, Vector3 from, Vector3 to, float hw, float k, bool lens)
    {
        PxMeteorFx.Grid(out var org, out float u);
        float un = 2f * u;
        from.z = to.z = 0f;
        var t = r.transform;
        if(lens) {
            t.position = from;
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(16f * un, 16f * un, 1f);
        } else {
            Vector3 d = to - from;
            t.position = (from + to) * 0.5f;
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            t.localScale = new Vector3(2f * (hw + 2f * un), d.magnitude + 2f * un, 1f);
        }
        r.enabled = true;
        r.GetPropertyBlock(mpb);
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVector("_Beam", new Vector4(from.x, from.y, to.x, to.y));
        mpb.SetVector("_P", new Vector4(hw / un, k, Time.time, lens ? 1f : 0f));
        r.SetPropertyBlock(mpb);
    }

    // 빛 구슬 (mode 0: x = 모으기 0~1) · 빛 고리 (mode 1: x = 폭발 뒤 시간, R = 반경 칸) · ext = 그림이 닿는 가장 먼 곳 (칸)
    public static void Fx(SpriteRenderer r, MaterialPropertyBlock mpb, Vector3 at, float mode, float x, float R, float seed, float ext)
    {
        PxMeteorFx.Grid(out var org, out float u);
        float un = 2f * u, s = 2f * (ext + 4f) * un;
        r.enabled = true;
        r.transform.position = new Vector3(at.x, at.y, 0f);
        r.transform.rotation = Quaternion.identity;
        r.transform.localScale = new Vector3(s, s, 1f);
        r.GetPropertyBlock(mpb);
        mpb.SetVector("_Grid", new Vector4(org.x, org.y, u, 0f));
        mpb.SetVector("_C", new Vector4(at.x, at.y, mode, seed));
        mpb.SetVector("_P", new Vector4(x, R, 0f, 0f));
        r.SetPropertyBlock(mpb);
    }

    // 땅 빛 (PxOrbLight): shape 0 줄 a → b (size = 반폭) · 1 원 두 단 (size = 반지름) · 2 원 세 단 (size = R, strength = 세기) · 월드
    public static void Light(SpriteRenderer r, MaterialPropertyBlock mpb, int shape, Vector3 a, Vector3 b, float size, float strength, Color warm)
    {
        PxMeteorFx.Grid(out _, out float u);
        float cell = 2f * u;
        a.z = b.z = 0f;
        var t = r.transform;
        if(shape == 0) {
            Vector3 d = b - a;
            t.position = (a + b) * 0.5f;
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            t.localScale = new Vector3(2f * (size + 2f * cell), d.magnitude + 2f * cell, 1f);
        } else {
            float rr = (shape == 1 ? 1.5f * size : size) + 2f * cell;
            t.position = a;
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(2f * rr, 2f * rr, 1f);
        }
        r.enabled = true;
        r.GetPropertyBlock(mpb);
        PxMeteorFx.GroundProps(mpb, false);
        mpb.SetVector("_Seg", new Vector4(a.x, a.y, b.x, b.y));
        mpb.SetVector("_L", new Vector4(shape, size, strength, 0f));
        mpb.SetVector("_Warm", new Vector4(warm.r, warm.g, warm.b, 0f));
        r.SetPropertyBlock(mpb);
    }

    // 불티 (미리보기 sparks): 2×2칸 네모 · 0.04초마다 빠르기 × 0.9 · 칸 꼭짓점에 맞춰요 · 한꺼번에 최대 120개
    public class Sparks
    {
        struct S { public SpriteRenderer r; public Vector2 p, v; public float age, life; }
        readonly List<S> list = new List<S>();
        readonly Transform parent;
        public Sparks(Transform parent) { this.parent = parent; }

        public void Add(Vector2 p, Vector2 v, float life, Color c)
        {
            if(list.Count >= 120) return;
            var r = new GameObject("ultOrbSpark").AddComponent<SpriteRenderer>();
            if(parent != null) r.transform.SetParent(parent, false);
            r.sprite = PxMeteorFx.White;
            r.color = c;
            r.sortingLayerName = RemasterFx.FxLayer;
            r.sortingOrder = 544;
            list.Add(new S { r = r, p = p, v = v, life = life });
            Tick(0f);
        }

        public void Tick(float dt)
        {
            PxMeteorFx.Grid(out var org, out float u);
            float un = 2f * u, drag = Mathf.Pow(0.9f, dt / 0.04f);
            for(int i = list.Count - 1; i >= 0; i--) {
                var s = list[i];
                s.p += s.v * dt;
                s.v *= drag;
                s.age += dt;
                if(s.r == null || s.age >= s.life) {
                    if(s.r != null) Object.Destroy(s.r.gameObject);
                    list.RemoveAt(i);
                    continue;
                }
                s.r.transform.position = new Vector3(org.x + Mathf.Round((s.p.x - org.x) / un) * un, org.y + Mathf.Round((s.p.y - org.y) / un) * un, 0f);
                s.r.transform.localScale = new Vector3(2f * un, 2f * un, 1f);
                list[i] = s;
            }
        }

        public void Clear()
        {
            foreach(var s in list) if(s.r != null) Object.Destroy(s.r.gameObject);
            list.Clear();
        }
    }

    // 빔에 맞은 적마다 불티 1~2개 (적 가운데보다 6칸 위에서 · 50~110칸/초 · 0.22초) · hits 는 비워요
    public static void HitSparks(Sparks sp, List<Enemy> hits)
    {
        if(hits.Count == 0) return;
        PxMeteorFx.Grid(out _, out float u);
        float un = 2f * u;
        foreach(var e in hits) {
            if(e == null) continue;
            int c = Random.value < 0.5f ? 1 : 2;
            for(int j = 0; j < c; j++) {
                float a = Random.Range(0f, Mathf.PI * 2f), v = Random.Range(50f, 110f) * un;
                sp.Add((Vector2)e.transform.position + new Vector2(0f, 6f * un), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v, 0.22f, Random.value < 0.5f ? C0 : Color.white);
            }
        }
        hits.Clear();
    }

    // 대폭발 그림 (피해는 부르는 쪽): 빛 고리 0.75초 + 땅 충격파 + 땅 빛 세 단 0.9초 + 불티 28 · 화면 번쩍 없음
    public static void Blast(Vector3 at, float brWorld)
    {
        var go = new GameObject("PxOrbBlast");
        go.transform.position = new Vector3(at.x, at.y, 0f);
        go.AddComponent<PxOrbBlast>().Init(brWorld, groundMat);
    }
}

// 궤도 포격 대폭발 (0.9초 뒤 스스로 사라져요)
public class PxOrbBlast : MonoBehaviour
{
    SpriteRenderer fx, gr, li;
    MaterialPropertyBlock mpbF, mpbG, mpbL;
    PxOrbital.Sparks sp;
    Vector3 at;
    float br, R, seed, t, shockT, reach, sw, push, sb;

    public void Init(float brWorld, Material groundMat)
    {
        at = transform.position;
        br = brWorld;
        PxMeteorFx.Grid(out _, out float u);
        float un = 2f * u;
        R = brWorld / un;
        seed = Random.Range(0f, 50f);
        fx = PxOrbital.Quad(transform, "Ring", RemasterFx.FxLayer, 542, PxOrbital.FxMat);
        gr = PxOrbital.Quad(transform, "Shock", "Mine", 0, groundMat);
        li = PxOrbital.Quad(transform, "Light", "Mine", 2, PxOrbital.LightMat);
        mpbF = new MaterialPropertyBlock();
        mpbG = new MaterialPropertyBlock();
        mpbL = new MaterialPropertyBlock();
        sp = new PxOrbital.Sparks(transform);
        for(int k = 0; k < 28; k++) {   // 불티 28 (120~300칸/초 · 0.3~0.5초)
            float a = Random.Range(0f, Mathf.PI * 2f), v = Random.Range(120f, 300f) * un;
            float c = Random.value;
            sp.Add(at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v, Random.Range(0.3f, 0.5f), c < 1f / 3f ? PxOrbital.C0 : (c < 2f / 3f ? Color.white : PxOrbital.C1));
        }
        // 땅 충격파: 반경 × 1.3 까지 0.3초 · 폭 14칸 · 밀림 14칸 · 밝기 +100%
        shockT = Mathf.Max(0.02f, Tuning.Get("ult_satlaser_px_shock_time", 0.3f));
        reach = brWorld * Tuning.Get("ult_satlaser_px_shock_reach", 1.3f);
        sw = 14f * un;
        push = 14f * un * Tuning.Get("ult_satlaser_px_shock_push", 1f);
        sb = Tuning.Get("ult_satlaser_px_shock_bright", 1f);
        float gs = 2f * (reach + sw + push + 2f * un);
        gr.transform.localScale = new Vector3(gs, gs, 1f);
        Draw(0f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        if(t >= 0.9f) { sp.Clear(); Destroy(gameObject); return; }
        Draw(dt);
    }

    void Draw(float dt)
    {
        if(t < 0.75f) PxOrbital.Fx(fx, mpbF, at, 1f, t, R, seed, 1.3f * R + 2f);
        else fx.enabled = false;
        if(t < shockT && gr.sharedMaterial != null) {
            gr.GetPropertyBlock(mpbG);
            bool has = PxMeteorFx.GroundProps(mpbG, true);
            gr.enabled = has;
            mpbG.SetVector("_Shock", new Vector4(at.x, at.y, t, shockT));
            mpbG.SetVector("_ShockP", new Vector4(reach, sw, push, sb));
            if(has) gr.SetPropertyBlock(mpbG);
        } else gr.enabled = false;
        PxOrbital.Light(li, mpbL, 2, at, at, br * 1.1f, (1f - t / 0.9f) * 1.3f, PxOrbital.WarmBlast);
        sp.Tick(dt);
    }

    void OnDestroy() { if(sp != null) sp.Clear(); }
}
