using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 짧은 알림(토스트) A (2026-11-28 사용자 "A 좋다" = previews/used/toast_abc_A선택.png · toast_A_single.png · tools/ui_preview/toast_preview.js 의 A)
// 미리보기 px (폰 360 × 780) 그대로: 화면 위 가운데 (위 140), 쌓이면 아래로 44 씩
//  알약 = 글 길이만큼 (높이 36, 둥글기 18): 진한 남색 tt_bg + 종류 색 안쪽 테두리 tt_ring(알파 0.4) · 왼쪽 동그라미 tt_dot 26 (5, 5) 종류 색 + 그림 16 · 글 13 흰색 + 외곽선 1.4 (왼쪽 39) · 오른쪽 여백 16
//  종류 3: 경고(잠김·부족, 자물쇠, 주황 #ff9a5a) · 얻음(별, 금 #ffd23f) · 안내(체크, 초록 #7dff9a)
//   부르는 곳(83곳)은 그대로 두고 글과 넘긴 색으로 종류를 알아내요
// toast_a 0 이면 예전 긴 판
public partial class RemasterUI
{
    RectTransform taSheet;

    RectTransform ToastSheet()
    {
        if(taSheet != null) return taSheet;
        var layer = Stretch("ToastA", toastRoot);
        // 창들(증강 고르기 500 · 확인 창 600) 위에 (2026-12-02: 고르기 중 "다이아가 부족해요" 같은 알림이 창 뒤에 숨었어요) · toast_sort 0 = 예전 (따로 안 정함)
        int tsort = Mathf.RoundToInt(Tuning.Get("toast_sort", 700f));
        if(tsort > 0) { var tcv = layer.gameObject.AddComponent<Canvas>(); tcv.overrideSorting = true; tcv.sortingOrder = tsort; }
        var fit = layer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", layer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        taSheet = PxBox("Sheet", frame, 0f, 0f, 360f, 780f);
        return taSheet;
    }

    // 0 경고 · 1 얻음 · 2 안내
    static int ToastKind(string text, Color c, bool big)
    {
        string t = text ?? "";
        if(t.StartsWith("[개발]")) return 2;   // 개발용 알림은 안내
        string[] warn = { "열려요", "부족", "모자", "가득", "없어요", "못 ", "못해", "할 수 없", "최대", "이미", "실패", "안 돼", "필요" };
        foreach(var w in warn) if(t.Contains(w)) return 0;
        if(big || t.Contains("+") || t.Contains("받았") || t.Contains("얻었") || t.Contains("획득") || t.Contains("!")) return 1;
        // 글로 모르겠으면 색으로: 흰색에 가까우면 안내, 빨강·주황이면 경고, 노랑·금이면 얻음
        if(c.r > 0.85f && c.g > 0.85f && c.b > 0.85f) return 2;
        if(c.r > 0.8f && c.g < 0.7f) return 0;
        if(c.r > 0.8f && c.g >= 0.7f && c.b < 0.6f) return 1;
        return 2;
    }

    RectTransform ToastA(string text, Color color, bool big, int forced = -1)
    {
        var s = ToastSheet();
        int kind = forced >= 0 ? forced : ToastKind(text, color, big);
        Color kc = Hex(kind == 0 ? "#ff9a5a" : kind == 1 ? "#ffd23f" : "#7dff9a");
        // 얻음·안내는 부르는 곳이 넘긴 색(계열 색 등)이 흰색이 아니면 그 색으로 — 세트 완성·북풍 같은 전투 알림이 계열 색을 지켜요. 경고는 늘 주황
        if(kind != 0 && !(color.r > 0.85f && color.g > 0.85f && color.b > 0.85f)) { kc = color; kc.a = 1f; }
        string icon = kind == 0 ? "Icon_Lock03" : kind == 1 ? "ItemIcon_Star_Purple" : "PictoIcon_Check_1";
        float fs = big ? 15f : 13f, dot = big ? 30f : 26f;
        // 여러 줄 알림(관문 첫 돌파 · 자리 비운 동안 보상 …)은 줄을 살려요. 한 줄 = 글 크기 × 1.3, 알약 높이 = 줄 수만큼 (2026-11-28 점검: 한 줄로 이어 붙이면 글이 아주 작아졌어요)
        string[] lines = text.Split('\n');
        float maxText = 360f - 24f - (5f + dot + 8f + 16f), lw = 0f;
        float keepMul = measureMul; measureMul = 1f;   // 토스트는 늘 원래 비율 (던전 판을 만드는 도중 뜬 알림이 ×0.82 로 재져 글씨가 판 밖으로 나갔어요 — 2026-11-28)
        foreach(var ln in lines) lw = Mathf.Max(lw, MeasureG(ln, fs));
        measureMul = keepMul;
        float k = Mathf.Min(1f, maxText / Mathf.Max(1f, lw));
        float tw = lw * k, lineH = fs * k * 1.3f;
        float h = Mathf.Max(big ? 40f : 36f, lines.Length * lineH + 14f);
        float w = 5f + dot + 8f + tw + 16f;
        var holder = PxBox("Toast", s, 180f - w / 2f, 140f, w, h);
        Plate(holder, "tt_bg", 0f, 0f, w, h, 0f);
        var ring = Plate(holder, "tt_ring", 0f, 0f, w, h, 0f); var rc = kc; rc.a = 0.4f; ring.color = rc;
        float dy = (h - dot) / 2f;
        Plate(holder, "tt_dot", 5f, dy, dot, dot, 0f).color = kc;
        var ic = PxAt("Icon", holder, 5f + dot / 2f, h / 2f, dot * 0.62f, dot * 0.62f).gameObject.AddComponent<Image>();
        ic.sprite = SkinRaw(icon); ic.preserveAspect = true; ic.raycastTarget = false;   // 색 점 위 흰 체크 그대로 (새 초록 체크는 초록 점에 묻혀요)
        var tx = PxTextG(holder, text, 5f + dot + 8f, h / 2f, fs * k, Color.white, 1.4f, TextAlignmentOptions.Left);
        var trt = tx.rectTransform; trt.sizeDelta = new Vector2((tw + 8f) * K, lines.Length * lineH * K + 4f * K);
        trt.anchoredPosition = new Vector2((5f + dot + 8f + (tw + 8f) / 2f) * K, trt.anchoredPosition.y);
        tx.lineSpacing = 0f;
        tx.raycastTarget = false;
        return holder;
    }

    // 쌓기: 맨 위 = 가장 새 것 (위 140, 아래로 알약 높이 + 8 씩 — 여러 줄 알림이 겹치지 않게)
    void ToastAStack()
    {
        float y = 140f;
        for(int i = 0; i < toasts.Count; i++) {
            var rt = toasts[i]; if(rt == null) continue;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -y * K);
            y += rt.sizeDelta.y / K + 8f;
        }
    }
}
