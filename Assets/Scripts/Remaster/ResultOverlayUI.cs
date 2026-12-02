using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 결과 창 A (원정 스테이지 승리 · 실패) — 2026-12-02 사용자 "A 밑에 UI 는 좋은데 위에 승리 아이콘은 지금 있는 거 사용해 줘"
//  미리보기 = previews/used/result_A_win_single.png · result_A_lose_single.png (tools/ui_preview/result_window_preview.js single)
//  원래 창(InfiniteStage.ResultTab_Cleared / Failed)은 그대로 켜고 끄되 투명하게 (보상 계산 · 시간 막대는 원래 코드 그대로) — 보상 칸은 원래 창에서 켜진 것(ItemIcon + 숫자)을 읽어요
//  배지 그림 = 씬 PopupDim_Play_Result_Victory / Defeat 와 같은 그림 (Resources/ResultUI 로 복사) · 크기 = 씬 값 ÷ 3
//  폰 360 × 780 px:
//  | 것 | px | 색 · 글 |
//  |---|---|---|
//  | 어둡게 | 전체 | rgba(5,7,26,.45) |
//  | 승리 배지 | 날개 방패 Image_Bagde_Wing1 (90.7, 158) 178.7 × 149.7 · 칼 Image_Bagde_Wing2 (130.7, 222.5) 98.7 × 76 | |
//  | 실패 배지 | Image_Badge_Skull (82, 181) 187.3 × 109.7 | |
//  | 리본 | (65, 290) 230 × 47.7 · 9-slice (하늘 좌우 152 · 빨강 278 / 262, 그림 1px = 1 단위) | Title_Ribbon01_Sky / Title_Ribbon04_Red |
//  | 제목 | 가운데 y 312 | 24 흰색 외곽선 2 "승리" / "실패" |
//  | 스테이지 줄 | 가운데 y 362 | 14 외곽선 1.4 · 승리 흰색 · 실패 #ff8a8a |
//  | 보상 칩 | 가운데 y 401 · 칩 사이 8 · 높이 33 | rs_chip (rgba(11,16,48,.75) · 흰 18% 테두리 1.5) · 왼 1.5 + 6 + 그림 20 + 5 + 글 13 외곽선 1.4 + 12 + 1.5 |
//  | 막대 | (90, 440) 180 × 5 | rs_bar_bg + 승리 #6fb6ff / 실패 #ff8a8a |
//  | 아래 글 | 가운데 y 458 | 10.5 #cfd8ff 외곽선 1 "다음 스테이지까지 N초" / "N초 뒤 다시 시작해요" |
//  result_new 0 = 예전 창
public partial class RemasterUI
{
    static RemasterUI rsInst;
    RectTransform rsLayer;
    Coroutine rsRoutine;

    // InfiniteStage 가 원래 창을 켠 바로 뒤에 불러요
    public static void ShowExpResult(bool win, GameObject tab, Slider slider, string stageLine)
    {
        if(tab == null) return;
        var cg = tab.GetComponent<CanvasGroup>(); if(cg == null) cg = tab.AddComponent<CanvasGroup>();
        bool on = Tuning.Get("result_new", 1f) > 0f;
        cg.alpha = on ? 0f : 1f;
        cg.blocksRaycasts = !on; cg.interactable = !on;   // 숨긴 예전 결과 창이 열린 창의 터치를 막지 않게 (2026-12-02)
        if(!on) return;
        if(rsInst == null) rsInst = FindAnyObjectByType<RemasterUI>();
        if(rsInst == null) { cg.alpha = 1f; return; }
        rsInst.RsShow(win, tab, slider, stageLine);
    }

    void RsShow(bool win, GameObject tab, Slider slider, string stageLine)
    {
        if(rsRoutine != null) StopCoroutine(rsRoutine);
        if(rsLayer != null) Destroy(rsLayer.gameObject);
        rsRoutine = StartCoroutine(RsRun(win, tab, slider, stageLine));
    }

    IEnumerator RsRun(bool win, GameObject tab, Slider slider, string stageLine)
    {
        yield return null;   // 원래 코드가 같은 프레임에 보상 칸을 채운 뒤에 읽어요
        if(tab == null || !tab.activeInHierarchy) yield break;
        MapFont();
        // 모든 창 뒤에 (2026-12-02 사용자 "승리랑 패배 창은 무조건 창들 뒤에 뜨게 · 뜨는 건 상관없는데 가려지면 안 되니까")
        //  우리 아래 캔버스(정렬 0) = 전투 화면 위 · 옛 창(상점 · 장비 · 랭킹 … 1 · 2) 과 우리 창(증강 창 · 환생 … 20) 아래. 누르는 곳이 없어서 아래에 둬도 돼요
        //  result_under 0 = 예전 (우리 창 위 result_sort 450)
        bool under = Tuning.Get("result_under", 1f) > 0f && underRoot != null;
        rsLayer = Stretch("ResultA", under ? underRoot : modalRoot);
        if(!under) { var cv = rsLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("result_sort", 450f)); }   // 증강 고르기(500) 아래
        rsLayer.SetAsLastSibling();
        var fit = rsLayer.gameObject.AddComponent<RemasterWidthFit>();
        var dim = Stretch("Dim", rsLayer).gameObject.AddComponent<Image>(); dim.color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.45f); dim.raycastTarget = false;
        var frame = Rect("Frame", rsLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var s = PxBox("Sheet", frame, 0f, 0f, 360f, 780f);

        // 배지 · 리본
        if(win) { RsImg(s, "Image_Bagde_Wing1", 90.7f, 158f, 178.7f, 149.7f, false); RsImg(s, "Image_Bagde_Wing2", 130.7f, 222.5f, 98.7f, 76f, false); }
        else RsImg(s, "Image_Badge_Skull", 82f, 181f, 187.3f, 109.7f, false);
        RsImg(s, win ? "Title_Ribbon01_Sky" : "Title_Ribbon04_Red", 65f, 290f, 230f, 47.7f, true);
        PxTextG(s, win ? "승리" : "실패", 180f, 312f, 24f, Color.white, 2f);
        PxTextG(s, stageLine, 180f, 362f, 14f, win ? Color.white : Hex("#ff8a8a"), 1.4f);

        // 보상 칩: 원래 창에서 켜진 보상 칸 (ItemIcon 그림 + 숫자)
        var rew = new List<(Sprite sp, string t)>();
        foreach(var im in tab.GetComponentsInChildren<Image>(false)) {
            if(im.name != "ItemIcon" || im.sprite == null) continue;
            var tx = im.transform.parent != null ? im.transform.parent.GetComponentInChildren<TextMeshProUGUI>(false) : null;
            string t = tx != null ? tx.text.Trim() : "";
            rew.Add((im.sprite, t.StartsWith("+") || t.Length == 0 ? t : "+" + t));
        }
        if(rew.Count > 0) {
            var ws = new float[rew.Count]; float total = 0f;
            for(int i = 0; i < rew.Count; i++) { ws[i] = 1.5f + 6f + 20f + 5f + MeasureG(rew[i].t, 13f) + 12f + 1.5f; total += ws[i] + (i > 0 ? 8f : 0f); }
            float x = 180f - total / 2f;
            for(int i = 0; i < rew.Count; i++) {
                Plate(s, "rs_chip", x, 401f - 16.5f, ws[i], 33f, 0f);
                var ic = PxAt("Icon", s, x + 7.5f + 10f, 401f, 20f, 20f).gameObject.AddComponent<Image>();
                ic.sprite = rew[i].sp; ic.preserveAspect = true; ic.raycastTarget = false;
                PxTextG(s, rew[i].t, x + 32.5f, 401f, 13f, Color.white, 1.4f, TextAlignmentOptions.Left);
                x += ws[i] + 8f;
            }
        } else if(win) PxTextG(s, "이미 넘은 스테이지 · 보상 없음", 180f, 401f, 11f, Hex("#9fb0d8"), 1f);

        // 막대 · 아래 글 (원래 시간 막대를 따라가요)
        Plate(s, "rs_bar_bg", 90f, 440f, 180f, 5f, 0f);
        var fill = Plate(s, "ap2_bar_fill", 90f, 440f, 180f, 5f, 0f); fill.color = Hex(win ? "#6fb6ff" : "#ff8a8a");
        var cd = PxTextG(s, "", 180f, 458f, 10.5f, Hex("#cfd8ff"), 1f);
        var frt = fill.rectTransform; float w0 = frt.sizeDelta.x;
        while(tab != null && tab.activeInHierarchy) {
            float max = slider != null ? Mathf.Max(0.01f, slider.maxValue) : 1f, v = slider != null ? Mathf.Clamp(slider.value, 0f, max) : 0f;
            frt.sizeDelta = new Vector2(w0 * v / max, frt.sizeDelta.y);
            int sec = Mathf.Max(1, Mathf.CeilToInt(v));
            cd.text = win ? $"다음 스테이지까지 {sec}초" : $"{sec}초 뒤 다시 시작해요";
            yield return null;
        }
        if(rsLayer != null) Destroy(rsLayer.gameObject);
        rsLayer = null; rsRoutine = null;
    }

    // ---- 행성 · 던전 결과 창 = 위쪽은 원정 A 그대로 + 버튼 A (2026-12-02 사용자 "A 좋다", previews/new/result_btn_abc.png A · tools/ui_preview/result_btn_preview.js)
    //  원래 창(PopupDim_Play_Result_Victory / Defeat)의 자식은 투명하게 (이름이 Popup 으로 시작하는 광고 안내 창은 그대로 보여요) · 우리 버튼은 원래 버튼 onClick 을 그대로 불러요
    //  | 것 | px | 색 · 글 |
    //  | 광고 버튼 (원래 Ads 가 켜져 있을 때만) | (90, 440) 180 × 36 | ap_btn_gold · ▶ ItemIcon_Video 18 + 5 + "광고 보고 보상 2배" 13 외곽선 |
    //  | 행성 버튼 | 위 494 · 100 × 44 · 왼쪽 24 / 130 / 236 | 모험 종료 ap_btn_gray · 재시도 ap_btn_blue · 다음 모험 ap_btn_gold (실패 · 마지막 맵이면 회색 55%, 안 눌림) · 14 외곽선 |
    //  | 던전 버튼 | (110, 460) 140 × 44 | ap_btn_blue "계속하기" 16 외곽선 |
    public static void ShowTabResult(bool win, GameObject tab, string line, bool planet)
    {
        if(tab == null || Tuning.Get("result_new", 1f) <= 0f) return;
        if(rsInst == null) rsInst = FindAnyObjectByType<RemasterUI>();
        if(rsInst == null) return;
        foreach(Transform ch in tab.transform) {
            var cg = ch.GetComponent<CanvasGroup>(); if(cg == null) cg = ch.gameObject.AddComponent<CanvasGroup>();
            bool keep = ch.name.StartsWith("Popup");
            cg.alpha = keep ? 1f : 0f; cg.blocksRaycasts = keep; cg.interactable = keep;
        }
        if(rsInst.rsRoutine != null) rsInst.StopCoroutine(rsInst.rsRoutine);
        if(rsInst.rsLayer != null) Destroy(rsInst.rsLayer.gameObject);
        rsInst.rsRoutine = rsInst.StartCoroutine(rsInst.RsTabRun(win, tab, line, planet));
    }

    // 보상 칸 = 'Price' 아래 켜진 칸마다 (이름에 Icon 이 든 그림 + 숫자 글)
    static List<(Sprite sp, TextMeshProUGUI tx)> RsSlots(GameObject tab)
    {
        var list = new List<(Sprite, TextMeshProUGUI)>();
        foreach(var tr in tab.GetComponentsInChildren<Transform>(false)) {
            if(tr.name != "Price" && tr.name != "ItemFrame02_Basic") continue;
            foreach(Transform slot in tr) {
                if(!slot.gameObject.activeSelf) continue;
                Image icon = null;
                foreach(var im in slot.GetComponentsInChildren<Image>(false)) if(im.sprite != null && im.name.IndexOf("Icon", System.StringComparison.OrdinalIgnoreCase) >= 0) { icon = im; break; }
                var tx = slot.GetComponentInChildren<TextMeshProUGUI>(false);
                if(icon != null && tx != null) list.Add((icon.sprite, tx));
            }
        }
        return list;
    }

    IEnumerator RsTabRun(bool win, GameObject tab, string line, bool planet)
    {
        yield return null;   // 원래 코드가 보상 칸을 채운 뒤
        if(tab == null || !tab.activeInHierarchy) yield break;
        MapFont();
        rsLayer = Stretch("ResultA", modalRoot);
        var cv = rsLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("result_sort", 450f));
        rsLayer.gameObject.AddComponent<GraphicRaycaster>();
        var fit = rsLayer.gameObject.AddComponent<RemasterWidthFit>();
        Stretch("Dim", rsLayer).gameObject.AddComponent<Image>().color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.45f);   // 뒤 화면 누르기도 막아요
        var frame = Rect("Frame", rsLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var s = PxBox("Sheet", frame, 0f, 0f, 360f, 780f);
        if(win) { RsImg(s, "Image_Bagde_Wing1", 90.7f, 158f, 178.7f, 149.7f, false); RsImg(s, "Image_Bagde_Wing2", 130.7f, 222.5f, 98.7f, 76f, false); }
        else RsImg(s, "Image_Badge_Skull", 82f, 181f, 187.3f, 109.7f, false);
        RsImg(s, win ? "Title_Ribbon01_Sky" : "Title_Ribbon04_Red", 65f, 290f, 230f, 47.7f, true);
        PxTextG(s, win ? "승리" : "실패", 180f, 312f, 24f, Color.white, 2f);
        PxTextG(s, line, 180f, 362f, 14f, win ? Color.white : Hex("#ff8a8a"), 1.4f);

        // 보상 칩 (광고 2배를 보면 숫자가 바뀌어서 바뀔 때마다 다시 그려요)
        RectTransform chips = null; string shown = null;
        System.Action drawChips = () => {
            var slots = RsSlots(tab);
            string key = ""; foreach(var sl in slots) key += sl.tx.text + "|";
            if(key == shown) return;
            shown = key;
            if(chips != null) Destroy(chips.gameObject);
            chips = PxBox("Chips", s, 0f, 0f, 360f, 780f);
            var ws = new float[slots.Count]; float total = 0f;
            for(int i = 0; i < slots.Count; i++) { string t = "+" + slots[i].tx.text.Trim().TrimStart('+'); ws[i] = 1.5f + 6f + 20f + 5f + MeasureG(t, 13f) + 12f + 1.5f; total += ws[i] + (i > 0 ? 8f : 0f); }
            float x = 180f - total / 2f;
            for(int i = 0; i < slots.Count; i++) {
                string t = "+" + slots[i].tx.text.Trim().TrimStart('+');
                Plate(chips, "rs_chip", x, 401f - 16.5f, ws[i], 33f, 0f);
                var ic = PxAt("Icon", chips, x + 17.5f, 401f, 20f, 20f).gameObject.AddComponent<Image>();
                ic.sprite = slots[i].sp; ic.preserveAspect = true; ic.raycastTarget = false;
                PxTextG(chips, t, x + 32.5f, 401f, 13f, Color.white, 1.4f, TextAlignmentOptions.Left);
                x += ws[i] + 8f;
            }
        };
        drawChips();

        // 버튼 (원래 버튼 onClick 을 불러요)
        Button Orig(string n) { foreach(var b in tab.GetComponentsInChildren<Button>(true)) if(b.name == n && b.transform.parent == tab.transform) return b; return null; }
        System.Action<Button> press = b => { if(b != null && b.gameObject.activeInHierarchy && b.interactable) b.onClick.Invoke(); };
        RectTransform adRoot = null; Button adBtn = null;
        if(planet) {
            adBtn = Orig("Ads");
            if(adBtn != null) {
                adRoot = PxBox("Ad", s, 0f, 0f, 360f, 780f);
                Plate(adRoot, "ap_btn_gold", 90f, 440f, 180f, 36f, 4f);
                float tw = MeasureG("광고 보고 보상 2배", 13f), bx = 180f - (18f + 5f + tw) / 2f;
                var vi = PxAt("Video", adRoot, bx + 9f, 458f, 18f, 18f).gameObject.AddComponent<Image>(); vi.sprite = Skin("ItemIcon_Video"); vi.preserveAspect = true; vi.raycastTarget = false;
                RlBold(PxTextG(adRoot, "광고 보고 보상 2배", bx + 23f, 458f, 13f, Color.white, 1.4f, TextAlignmentOptions.Left), AugBtnOl);
                MdHit(adRoot, 90f, 440f, 180f, 36f, () => press(adBtn));
            }
            var back = Orig("BackToVillage"); var re = Orig("Restart"); var next = Orig("NextStage");
            bool nextOn = next != null && next.interactable;
            RsBtn(s, "ap_btn_gray", 24f, "모험 종료", true, () => press(back));
            RsBtn(s, "ap_btn_blue", 130f, "재시도", true, () => press(re));
            RsBtn(s, nextOn ? "ap_btn_gold" : "ap_btn_gray", 236f, "다음 모험", nextOn, () => press(next));
        } else {
            var cont = Orig("Button_124_Blue");
            Plate(s, "ap_btn_blue", 110f, 460f, 140f, 44f, 4f);
            RlBold(PxTextG(s, "계속하기", 180f, 482f, 16f, Color.white, 1.6f), AugBtnOl);
            MdHit(s, 110f, 460f, 140f, 44f, () => press(cont));
        }
        StartCoroutine(SlideIn(s));

        while(tab != null && tab.activeInHierarchy) {
            drawChips();
            if(adRoot != null) adRoot.gameObject.SetActive(adBtn != null && adBtn.gameObject.activeSelf);
            // 원래 광고 안내 창(Popup_*)이 떠 있으면 우리 창을 잠깐 숨겨요 (그 창이 우리 층 아래라서)
            bool popup = false; foreach(Transform ch in tab.transform) if(ch.name.StartsWith("Popup") && ch.gameObject.activeSelf) popup = true;
            if(rsLayer != null && rsLayer.gameObject.activeSelf == popup) rsLayer.gameObject.SetActive(!popup);
            yield return null;
        }
        if(rsLayer != null) Destroy(rsLayer.gameObject);
        rsLayer = null; rsRoutine = null;
    }

    void RsBtn(Transform s, string plate, float x, string t, bool on, UnityEngine.Events.UnityAction act)
    {
        var p = Plate(s, plate, x, 494f, 100f, 44f, 4f);
        var tx = PxTextG(s, t, x + 50f, 516f, 14f, on ? Color.white : Hex("#c8d0e6"), 1.4f);
        RlBold(tx, AugBtnOl);
        if(!on) { p.color = new Color(1f, 1f, 1f, 0.55f); tx.alpha = 0.55f; return; }
        MdHit(s, x, 494f, 100f, 44f, act);
    }

    Image RsImg(Transform s, string name, float x, float y, float w, float h, bool sliced)
    {
        var img = PxBox(name, s, x, y, w, h).gameObject.AddComponent<Image>();
        img.sprite = Resources.Load<Sprite>("ResultUI/" + name);
        img.raycastTarget = false;
        if(sliced) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
        return img;
    }
}
