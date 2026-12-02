using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 시작 로딩 화면 L1 · D2 (2026-12-01 사용자 "그냥 L1 D2로 해줘")
//  미리보기: 작업 폴더 tools/ui_preview/loading_gods_preview.js (l1f(.28)) → previews/used/loading_d2_single.png
//  그림: node loading_gods_preview.js ld → Resources/PlanetMap/ld_bg (바탕 · 신의 행성 호 · 지평선 · 해돋이 · 빛 꼬리 · 제목 묶음) · ld_ship · ld_fill · ld_head
//  예전 로딩 화면(StartScreenScript.LoadingUI) 위를 덮어요. LoadingUI 가 꺼지면 같이 사라져요. ld_new 0 이면 안 덮어요 (예전 화면)
//
//  | 물건 | 미리보기 px (360 × 780) | 색 · 글자 |
//  |---|---|---|
//  | 바탕 | 전체 | ld_bg · 화면이 더 길면 위 #020309 · 아래 #07142c |
//  | 수호선 | 가운데 (180, 508) · 36 (+ 빛 여백 12) | ld_ship · 위아래로 1.5px 천천히 |
//  | 한 줄 이야기 | 가운데 y 622.6 | 11.5 · #ffe2a0 · 글자 사이 .05em |
//  | 막대 바닥 | 왼쪽 70 · 위 672 · 220 × 2 | rgba(255,255,255,.16) |
//  | 막대 채움 | 같은 자리 · 폭 220 × 진행 (+ 빛 여백 8) | ld_fill (금 .3 → #ffe9a8, 빛) |
//  | 막대 끝 점 | (70 + 220 × 진행, 673) · 6 (+ 빛 여백 10) | ld_head |
//  | % | 가운데 y 692.9 | 12 · 흰색 · .06em |
//  | 팁 | 가운데 y 722.3 | 11 · #9fb0d8 · .04em |
//  | 버전 | 오른쪽 346 · 가운데 y 762.3 | 10 · #6f7fa8 |
public class LoadingArtUI : MonoBehaviour
{
    const float K = 3f;   // 미리보기 1px = 게임 3단위
    public static float Progress;   // 0 ~ 1 (StartScreenScript 가 올려요)

    StartScreenScript ss;
    RectTransform fill, head, ship;
    TextMeshProUGUI pct;
    float shown;
    static TMP_FontAsset font;

    static readonly string[] Tips = {
        "행성마다 신을 구하며 나아가요",   // 축복 없앰 (2026-12-02) — 신 = 관문에서 전설 증강
        "신의 관문을 처음 이기면 그 신의 전설 증강이 열려요",
        "우주 광산에서 강화석과 광석을 모아요",
        "똑같은 장비를 모으면 다음 등급 장비를 얻어요",
        "레벨이 오를 때마다 데미지가 늘어요",
    };

    public static void Show(StartScreenScript s)
    {
        if(s == null || Tuning.Get("ld_new", 1f) <= 0f) return;
        var bg = Resources.Load<Sprite>("PlanetMap/ld_bg");
        if(bg == null) return;   // 그림이 없으면 예전 화면 그대로
        Progress = 0f;
        var go = new GameObject("LoadingArt", typeof(RectTransform));
        var ui = go.AddComponent<LoadingArtUI>();
        ui.ss = s;
        ui.Build(bg);
    }

    static Sprite Sp(string n) => Resources.Load<Sprite>("PlanetMap/" + n);

    static TMP_FontAsset Font()
    {
        if(font != null) return font;
        try {
            var src = Resources.Load<Font>("Fonts/MiwonDyn");   // 원래 게임 글꼴 미원 (RemasterUI.FindFont 와 같은 파일, 외곽선은 안 켜요)
            if(src != null) {
                font = TMP_FontAsset.CreateFontAsset(src, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                if(font != null) font.name = "MiwonLoading";
            }
        } catch(System.Exception e) { Debug.LogWarning("[로딩] 글꼴 만들기 실패: " + e.Message); }
        return font;
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    RectTransform Box(string n, Transform p, float x, float y, float w, float h)
    {
        var rt = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(p, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(w * K, h * K); rt.anchoredPosition = new Vector2(x * K, -y * K);
        return rt;
    }
    RectTransform At(string n, Transform p, float cx, float cy, float w, float h)
    {
        var rt = Box(n, p, 0, 0, w, h);
        rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(cx * K, -cy * K);
        return rt;
    }
    Image Img(RectTransform rt, Sprite s, Color c)
    {
        var im = rt.gameObject.AddComponent<Image>(); im.sprite = s; im.color = c; im.raycastTarget = false; return im;
    }
    TextMeshProUGUI Txt(Transform p, string t, float cx, float cy, float size, Color c, float cs, TextAlignmentOptions al = TextAlignmentOptions.Center, float boxW = 340f)
    {
        var rt = At("Text", p, al == TextAlignmentOptions.Right ? cx - boxW / 2f : cx, cy, boxW, size * 2f);
        var tx = rt.gameObject.AddComponent<TextMeshProUGUI>();
        var f = Font(); if(f != null) tx.font = f;
        tx.text = t; tx.fontSize = size * K; tx.color = c; tx.characterSpacing = cs; tx.alignment = al;
        tx.enableWordWrapping = false; tx.overflowMode = TextOverflowModes.Overflow; tx.raycastTarget = false;
        return tx;
    }

    void Build(Sprite bg)
    {
        var cv = gameObject.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ld_sort", 900f));
        var sc = gameObject.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1080f, 2340f);
        sc.matchWidthOrHeight = 0f;   // 폭 맞춤 (미리보기 360 = 1080)
        gameObject.AddComponent<GraphicRaycaster>();   // 로딩 중엔 아래를 못 누르게

        var root = (RectTransform)transform;
        // 화면이 미리보기보다 길면 위 · 아래를 바탕 끝 색으로 채워요
        var top = new GameObject("FillTop", typeof(RectTransform)).GetComponent<RectTransform>();
        top.SetParent(root, false); top.anchorMin = new Vector2(0f, 0.5f); top.anchorMax = Vector2.one; top.offsetMin = top.offsetMax = Vector2.zero;
        top.gameObject.AddComponent<Image>().color = Hex("#020309");
        var bot = new GameObject("FillBottom", typeof(RectTransform)).GetComponent<RectTransform>();
        bot.SetParent(root, false); bot.anchorMin = Vector2.zero; bot.anchorMax = new Vector2(1f, 0.5f); bot.offsetMin = bot.offsetMax = Vector2.zero;
        bot.gameObject.AddComponent<Image>().color = Hex("#07142c");   // 아래 막는 판 (raycast 켬)

        var card = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>();
        card.SetParent(root, false);
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f); card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(1080f, 2340f); card.anchoredPosition = Vector2.zero;

        Img(Box("Bg", card, 0f, 0f, 360f, 780f), bg, Color.white);
        ship = At("Ship", card, 180f, 508f, 60f, 60f); Img(ship, Sp("ld_ship"), Color.white);

        Txt(card, "봉인이 깨졌어요 · 신들의 행성을 지켜 주세요", 180f, 622.6f, 11.5f, Hex("#ffe2a0"), 5f);
        Img(Box("Track", card, 70f, 672f, 220f, 2f), null, new Color(1f, 1f, 1f, 0.16f));
        fill = Box("Fill", card, 70f - 8f, 672f - 8f, 16f, 18f); Img(fill, Sp("ld_fill"), Color.white);
        head = At("Head", card, 70f, 673f, 26f, 26f); Img(head, Sp("ld_head"), Color.white);
        pct = Txt(card, "0%", 180f, 692.9f, 12f, Color.white, 6f);
        Txt(card, Tips[Random.Range(0, Tips.Length)], 180f, 722.3f, 11f, Hex("#9fb0d8"), 4f);
        Txt(card, "Ver. " + Application.version, 346f, 762.3f, 10f, Hex("#6f7fa8"), 0f, TextAlignmentOptions.Right, 200f);
        Apply(0f);
    }

    void Apply(float p)
    {
        p = Mathf.Clamp01(p);
        float w = 220f * p;
        if(fill != null) { fill.sizeDelta = new Vector2((w + 16f) * K, 18f * K); fill.gameObject.SetActive(w > 0.5f); }
        if(head != null) head.anchoredPosition = new Vector2((70f + w) * K, -673f * K);
        if(pct != null) pct.text = Mathf.RoundToInt(p * 100f) + "%";
    }

    void LateUpdate()
    {
        if(ss == null || ss.LoadingUI == null || !ss.LoadingUI.activeInHierarchy) { Destroy(gameObject); return; }
        // 진행은 부드럽게 따라가요 (한 번에 튀지 않게)
        shown = Mathf.MoveTowards(shown, Progress, Time.unscaledDeltaTime * Tuning.Get("ld_bar_speed", 1.6f));
        Apply(shown);
        if(ship != null) ship.anchoredPosition = new Vector2(180f * K, -(508f + Mathf.Sin(Time.unscaledTime * 2f) * 1.5f) * K);
    }
}
