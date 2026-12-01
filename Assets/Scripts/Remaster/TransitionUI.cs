using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 전환 화면 T2 — 게임 전체 공용 (행성 · 지구 · 우주 광산 · 던전), 2026-12-01 사용자 "T2 좋고"
//  미리보기: 작업 폴더 tools/ui_preview/loading_gods_preview.js 의 t2 → previews/used/transition_v2.png
//  TransformTab.startFading(이름) 이 여기로 와요 (tr_new 0 이면 예전 화면). 예전 4초(1 + 2 + 1) → 약 1.45초 (tr_in + tr_hold + tr_out)
//  부르는 쪽(행성 · 지구 · 던전 · 우주 광산)은 TransformTab.CoverMs / CoverSec 만큼 기다렸다가(다 덮인 뒤) 장면을 바꿔요
//
//  | 물건 | 미리보기 px (360 × 780) | 색 · 글자 |
//  |---|---|---|
//  | 바탕 | 전체 | tr_bg (타원 #121845 → #05061a + 별 70) · 화면이 더 길면 바깥 #05061a |
//  | 빛 | 가운데 (180, 300) · 140 × 140 | tr_glow rgba(255,226,140,.35) |
//  | 그림 | 가운데 (180, 300) · 110 (광산 90 · 던전 차원문 110 + 여백) | 픽셀 그대로 |
//  | 부제 | 가운데 y 398 | 11 · #ffe2a0 · 글자 사이 .3em · 외곽선 없음 |
//  | 이름 | 가운데 y 431 | 32 · 흰색 · 외곽선 2.2 #0b1030 · 글자 사이 .08em |
//  | 점 3개 | y 473.5 · x 165 / 180 / 195 · 7px | #ffd23f · 1 / .55 / .25 (돌아가며 밝아져요) |
public partial class RemasterUI
{
    RectTransform trLayer;
    CanvasGroup trCg;
    Image[] trDots;
    Coroutine trRun;

    public static float TrIn => Mathf.Max(0.05f, Tuning.Get("tr_in", 0.3f));       // 어두워지기 (초)
    public static float TrHold => Mathf.Max(0f, Tuning.Get("tr_hold", 0.7f));      // 다 덮인 채로 (초)
    public static float TrOut => Mathf.Max(0.05f, Tuning.Get("tr_out", 0.45f));    // 걷히기 (초)
    public static float TrCover => TrIn + 0.05f;                                    // 부르는 쪽이 장면을 바꾸는 때
    public static float TrAfter => Mathf.Max(0f, TrIn + TrHold + TrOut - TrCover);  // 바꾼 뒤 다 걷힐 때까지

    // 목적지 이름 → 부제 · 그림
    void TrDest(string name, out string sub, out Sprite img, out float size, out Color tint)
    {
        sub = ""; img = null; size = 110f; tint = Color.white;
        int pi = System.Array.IndexOf(PlanetNames.Names, name);
        if(pi >= 0) { sub = "신의 행성"; img = Resources.Load<Sprite>("PlanetArt/planet_" + pi); return; }
        if(name == "지구") { sub = "귀환"; img = Skin("HomeEarth"); return; }
        if(name == "우주 광산") { sub = "채굴"; img = Resources.Load<Sprite>("Asteroid/ast_g3"); size = 90f; return; }
        int di = DungeonNames.ShownIndex(name);
        if(di >= 0) { sub = "던전"; img = MapSprite("dg_portal"); tint = Hex(DsCol[di]); size = 110f * 180f / 140f; return; }   // 차원문 그림 여백 20 포함
    }

    public bool ShowTransition(string name)
    {
        if(modalRoot == null) return false;
        float keepA = trCg != null ? trCg.alpha : 0f;   // 이미 덮여 있으면 그대로 이어서
        if(trRun != null) StopCoroutine(trRun);
        if(trLayer != null) Destroy(trLayer.gameObject);
        TrBuild(name);
        trRun = StartCoroutine(TrPlay(keepA));
        return true;
    }

    void TrBuild(string name)
    {
        trLayer = Stretch("Transition", modalRoot);
        var cv = trLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("tr_sort", 1000f));
        trLayer.gameObject.AddComponent<GraphicRaycaster>();
        trCg = trLayer.gameObject.AddComponent<CanvasGroup>();
        trCg.alpha = 0f; trCg.blocksRaycasts = true; trCg.interactable = true;
        var back = Stretch("Back", trLayer).gameObject.AddComponent<Image>();
        back.color = Hex("#05061a"); back.raycastTarget = true;   // 덮인 동안 아래가 눌리지 않게
        var fit = trLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", trLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var s = PxBox("Card", frame, 0f, 0f, 360f, 780f);
        s.anchorMin = s.anchorMax = new Vector2(0.5f, 0.5f); s.pivot = new Vector2(0.5f, 0.5f); s.anchoredPosition = Vector2.zero;

        var bg = PxBox("Bg", s, 0f, 0f, 360f, 780f).gameObject.AddComponent<Image>();
        bg.sprite = MapSprite("tr_bg"); bg.raycastTarget = false;

        TrDest(name, out string sub, out Sprite img, out float size, out Color tint);
        if(img != null) {
            var g = PxAt("Glow", s, 180f, 300f, 140f, 140f).gameObject.AddComponent<Image>();
            g.sprite = MapSprite("tr_glow"); g.raycastTarget = false;
            var im = PxAt("Dest", s, 180f, 300f, size, size).gameObject.AddComponent<Image>();
            im.sprite = img; im.preserveAspect = true; im.color = tint; im.raycastTarget = false;
        }
        float nameY = 431f;
        if(!string.IsNullOrEmpty(sub)) {
            var st = PxTextG(s, sub, 180f, 398f, 11f, Hex("#ffe2a0"));
            st.characterSpacing = 30f;   // .3em
        } else nameY = 410f;             // 부제가 없으면(예전 장소) 이름을 조금 올려요
        var nt = PxTextG(s, name ?? "", 180f, nameY, 32f, Color.white, 2.2f);
        nt.characterSpacing = 8f;        // .08em
        trDots = new Image[3];
        for(int i = 0; i < 3; i++) {
            var d = PxAt("Dot" + i, s, 165f + i * 15f, nameY + 42.5f, 7f, 7f).gameObject.AddComponent<Image>();
            d.sprite = MapSprite("tr_dot"); d.raycastTarget = false;
            trDots[i] = d;
        }
    }

    System.Collections.IEnumerator TrPlay(float startA)
    {
        float tin = TrIn, hold = TrHold, tout = TrOut;
        float t = startA * tin;   // 이미 덮여 있던 만큼 앞으로
        float total = tin + hold + tout;
        float[] dotA = { 1f, 0.55f, 0.25f };
        while(t < total) {
            float a = t < tin ? t / tin : t < tin + hold ? 1f : 1f - (t - tin - hold) / tout;
            if(trCg != null) {
                trCg.alpha = Mathf.Clamp01(a);
                trCg.blocksRaycasts = a > 0.02f;
            }
            // 점: 0.25초마다 밝은 점이 오른쪽으로 옮겨 가요
            int k = Mathf.FloorToInt(t / 0.25f) % 3;
            if(trDots != null)
                for(int i = 0; i < 3; i++) if(trDots[i] != null) { var c = trDots[i].color; c.a = dotA[(i - k + 3) % 3]; trDots[i].color = c; }
            yield return null;
            t += Time.unscaledDeltaTime;
        }
        if(trLayer != null) Destroy(trLayer.gameObject);
        trLayer = null; trCg = null; trDots = null; trRun = null;
    }
}
