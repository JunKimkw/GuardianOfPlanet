using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 증강 효과 연출 (폭발 원, 충격파, 파편 선). 그림 파일 없이 코드로 만든 원 텍스처를 써요.
public class RemasterFx : MonoBehaviour
{
    static RemasterFx inst;

    // 연출은 탄 레이어 맨 위에 그려요 (적·무기·탄보다 위, 피해 숫자보다 아래).
    // 예전엔 Default 레이어라 배경(Map 레이어)에 가려서 폭발·번개·블랙홀 같은 연출이 거의 안 보였어요
    public const string FxLayer = "Bullets";
    static Sprite circle, ring;
    static Material lineMat;
    readonly Stack<SpriteRenderer> spritePool = new Stack<SpriteRenderer>();
    readonly Stack<LineRenderer> linePool = new Stack<LineRenderer>();
    int activeBursts;

    static RemasterFx Get()
    {
        if(inst == null) {
            var go = new GameObject("RemasterFx");
            inst = go.AddComponent<RemasterFx>();
        }
        return inst;
    }

    public static Sprite CircleSprite {
        get {
            if(circle == null) circle = MakeCircle(128, false);
            return circle;
        }
    }

    static Sprite RingSprite {
        get {
            if(ring == null) ring = MakeCircle(128, true);
            return ring;
        }
    }

    static Sprite MakeCircle(int size, bool ringOnly)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = size / 2f;
        var px = new Color32[size * size];
        for(int y = 0; y < size; y++) {
            for(int x = 0; x < size; x++) {
                float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                float a;
                if(ringOnly) a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.88f) / 0.12f);
                else a = Mathf.Clamp01((1f - d) * 6f) * Mathf.Lerp(0.35f, 1f, d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    SpriteRenderer TakeSprite()
    {
        SpriteRenderer sr = spritePool.Count > 0 ? spritePool.Pop() : null;
        if(sr == null) {
            var go = new GameObject("fx");
            go.transform.SetParent(transform);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = FxLayer;
            sr.sortingOrder = 500;
        }
        sr.gameObject.SetActive(true);
        return sr;
    }

    // 폭발: 반경 radius(월드 단위)의 원이 퍼지며 사라짐
    public static void Burst(Vector3 pos, float radius, Color color)
    {
        var fx = Get();
        if(fx.activeBursts > 60) return; // 너무 많으면 연출만 생략 (피해는 그대로)
        fx.StartCoroutine(fx.BurstRoutine(pos, radius, color, CircleSprite, 0.28f));
    }

    // 고리 (종결 증강 독의 장막 등)
    public static void Ring(Vector3 pos, float radius, Color color, float duration)
    {
        var fx = Get();
        fx.StartCoroutine(fx.BurstRoutine(pos, radius, color, RingSprite, duration));
    }

    // 운석 떨어진 자리 전용 폭발 · 고리 (픽셀판이면 3차 그림: 덩이 → 연기 흩어짐 · 사용자 "운석 터지는 디자인 별로" 12-04).
    //  다른 폭발(유도탄 · 증강)은 2차 그림 그대로 (사용자 "유도탄은 왜 바꿨어"). 픽셀판이 꺼져 있으면 Burst · Ring 과 같아요
    public static void BurstPx3(Vector3 pos, float radius, Color color)
    {
        var fx = Get();
        if(fx.activeBursts > 60) return;
        fx.StartCoroutine(fx.BurstRoutine(pos, radius, color, CircleSprite, 0.28f, true));
    }

    public static void RingPx3(Vector3 pos, float radius, Color color, float duration)
    {
        var fx = Get();
        fx.StartCoroutine(fx.BurstRoutine(pos, radius, color, RingSprite, duration, true));
    }

    // 연쇄 폭발 (2026-11-21 사용자 결정: 폭격기 폭발과 "보이는 것만" 다르게). 노란 불꽃이 톡 —
    // 가운데가 반짝이고, 실제 맞는 범위만큼 고리가 퍼지고, 불꽃 선 6개가 사방으로 튀어요. 폭격기는 큰 주황 폭발 그림 그대로
    public static void Spark(Vector3 pos, float radius, Color color)
    {
        var fx = Get();
        if(fx.activeBursts > 60) return;   // 너무 많으면 연출만 생략 (피해는 그대로)
        fx.StartCoroutine(fx.BurstRoutine(pos, radius * 0.3f, new Color(1f, 1f, 0.85f), CircleSprite, 0.12f));
        fx.StartCoroutine(fx.BurstRoutine(pos, radius, color, RingSprite, 0.2f));
        float start = Random.Range(0f, 360f);
        for(int i = 0; i < 6; i++) {
            float a = (start + i * 60f + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            fx.StartCoroutine(fx.LineRoutine(pos + dir * radius * 0.15f, pos + dir * radius * Random.Range(0.7f, 1f), color, 0.05f, 0.16f));
        }
    }

    public static void Shockwave(Vector3 pos)
    {
        var fx = Get();
        fx.StartCoroutine(fx.BurstRoutine(pos, 12f, new Color(1f, 0.9f, 0.6f), RingSprite, 0.6f));
        fx.StartCoroutine(fx.BurstRoutine(pos, 8f, new Color(1f, 0.6f, 0.3f), CircleSprite, 0.45f));
    }

    IEnumerator BurstRoutine(Vector3 pos, float radius, Color color, Sprite sprite, float duration, bool px3 = false)
    {
        activeBursts++;
        var sr = TakeSprite();
        sr.sprite = sprite;
        sr.transform.position = new Vector3(pos.x, pos.y, 0f);
        // 픽셀판 (CombatPx, Tuning fx_px): 원 → 흰 폭발 8장 · 고리 → 흰 고리 6장에 색을 입혀요.
        //  퍼지고 흩어지는 것까지 그림에 있어서 크기는 처음부터 끝 크기 그대로 (커지면 픽셀 크기가 바뀌어 보여서)
        Sprite[] pf = !CombatPx.On ? null : px3 ? CombatPx.FxFrames3(sprite == RingSprite, radius) : CombatPx.FxFrames(sprite == RingSprite, radius);
        float t = 0;
        while(t < duration) {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            if(pf != null) {
                sr.sprite = pf[Mathf.Min(pf.Length - 1, (int)(k * pf.Length))];
                sr.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
                sr.color = new Color(color.r, color.g, color.b, 0.95f);
                yield return null;
                continue;
            }
            float s = Mathf.Lerp(0.3f, 1f, 1f - (1f - k) * (1f - k)) * radius * 2f;
            sr.transform.localScale = new Vector3(s, s, 1f);
            sr.color = new Color(color.r, color.g, color.b, (1f - k) * 0.85f);
            yield return null;
        }
        sr.gameObject.SetActive(false);
        spritePool.Push(sr);
        activeBursts--;
    }

    public static void Line(Vector3 from, Vector3 to, Color color)
    {
        var fx = Get();
        fx.StartCoroutine(fx.LineRoutine(from, to, color, 0.08f, 0.18f));
    }

    // 굵은 빔 (레일건): width 는 월드 단위 폭
    public static void Beam(Vector3 from, Vector3 to, Color color, float width)
    {
        var fx = Get();
        fx.StartCoroutine(fx.LineRoutine(from, to, color, width, 0.3f));
    }

    IEnumerator LineRoutine(Vector3 from, Vector3 to, Color color, float width, float dur)
    {
        LineRenderer lr = linePool.Count > 0 ? linePool.Pop() : null;
        if(lr == null) {
            var go = new GameObject("fxLine");
            go.transform.SetParent(transform);
            lr = go.AddComponent<LineRenderer>();
            if(lineMat == null) lineMat = new Material(Shader.Find("Sprites/Default"));
            lr.material = lineMat;
            lr.positionCount = 2;
            lr.sortingLayerName = FxLayer;
            lr.sortingOrder = 501;
            lr.useWorldSpace = true;
        }
        lr.gameObject.SetActive(true);
        lr.SetPosition(0, new Vector3(from.x, from.y, 0));
        lr.SetPosition(1, new Vector3(to.x, to.y, 0));
        float t = 0;
        while(t < dur) {
            t += Time.deltaTime;
            float a = 1f - t / dur;
            lr.startColor = new Color(1f, 1f, 1f, a);
            lr.endColor = new Color(color.r, color.g, color.b, a);
            lr.widthMultiplier = width * a + 0.02f;
            yield return null;
        }
        lr.gameObject.SetActive(false);
        linePool.Push(lr);
    }
}
