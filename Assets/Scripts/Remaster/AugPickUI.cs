using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 증강 고르기 카드 A (2026-11-28 사용자 "A 좋다" = previews/used/aug_pick_abc_A선택.png · aug_pick_A_single.png · tools/ui_preview/aug_pick_preview.js)
// 미리보기 px (폰 360 × 780, 1px = 3 단위) 그대로:
//  제목 "증강 고르기" 22 (가운데 y 105) · "하나를 골라요 · 리롤 N" 11 #cfd8ff (y 129)
//  카드 332 × 154 (왼쪽 14, 위 150 / 314 / 478) — 등급 바탕 ap_card_* · 고른 카드 = 빨간 테두리 ap_sel + "선택" 딱지 (-3, -12)
//   안쪽 12.5: 줄 1 (가운데 27.5) = [계열 그림 14 + 이름 10] 알약 ap_chip(계열 색) · 등급 10 (등급 색) · 오른쪽 리롤 ↻ 30 (ap_reroll_on / off)
//   줄 2 (위 49.5) = 그림 칸 62 ap_tile_* · 이름 15 (골드 = #ffe07a) + NEW(#7dff9a) / ★a → ★b(#ffd23f) 11 · 설명 10.5 #e6efff (줄 14)
//   줄 3 (위 118.5, 높이 23) = 세트 줄: 세트가 켜지면 초록 (ap_set_on, #7dff9a "저주 3 → 4개 · 세트 켜짐: …"), 아니면 어두운 판 (#9fb0d8)
//  [받기] 150 × 42 (가운데, 위 654) — 안 골랐으면 회색 · 아래 시간 막대 (40 ~ 320, 위 706, 노랑) + "N초 뒤 …" 9.5 #9fb0d8
// aug_pick_a 0 이면 예전 카드
public partial class RemasterUI
{
    RectTransform apLayer, apSheet;
    Coroutine apRoutine;

    bool ShowPullA(List<AugmentDef> defs, List<int> newLevels, List<bool> rerolled, string rerollLabel, Action<int> onAccept, Action<int> onReroll)
    {
        if(Tuning.Get("aug_pick_a", 1f) <= 0f) return false;
        if(defs.Count > 3) return false;   // 카드 A 는 3장 자리만 있어요 (aug_choices 를 4 이상으로 올리면 예전 카드로, 2026-11-28 점검)
        MapFont();
        bool first = apLayer == null;
        if(first) {
            apLayer = Stretch("AugPick", modalRoot);
            // 맨 위에 그려요: 아래 서랍(자동·모험·올리기)·아래 메뉴가 고르기 화면 위로 보였어요 (2026-11-28 화면 비교 shot_req_44)
            var apCv = apLayer.gameObject.AddComponent<Canvas>(); apCv.overrideSorting = true; apCv.sortingOrder = Mathf.RoundToInt(Tuning.Get("aug_pick_sort", 500f));
            apLayer.gameObject.AddComponent<GraphicRaycaster>();
            var dimRt = Stretch("Dim", apLayer);
            dimRt.gameObject.AddComponent<Image>().color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.62f);
            var fit = apLayer.gameObject.AddComponent<RemasterWidthFit>();
            var frame = Rect("Frame", apLayer, new Vector2(1080, 2340), Vector2.zero);
            fit.target = frame; fit.Apply();
            // 2026-11-30 사용자 "이거 좀만 올려 줘" (스크린샷: 시간 막대 · 안내 글이 아래 메뉴에 붙어 가려짐) → 판 전체를 aug_pick_up px (기본 24) 위로
            //  받기 654 → 630 · 막대 706 → 682 · 글 722 → 698 (아래 메뉴 윗선 710 위)
            apSheet = PxBox("Sheet", frame, 0f, -Tuning.Get("aug_pick_up", 24f), 360f, 780f);
            openModals++;
            // 아래 서랍(자동·x1·원정·모험·올리기)은 어두운 막 너머로 비쳐 보여서 고르는 동안 숨겨요 (미리보기 A 엔 없어요, 2026-11-28 화면 비교 shot_req_45)
            MdHideFor(true);
        }
        foreach(Transform ch in apSheet) Destroy(ch.gameObject);
        if(apRoutine != null) StopCoroutine(apRoutine);
        var s = apSheet;
        bool done = false;
        int picked = -1;
        Action close = () => {
            if(apLayer != null) Destroy(apLayer.gameObject);
            apLayer = null; apSheet = null;
            MdHideFor(false);
            openModals = Mathf.Max(0, openModals - 1);
            RefreshHUD();
        };
        Action<int> accept = idx => {
            if(done) return;
            done = true;
            if(apRoutine != null) StopCoroutine(apRoutine);
            close();
            onAccept?.Invoke(Mathf.Clamp(idx, 0, defs.Count - 1));
        };

        PxTextG(s, mgr.InPlanetRun ? $"레벨 업! Lv.{mgr.PlanetLevel}" : "증강 고르기", 180f, 105f, 22f, Color.white, 2f);
        PxTextG(s, "하나를 골라요" + (string.IsNullOrEmpty(rerollLabel) ? "" : " · " + rerollLabel), 180f, 129f, 11f, Hex("#cfd8ff"), 0f);

        int n = Mathf.Min(3, defs.Count);
        var sel = new GameObject[n];
        for(int i = 0; i < n; i++) {
            var d = defs[i];
            int lv = i < newLevels.Count ? newLevels[i] : 1;
            int idx = i;
            float cx = 14f, cy = 150f + i * 164f;
            bool weaponCard = d.grantWeapon != SideWeapon.None;
            string gk = d.grade == AugGrade.Gold ? "gold" : d.grade == AugGrade.Prism ? "prism" : "silver";
            var bg = Plate(s, "ap_card_" + gk, cx, cy, 332f, 154f, 0f);
            if(weaponCard) bg.color = new Color(0.55f, 1f, 1f);   // 추가 무기 카드 = 청록 빛
            bg.raycastTarget = true;
            float ix = cx + 12.5f, iy = cy + 12.5f;
            // 줄 1: 계열 알약 · 등급 · 리롤
            AugTag tag = d.tag;
            string tname = weaponCard ? "추가 무기" : d.fusion >= 0 ? "합체" : AugmentDefs.TagName(tag);
            Color tcol = weaponCard ? new Color(1f, 0.45f, 0.12f) : AugmentDefs.TagColor(tag);
            float tw = MeasureG(tname, 10f);
            // 계열 알약 (2026-11-28 사용자 "이거 UI 만 좀 수정"): 어두운 바탕 + 계열 색 테두리 + 그림 13 (색 네모 없이) + 흰 글
            //  테두리 1.5 · 왼쪽 여백 4 · 그림 13 · 사이 3 · 글 · 오른쪽 여백 7
            float chipW = 1.5f + 4f + 13f + 3f + tw + 7f + 1.5f, chipY = iy + 15f - 9.5f;
            Plate(s, "ap_chip_bg", ix, chipY, chipW, 19f, 0f);
            Plate(s, "ap_chip_ring", ix, chipY, chipW, 19f, 0f).color = tcol;
            var tic = PxAt("TagIcon", s, ix + 5.5f + 6.5f, chipY + 9.5f, 13f, 13f).gameObject.AddComponent<Image>();
            tic.sprite = Skin(weaponCard ? "ItemIcon_Gear_Sword" : AugmentDefs.TagPic(tag)); tic.preserveAspect = true; tic.raycastTarget = false;
            PxTextG(s, tname, ix + 5.5f + 13f + 3f, chipY + 9.5f, 10f, Color.white, 1f, TextAlignmentOptions.Left);
            string gname = AugmentDefs.GradeName(d.grade);
            PxTextG(s, gname, ix + chipW + 6f, chipY + 9.5f, 10f, AugmentDefs.GradeColor(d.grade), 1f, TextAlignmentOptions.Left);
            bool used = i < rerolled.Count && rerolled[i];
            Plate(s, used ? "ap_reroll_off" : "ap_reroll_on", cx + 332f - 12.5f - 30f, iy, 30f, 30f, 2f);
            if(!used) MdHit(s, cx + 332f - 12.5f - 34f, iy - 4f, 38f, 38f, () => { if(!done) onReroll?.Invoke(idx); });
            // 줄 2: 그림 칸 · 이름 · NEW/★ · 설명
            float ry = iy + 30f + 7f;
            Plate(s, "ap_tile_" + gk, ix, ry, 62f, 62f, 0f);
            var sp = weaponCard ? Skin("ItemIcon_Gear_Sword") : AwIcon(d);
            if(sp == null) sp = Skin(AugmentDefs.TagPic(tag));
            var ic = PxAt("Icon", s, ix + 31f, ry + 31f, 41f, 41f).gameObject.AddComponent<Image>();
            ic.sprite = sp; ic.preserveAspect = true; ic.raycastTarget = false;
            float tx = ix + 62f + 10f;
            string nm = weaponCard ? AugmentDefs.WeaponName(d.grantWeapon) : d.name;
            float nsz = Mathf.Min(15f, 15f * 160f / Mathf.Max(1f, MeasureG(nm, 15f)));
            PxTextG(s, nm, tx, ry + 10f, nsz, d.grade == AugGrade.Gold ? Hex("#ffe07a") : Color.white, 1.6f, TextAlignmentOptions.Left);
            bool isNew = lv <= 1;
            string lvs = isNew ? "NEW" : $"★{lv - 1} → ★{lv}";
            PxTextG(s, lvs, tx + MeasureG(nm, nsz) + 6f, ry + 11f, 11f, isNew ? Hex("#7dff9a") : Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Left);
            string desc = weaponCard ? "두 번째 무기로 바로 같이 쏴요\n이 행성에서만 · 고르면 더는 안 나와요" : d.describe(lv);
            var dt = PxTextG(s, desc, tx, ry + 21f + 21f, 10.5f, Hex("#e6efff"), 0f, TextAlignmentOptions.Left, 332f - 25f - 72f);
            dt.rectTransform.sizeDelta = new Vector2((332f - 25f - 72f) * K, 42f * K);
            dt.textWrappingMode = TextWrappingModes.Normal; dt.overflowMode = TextOverflowModes.Ellipsis;
            dt.alignment = TextAlignmentOptions.TopLeft; dt.lineSpacing = -6f;
            // 줄 3: 세트 줄
            string line; bool on = false;
            if(weaponCard) line = "추가 무기 · 세트와 상관없어요";
            else if(d.fusion >= 0) line = $"합체 · {AugmentDefs.Fusions[d.fusion].name} 전용";
            else if(d.tag == AugTag.Weapon) line = $"무기 전용 · {AugmentDefs.WeaponName(d.requiredWeapon)}";
            else if(d.planetOnly) line = "능력치 · 이 행성에서만";
            else if(!AugmentDefs.IsMain(d.tag)) line = $"{AugmentDefs.TagName(d.tag)} · 세트 없음";
            else {
                int from = mgr.TagCount(d.tag), to = isNew ? from + 1 : from;
                string tn = AugmentDefs.TagName(d.tag);
                if(to > from && (to == 2 || to == 4 || to == 6 || to == 8)) { on = true; line = $"{tn} {from} → {to}개 · 세트 켜짐: {AugmentDefs.SynergyText(d.tag, to)}"; }
                else if(to > from) { int nx = to < 2 ? 2 : to < 4 ? 4 : to < 6 ? 6 : 8; line = to >= 8 ? $"{tn} {from} → {to}개" : $"{tn} {from} → {to}개 · {nx}개면 세트"; }
                else line = $"{tn} {from}개 그대로 (레벨만 올라요)";
            }
            float ly = ry + 62f + 7f;
            Plate(s, on ? "ap_set_on" : "ap_set_off", ix, ly, 307f, 23f, 0f);
            PxTextG(s, line, ix + 7f, ly + 11.5f, AwFit(line, 10f, 293f), on ? Hex("#7dff9a") : Hex("#9fb0d8"), on ? 1f : 0f, TextAlignmentOptions.Left);
            // 고른 표시 (빨간 테두리 + 선택 딱지)
            var selRoot = PxBox("Sel", s, 0f, 0f, 1f, 1f);
            Plate(selRoot, "ap_sel", cx, cy, 332f, 154f, 3f);
            Plate(selRoot, "ap_sel_tag", cx - 3f, cy - 12f, 40f, 18f, 0f);
            PxTextG(selRoot, "선택", cx - 3f + 20f, cy - 3f, 10f, Color.white, 1f);
            selRoot.gameObject.SetActive(false);
            sel[i] = selRoot.gameObject;
            MdHit(s, cx, cy + 40f, 332f, 114f, () => { if(done) return; picked = idx; for(int k = 0; k < n; k++) sel[k].SetActive(k == picked); apTake?.Invoke(); });
            // 카드 위쪽(리롤 줄)도 누르면 고르기 — 리롤 버튼 자리는 빼고
            MdHit(s, cx, cy, 332f - 12.5f - 40f, 40f, () => { if(done) return; picked = idx; for(int k = 0; k < n; k++) sel[k].SetActive(k == picked); apTake?.Invoke(); });
        }
        // 받기
        var takeImg = Plate(s, "ap_btn_gray", 105f, 654f, 150f, 42f, 4f);
        var takeTx = PxTextG(s, "받기", 180f, 675f, 18f, Hex("#c8d0e6"), 1.6f);
        apTake = () => { takeImg.sprite = MapSprite(picked >= 0 ? "ap_btn_green" : "ap_btn_gray"); takeTx.color = picked >= 0 ? Color.white : Hex("#c8d0e6"); };
        MdHit(s, 105f, 654f, 150f, 42f, () => { if(picked >= 0) accept(picked); });
        // 시간 막대
        Plate(s, "at_bar_bg", 40f, 706f, 280f, 6f, 0f);
        var fill = Plate(s, "at_bar_fill", 40f, 706f, 280f, 6f, 0f); fill.color = Hex("#ffd23f");
        var cd = PxTextG(s, "", 180f, 722f, 9.5f, Hex("#9fb0d8"), 0f);
        GameFontAll(s);
        RlBold(takeTx);   // [받기] 글 = 남색 외곽선 (GameFontAll 뒤에)
        if(first) StartCoroutine(SlideIn(apSheet));
        apRoutine = StartCoroutine(ApCountdown(fill.rectTransform, cd, () => picked, accept));
        return true;
    }
    Action apTake;

    // 아래 서랍 숨기기 (고르기·룰렛·환생 창이 떠 있는 동안). 여러 창이 겹쳐도 마지막 창이 닫힐 때만 다시 보여요 (2026-11-28 점검: 먼저 닫힌 창이 서랍을 다시 켰어요)
    int mdHideCount;
    void MdHideFor(bool on)
    {
        mdHideCount = Mathf.Max(0, mdHideCount + (on ? 1 : -1));
        if(mdLayer == null) return;
        var mcg = mdLayer.GetComponent<CanvasGroup>(); if(mcg == null) mcg = mdLayer.gameObject.AddComponent<CanvasGroup>();
        mcg.alpha = mdHideCount > 0 ? 0f : 1f;
    }

    IEnumerator ApCountdown(RectTransform fill, TextMeshProUGUI cd, Func<int> picked, Action<int> accept)
    {
        float total = Mathf.Max(3f, Tuning.Get("aug_auto_seconds", 15f)), left = total;
        float w0 = fill.sizeDelta.x;
        while(left > 0f) {
            if(fill != null) fill.sizeDelta = new Vector2(Mathf.Max(0f, w0 * left / total), fill.sizeDelta.y);
            if(cd != null) cd.text = picked() >= 0 ? $"{Mathf.CeilToInt(left)}초 뒤 고른 카드를 받아요" : $"{Mathf.CeilToInt(left)}초 뒤 고른 카드(없으면 첫 카드)를 받아요";
            left -= Time.unscaledDeltaTime;
            yield return null;
        }
        accept(Mathf.Max(0, picked()));
    }
}
