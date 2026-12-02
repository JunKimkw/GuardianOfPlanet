using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 환생 창 A + 영원한 힘(환생 트리) B (2026-11-28 사용자 "A 로 하고 트리는 B 로, 별의 먼지로 올리면 올라가는 수치를 더 정확하게"
//  = previews/used/rebirth_A_single.png · rebirth_tree_B_single.png · tools/ui_preview/rebirth_preview.js)
// 미리보기 px (폰 360 × 780) 그대로, 판 없이 어두운 막 위에:
//  A '환생할까요?': 제목 24 (y 127) · 설명 11 (y 153) · 카드 (16, 172, 328 × 56) "40스테이지 → 1스테이지부터 · ★+16"
//   · 3칸 (16, 240, 각 105.3 × 120, 사이 6): 사라져요(빨강) · 남아요(초록) · 받아요(금) · [환생하기] (70, 384, 220 × 50) · [별의 먼지 쓰기 ›] (70, 448, 220 × 36) · "나중에 하기" (y 508)
//  B '영원한 힘': 창 (14, 96, 332 × 644) · 제목 · ✕ · 탭 [환생][영원한 힘] · "별의 먼지로 영원히 강해져요" + 먼지
//   · 줄 (찍을 수 있음, 78): 그림 40 · 이름 13.5 + Lv · 쉬운 설명 9.5 · 오른쪽 위 가격 62 × 30 · 아래 [지금 값 → 강화하면 값] (AugmentManager.TreeValue)
//   · 잠긴 줄 (44): 흐린 그림 · 이름 · "먼저 '…' 을 찍어야 열려요" · 자물쇠
// rb_ui_a 0 이면 예전 환생 창
public partial class RemasterUI
{
    RectTransform rbLayer, rbSheet;
    static readonly string[] RbBranchCol = { "#3aa0ff", "#ff8a5a", "#ff5a6a", "#ffd23f" };   // 증강 · 출발 · 전투 · 보상
    static readonly string[] RbBranchIc = { "ItemIcon_Gem_Circle", "ItemIcon_Map", "Icon_Sword01", "ItemIcon_Money_Coin" };

    bool ShowRebirthA()
    {
        if(Tuning.Get("rb_ui_a", 1f) <= 0f) return false;
        MapFont();
        // 이미 떠 있으면 새로 만들지 않고 첫 화면으로만 (ShowRebirth 가 PauseForUI 를 한 번 더 불러서, 닫을 때 멈춤이 남았어요 — 2026-11-28 점검)
        if(rbLayer != null) { RbBuildA(); return true; }   // (2026-12-02 이제 환생 창은 멈추지 않아서 멈춤을 되돌릴 것도 없어요)
        rbLayer = Stretch("Rebirth", modalRoot);
        var cv = rbLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("aug_pick_sort", 500f));
        rbLayer.gameObject.AddComponent<GraphicRaycaster>();
        var dimRt = Stretch("Dim", rbLayer);
        dimRt.gameObject.AddComponent<Image>().color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.62f);
        var fit = rbLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", rbLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        rbSheet = PxBox("Sheet", frame, 0f, 0f, 360f, 780f);
        openModals++;
        MdHideFor(true);
        RbBuildA();
        return true;
    }

    void RbClose(bool resume)
    {
        if(rbLayer == null) return;
        Destroy(rbLayer.gameObject);
        rbLayer = null; rbSheet = null;
        openModals = Mathf.Max(0, openModals - 1);
        MdHideFor(false);
        RefreshHUD();
        // (resume) 예전엔 여기서 멈춤을 풀었어요 — 2026-12-02 부터 환생 창 A 는 멈추지 않아서 풀 것이 없어요 (다른 창의 멈춤을 잘못 풀지 않게 안 불러요)
    }

    void RbClear() { if(rbSheet != null) foreach(Transform ch in rbSheet) Destroy(ch.gameObject); }

    // 먼지 그림 + 숫자 (x = 왼쪽, 오른쪽 정렬이면 x = 오른쪽 끝). 돌려주는 값 = 폭
    float RbDust(Transform s, string n, float x, float cy, float size, bool right, Color c)
    {
        float ic = size + 4f, w = ic + 3f + MeasureG(n, size);
        float x0 = right ? x - w : x;
        var img = PxAt("Dust", s, x0 + ic / 2f, cy, ic, ic).gameObject.AddComponent<Image>();
        img.sprite = Skin("ItemIcon_Star_Purple"); img.preserveAspect = true; img.raycastTarget = false;
        PxTextG(s, n, x0 + ic + 3f, cy, size, c, 1.4f, TextAlignmentOptions.Left);
        return w;
    }

    // ---- A 다듬기 B '받아요 강조' (2026-12-02 사용자 "환생 창이 너무 복잡해" → "지금 창에서 다듬은 버전 세 개" → "B 로 해 줘")
    //  = previews/used/rebirth4_abc.png B · tools/ui_preview/rebirth4_preview.js B (미리보기 px 그대로, 판 그림 = render_sprites.js rb5_*)
    //  제목 25 (y 127) · 설명 11 (153) · 스테이지 줄 15 (190: '무한 스테이지 304' 흰 · '→' 흐림 · '1부터' 빨강, 사이 6) · 알약 (210, 높이 27: 초록 = 인정 환생 / 회색 = 아직 — 그림 16 + 글 11)
    //  3칸 (위 248 · 왼쪽 12 · 사이 6): 사라져요 (12, 264, 102 × 140, 빨강 머리띠 24) · 받아요 (120, 248, 120 × 172, 금 테두리 + 빛 18) · 남아요 (246, 264, 102 × 140, 초록 머리띠)
    //   양옆 줄 = 그림 22 + 5 + 글 11.5 (80 폭 가운데, 줄 가운데 317 · 346 · 375) · 받아요 = '받아요' 13 (271.5) · 별 56 (314.5) · '+335' 26 (366.5) · '별의 먼지' 11 (402)
    //  [환생하기] 금 (65, 444, 230 × 54) 21 · '영원한 힘 ★22 ›' 보라 알약 (위 512, 높이 32) · '나중에 하기' 12 밑줄 (564). 무기 그림 = 우리 우주선 (검 안 써요) · rb_ui_b 0 = 예전 A
    void RbBuildA5()
    {
        var s = rbSheet;
        int stage = InfiniteStage.Instance != null ? InfiniteStage.Instance.CurrentStage : 1;
        bool can = mgr.CanRebirth;
        PxTextG(s, "환생할까요?", 180f, 127f, 25f, Color.white, 2f);
        PxTextG(s, "처음부터 다시 달리는 대신, 영원히 남는 힘을 받아요", 180f, 153f, 11f, Hex("#cfd8ff"), 0f);
        if(can) {
            string a = $"무한 스테이지 {stage:N0}", arrow = "→", b = $"{mgr.RebirthStartPreview:N0}부터";
            float w = MeasureG(a, 15f) + 6f + MeasureG(arrow, 15f) + 6f + MeasureG(b, 15f), x = 180f - w / 2f;
            PxTextG(s, a, x, 190f, 15f, Color.white, 1.6f, TextAlignmentOptions.Left); x += MeasureG(a, 15f) + 6f;
            PxTextG(s, arrow, x, 190f, 15f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left); x += MeasureG(arrow, 15f) + 6f;
            PxTextG(s, b, x, 190f, 15f, Hex("#ff8a8a"), 1.4f, TextAlignmentOptions.Left);
            var chip = (kind: 0, text: (string)null);
            if(AugmentDefs.V3) chip = mgr.RebirthRecogChip(stage);
            if(chip.kind > 0 && !string.IsNullOrEmpty(chip.text)) {
                Color tc = chip.kind == 1 ? Hex("#7dff9a") : Hex("#cfd8ff");
                float cw = 1.5f + 8f + 16f + 5f + MeasureG(chip.text, 11f) + 12f + 1.5f, cx = 180f - cw / 2f;
                Plate(s, chip.kind == 1 ? "rb5_chip_g" : "rb5_chip_n", cx, 210f, cw, 27f, 0f);
                var ci = PxAt("Ic", s, cx + 1.5f + 8f + 8f, 223.5f, 16f, 16f).gameObject.AddComponent<Image>();
                ci.sprite = Skin("ItemIcon_Gem_Circle"); ci.preserveAspect = true; ci.raycastTarget = false;
                PxTextG(s, chip.text, cx + 1.5f + 8f + 16f + 5f, 223.5f, 11f, tc, 1.1f, TextAlignmentOptions.Left);
            }
        } else {
            PxTextG(s, $"무한 스테이지 {mgr.RebirthThreshold:N0}부터 환생할 수 있어요 (지금 {stage:N0})", 180f, 200f, 12.5f, Hex("#ffd23f"), 1.2f);
        }
        // 양옆 칸 (사라져요 · 남아요) + 가운데 받아요
        void Side(float x, string spr, string title, string[,] arr)
        {
            Plate(s, spr, x, 264f, 102f, 140f, 0f);
            PxTextG(s, title, x + 51f, 278.5f, 12f, Color.white, 1.4f);
            for(int i = 0; i < 3; i++) {
                float rx = x + 11f, y = 317f + i * 29f;
                var img = PxAt("Ic", s, rx + 11f, y, 22f, 22f).gameObject.AddComponent<Image>();
                img.sprite = Skin(arr[i, 1]); img.preserveAspect = true; img.raycastTarget = false;
                PxTextG(s, arr[i, 0], rx + 27f, y, 11.5f, Color.white, 1.1f, TextAlignmentOptions.Left);
            }
        }
        Side(12f, "rb5_side_r", "사라져요", new[,] { { "증강", "ItemIcon_Gem_Circle" }, { "스테이지", "ItemIcon_Map" }, { "룰렛", "ItemIcon_Star_Red" } });
        Side(246f, "rb5_side_g", "남아요", new[,] { { "무기", "KwV3_Weapon" }, { "장비", "ItemIcon_Gear_Ring" }, { "골드", "ItemIcon_Money_Coin" } });
        Plate(s, "rb5_get", 120f, 248f, 120f, 172f, 18f);
        PxTextG(s, "받아요", 180f, 271.5f, 13f, Hex("#ffd23f"), 1.4f);
        var star = PxAt("Star", s, 180f, 314.5f, 56f, 56f).gameObject.AddComponent<Image>();
        star.sprite = Skin("ItemIcon_Star_Purple"); star.preserveAspect = true; star.raycastTarget = false;
        PxTextG(s, can ? "+" + mgr.RebirthGain.ToString("N0") : "+0", 180f, 366.5f, 26f, Hex("#ffd23f"), 2f);
        PxTextG(s, "별의 먼지", 180f, 402f, 11f, Color.white, 1f);
        // [환생하기]
        Plate(s, can ? "rl_btn_gold" : "ap_btn_gray", 65f, 444f, 230f, 54f, 4f);
        var rt = PxTextG(s, "환생하기", 180f, 471f, 21f, can ? Color.white : Hex("#c8d0e6"), 1.6f);
        MdHit(s, 65f, 444f, 230f, 54f, () => {
            if(!mgr.CanRebirth) return;
            if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
            RbClose(true);
            mgr.DoRebirth();
        });
        // '영원한 힘 ★22 ›' 보라 알약 (= 별의 먼지 쓰기 → B 영원한 힘)
        string dust = mgr.Stardust.ToString("N0") + " ›";
        float pw = 1.5f + 14f + MeasureG("영원한 힘", 12f) + 5f + 16f + 5f + MeasureG(dust, 12f) + 14f + 1.5f, px = 180f - pw / 2f, tx = px + 1.5f + 14f;
        Plate(s, "rb5_pill_tree", px, 512f, pw, 32f, 0f);
        PxTextG(s, "영원한 힘", tx, 528f, 12f, Hex("#e6d4ff"), 1.1f, TextAlignmentOptions.Left); tx += MeasureG("영원한 힘", 12f) + 5f;
        var di = PxAt("Dust", s, tx + 8f, 528f, 16f, 16f).gameObject.AddComponent<Image>();
        di.sprite = Skin("ItemIcon_Star_Purple"); di.preserveAspect = true; di.raycastTarget = false; tx += 16f + 5f;
        PxTextG(s, dust, tx, 528f, 12f, Hex("#ffd23f"), 1.1f, TextAlignmentOptions.Left);
        MdHit(s, px, 508f, pw, 40f, () => { if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX(); RbBuildB(); });
        var later = PxTextG(s, "나중에 하기", 180f, 564f, 12f, Hex("#9fb0d8"), 0f);
        MdHit(s, 120f, 552f, 120f, 26f, () => RbClose(true));
        GameFontAll(s);
        RlBold(rt, Tuning.Get("rb_btn_outline_mul", 0.5f)); rt.characterSpacing = Tuning.Get("rb_btn_spacing", 6f);   // 예전 A 와 같게 (2026-11-28 사용자 "너무 찐하고 글자가 붙어 있어")
        later.fontStyle = FontStyles.Underline;   // GameFontAll 뒤에
    }

    // ---- A: 환생할까요?
    void RbBuildA()
    {
        RbClear();
        if(Tuning.Get("rb_ui_b", 1f) > 0f) { RbBuildA5(); return; }   // 다듬은 B (2026-12-02) · 0 = 아래 예전 A
        var s = rbSheet;
        int stage = InfiniteStage.Instance != null ? InfiniteStage.Instance.CurrentStage : 1;
        bool can = mgr.CanRebirth;
        PxTextG(s, "환생할까요?", 180f, 127f, 24f, Color.white, 2f);
        PxTextG(s, "처음부터 다시 달리는 대신, 영원히 남는 힘을 받아요", 180f, 153f, 11f, Hex("#cfd8ff"), 0f);
        // 카드: 지금 → 다음 시작 · 받는 먼지
        Plate(s, "ux_card", 16f, 172f, 328f, 56f, 0f);
        if(can) {
            // 증강 v3 6단계: 카드 안 두 줄 — 아래 줄 = 인정 환생 (최고 기록의 90% 이상이면 증강 해금에 들어가요)
            string recog = AugmentDefs.V3 ? mgr.RebirthRecogLine(stage) : null;
            float ly = recog != null ? 192f : 200f;
            string a = $"무한 스테이지 {stage:N0}", arrow = "→", b = $"{mgr.RebirthStartPreview:N0}부터", dot = "·", g = "+" + mgr.RebirthGain.ToString("N0");
            float gw = 20f + 3f + MeasureG(g, 16f);
            float w = MeasureG(a, 14f) + 10f + MeasureG(arrow, 14f) + 10f + MeasureG(b, 14f) + 10f + MeasureG(dot, 14f) + 10f + gw;
            float x = 180f - w / 2f;
            PxTextG(s, a, x, ly, 14f, Color.white, 1.6f, TextAlignmentOptions.Left); x += MeasureG(a, 14f) + 10f;
            PxTextG(s, arrow, x, ly, 14f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left); x += MeasureG(arrow, 14f) + 10f;
            PxTextG(s, b, x, ly, 14f, Hex("#ff8a8a"), 1.4f, TextAlignmentOptions.Left); x += MeasureG(b, 14f) + 10f;
            PxTextG(s, dot, x, ly, 14f, Hex("#6b7194"), 0f, TextAlignmentOptions.Left); x += MeasureG(dot, 14f) + 10f;
            RbDust(s, g, x, ly, 16f, false, Hex("#ffd23f"));
            if(recog != null) PxTextG(s, recog, 180f, 214f, 10f, Hex("#9fb0d8"), 0f);
        } else {
            PxTextG(s, $"무한 스테이지 {mgr.RebirthThreshold:N0}부터 환생할 수 있어요 (지금 {stage:N0})", 180f, 200f, 12.5f, Hex("#ffd23f"), 1.2f);
        }
        // 3칸
        float cw = (328f - 12f) / 3f, cy = 240f, ch = 120f;
        void Col(int k, string title, string col)
        {
            float x = 16f + k * (cw + 6f);
            var c = Hex(col);
            Plate(s, "rb_col", x, cy, cw, ch, 0f).color = c;
            PxTextG(s, title, x + cw / 2f, cy + 18f, 12f, c, 1.2f);
        }
        Col(0, "사라져요", "#ff8a8a"); Col(1, "남아요", "#7dff9a"); Col(2, "받아요", "#ffd23f");
        string[,] items = { { "증강", "ItemIcon_Gem_Circle" }, { "무한 스테이지", "ItemIcon_Map" }, { "룰렛", "ItemIcon_Star_Red" } };
        string[,] keep = { { "무기", "Icon_Sword01" }, { "장비", "ItemIcon_Gear_Ring" }, { "골드", "ItemIcon_Money_Coin" } };
        for(int k = 0; k < 2; k++) {
            var arr = k == 0 ? items : keep;
            for(int i = 0; i < 3; i++) {
                string n = arr[i, 0];
                float w = 20f + 4f + MeasureG(n, 11f), x = 16f + k * (cw + 6f) + cw / 2f - w / 2f, y = cy + 44f + i * 25f;
                var img = PxAt("Ic", s, x + 10f, y, 20f, 20f).gameObject.AddComponent<Image>();
                img.sprite = Skin(arr[i, 1]); img.preserveAspect = true; img.raycastTarget = false;
                PxTextG(s, n, x + 24f, y, 11f, Color.white, 1f, TextAlignmentOptions.Left);
            }
        }
        {
            float x = 16f + 2f * (cw + 6f) + cw / 2f;
            var img = PxAt("Ic", s, x, cy + 58f, 40f, 40f).gameObject.AddComponent<Image>();
            img.sprite = Skin("ItemIcon_Star_Purple"); img.preserveAspect = true; img.raycastTarget = false;
            PxTextG(s, can ? $"별의 먼지 {mgr.RebirthGain:N0}" : "별의 먼지", x, cy + 89f, 11f, Color.white, 1f);
            PxTextG(s, "영원히 남는 힘에 써요", x, cy + 105f, 8.5f, Hex("#cfd8ff"), 0f);
        }
        // 버튼
        Plate(s, can ? "rl_btn_gold" : "ap_btn_gray", 70f, 384f, 220f, 50f, 4f);
        var rt = PxTextG(s, "환생하기", 180f, 409f, 20f, can ? Color.white : Hex("#c8d0e6"), 1.6f);
        MdHit(s, 70f, 384f, 220f, 50f, () => {
            if(!mgr.CanRebirth) return;
            if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
            RbClose(true);
            mgr.DoRebirth();
        });
        Plate(s, "rb_btn_purple", 70f, 442f, 220f, 36f, 4f);
        var dt = PxTextG(s, $"별의 먼지 쓰기 ›  (지금 {mgr.Stardust:N0})", 180f, 460f, 13f, Color.white, 1.6f);
        MdHit(s, 70f, 442f, 220f, 36f, () => { if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX(); RbBuildB(); });
        var later = PxTextG(s, "나중에 하기", 180f, 498f, 12f, Hex("#9fb0d8"), 0f);
        MdHit(s, 120f, 486f, 120f, 24f, () => RbClose(true));
        GameFontAll(s);
        // [환생하기] 20px: 외곽선을 가늘게 · 글자 사이 넓게 (2026-11-28 사용자 "너무 찐하고 글자가 붙어 있어")
        RlBold(rt, Tuning.Get("rb_btn_outline_mul", 0.5f)); rt.characterSpacing = Tuning.Get("rb_btn_spacing", 6f);
        RlBold(dt);
        later.fontStyle = FontStyles.Underline;   // GameFontAll 뒤에 (밑줄이 지워졌어요, shot_req_62)
    }

    // ---- B: 영원한 힘
    void RbBuildB()
    {
        RbClear();
        var s = rbSheet;
        float wx = 14f, wy = 60f, ww = 332f, wh = 636f,   // 96 → 60 · 아래 끝 740 → 696: 아래 메뉴(710) 위로 (2026-11-28 사용자 "창이 너무 내려가 있어", shot_req_60)
               ix = wx + 3f, iy = wy + 3f, iw = ww - 6f;
        Plate(s, "at_win", wx, wy, ww, wh, 8f).raycastTarget = true;
        PxTextG(s, "환생", 180f, iy + 22f, 19f, Color.white, 2f);
        Plate(s, "ex_close", ix + iw - 14f - 30f, iy + 6f, 30f, 30f, 4f);
        MdHit(s, ix + iw - 14f - 34f, iy + 2f, 38f, 38f, () => RbClose(true));
        // 탭
        float tx = ix + 12f, tw = iw - 24f, ty = iy + 48f;
        Plate(s, "aw_tabs", tx, ty, tw, 34f, 0f);
        float hw = (tw - 9f) / 2f;
        Plate(s, "aw_tab_on", tx + 3f + hw + 3f, ty + 3f, hw, 28f, 0f);
        PxTextG(s, "환생", tx + 3f + hw / 2f, ty + 17f, 13f, Hex("#cfd8ff"), 0f);
        PxTextG(s, "영원한 힘", tx + 3f + hw + 3f + hw / 2f, ty + 17f, 13f, Hex("#3a2400"), 0f);
        MdHit(s, tx, ty, tw / 2f, 34f, RbBuildA);
        // 먼지
        PxTextG(s, "별의 먼지로 영원히 강해져요", ix + 12f, iy + 102f, 11f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        RbDust(s, mgr.Stardust.ToString("N0"), ix + iw - 12f, iy + 102f, 13f, true, Hex("#ffd23f"));
        // 목록 (찍을 수 있음 → 잠김)
        var open = new List<int>(); var locked = new List<int>();
        for(int br = 0; br < AugmentManager.BranchNames.Length; br++)
            for(int nd = 0; nd < AugmentManager.TreeNames.Length; nd++) {
                if(AugmentManager.TreeBranch[nd] != br) continue;
                if(mgr.TreeUnlocked(nd)) open.Add(nd); else locked.Add(nd);
            }
        float listTop = iy + 116f, listH = (wy + wh - 12f) - listTop, rw = iw - 24f;
        float contentH = 22f + open.Count * 84f + (locked.Count > 0 ? 26f + locked.Count * 50f : 0f) + 10f;
        var c = AwScroll(s, ix + 12f, listTop, rw, listH, contentH);
        float y = 0f;
        PxTextG(c, "지금 찍을 수 있어요", 0f, y + 9f, 11f, Hex("#7dff9a"), 1f, TextAlignmentOptions.Left); y += 22f;
        foreach(int nd in open) { RbRow(c, nd, 0f, y, rw); y += 84f; }
        if(locked.Count > 0) {
            y += 4f;
            PxTextG(c, "찍으면 열려요", 0f, y + 9f, 11f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left); y += 22f;
            foreach(int nd in locked) { RbLockRow(c, nd, 0f, y, rw); y += 50f; }
        }
        GameFontAll(s);
        foreach(var t in s.GetComponentsInChildren<TMP_Text>(true)) if(t.name == "PriceTx") RlBold(t);
    }

    void RbRow(Transform c, int nd, float x, float y, float w)
    {
        int br = AugmentManager.TreeBranch[nd]; Color col = Hex(RbBranchCol[br]);
        int lv = mgr.TreeLevel(nd), mx = AugmentManager.TreeMaxOf(nd), cost = mgr.TreeCost(nd);
        bool max = lv >= mx, afford = !max && mgr.Stardust >= cost;
        Plate(c, "rb_row_bg", x, y, w, 78f, 0f);
        Plate(c, "rb_row_ring", x, y, w, 78f, 0f).color = col;
        Plate(c, "rb_ic", x + 9f, y + 8f, 40f, 40f, 0f).color = col;
        var ic = PxAt("Ic", c, x + 29f, y + 28f, 28f, 28f).gameObject.AddComponent<Image>();
        ic.sprite = Skin(RbBranchIc[br]); ic.preserveAspect = true; ic.raycastTarget = false;
        Plate(c, "rb_ic_ring", x + 9f, y + 8f, 40f, 40f, 0f);
        string nm = AugmentManager.TreeNames[nd];
        PxTextG(c, nm, x + 58f, y + 18f, 13.5f, Color.white, 1.4f, TextAlignmentOptions.Left);
        PxTextG(c, mx >= 99 ? $"Lv.{lv}" : $"Lv.{lv}/{mx}", x + 58f + MeasureG(nm, 13.5f) + 6f, y + 18.5f, 10f, Hex("#ffd23f"), 1f, TextAlignmentOptions.Left);
        string what = AugmentManager.TreeWhat(nd);
        PxTextG(c, what, x + 58f, y + 37f, AwFit(what, 9.5f, w - 58f - 78f), Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        // 가격 (오른쪽 위) — 먼지가 모자라면 회색, 최대면 "최대"
        float bx = x + w - 8f - 62f, by = y + 8f;
        Plate(c, afford ? "eq_btn_blue" : "eq_btn_gray", bx, by, 62f, 30f, 4f);
        if(max) { var mt = PxTextG(c, "최대", bx + 31f, by + 15f, 12f, Hex("#c8d0e6"), 1.4f); mt.name = "PriceTx"; }
        else {
            string cs = cost.ToString("N0");
            float pw = 18f + 2f + MeasureG(cs, 12f), px = bx + 31f - pw / 2f;
            var di = PxAt("Dust", c, px + 9f, by + 15f, 16f, 16f).gameObject.AddComponent<Image>();
            di.sprite = Skin("ItemIcon_Star_Purple"); di.preserveAspect = true; di.raycastTarget = false;
            var pt = PxTextG(c, cs, px + 20f, by + 15f, 12f, afford ? Color.white : Hex("#c8d0e6"), 1.4f, TextAlignmentOptions.Left); pt.name = "PriceTx";
            int node = nd;
            MdHit(c, bx, by, 62f, 30f, () => {
                if(!mgr.UpgradeTree(node)) return;
                if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
                RbBuildB();
            });
        }
        // 값: 지금 → 강화하면 (최대면 지금 값만)
        Plate(c, "rb_val", x + 9f, y + 54f, w - 18f, 18f, 0f);
        float vx = x + 16f, vy = y + 63f;
        string now = AugmentManager.TreeValue(nd, lv);
        float lim = w - 32f;
        if(max) {
            string line = $"지금 {now} (최대)";
            PxTextG(c, line, vx, vy, AwFit(line, 10f, lim), Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        } else {
            string nx = AugmentManager.TreeValue(nd, lv + 1);
            float full = MeasureG("지금", 9f) + 5f + MeasureG(now, 10f) + 5f + MeasureG("→", 10f) + 5f + MeasureG(nx, 10.5f);
            float k = Mathf.Min(1f, lim / Mathf.Max(1f, full));
            PxTextG(c, "지금", vx, vy, 9f * k, Hex("#7d8bb5"), 0f, TextAlignmentOptions.Left); vx += (MeasureG("지금", 9f) + 5f) * k;
            PxTextG(c, now, vx, vy, 10f * k, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left); vx += (MeasureG(now, 10f) + 5f) * k;
            PxTextG(c, "→", vx, vy, 10f * k, Hex("#ffd23f"), 1f, TextAlignmentOptions.Left); vx += (MeasureG("→", 10f) + 5f) * k;
            PxTextG(c, nx, vx, vy, 10.5f * k, Hex("#7dff9a"), 1f, TextAlignmentOptions.Left);
        }
    }

    void RbLockRow(Transform c, int nd, float x, float y, float w)
    {
        int br = AugmentManager.TreeBranch[nd]; Color col = Hex(RbBranchCol[br]);
        Plate(c, "rb_lock_row", x, y, w, 44f, 0f);
        var cc = col; cc.a = 0.33f;
        Plate(c, "rb_ic", x + 9f, y + 7f, 30f, 30f, 0f).color = cc;
        var ic = PxAt("Ic", c, x + 24f, y + 22f, 20f, 20f).gameObject.AddComponent<Image>();
        ic.sprite = Skin(RbBranchIc[br]); ic.preserveAspect = true; ic.raycastTarget = false; ic.color = new Color(1f, 1f, 1f, 0.5f);
        Plate(c, "rb_ic_ring", x + 9f, y + 7f, 30f, 30f, 0f);
        string nm = AugmentManager.TreeNames[nd];
        int mx = AugmentManager.TreeMaxOf(nd);
        PxTextG(c, nm, x + 48f, y + 15f, 11.5f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        PxTextG(c, mx >= 99 ? $"Lv.{mgr.TreeLevel(nd)}" : $"Lv.{mgr.TreeLevel(nd)}/{mx}", x + 48f + MeasureG(nm, 11.5f) + 6f, y + 15.5f, 10f, Hex("#ffd23f"), 0f, TextAlignmentOptions.Left);
        int req = AugmentManager.TreeRequires[nd];
        string why = req >= 0 ? $"먼저 '{AugmentManager.TreeNames[req]}' 을 찍어야 열려요" : "";
        PxTextG(c, why, x + 48f, y + 31f, 9.5f, Hex("#7d8bb5"), 0f, TextAlignmentOptions.Left);
        var lk = PxAt("Lock", c, x + w - 20f, y + 22f, 16f, 16f).gameObject.AddComponent<Image>();
        lk.sprite = Skin("Icon_Lock03"); lk.preserveAspect = true; lk.raycastTarget = false;
    }
}
