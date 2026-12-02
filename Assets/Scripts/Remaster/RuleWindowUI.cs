using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 규칙 카드 창 A (2026-12-02 사용자 "규칙 카드 UI는 A로해줘") — 신의 관문 보상: 규칙 2장 중 1장 · [받지 않기] · 30초 안 고르면 받지 않음
//  (같은 날 사용자 "30초 대기로 하고 자리를 비웠을 때는 선택 안 되게" — 보류 칸은 일부러 미루는 악용이 돼서 없앴어요. 대가가 있어서 자동으로 받지 않아요)
//  미리보기 = previews/used/rule_window_A_single.png (tools/ui_preview/rule_window_preview.js single)
//   자리 = previews/used/rule_window_A_measure.json (크롬에서 잰 값). 판 그림 = render_sprites.js (rw_card · ap2_sel · ap2_tile_gold · ap_btn_gold / ap_btn_gray · ap2_bar_*)
//  폰 360 × 780 px (1px = 3 단위):
//  | 것 | px | 색 · 글 |
//  |---|---|---|
//  | 어둡게 | 화면 전체 | rgba(5,7,26,.66) (고르기 창과 같음) |
//  | 제목 "규칙 카드" | 가운데 y 163 | 22 흰색 외곽선 2 |
//  | 부제 | 가운데 y 191 | 11 #cfd8ff "신의 관문 보상 · 2장 중 1장 · 받지 않아도 돼요" |
//  | 카드 | 왼쪽 14 · 폭 332 · 위 214 · 높이 128 (글이 넘치면 늘어나요) · 사이 14 | rw_card (#5a4214→#3a2a0c · 남색 테두리 2.5 · 둥글기 16) · 고른 카드 = ap2_sel (빨간 테두리 3 #ff5a5a) |
//  | 그림 칸 | 카드 + 14.5 (테두리 2.5 + 여백 12) · 52 | ap2_tile_gold (#ffd23f 테두리 2) · 그림 36.4 |
//  | 글 칸 | 왼쪽 = 카드 + 77.5 (14.5 + 52 + 사이 11) · 위 = 카드 + 14.5 · 폭 최대 240 | 줄 사이 3 (넘치면 글을 줄여요) |
//  |  이름 | 줄 높이 19.375 | 15.5 #ffe07a 외곽선 1.6 |
//  |  좋은 점 (줄마다) | 13.125 | 10.5 흰색 |
//  |  가르는 선 | 위 3 + 1 + 아래 3 = 7 · 폭 = 가장 긴 글 줄 | 흰색 15% |
//  |  대가 (줄마다) | 13.125 | 10.5 #ff8a8a |
//  |  작은 줄 | 11.25 | 9 #9fb0d8 ("실드 규칙 · 한 판 1장" · "함께 불가: …") |
//  | [받기] | 150 × 42 · 왼쪽 105 · 위 = 마지막 카드 밑 + 36 (카드가 128 이면 520) | 고르면 ap_btn_gold · 안 고르면 ap_btn_gray · 18 (외곽선 AugBtnOl) |
//  | 받지 않기 | 가운데 y = 받기 위 + 63 (583) | 11.5 #cfd8ff 외곽선 1 · 누르는 칸 120 × 26 |
//  | 시간 막대 | 왼쪽 70 · 폭 220 · 높이 5 · 위 = 받기 위 + 82 (602) | ap2_bar_bg + 노랑 #ffd23f |
//  | 시간 글 | 가운데 y = 받기 위 + 102.5 (622.5) | 9.5 #9fb0d8 "N초 뒤 받지 않고 넘어가요" |
//  rule_window_a 0 = 예전 임시 (증강 고르기 창의 규칙 모드, AugPickUI.ShowRuleOfferOld)
public partial class RemasterUI
{
    RectTransform rwLayer;
    Coroutine rwRoutine;
    public bool RuleWindowOpen => rwLayer != null;

    // 규칙 카드 그림 — 카드 그림 52장 고르기 전 임시 (게임에 있는 아이템 그림 · 미리보기: 유리 대포 = ItemIcon_Damage · 난사 = ItemIcon_Energy_Blue)
    static string RuleIcon(string id)
    {
        switch(id) {
            case "glasscannon": return "ItemIcon_Damage";
            case "onestrike": return "Icon_Sword02";
            case "barrage": return "ItemIcon_Energy_Blue";
            case "chaos": return "ItemIcon_Money_Coin";
            case "elite": return "ItemIcon_Badge_Crown";
            case "scales": return "PictoIcon_Boss";
            case "bossrush": return "ItemIcon_Trophy_Gold";
            case "timecompress": return "Icon_Timer";
            case "twinstar": return "ItemIcon_Star_Gold";
            case "forbidden": return "ItemIcon_Book_1_Purple";
            case "extraarms": return "ItemIcon_Gear_Sword";
            case "onewell": return "ItemIcon_Gem_Diamond_Purple";
            case "omnivore": return "ItemIcon_Clover_Green";
            case "berserker": return "ItemIcon_Skull";
            case "laststar": return "ItemIcon_Star_Red";
            case "hourglass": return "PictoIcon_Clock_1";
        }
        return AugmentDefs.TagPic(AugTag.Rule);
    }

    // 카드 아래 작은 줄: 실드 규칙 (한 판 1장) · 함께 가질 수 없는 규칙
    static string RuleNote(AugmentDef d)
    {
        if(Array.IndexOf(AugmentDefs.ShieldRules, d.id) >= 0) return "실드 규칙 · 한 판 1장";
        foreach(var o in AugmentDefs.All)
            if(o.tag == AugTag.Rule && o.id != d.id && Array.IndexOf(AugmentDefs.ShieldRules, o.id) < 0 && AugmentDefs.RuleExclusiveWith(d.id, o.id)) return "함께 불가: " + o.name;
        return "";
    }

    public void ShowRuleOffer(List<AugmentDef> defs, Action<int> onAccept, Action onDecline)
    {
        if(Tuning.Get("rule_window_a", 1f) <= 0f) { ShowRuleOfferOld(defs, onAccept, onDecline); return; }
        MapFont();
        if(rwRoutine != null) { StopCoroutine(rwRoutine); rwRoutine = null; }
        if(rwLayer != null) { Destroy(rwLayer.gameObject); rwLayer = null; openModals = Mathf.Max(0, openModals - 1); MdHideFor(false); }
        rwLayer = Stretch("RuleWindow", modalRoot);
        var cv = rwLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("aug_pick_sort", 500f));
        rwLayer.gameObject.AddComponent<GraphicRaycaster>();
        Stretch("Dim", rwLayer).gameObject.AddComponent<Image>().color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.66f);
        var fit = rwLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", rwLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var s = PxBox("Sheet", frame, 0f, 0f, 360f, 780f);
        openModals++;
        MdHideFor(true);

        bool done = false;
        int picked = -1;
        Action close = () => {
            if(rwRoutine != null) { StopCoroutine(rwRoutine); rwRoutine = null; }
            if(rwLayer != null) Destroy(rwLayer.gameObject);
            rwLayer = null;
            MdHideFor(false);
            openModals = Mathf.Max(0, openModals - 1);
            RefreshHUD();
        };
        Action<int> accept = i => { if(done) return; done = true; close(); onAccept?.Invoke(i); };
        Action decline = () => { if(done) return; done = true; close(); onDecline?.Invoke(); };

        // 제목 · 부제
        PxTextG(s, "규칙 카드", 180f, 163f, 22f, Color.white, 2f);
        PxTextG(s, "신의 관문 보상", 180f, 191f, 11f, Hex("#cfd8ff"), 0f);   // 12-02 사용자 "그냥 신의 관문 보상으로"

        int n = Mathf.Min(2, defs.Count);
        var sel = new GameObject[n];
        Image takeImg = null; TextMeshProUGUI takeTx = null;
        Action<int> pick = idx => {
            if(done) return;
            picked = idx;
            for(int k = 0; k < n; k++) sel[k].SetActive(k == picked);
            if(takeImg != null) { takeImg.sprite = MapSprite("ap_btn_gold"); takeTx.color = Color.white; }
        };

        const float TW = 240f, GAP = 3f;
        float y = 214f;
        for(int i = 0; i < n; i++) {
            var d = defs[i];
            int idx = i;
            // 글 줄 (줄 높이 = 글 크기 × 1.25, 미리보기 line-height 1.25) · 가르는 선 = null
            var rows = new List<(string t, float size, Color c, float ow)>();
            rows.Add((d.name, 15.5f, Hex("#ffe07a"), 1.6f));
            foreach(var g in (d.describe(1) ?? "").Split('\n')) if(g.Length > 0) rows.Add((g, 10.5f, Color.white, 0f));
            if(!string.IsNullOrEmpty(d.cost)) {
                rows.Add((null, 0f, Color.clear, 0f));
                foreach(var c in d.cost.Split('\n')) if(c.Length > 0) rows.Add((c, 10.5f, Hex("#ff8a8a"), 0f));
            }
            string note = RuleNote(d);
            if(note.Length > 0) rows.Add((note, 9f, Hex("#9fb0d8"), 0f));
            float contentH = 0f, colW = 0f;
            for(int k = 0; k < rows.Count; k++) {
                contentH += (rows[k].t == null ? 7f : rows[k].size * 1.25f) + (k > 0 ? GAP : 0f);
                if(rows[k].t != null) colW = Mathf.Max(colW, Mathf.Min(TW, MeasureG(rows[k].t, rows[k].size)));
            }
            float ch = Mathf.Max(128f, contentH + 29f);

            // 판 · 누르기 · 고른 테두리
            Plate(s, "rw_card", 14f, y, 332f, ch, 0f);
            MdHit(s, 14f, y, 332f, ch, () => pick(idx));
            var selImg = Plate(s, "ap2_sel", 14f, y, 332f, ch, 0f);
            selImg.gameObject.SetActive(false);
            sel[i] = selImg.gameObject;
            // 그림 칸
            Plate(s, "ap2_tile_gold", 28.5f, y + 14.5f, 52f, 52f, 0f);
            var ic = PxAt("Icon", s, 28.5f + 26f, y + 14.5f + 26f, 36.4f, 36.4f).gameObject.AddComponent<Image>();
            ic.sprite = AwIcon(d) ?? Skin(RuleIcon(d.id)) ?? Skin(AugmentDefs.TagPic(AugTag.Rule));   // 새 아이콘 (AugIconV3) 먼저
            ic.preserveAspect = true; ic.raycastTarget = false;
            // 글
            float ty = y + 14.5f, tx = 14f + 77.5f;
            for(int k = 0; k < rows.Count; k++) {
                if(k > 0) ty += GAP;
                var r = rows[k];
                if(r.t == null) {
                    Plate(s, "tb_white", tx, ty + 3f, colW, 1f, 0f).color = new Color(1f, 1f, 1f, 0.15f);
                    ty += 7f;
                    continue;
                }
                float h = r.size * 1.25f;
                PxTextG(s, r.t, tx, ty + h / 2f, AwFit(r.t, r.size, TW), r.c, r.ow, TextAlignmentOptions.Left);
                ty += h;
            }
            y += ch + 14f;
        }
        float btnY = y - 14f + 36f;

        // [받기] (안 고르면 회색) · 받지 않기 · 시간 막대
        takeImg = Plate(s, "ap_btn_gray", 105f, btnY, 150f, 42f, 4f);
        takeTx = PxTextG(s, "받기", 180f, btnY + 21f, 18f, Hex("#c8d0e6"), 1.6f);
        RlBold(takeTx, AugBtnOl);   // 고르기 창 [받기] 와 같은 외곽선 (12-02 사용자 "얘도 좀 굵어")
        MdHit(s, 105f, btnY, 150f, 42f, () => { if(picked >= 0) accept(picked); });
        PxTextG(s, "받지 않기", 180f, btnY + 63f, 11.5f, Hex("#cfd8ff"), 1f);
        MdHit(s, 120f, btnY + 50f, 120f, 26f, () => decline());
        Plate(s, "ap2_bar_bg", 70f, btnY + 82f, 220f, 5f, 0f);
        var fill = Plate(s, "ap2_bar_fill", 70f, btnY + 82f, 220f, 5f, 0f); fill.color = Hex("#ffd23f");
        var cd = PxTextG(s, "", 180f, btnY + 102.5f, 9.5f, Hex("#9fb0d8"), 0f);

        StartCoroutine(SlideIn(s));
        rwRoutine = StartCoroutine(RwCountdown(fill.rectTransform, cd, decline));
    }

    // rule_auto_seconds (30초) 뒤 받지 않음 — 고른 카드가 있어도 (규칙은 대가가 있어서 자동으로 받지 않아요). 광고가 떠 있는 동안은 멈춰요
    IEnumerator RwCountdown(RectTransform fill, TextMeshProUGUI cd, Action timeout)
    {
        float total = Mathf.Max(3f, Tuning.Get("rule_auto_seconds", 30f)), left = total;
        float w0 = fill.sizeDelta.x;
        while(left > 0f) {
            var am = AdmobManager.Instance;
            if(am != null && am.AdShowing) { yield return null; continue; }
            if(fill != null) fill.sizeDelta = new Vector2(Mathf.Max(0f, w0 * left / total), fill.sizeDelta.y);
            if(cd != null) cd.text = $"{Mathf.CeilToInt(left)}초 뒤 받지 않고 넘어가요";
            left -= Time.unscaledDeltaTime;
            yield return null;
        }
        rwRoutine = null;
        timeout?.Invoke();
    }
}
