using System;
using System.Linq;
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
    List<AugmentDef> apDefs;   // 자동으로 받을 때 가장 좋은 카드를 고르려고 (AugmentManager.BestChoice)
    // 증강 화면 버튼 글 외곽선 굵기 배율 ([받기] · 확인 창 · 자리 비운 사이 카드) — 룰렛(rl_btn_outline)과 따로. 12-02 사용자 "얘도 좀 굵어" 1 → 0.6
    public float AugBtnOl => Tuning.Get("aug_btn_outline_mul", 0.6f);
    readonly List<TMP_Text> apRrTexts = new List<TMP_Text>();
    int apKeepPick = -1;   // 고른 카드 자리 (리롤로 다시 그려도 그대로 열어 둬요)   // 리롤 알약 글 (GameFontAll 뒤에 외곽선)
    Coroutine apRoutine;

    bool ShowPullA(List<AugmentDef> defs, List<int> newLevels, List<bool> rerolled, string rerollLabel, Action<int> onAccept, Action<int> onReroll)
    {
        if(Tuning.Get("aug_pick_a", 1f) <= 0f) return false;
        if(defs.Count > 3) return false;   // 카드 A 는 3장 자리만 있어요 (aug_choices 를 4 이상으로 올리면 예전 카드로, 2026-11-28 점검)
        apDefs = defs;
        if(Tuning.Get("aug_pick_tap", 1f) > 0f) return ShowPullTap(defs, newLevels, rerolled, rerollLabel, onAccept, onReroll);   // 2026-12-02 '누르면 자세히' (아래)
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
            tic.sprite = Skin(weaponCard ? AugmentDefs.TagPic(AugTag.Weapon) : AugmentDefs.TagPic(tag)); tic.preserveAspect = true; tic.raycastTarget = false;
            PxTextG(s, tname, ix + 5.5f + 13f + 3f, chipY + 9.5f, 10f, Color.white, 1f, TextAlignmentOptions.Left);
            string gname = AugmentDefs.GradeName(d.grade);
            PxTextG(s, gname, ix + chipW + 6f, chipY + 9.5f, 10f, AugmentDefs.GradeColor(d.grade), 1f, TextAlignmentOptions.Left);
            bool used = i < rerolled.Count && rerolled[i];
            Plate(s, used ? "ap_reroll_off" : "ap_reroll_on", cx + 332f - 12.5f - 30f, iy, 30f, 30f, 2f);
            if(!used) MdHit(s, cx + 332f - 12.5f - 34f, iy - 4f, 38f, 38f, () => { if(!done) onReroll?.Invoke(idx); });
            // 줄 2: 그림 칸 · 이름 · NEW/★ · 설명
            float ry = iy + 30f + 7f;
            Plate(s, "ap_tile_" + gk, ix, ry, 62f, 62f, 0f);
            var sp = weaponCard ? Skin(AugmentDefs.TagPic(AugTag.Weapon)) : AwIcon(d);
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
            else if(!AugmentDefs.IsMain(d.tag)) line = $"{AugmentDefs.TagName(d.tag)} · {(AugmentDefs.V3 ? "시너지" : "세트")} 없음";
            else if(AugmentDefs.V3) line = ApV3Line(d, isNew, out on);   // 증강 v3: 두 키워드 ('치명 3 → 4 · 번개 1 → 2'), '세트' 대신 '시너지'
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
        RlBold(takeTx, AugBtnOl);   // [받기] 글 = 남색 외곽선 (GameFontAll 뒤에)
        if(first) StartCoroutine(SlideIn(apSheet));
        apRoutine = StartCoroutine(ApCountdown(fill.rectTransform, cd, () => picked, accept));
        return true;
    }
    Action apTake;

    // ---- 증강 고르기 '누르면 자세히' (2026-12-02 사용자: 처음 카드 = aug_pick8 A "안 누른 모습은 A 가 제일 좋고" · 상세 = aug_pick9 C "C 좋다")
    //  미리보기 = previews/used/aug_pick9_C_single.png (tools/ui_preview/aug_pick9_preview.js C) · 판 그림 ap2_* (render_sprites.js) · 폰 360 × 780 px 그대로 (판을 위로 올리지 않아요, aug_pick_tap_up 0)
    //  제목 "증강 고르기" 22 외곽선 2 (가운데 y 109) · "눌러서 자세히 · 리롤 …" 11 #cfd8ff (y 132)
    //  카드 332 × 86 (왼쪽 14, 위 166 / 266 / 366) — ap_card_* (남색 테두리 2.5) · 고른 카드 = ap2_sel 빨간 테두리 3
    //   그림 칸 ap2_tile_* 52 (왼쪽 14.5, 세로 가운데) · 그림 36.4
    //   가운데 (왼쪽 77.5, 폭 229 - 오른쪽 칸): 이름 15.5 외곽선 1.6 (골드 #ffe07a · 프리즘 #ffc8f8) + 6 + NEW(#7dff9a) / ★a → ★b(#ffd23f) 13.5 외곽선 1.4
    //    · 아래 3 · 설명 10.5 #e6efff 줄 14.5 최대 2줄 (넘치면 …) — 이름 줄 + 설명을 카드 안 세로 가운데로
    //   오른쪽 (오른쪽 14.5): 리롤 알약 ap4_rr 높이 26 (위 12.5, 12-02 → aug_pick12 A · 아래 코드) · 아래 키워드 문장 17 (ap2_emb_bg + 키워드 색 ap2_emb_ring + 그림 11.2, 사이 2, 아래 12.5)
    //    · 시너지가 켜지는 카드는 문장 왼쪽 4 에 ap2_syn 딱지 '시너지' 9.5 (좌우 7 + 테두리 1.5)
    //  설명 판 = 누른 카드 밑 6 에 열리고 아래 카드가 내려가요 (아코디언 aug_pick11 A) · 판 디자인 = aug_pick10 B (아래 buildDetail)
    //   (예전 C = 아래 고정 어두운 판 ap2_detail — 안 써요)
    //  [받기] 150 × 42 (105, 600) 안 골랐으면 회색 · 시간 막대 ap2_bar (70 ~ 290, 위 652, 높이 5, 노랑) + "N초 뒤 자동으로 받아요" 9.5 #9fb0d8 (y 666.5)
    //  aug_auto_seconds (30초) 뒤 고른 카드(없으면 가장 좋은 카드 — BestChoice)를 받아요 — 누른다고 멈추지 않아요 (사용자 12-02)
    bool ShowPullTap(List<AugmentDef> defs, List<int> newLevels, List<bool> rerolled, string rerollLabel, Action<int> onAccept, Action<int> onReroll)
    {
        MapFont();
        bool first = apLayer == null;
        if(first) {
            apLayer = Stretch("AugPick", modalRoot);
            var apCv = apLayer.gameObject.AddComponent<Canvas>(); apCv.overrideSorting = true; apCv.sortingOrder = Mathf.RoundToInt(Tuning.Get("aug_pick_sort", 500f));
            apLayer.gameObject.AddComponent<GraphicRaycaster>();
            var dimRt = Stretch("Dim", apLayer);
            dimRt.gameObject.AddComponent<Image>().color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.66f);
            var fit = apLayer.gameObject.AddComponent<RemasterWidthFit>();
            var frame = Rect("Frame", apLayer, new Vector2(1080, 2340), Vector2.zero);
            fit.target = frame; fit.Apply();
            apSheet = PxBox("Sheet", frame, 0f, -Tuning.Get("aug_pick_tap_up", 0f), 360f, 780f);
            openModals++;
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

        // 제목 + 카드를 aug_pick_tap_dy 만큼 아래로 (2026-12-02 사용자 "가운데로 배치해 줘, 좀 올라가 있는 느낌" — 카드 밑 ~ [받기] 사이가 148 비었어요)
        //  50 = 제목 159 · 카드 216 ~ 502 (아래 빈칸 98). 설명 판이 길어 카드가 올라가야 하면 제목도 같이 올라가요 (layout)
        float apDy = Tuning.Get("aug_pick_tap_dy", 50f);
        var apTitle = PxTextG(s, apRuleMode ? "규칙 카드" : mgr.InPlanetRun ? $"레벨 업! Lv.{mgr.PlanetLevel}" : "증강 고르기", 180f, 109f + apDy, 22f, Color.white, 2f);
        var apSub = PxTextG(s, apRuleMode ? "신의 관문 보상 · 2장 중 1장 · 받지 않아도 돼요" : "눌러서 자세히" + (string.IsNullOrEmpty(rerollLabel) ? "" : " · " + rerollLabel), 180f, 132f + apDy, 11f, Hex("#cfd8ff"), 0f);

        int n = Mathf.Min(3, defs.Count);
        var sel = new GameObject[n];
        var syns = new List<(AugTag t, int to)>[n];
        var descs = new string[n];
        RectTransform detail = null;
        Image takeImg = null; TextMeshProUGUI takeTx = null;
        float synW10 = MeasureG("시너지", 9.5f) + 17f;

        var embList = new List<(string pic, Color col)>[n];
        var cardRoots = new RectTransform[n];
        float detailH = 0f;
        // 고른 카드의 설명 판 B (2026-12-02 사용자 "B 이쁘다" = previews/used/aug_pick10_abc_B선택.png · aug_pick10_B_single.png · tools/ui_preview/aug_pick10_preview.js B)
        //  판 ap3_detail (왼쪽 14, 332 × 높이 · #232a5a · 남색 테두리 2.5 · 위 광택) — 자리는 layout (누른 카드 밑 6)
        //  머리 띠 ap3_head (안쪽 2.5, 327 × 27.5 = 26 + 아래 남색 선 1.5, #1b2250): 왼쪽 12 에 ▼ ap3_tri 8 × 6 (#ff8a8a) + 6 + 이름 12.5 외곽선 1.4 + 6 + '자세히' 10 #9fb0d8
        //   (오른쪽 키워드 문장은 12-02 사용자 "바로 위에 있는데" → 뺌)
        //  본문 (여백 위 9 · 옆 13 · 아래 12): 설명 11.5 #e6efff 줄 16.1 · 시너지가 있으면 8 아래에 왼쪽 초록 띠 3 (#7dff9a, 위아래 2) + 9
        //   · 줄마다 ✓ ap3_check 14 + 6 + '수호 2개' 10.5 흰 외곽선 1 + 6 + 효과 10.5 #7dff9a 외곽선 1 (줄 사이 5)
        Action buildDetail = () => {
            if(detail != null) Destroy(detail.gameObject);
            detail = null;
            if(picked < 0 || picked >= n) return;
            var d = defs[picked];
            detail = PxBox("Detail", s, 0f, 0f, 360f, 780f);
            float iw = 332f - 5f - 26f;   // 본문 폭 301
            var dt = PxTextG(detail, descs[picked], 0f, 0f, 11.5f, Hex("#e6efff"), 0f, TextAlignmentOptions.Left, iw);
            dt.textWrappingMode = TextWrappingModes.Normal; dt.alignment = TextAlignmentOptions.TopLeft; dt.lineSpacing = 0.7f;   // 줄 16.1 (미원 11.5 기본 ≈ 16.02)
            float descH = Mathf.Max(16.1f, dt.GetPreferredValues(descs[picked], iw * K, 0f).y / K);
            int rows = syns[picked].Count;
            float synH = rows > 0 ? 8f + 4f + rows * 14f + (rows - 1) * 5f : 0f;
            // 레벨별 수치 B (2026-12-04 사용자 "도감 자세히 보기처럼 · 시너지도" → "B", previews/used/aug_pick_lv_ab_B선택.png): 시너지 아래 선 · 줄마다 '이름 [ ★1 / ★2 / ★3 ]'
            //  선 (본문 왼쪽, 시너지 아래 10) 301 × 1 흰 16% · 줄 17 (선 아래 10 부터): 이름 10.5 #cfd8ff · 값 10.5 오른쪽 (이번 ★ 금색 외곽선 1 · 가진 ★ #6f7fae · 위 ★ 흰 · 괄호 · 빗금 #6f7fae)
            int pLv = picked < newLevels.Count ? newLevels[picked] : 1;
            var lvRows = d.grantWeapon != SideWeapon.None ? new List<(string label, string[] vals, int index)>() : DxLevelRows(d, out _);
            float lvH = lvRows.Count > 0 ? 10f + 1f + 10f + lvRows.Count * 17f - 3f : 0f;
            if(lvRows.Count > 0) {   // 설명 속 레벨마다 바뀌는 숫자 금색
                var dm = DxNum.Matches(descs[picked]);
                string dsc = descs[picked];
                foreach(var r in lvRows.OrderByDescending(r => r.index)) if(r.index < dm.Count) { var m = dm[r.index]; dsc = dsc.Substring(0, m.Index) + "<color=#ffd23f>" + m.Value + "</color>" + dsc.Substring(m.Index + m.Length); }
                dt.richText = true; dt.text = dsc;
            }
            // 본문 위아래 여백 10.5 똑같이 (예전 9 · 12 — 2026-12-02 사용자 "설명 가운데로, 좀 위로 올라가 있네") · 판 높이는 그대로
            float h = 2.5f + 27.5f + 10.5f + descH + synH + lvH + 10.5f + 2.5f;
            float top = 0f;   // 판 묶음 안 좌표 (묶음 위치는 layout: 누른 카드 밑 6)
            detailH = h;
            var pl = Plate(detail, "ap3_detail", 14f, top, 332f, h, 0f);
            pl.transform.SetAsFirstSibling();
            // 머리 띠
            Plate(detail, "ap3_head", 16.5f, top + 2.5f, 327f, 27.5f, 0f);
            float hy = top + 2.5f + 13f, hx = 16.5f + 12f;
            Plate(detail, "ap3_tri", hx, hy - 3f, 8f, 6f, 0f);
            hx += 8f + 6f;
            string nm = d.grantWeapon != SideWeapon.None ? AugmentDefs.WeaponName(d.grantWeapon) : d.name;
            PxTextG(detail, nm, hx, hy, 12.5f, ApNameCol(d), 1.4f, TextAlignmentOptions.Left);
            PxTextG(detail, "자세히", hx + MeasureG(nm, 12.5f) + 6f, hy + 0.5f, 10f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
            if(lvRows.Count > 0) PxTextG(detail, $"이번에 ★{pLv}", 14f + 332f - 14f, hy + 0.5f, 10f, Hex("#ffd23f"), 1f, TextAlignmentOptions.Right);
            // (머리 띠 오른쪽 키워드 문장은 뺐어요 — 바로 위 카드에 있어서, 사용자 12-02)
            // 본문: 설명
            float bx = 14f + 2.5f + 13f, y = top + 2.5f + 27.5f + 10.5f;
            var rt = dt.rectTransform;
            rt.sizeDelta = new Vector2(iw * K, descH * K);
            rt.anchoredPosition = PxPos(bx + iw / 2f, y + descH / 2f + Tuning.Get("ap_detail_dy", 1f));   // 미원 글자는 줄 칸 위쪽에 붙어 보여서 1px 내려요
            y += descH;
            // 시너지: 왼쪽 초록 띠 + ✓ 줄
            if(rows > 0) {
                y += 8f;
                float bh = 4f + rows * 14f + (rows - 1) * 5f;
                Plate(detail, "tb_white", bx, y, 3f, bh, 0f).color = Hex("#7dff9a");
                float ry = y + 2f, rx = bx + 3f + 9f;
                foreach(var (t, to) in syns[picked]) {
                    Plate(detail, "ap3_check", rx, ry, 14f, 14f, 0f);
                    string k1 = $"{AugmentDefs.TagName(t)} {to}개";
                    float w1 = MeasureG(k1, 10.5f);
                    PxTextG(detail, k1, rx + 14f + 6f, ry + 7f, 10.5f, Color.white, 1f, TextAlignmentOptions.Left);
                    string e = AugmentDefs.SynergyText(t, to);
                    float ew = bx + iw - (rx + 20f + w1 + 6f);
                    PxTextG(detail, e, rx + 20f + w1 + 6f, ry + 7f, AwFit(e, 10.5f, ew), Hex("#7dff9a"), 1f, TextAlignmentOptions.Left);
                    ry += 14f + 5f;
                }
                y += 4f + rows * 14f + (rows - 1) * 5f;
            }
            if(lvRows.Count > 0) {
                y += 10f;
                var ln = PxBox("Line", detail, bx, y, iw, 1f).gameObject.AddComponent<Image>(); ln.color = new Color(1f, 1f, 1f, 0.16f); ln.raycastTarget = false;
                y += 1f + 10f;
                foreach(var r in lvRows) {
                    PxTextG(detail, r.label, bx, y + 7f, 10.5f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
                    string v = "[ " + string.Join(" / ", r.vals.Select((x, k) => k == pLv - 1 ? "<color=#ffd23f>" + x + "</color>" : k < pLv - 1 ? x : "<color=#ffffff>" + x + "</color>")) + " ]";
                    PxTextG(detail, v, bx + iw, y + 7f, 10.5f, Hex("#6f7fae"), 0f, TextAlignmentOptions.Right).richText = true;
                    y += 17f;
                }
            }
            GameFontAll(detail);
        };
        // 아코디언 (2026-12-02 사용자 "1번 좋아" = aug_pick11 A · previews/used/aug_pick11_ab_A선택.png · aug_pick11_A_single.png):
        //  카드 166 부터 86 + 사이 14 · 누른 카드 밑 6 에 설명 판, 아래 카드는 그만큼 내려가요. 넘치면 [받기] 위 592 에 맞춰 위로 (제목 밑 146 까지)
        Action layout = () => {
            float total = n * 86f + (n - 1) * 14f + (detail != null ? 6f + detailH : 0f);
            float y = Mathf.Max(146f, Mathf.Min(166f + apDy, 592f - total));
            // 제목 ↔ 첫 카드 57 은 그대로: 카드가 올라가면 제목도 (내려간 자리보다 아래로는 안 가요)
            float ty = Mathf.Min(109f + apDy, y - 57f);
            if(apTitle != null) apTitle.rectTransform.anchoredPosition = new Vector2(apTitle.rectTransform.anchoredPosition.x, -ty * K);
            if(apSub != null) apSub.rectTransform.anchoredPosition = new Vector2(apSub.rectTransform.anchoredPosition.x, -(ty + 23f) * K);
            for(int k = 0; k < n; k++) {
                cardRoots[k].anchoredPosition = new Vector2(0f, -y * K);
                y += 86f;
                if(k == picked && detail != null) { detail.anchoredPosition = new Vector2(0f, -(y + 6f) * K); y += 6f + detailH; }
                y += 14f;
            }
        };
        Action<int> pick = idx => {
            if(done) return;
            picked = idx;
            apKeepPick = idx;
            for(int k = 0; k < n; k++) sel[k].SetActive(k == picked);
            buildDetail();
            layout();
            if(takeImg != null) { takeImg.sprite = MapSprite("ap_btn_green"); takeTx.color = Color.white; }
        };

        for(int i = 0; i < n; i++) {
            var d = defs[i];
            int lv = i < newLevels.Count ? newLevels[i] : 1;
            int idx = i;
            bool isNew = lv <= 1;
            float cx = 14f, cy = 0f;   // 카드 묶음 안 좌표 (묶음 위치는 layout)
            var cr = PxBox("Card" + i, s, 0f, 0f, 360f, 100f);
            cardRoots[i] = cr;
            bool weaponCard = d.grantWeapon != SideWeapon.None;
            string gk = d.grade == AugGrade.Gold ? "gold" : d.grade == AugGrade.Prism ? "prism" : "silver";
            var bg = Plate(cr, "ap_card_" + gk, cx, cy, 332f, 86f, 0f);
            if(weaponCard) bg.color = new Color(0.55f, 1f, 1f);   // 추가 무기 카드 = 청록 빛
            bg.raycastTarget = true;
            MdHit(cr, cx, cy, 332f, 86f, () => pick(idx));
            // 그림 칸
            Plate(cr, "ap2_tile_" + gk, cx + 14.5f, cy + 17f, 52f, 52f, 0f);
            var sp = weaponCard ? Skin(AugmentDefs.TagPic(AugTag.Weapon)) : AwIcon(d);
            if(sp == null) sp = Skin(AugmentDefs.TagPic(d.tag));
            var ic = PxAt("Icon", cr, cx + 14.5f + 26f, cy + 17f + 26f, 36.4f, 36.4f).gameObject.AddComponent<Image>();
            ic.sprite = sp; ic.preserveAspect = true; ic.raycastTarget = false;
            // 키워드 문장 (오른쪽 아래) · 켜지는 시너지
            var embs = new List<(string pic, Color col)>();
            var embNm = new List<string>();   // 키워드 이름 (알약 F)
            syns[i] = new List<(AugTag t, int to)>();
            if(weaponCard) { embs.Add((AugmentDefs.TagPic(AugTag.Weapon), new Color(1f, 0.45f, 0.12f))); embNm.Add("무기"); }
            else if(d.tag == AugTag.Weapon || d.planetOnly) { embs.Add((AugmentDefs.TagPic(AugTag.Weapon), AugmentDefs.TagColor(AugTag.Weapon))); embNm.Add("무기"); }
            else {
                var tags = new List<AugTag> { d.tag };
                if(d.tag2.HasValue && d.tag2.Value != d.tag) tags.Add(d.tag2.Value);
                foreach(var t in tags) {
                    embs.Add((AugmentDefs.TagPic(t), AugmentDefs.TagColor(t))); embNm.Add(AugmentDefs.TagName(t));
                    if(!isNew || !AugmentDefs.IsMain(t) || !AugmentDefs.SynergyReady(t)) continue;
                    int to = mgr.TagCount(t) + 1;
                    if(Array.IndexOf(AugmentDefs.SetTiers, to) >= 0) syns[i].Add((t, to));
                }
            }
            embList[i] = embs;
            float ey = cy + 56.5f, embW, ex;
            if(Tuning.Get("kw_pill", 1f) > 0f) {
                // 키워드 이름 알약 F (2026-12-02 사용자 "F 이름 알약으로" = previews/new/keyword_badge_more.png F · tools/ui_preview/aug_icons_v3.js kw3)
                //  높이 18 (위 ey - 0.5) · ap5_pill_bg (rgba(11,16,48,.85)) + ap5_pill_ring (테두리 1.5, 키워드색) · 왼 2 + 아이콘 14.45 + 2 + 이름 9.5 외곽선 + 오른 6 · 알약 사이 3
                var pw = new float[embs.Count]; embW = 0f;
                for(int k = 0; k < embs.Count; k++) { pw[k] = 2f + 14.45f + 2f + MeasureG(embNm[k], 9.5f) + 6f; embW += pw[k] + (k > 0 ? 3f : 0f); }
                ex = cx + 317.5f - embW;
                float px = ex;
                for(int k = 0; k < embs.Count; k++) {
                    Plate(cr, "ap5_pill_bg", px, ey - 0.5f, pw[k], 18f, 0f);
                    Plate(cr, "ap5_pill_ring", px, ey - 0.5f, pw[k], 18f, 0f).color = embs[k].col;
                    var ei = PxAt("Emb", cr, px + 2f + 7.225f, ey + 8.5f, 14.45f, 14.45f).gameObject.AddComponent<Image>();
                    ei.sprite = Skin(embs[k].pic); ei.preserveAspect = true; ei.raycastTarget = false;
                    apRrTexts.Add(PxTextG(cr, embNm[k], px + 18.45f, ey + 8.5f, 9.5f, Color.white, 1f, TextAlignmentOptions.Left));   // 외곽선은 GameFontAll 뒤에 (리롤 알약 글과 같이)
                    px += pw[k] + 3f;
                }
            } else {
                embW = embs.Count * 17f + (embs.Count - 1) * 2f;
                ex = cx + 317.5f - embW;
                for(int k = 0; k < embs.Count; k++) {
                    float x = ex + k * 19f;
                    Plate(cr, "ap2_emb_bg", x, ey, 17f, 17f, 0f);
                    Plate(cr, "ap2_emb_ring", x, ey, 17f, 17f, 0f).color = embs[k].col;
                    var ei = PxAt("Emb", cr, x + 8.5f, ey + 8.5f, 11.2f, 11.2f).gameObject.AddComponent<Image>();
                    ei.sprite = Skin(embs[k].pic); ei.preserveAspect = true; ei.raycastTarget = false;
                }
            }
            // 리롤 = 알약 버튼 A (2026-12-02 사용자 "A 좋다" = previews/used/aug_pick12_abc_A선택.png · tools/ui_preview/aug_pick12_preview.js A)
            //  높이 26 · 오른쪽 14.5 · 위 12.5 · 테두리 2 + 왼 여백 7 + [↻ ap4_rr_glyph 13 | ▶ ItemIcon_Video 14 | 다이아 14] + 4 + 글 10.5 외곽선 1.2 + 오른 여백 9 + 테두리 2
            //  '리롤' (그 자리 공짜 · 주머니) · '광고' (그 자리 두 번째) · 다 하면 회색 ap4_rr_off '리롤함' (#c8d0e6, 80%) — 광고는 누르면 확인 창 (ShowCostConfirm)
            float rw = 0f;
            if(!apRuleMode) {   // 규칙 카드 창(임시)엔 리롤이 없어요
            bool used = i < rerolled.Count && rerolled[i];
            int cost = used ? 0 : mgr.RerollCostAt(i);   // 자리마다 공짜 1 + 광고 1 (2026-12-02)
            string rl = used ? "리롤함" : cost == 1 ? "광고" : "리롤";
            float riw = used ? 0f : cost == 0 ? 13f : 14f, rgap = used ? 0f : 4f, rtw = MeasureG(rl, 10.5f);
            // '리롤함' (그림 없음) = 좌우 여백 9 똑같이 · 글 가운데 (2026-12-02 사용자 "리롤함 문구 가운데로")
            rw = used ? 2f + 9f + rtw + 9f + 2f : 2f + 7f + riw + rgap + rtw + 9f + 2f;
            float rx = cx + 317.5f - rw, ry = cy + 12.5f;
            var rbg = Plate(cr, used ? "ap4_rr_off" : "ap4_rr_on", rx, ry, rw, 26f, 0f);
            if(used) rbg.color = new Color(1f, 1f, 1f, 0.8f);
            if(!used) {
                var ri = PxAt("RerollIcon", cr, rx + 9f + riw / 2f, ry + 13f, riw, riw).gameObject.AddComponent<Image>();
                ri.sprite = cost == 1 ? Skin("ItemIcon_Video") : MapSprite("ap4_rr_glyph");
                ri.preserveAspect = true; ri.raycastTarget = false;
            }
            apRrTexts.Add(used ? PxTextG(cr, rl, rx + rw / 2f, ry + 13f, 10.5f, new Color(0.784f, 0.816f, 0.902f, 0.8f), 1.2f)
                               : PxTextG(cr, rl, rx + 9f + riw + rgap, ry + 13f, 10.5f, Color.white, 1.2f, TextAlignmentOptions.Left));
            if(!used) MdHit(cr, rx - 4f, ry - 6f, rw + 8f, 38f, () => { if(!done) onReroll?.Invoke(idx); });
            }
            float rightW = Mathf.Max(rw, embW);
            if(syns[i].Count > 0) {
                float sx = ex - 4f - synW10;
                Plate(cr, "ap2_syn", sx, ey - 0.25f, synW10, 17.5f, 0f);
                PxTextG(cr, "시너지", sx + synW10 / 2f, ey + 8.5f, 9.5f, Color.white, 1f);
                rightW = Mathf.Max(rightW, embW + 4f + synW10);
            }
            // 가운데: 이름 + NEW/★ · 설명 2줄 (세로 가운데)
            float mx = cx + 77.5f, mw = 229f - rightW;
            string nm = weaponCard ? AugmentDefs.WeaponName(d.grantWeapon) : d.name;
            string lvs = isNew ? "NEW" : $"★{lv - 1} → ★{lv}";
            float lvw = MeasureG(lvs, 13.5f);
            float nsz = Mathf.Min(15.5f, 15.5f * Mathf.Max(40f, mw - lvw - 6f) / Mathf.Max(1f, MeasureG(nm, 15.5f)));
            descs[i] = weaponCard ? "두 번째 무기로 바로 같이 쏴요\n이 행성에서만 · 고르면 더는 안 나와요" : d.describe(lv);
            if(d.tag == AugTag.Rule && !string.IsNullOrEmpty(d.cost)) descs[i] += "\n<color=#ff8a8a>" + d.cost + "</color>";   // 규칙: 대가 (빨강)
            var dt = PxTextG(cr, descs[i], mx + mw / 2f, 0f, 10.5f, Hex("#e6efff"), 0f, TextAlignmentOptions.TopLeft, mw);
            dt.textWrappingMode = TextWrappingModes.Normal; dt.overflowMode = TextOverflowModes.Ellipsis; dt.alignment = TextAlignmentOptions.TopLeft; dt.lineSpacing = -1.2f;   // 줄 14.5
            dt.rectTransform.sizeDelta = new Vector2(mw * K, 29f * K);
            dt.ForceMeshUpdate();
            int lines = Mathf.Clamp(dt.textInfo.lineCount, 1, 2);
            float contentH = 17.8f + 3f + lines * 14.5f, top = cy + 12.5f + (61f - contentH) / 2f;
            dt.rectTransform.anchoredPosition = PxPos(mx + mw / 2f, top + 17.8f + 3f + 14.5f);
            PxTextG(cr, nm, mx, top + 8.9f, nsz, ApNameCol(d), 1.6f, TextAlignmentOptions.Left);
            PxTextG(cr, lvs, mx + MeasureG(nm, nsz) + 6f, top + 8.9f, 13.5f, isNew ? Hex("#7dff9a") : Hex("#ffd23f"), 1.4f, TextAlignmentOptions.Left);
            // 고른 표시 (빨간 테두리)
            var selRoot = PxBox("Sel", cr, 0f, 0f, 1f, 1f);
            Plate(selRoot, "ap2_sel", cx, cy, 332f, 86f, 0f);
            selRoot.gameObject.SetActive(false);
            sel[i] = selRoot.gameObject;
        }
        layout();
        // 받기
        takeImg = Plate(s, "ap_btn_gray", 105f, 600f, 150f, 42f, 4f);
        takeTx = PxTextG(s, "받기", 180f, 621f, 18f, Hex("#c8d0e6"), 1.6f);
        MdHit(s, 105f, 600f, 150f, 42f, () => { if(picked >= 0) accept(picked); });
        // 시간 막대
        Plate(s, "ap2_bar_bg", 70f, 652f, 220f, 5f, 0f);
        var fill = Plate(s, "ap2_bar_fill", 70f, 652f, 220f, 5f, 0f); fill.color = Hex("#ffd23f");
        var cd = PxTextG(s, "", 180f, 666.5f, 9.5f, Hex("#9fb0d8"), 0f);
        Action ruleTimeout = null;
        if(apRuleMode) {
            // 규칙 카드 창 (임시 · 창 모양은 사용자 고르기 전): [받지 않기] · 30초 안 고르면 받지 않음
            //  (2026-12-02 사용자 "30초 대기로 하고 자리를 비웠을 때는 선택 안 되게" — 보류 칸은 일부러 미루는 악용이 돼서 없앴어요.
            //   규칙은 대가가 있어서 카드를 눌러 둔 채 시간이 다 돼도 받지 않아요)
            Action dec = () => { if(done) return; done = true; if(apRoutine != null) StopCoroutine(apRoutine); close(); var f = apRuleDecline; ClearRuleMode(); f?.Invoke(); };
            ruleTimeout = () => { if(done) return; done = true; close(); var f = apRuleDecline; ClearRuleMode(); f?.Invoke(); };
            PxTextG(s, "받지 않기", 180f, 690f, 11.5f, Hex("#cfd8ff"), 1f);
            MdHit(s, 120f, 678f, 120f, 26f, () => dec());
        }
        GameFontAll(s);
        RlBold(takeTx, AugBtnOl);   // [받기] 글 = 남색 외곽선 (GameFontAll 뒤에)
        // 리롤 알약 글도 남색 외곽선 (2026-12-02 사용자 "얘네도 테두리 만들어 주고") — GameFontAll 이 외곽선을 지워요. 10.5 글이라 [받기](18)와 같은 굵기 비율로 ×3.3 → 12-02 사용자 "조금 진한 거 같은데" ×2.0
        foreach(var t in apRrTexts) RlBold(t, Tuning.Get("ap_rr_outline_mul", 2.0f));
        apRrTexts.Clear();
        // 리롤로 다시 그릴 때: 고른 자리 + 설명 판을 그대로 (2026-12-02 사용자 "선택된 상태에서 자세히 보기가 켜진 채 리롤되면 똑같이 자세히 보기 있게")
        if(first) apKeepPick = -1;
        else if(apKeepPick >= 0 && apKeepPick < n) pick(apKeepPick);
        if(first) StartCoroutine(SlideIn(apSheet));
        apRoutine = StartCoroutine(ApCountdownTap(fill.rectTransform, cd, () => picked, accept, ruleTimeout));
        return true;
    }

    // ---- 규칙 카드 창 (임시: 이 고르기 창의 규칙 모드, 2026-12-02 증강 v3 5단계) — 창 모양은 사용자 고르기 대기 (previews/new/rule_window_abc.png)
    bool apRuleMode; Action apRuleDecline;
    public void ClearRuleMode() { apRuleMode = false; apRuleDecline = null; }
    //  12-02 사용자가 A 를 골라서 새 창은 RuleWindowUI.cs — 이건 rule_window_a 0 일 때만 (되돌리기용)
    void ShowRuleOfferOld(List<AugmentDef> defs, Action<int> onAccept, Action onDecline)
    {
        apRuleMode = true; apRuleDecline = onDecline;
        var lv = new List<int>(); var no = new List<bool>();
        foreach(var _ in defs) { lv.Add(1); no.Add(true); }
        ShowPull(defs, lv, no, "", i => { ClearRuleMode(); onAccept?.Invoke(i); }, null);
    }

    // 이름 색: 골드 #ffe07a · 프리즘(전설 · 합체) #ffc8f8 · 실버 흰색
    Color ApNameCol(AugmentDef d) => d.grade == AugGrade.Gold ? Hex("#ffe07a") : d.grade == AugGrade.Prism ? Hex("#ffc8f8") : Color.white;
    // 미리보기 px (왼쪽 위 기준) → PxBox(0,0,360,780) 안 anchoredPosition (PxText 와 같은 기준)
    Vector2 PxPos(float x, float y) => new Vector2(x * K, -y * K);

    // 시간 막대 ('누르면 자세히'): aug_auto_seconds (30초, 사용자 12-02 "멈추는 옵션은 넣지 말고 30초로") 뒤 고른 카드(없으면 가장 좋은 카드 — BestChoice)
    //  ruleTimeout != null = 규칙 카드 창: rule_auto_seconds (30초) 뒤 받지 않음 (고른 카드가 있어도)
    IEnumerator ApCountdownTap(RectTransform fill, TextMeshProUGUI cd, Func<int> picked, Action<int> accept, Action ruleTimeout = null)
    {
        float total = Mathf.Max(3f, ruleTimeout != null ? Tuning.Get("rule_auto_seconds", 30f) : Tuning.Get("aug_auto_seconds", 30f)), left = total;
        float w0 = fill.sizeDelta.x;
        while(left > 0f) {
            // 리롤 확인 창 · 광고가 떠 있는 동안은 시간이 안 흘러요 (광고 보는 중에 자동으로 받아지지 않게)
            var am = AdmobManager.Instance;
            if(CostConfirmOpen || awayLayer != null || (am != null && am.AdShowing)) { yield return null; continue; }   // + 자리 비운 사이 카드를 보는 동안
            if(fill != null) fill.sizeDelta = new Vector2(Mathf.Max(0f, w0 * left / total), fill.sizeDelta.y);
            if(cd != null) cd.text = ruleTimeout != null ? $"{Mathf.CeilToInt(left)}초 뒤 받지 않고 넘어가요" : $"{Mathf.CeilToInt(left)}초 뒤 자동으로 받아요";
            left -= Time.unscaledDeltaTime;
            yield return null;
        }
        if(ruleTimeout != null) { ruleTimeout(); yield break; }   // 규칙 카드: 자동 받기 없음 → 받지 않음
        ApAutoAccept(picked, accept);   // 안 골랐으면 가장 좋은 카드 (2026-12-02 사용자, 예전 첫 카드) + 자리 비운 사이 카드에 모아요
    }

    // 아래 서랍 숨기기 (고르기·룰렛·환생 창이 떠 있는 동안). 여러 창이 겹쳐도 마지막 창이 닫힐 때만 다시 보여요 (2026-11-28 점검: 먼저 닫힌 창이 서랍을 다시 켰어요)
    int mdHideCount;
    void MdHideFor(bool on)
    {
        mdHideCount = Mathf.Max(0, mdHideCount + (on ? 1 : -1));
        if(mdLayer == null) return;
        var mcg = mdLayer.GetComponent<CanvasGroup>(); if(mcg == null) mcg = mdLayer.gameObject.AddComponent<CanvasGroup>();
        mcg.alpha = mdHideCount > 0 ? 0f : 1f;
    }

    // 증강 v3 고르기 카드 셋째 줄: 키워드 하나 = '치명 3 → 4개 · 6개면 시너지' / 두 키워드 = '치명 3 → 4 · 번개 1 → 2'
    //  시너지가 켜지면 그 키워드 하나만 '치명 3 → 4개 · 시너지 켜짐: …' (초록)
    string ApV3Line(AugmentDef d, bool isNew, out bool on)
    {
        on = false;
        var tags = new List<AugTag> { d.tag };
        if(d.tag2.HasValue && d.tag2.Value != d.tag) tags.Add(d.tag2.Value);
        var tiers = AugmentDefs.SetTiers;
        foreach(var t in tags) {
            int from = mgr.TagCount(t), to = isNew ? from + 1 : from;
            if(to > from && System.Array.IndexOf(tiers, to) >= 0 && AugmentDefs.SynergyReady(t)) { on = true; return $"{AugmentDefs.TagName(t)} {from} → {to}개 · 시너지 켜짐: {AugmentDefs.SynergyText(t, to)}"; }
        }
        if(!isNew) return tags.Count > 1 ? $"{AugmentDefs.TagName(tags[0])} {mgr.TagCount(tags[0])} · {AugmentDefs.TagName(tags[1])} {mgr.TagCount(tags[1])} 그대로 (레벨만 올라요)" : $"{AugmentDefs.TagName(d.tag)} {mgr.TagCount(d.tag)}개 그대로 (레벨만 올라요)";
        if(tags.Count > 1) {
            var parts = new List<string>();
            foreach(var t in tags) { int c = mgr.TagCount(t); parts.Add($"{AugmentDefs.TagName(t)} {c} → {c + 1}"); }
            return string.Join(" · ", parts);
        }
        int f = mgr.TagCount(d.tag), nx = 0;
        foreach(int tr in tiers) if(tr > f + 1) { nx = tr; break; }
        return nx > 0 ? $"{AugmentDefs.TagName(d.tag)} {f} → {f + 1}개 · {nx}개면 시너지" : $"{AugmentDefs.TagName(d.tag)} {f} → {f + 1}개";
    }

    IEnumerator ApCountdown(RectTransform fill, TextMeshProUGUI cd, Func<int> picked, Action<int> accept)
    {
        float total = Mathf.Max(3f, Tuning.Get("aug_auto_seconds", 30f)), left = total;
        float w0 = fill.sizeDelta.x;
        while(left > 0f) {
            if(fill != null) fill.sizeDelta = new Vector2(Mathf.Max(0f, w0 * left / total), fill.sizeDelta.y);
            if(cd != null) cd.text = picked() >= 0 ? $"{Mathf.CeilToInt(left)}초 뒤 고른 카드를 받아요" : $"{Mathf.CeilToInt(left)}초 뒤 고른 카드(없으면 가장 좋은 카드)를 받아요";
            left -= Time.unscaledDeltaTime;
            yield return null;
        }
        ApAutoAccept(picked, accept);   // 안 골랐으면 가장 좋은 카드 (2026-12-02 사용자, 예전 첫 카드) + 자리 비운 사이 카드에 모아요
    }

    // ---- 자리 비운 사이 자동으로 받은 증강 — 요약 카드 A (2026-12-02 사용자 "A로 해줘" · "외 2개 더 말고 자세히 보기해서 다 볼 수 있게")
    //  미리보기 = previews/used/aug_away_A_single.png (2개) · aug_away_A_more_single.png (7개) · previews/new/aug_away_A.png (tools/ui_preview/aug_away_preview.js)
    //  부족 카드(ShowLackCard)와 같은 판 · ✕ · 금색 [확인], 판 높이만 줄 수에 따라 (aws_panel 9-slice). px (폰 360 × 780):
    //   판 왼쪽 30 · 폭 300 · 높이 ph = 137 + 줄 × 36 (+30 자세히 보기 알약) · 위 py = 390 - ph/2 (세로 가운데)
    //   제목 "자동으로 받은 증강" 18 외곽선 2 (py + 28.5) · ✕ ex_close 30 (33 + 254, py + 13) · 부제 "자리 비운 사이 가장 좋은 카드를 받았어요" 10.5 #9fb0d8 (py + 53)
    //   줄 aws_row 264 × 32 (왼쪽 48, 위 py + 68 + i × 36) — 칸 aws_tile_* 24 (줄 왼 + 5, 위 + 4) 그림 17 · 이름 13 외곽선 1.4 (줄 왼 + 37, 골드 #ffe07a · 전설 #ffc8f8)
    //    + 5 + NEW #7dff9a / ★a → ★b #ffd23f 11 외곽선 1.2 · 오른쪽 키워드 문장 17 (ap2_emb_bg + ap2_emb_ring 색 · 그림 11.2, 사이 2, 줄 오른쪽 - 8, 위 + 7.5)
    //   접힘: 줄 5개까지, 더 있으면 파란 알약 aws_more 높이 24 [자세히 보기 (N개 모두)] 11 외곽선 1.2 (좌우 12, 줄 끝 + 8)
    //   펼침(알약을 누른 뒤): 줄 9개까지 보이고 넘으면 스크롤 (AwScroll, 위아래 흐림 10)
    //   [확인] ad_btn_gold 258 × 44 (왼쪽 51, 위 = 줄 끝 + 14 (+30)) 글 15 외곽선 2
    //  같은 증강은 한 줄 (처음 레벨 → 지금 레벨). 고르기 창 · 확인 창 · 광고가 없을 때 처음 화면을 누르면 떠요 (aug_away_card 0 = 끔)
    readonly List<(AugmentDef d, int from)> awayAugs = new List<(AugmentDef d, int from)>();
    RectTransform awayLayer;
    Coroutine awayWait;

    // 시간이 다 됐을 때: 고른 카드가 있으면 그 카드, 없으면 가장 좋은 카드 (그땐 요약 카드에 모아요)
    void ApAutoAccept(Func<int> picked, Action<int> accept)
    {
        int idx = picked();
        if(idx >= 0) { accept(idx); return; }
        idx = Mathf.Max(0, mgr.BestChoice(apDefs));
        var d = apDefs != null && idx < apDefs.Count ? apDefs[idx] : null;
        int from = d != null ? mgr.Level(d.id) : 0;
        accept(idx);
        AwayAdd(d, from);
    }

    // 오프라인으로 자동으로 받은 고르기도 같은 요약 카드에 (AugmentManager.AutoResolvePending, 2026-12-02)
    public void AwayAddAuto(AugmentDef d, int from) => AwayAdd(d, from);

    void AwayAdd(AugmentDef d, int from)
    {
        if(d == null || Tuning.Get("aug_away_card", 1f) <= 0f) return;
        if(awayAugs.FindIndex(a => a.d.id == d.id) < 0) awayAugs.Add((d, from));   // 같은 증강은 처음 레벨 그대로 한 줄
        if(awayWait == null) awayWait = StartCoroutine(AwayWait());
    }

    // 돌아와서 처음 누를 때 (고르기 창 · 확인 창 · 광고가 떠 있으면 그게 끝난 뒤 누를 때)
    IEnumerator AwayWait()
    {
        while(true) {
            yield return null;
            var am = AdmobManager.Instance;
            // + 위쪽 창(접속 때 공지 · 출석 등, PopupQueueUI)이 열려 있으면 다 닫힌 뒤 (한 번에 한 창씩 — 오프라인 자동 받기 2026-12-02)
            if(apLayer != null || CostConfirmOpen || awayLayer != null || (am != null && am.AdShowing) || WindowOpen) continue;
            if(Input.GetMouseButtonDown(0)) break;
        }
        awayWait = null;
        ShowAwayCard(false);
    }

    void ShowAwayCard(bool all)
    {
        if(awayAugs.Count == 0 || !EnsureBuilt()) return;
        MapFont();
        if(awayLayer != null) Destroy(awayLayer.gameObject);
        awayLayer = Stretch("AwayAugCard", modalRoot);
        var cv = awayLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f));
        awayLayer.gameObject.AddComponent<GraphicRaycaster>();
        Stretch("Dim", awayLayer).gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var fit = awayLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", awayLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var s = PxBox("Card", frame, 0f, 0f, 360f, 780f);
        s.anchorMin = s.anchorMax = new Vector2(0.5f, 0.5f); s.pivot = new Vector2(0.5f, 0.5f); s.anchoredPosition = Vector2.zero;
        Action close = () => { if(awayLayer != null) Destroy(awayLayer.gameObject); awayLayer = null; awayAugs.Clear(); };
        var hit = PxBox("Block", s, 0, 0, 360, 780);
        hit.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        MdHit(s, 0f, 0f, 360f, 780f, () => close());   // 바깥을 눌러도 닫혀요 (알림 카드라)

        int total = awayAugs.Count, n = Mathf.Min(all ? 9 : 5, total);
        bool moreBtn = !all && total > n;
        float ph = 137f + n * 36f + (moreBtn ? 30f : 0f), py = Mathf.Round(390f - ph / 2f);
        Plate(s, "aws_panel", 30f, py, 300f, ph, 6f);
        MdHit(s, 30f, py, 300f, ph, () => { });   // 카드 안은 막기만
        PxTextG(s, "자동으로 받은 증강", 180f, py + 28.5f, 18f, Color.white, 2f);
        Plate(s, "ex_close", 33f + 254f, py + 13f, 30f, 30f, 4f);
        MdHit(s, 33f + 250f, py + 9f, 38f, 38f, () => close());
        PxTextG(s, "자리 비운 사이 가장 좋은 카드를 받았어요", 180f, py + 53f, 10.5f, Hex("#9fb0d8"), 0f);
        // 줄: 펼치면 스크롤 판 안에 (보는 칸을 위아래 10 넓히고 내용을 10 내려요 — AwScroll)
        Transform rows = s; float r0 = py + 68f, rx0 = 48f;
        if(all) {
            float viewH = n * 36f - 4f;
            rows = AwScroll(s, 48f, r0 - 10f, 264f, viewH + 20f, total * 36f - 4f + 20f);
            r0 = 10f; rx0 = 0f;
        }
        int shown = all ? total : n;
        for(int i = 0; i < shown; i++) AwayRow(rows, rx0, r0 + i * 36f, awayAugs[i].d, awayAugs[i].from);
        float end = py + 68f + n * 36f - 4f;
        if(moreBtn) {
            string mt = $"자세히 보기 ({total}개 모두)";
            float mw = 12f + MeasureG(mt, 11f) + 12f, mx = 180f - mw / 2f;
            Plate(s, "aws_more", mx, end + 8f, mw, 24f, 2f);
            PxTextG(s, mt, 180f, end + 8f + 12f, 11f, Color.white, 1.2f);
            MdHit(s, mx - 4f, end + 4f, mw + 8f, 32f, () => ShowAwayCard(true));
        }
        float by = end + 14f + (moreBtn ? 30f : 0f);
        Plate(s, "ad_btn_gold", 51f, by, 258f, 44f, 4f);
        RlBold(PxTextG(s, "확인", 180f, by + 22f, 15f, Color.white, 2f), AugBtnOl);
        MdHit(s, 51f, by, 258f, 44f, () => close());
        NumLetterSpace(awayLayer);
    }

    // [개발] Q: 고르기에 나오는 카드 중 무작위 count 개로 요약 카드를 바로 (증강은 안 줘요). 가진 증강은 ★(지금 − 1) → ★지금, 없는 건 NEW
    public void DevAwayCard(int count)
    {
        if(!EnsureBuilt()) return;
        awayAugs.Clear();
        var pool = AugmentDefs.All.FindAll(d => AugmentDefs.Ready(d) && d.grantWeapon == SideWeapon.None);
        for(int i = 0; i < count && pool.Count > 0; i++) {
            int k = UnityEngine.Random.Range(0, pool.Count);
            var d = pool[k]; pool.RemoveAt(k);
            awayAugs.Add((d, Mathf.Max(0, mgr.Level(d.id) - 1)));
        }
        ShowAwayCard(false);
    }

    // 요약 카드 한 줄 (x, y = 줄 왼쪽 위)
    void AwayRow(Transform p, float x, float y, AugmentDef d, int from)
    {
        bool weaponCard = d.grantWeapon != SideWeapon.None;
        string gk = d.grade == AugGrade.Gold ? "gold" : d.grade == AugGrade.Prism ? "prism" : "silver";
        Plate(p, "aws_row", x, y, 264f, 32f, 0f);
        Plate(p, "aws_tile_" + gk, x + 5f, y + 4f, 24f, 24f, 0f);
        var sp = weaponCard ? Skin(AugmentDefs.TagPic(AugTag.Weapon)) : AwIcon(d);
        if(sp == null) sp = Skin(AugmentDefs.TagPic(d.tag));
        var ic = PxAt("Icon", p, x + 17f, y + 16f, 17f, 17f).gameObject.AddComponent<Image>();
        ic.sprite = sp; ic.preserveAspect = true; ic.raycastTarget = false; if(sp == null) ic.color = Color.clear;
        // 키워드 문장 (오른쪽)
        var embs = new List<(string pic, Color col)>();
        if(weaponCard) embs.Add((AugmentDefs.TagPic(AugTag.Weapon), new Color(1f, 0.45f, 0.12f)));
        else if(d.tag == AugTag.Weapon || d.planetOnly) embs.Add((AugmentDefs.TagPic(AugTag.Weapon), AugmentDefs.TagColor(AugTag.Weapon)));
        else {
            embs.Add((AugmentDefs.TagPic(d.tag), AugmentDefs.TagColor(d.tag)));
            if(d.tag2.HasValue && d.tag2.Value != d.tag) embs.Add((AugmentDefs.TagPic(d.tag2.Value), AugmentDefs.TagColor(d.tag2.Value)));
        }
        float embW = embs.Count * 17f + (embs.Count - 1) * 2f, ex = x + 264f - 8f - embW;
        for(int k = 0; k < embs.Count; k++) {
            float ex1 = ex + k * 19f;
            Plate(p, "ap2_emb_bg", ex1, y + 7.5f, 17f, 17f, 0f);
            Plate(p, "ap2_emb_ring", ex1, y + 7.5f, 17f, 17f, 0f).color = embs[k].col;
            var ei = PxAt("Emb", p, ex1 + 8.5f, y + 16f, 11.2f, 11.2f).gameObject.AddComponent<Image>();
            ei.sprite = Skin(embs[k].pic); ei.preserveAspect = true; ei.raycastTarget = false;
        }
        // 이름 + NEW / ★처음 → ★지금 (이름이 길면 줄여요)
        string nm = weaponCard ? AugmentDefs.WeaponName(d.grantWeapon) : d.name;
        int to = weaponCard ? 1 : mgr.Level(d.id);
        string lvs = from <= 0 ? (to > 1 ? $"NEW ★{to}" : "NEW") : to > from ? $"★{from} → ★{to}" : $"★{to}";
        float lvw = MeasureG(lvs, 11f), room = ex - 4f - (x + 37f) - 5f - lvw;
        float nsz = Mathf.Min(13f, 13f * Mathf.Max(30f, room) / Mathf.Max(1f, MeasureG(nm, 13f)));
        PxTextG(p, nm, x + 37f, y + 16f, nsz, ApNameCol(d), 1.4f, TextAlignmentOptions.Left);
        PxTextG(p, lvs, x + 37f + MeasureG(nm, nsz) + 5f, y + 16f, 11f, from <= 0 ? Hex("#7dff9a") : Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Left);
    }
}
