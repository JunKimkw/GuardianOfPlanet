using UnityEngine;

// 새 그림 시험 (2026-11-29 사용자: "몬스터 하나만 게임에 적용시켜서 내가 볼 수 있게") — AI(ComfyUI + SDXL)로 그린 적 그림을 일반 적에 씌워 봐요
//  그림: Resources/ArtTest/<art_test_name>.png (tools/art/comfy_gen.js 로 그리고 tools/art/cutout.py 로 배경 지움)
//  원래 프리팹은 그대로: 원래 그림(Body)은 끄고, 그 위에 새 그림을 얹어요. 매 프레임 Body 의 색(맞음 빨강 · 얼음 · 죽음 흐려짐) · 뒤집기 · 그리는 순서를 따라가요
//  art_test_monster 0 이면 꺼져요 (원래 그림으로 돌아와요) · art_test_scale = 원래 그림 높이 대비 크기
public partial class RemasterUI
{
    float atNext;
    void UpdateArtTest()
    {
        UpdateArtTestBg();
        if(Time.unscaledTime < atNext) return;
        atNext = Time.unscaledTime + 0.25f;
        var em = EnemyManager.Instance;
        if(em == null || em.enemyData == null) return;
        bool on = Tuning.Get("art_test_monster", 1f) > 0f;
        foreach(var e in em.enemyData) {
            if(e == null || e.IsBoss) continue;
            var o = e.GetComponent<ArtTestOverride>();
            if(on && o == null) e.gameObject.AddComponent<ArtTestOverride>();
            else if(!on && o != null) o.Off();
        }
    }
}

// 새 배경 시험 (2026-11-29 사용자: "적이랑 배경 하나만 적용시켜 봐") — 원정 구간 배경(GridManager.grids 의 켜진 타일맵)을 숨기고
//  같은 그리는 순서에 Resources/ArtTest/bg_ground.png 를 화면에 꽉 차게 깔아요. art_test_bg 0 이면 원래 타일맵
public partial class RemasterUI
{
    SpriteRenderer atBg;
    // 숨긴 배경 렌더러 (구간 배경은 타일맵이 아니라 조각 그림 SpriteRenderer 여러 장이에요 — shot_req_108 에서 안 바뀌었던 이유)
    readonly System.Collections.Generic.List<Renderer> atHidden = new System.Collections.Generic.List<Renderer>();

    void UpdateArtTestBg()
    {
        var gm = GridManager.instance;
        GameObject grid = null;
        if(gm != null && gm.grids != null) foreach(var g in gm.grids) if(g != null && g.activeInHierarchy) { grid = g; break; }
        bool on = Tuning.Get("art_test_bg", 1f) > 0f && grid != null;
        if(!on) {
            foreach(var r in atHidden) if(r != null) r.enabled = true;
            atHidden.Clear();
            if(atBg != null) atBg.gameObject.SetActive(false);
            return;
        }
        // 켜진 구간 배경 숨기기 (조각 그림 · 타일맵 둘 다). 그리는 순서는 가장 아래 것을 써요
        Renderer first = null;
        foreach(var r in grid.GetComponentsInChildren<Renderer>(true)) {
            if(!(r is SpriteRenderer) && !(r is UnityEngine.Tilemaps.TilemapRenderer)) continue;
            if(first == null || r.sortingOrder < first.sortingOrder) first = r;
            if(r.enabled) { r.enabled = false; if(!atHidden.Contains(r)) atHidden.Add(r); }
        }
        if(atBg == null) {
            var sp = Resources.Load<Sprite>("ArtTest/bg_ground");
            if(sp == null) return;
            var go = new GameObject("ArtTestBG");
            atBg = go.AddComponent<SpriteRenderer>();
            atBg.sprite = sp;
        }
        atBg.gameObject.SetActive(true);
        if(first != null) { atBg.sortingLayerID = first.sortingLayerID; atBg.sortingOrder = first.sortingOrder; }
        var cam = Camera.main;
        if(cam == null) return;
        // 화면을 꽉 채우게 (가로·세로 중 더 큰 배율)
        float h = cam.orthographicSize * 2f, w = h * cam.aspect;
        var b = atBg.sprite.bounds.size;
        float k = Mathf.Max(w / b.x, h / b.y) * Tuning.Get("art_test_bg_scale", 1f);
        atBg.transform.localScale = new Vector3(k, k, 1f);
        var p = cam.transform.position;
        atBg.transform.position = new Vector3(p.x, p.y, grid.transform.position.z);
    }
}

public class ArtTestOverride : MonoBehaviour
{
    SpriteRenderer body, art;
    static Sprite cached; static string cachedName;

    static Sprite Art()
    {
        string n = "mob_test";   // 2026-11-29: 3D 장난감 느낌 게(mob_crab_2)는 '퀄리티가 너무 높아 이상해요' → UI 같은 단순 2D 카툰 슬라임 (art_flat_slime_1)
        if(cached == null || cachedName != n) { cached = Resources.Load<Sprite>("ArtTest/" + n); cachedName = n; }
        return cached;
    }

    void Start()
    {
        var t = transform.Find("Body");
        body = t != null ? t.GetComponent<SpriteRenderer>() : null;
        var sp = Art();
        if(body == null || sp == null) { Destroy(this); return; }
        var go = new GameObject("ArtTest");
        go.transform.SetParent(body.transform, false);
        art = go.AddComponent<SpriteRenderer>();
        art.sprite = sp;
        bodyH = body.sprite != null ? body.sprite.bounds.size.y : 1f;
        bodyBottom = body.sprite != null ? body.sprite.bounds.min.y : 0f;
        bodyCx = body.sprite != null ? body.sprite.bounds.center.x : 0f;
        Fit();
    }

    // 원래 그림 높이에 맞춰요 (원래 그림 바닥 = 새 그림 바닥). 매 프레임 — Tuning 을 바꾸면 이미 나온 적도 바로 바뀌어요
    float bodyH, bodyBottom, bodyCx;
    void Fit()
    {
        var sp = art.sprite;
        float k = bodyH / Mathf.Max(0.01f, sp.bounds.size.y) * Tuning.Get("art_test_scale", 1.5f);
        art.transform.localScale = new Vector3(k, k, 1f);
        art.transform.localPosition = new Vector3(bodyCx, bodyBottom - sp.bounds.min.y * k, 0f);
    }

    void LateUpdate()
    {
        if(body == null || art == null) return;
        Fit();
        art.color = body.color;
        art.flipX = body.flipX;
        art.sortingLayerID = body.sortingLayerID;
        art.sortingOrder = body.sortingOrder;
        art.enabled = body.gameObject.activeInHierarchy;
        if(body.enabled) body.enabled = false;
    }

    public void Off()
    {
        if(body != null) body.enabled = true;
        if(art != null) Destroy(art.gameObject);
        Destroy(this);
    }
}
