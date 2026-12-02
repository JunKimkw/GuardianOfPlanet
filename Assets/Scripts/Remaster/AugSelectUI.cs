using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 가진 증강 1개 고르기 창 A (2026-12-02 사용자 "A로 해 줘 · 그만두기랑 안 가져가기가 밑 UI 랑 너무 붙어 있어")
//  두 카드가 같이 써요: 다시 쓰기 (버릴 증강 → 그 레벨만큼 다시 고르기) · 데메테르의 씨앗 (환생할 때 가져갈 증강 → 다음 원정 ★1)
//  미리보기 = previews/used/aug_select_A_single.png (tools/ui_preview/aug_select_preview.js single · 자리 = previews/used/aug_select_A_measure.json)
//  판 그림 = render_sprites.js (at_win · as_cell · as_ring · as_tile_* · as_bar · ap_btn_gold / green / gray · ex_close)
//  폰 360 × 780 px:
//  | 것 | px | 색 · 글 |
//  |---|---|---|
//  | 창 | 왼쪽 12 · 위 116 · 336 × 576 | at_win (#2c3570→#232b62→#1a1f44 · 남색 3 · 위 광택) |
//  | 제목 | 가운데 y 142 | 20 흰색 외곽선 2 ("다시 쓰기" / "데메테르의 씨앗") |
//  | 부제 | 가운데 y 169.5 | 10.5 #cfd8ff |
//  | ✕ | 가운데 (322, 140) · 28 | ex_close (= 그만두기 · 안 가져가기) |
//  | 칸 | 왼쪽 30 + 열 × 76 · 위 194 + 줄 × 92 · 72 × 88 (4칸) · 넘치면 스크롤 (보는 칸 y 184 ~ 554, 위아래 흐림 10) | as_cell #1b2250 · 고른 칸 as_ring 3 (다시 쓰기 #ff5a5a · 데메테르 #ffd23f) |
//  |  그림 칸 | 칸 가운데 · 위 + 6 · 46 | as_tile_* (등급 테두리) · 그림 32.2 |
//  |  이름 | 가운데 y = 칸 위 + 61.56 (5글자 넘으면 9 → + 60.63) | 10.5 / 9 · 등급 색 · 외곽선 1.2 |
//  |  ★ | 가운데 y = 칸 위 + 77.38 (이름 9 면 + 75.5) | 10 #ffd23f 외곽선 1.2 |
//  | 고른 증강 줄 | 왼쪽 30 · 위 562 · 300 × 30 · 글 가운데 y 577 | as_bar · 11.5 외곽선 1 (다시 쓰기 #ff8a8a · 데메테르 #ffd23f) · 안 골랐으면 #9fb0d8 안내 |
//  | 버튼 | 왼쪽 80 · 위 602 · 200 × 42 · 글 y 623 | 고르면 ap_btn_gold (다시 쓰기) / ap_btn_green (데메테르) · 안 고르면 ap_btn_gray · 16 (외곽선 AugBtnOl) |
//  | 아래 글 | 가운데 y 673.5 | 10.5 #9fb0d8 "그만두기 (카드는 사라져요)" / "안 가져가기" |
public partial class RemasterUI
{
    RectTransform asLayer;
    public bool AugSelectOpen => asLayer != null;

    public void ShowAugSelect(bool rewrite, List<(AugmentDef d, int lv)> items, Action<AugmentDef> onPick, Action onCancel)
    {
        MapFont();
        if(asLayer != null) { Destroy(asLayer.gameObject); asLayer = null; openModals = Mathf.Max(0, openModals - 1); MdHideFor(false); }
        asLayer = Stretch("AugSelect", modalRoot);
        var cv = asLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("aug_select_sort", 650f));   // 환생 창 위
        asLayer.gameObject.AddComponent<GraphicRaycaster>();
        Stretch("Dim", asLayer).gameObject.AddComponent<Image>().color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.66f);
        var fit = asLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", asLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var s = PxBox("Sheet", frame, 0f, 0f, 360f, 780f);
        openModals++;
        MdHideFor(true);

        bool done = false;
        int picked = -1;
        Color selC = rewrite ? Hex("#ff5a5a") : Hex("#ffd23f");
        Action close = () => {
            if(asLayer != null) Destroy(asLayer.gameObject);
            asLayer = null;
            MdHideFor(false);
            openModals = Mathf.Max(0, openModals - 1);
            RefreshHUD();
        };
        Action cancel = () => { if(done) return; done = true; close(); onCancel?.Invoke(); };

        Plate(s, "at_win", 12f, 116f, 336f, 576f, 8f);
        PxTextG(s, rewrite ? "다시 쓰기" : "데메테르의 씨앗", 180f, 142f, 20f, Color.white, 2f);
        PxTextG(s, rewrite ? "버릴 증강 1개를 골라요 · 그 레벨만큼 다시 골라요" : "다음 원정에 가져갈 증강 1개 · ★1로 시작해요", 180f, 169.5f, 10.5f, Hex("#cfd8ff"), 0f);
        Plate(s, "ex_close", 308f, 126f, 28f, 28f, 0f);
        MdHit(s, 304f, 122f, 36f, 36f, () => cancel());

        // 칸 (스크롤: 보는 칸 184 ~ 554, 내용은 10 내려서 — AwScroll 위아래 흐림) · 12-02 사용자 "스크롤하면 문구랑 너무 붙어" → 176 → 184 (칸 186 → 194)
        int n = items.Count, rows = (n + 3) / 4;
        var c = AwScroll(s, 12f, 184f, 336f, 370f, rows * 92f - 4f + 20f);
        var rings = new Image[n];
        TextMeshProUGUI lineTx = null;
        Image btnImg = null; TextMeshProUGUI btnTx = null;
        for(int i = 0; i < n; i++) {
            var (d, lv) = items[i];
            int idx = i;
            float x = 18f + (i % 4) * 76f, y = 10f + (i / 4) * 92f;   // AwScroll content 안 (창 왼쪽 12 · 보는 칸 위 176 기준)
            var cell = Plate(c, "as_cell", x, y, 72f, 88f, 0f);
            cell.raycastTarget = true;
            var ring = Plate(c, "as_ring", x - 2f, y - 2f, 76f, 92f, 0f);
            ring.color = selC; ring.gameObject.SetActive(false);
            rings[i] = ring;
            string gk = d.grade == AugGrade.Gold ? "gold" : d.grade == AugGrade.Prism ? "prism" : "silver";
            Plate(c, "as_tile_" + gk, x + 13f, y + 6f, 46f, 46f, 0f);
            var ic = PxAt("Icon", c, x + 36f, y + 29f, 32.2f, 32.2f).gameObject.AddComponent<Image>();
            ic.sprite = AwIcon(d) ?? Skin(AugmentDefs.TagPic(d.tag)); ic.preserveAspect = true; ic.raycastTarget = false;
            bool small = d.name.Length > 5;
            float ns = AwFit(d.name, small ? 9f : 10.5f, 68f);
            PxTextG(c, d.name, x + 36f, y + (small ? 60.63f : 61.56f), ns, ApNameCol(d), 1.2f);
            PxTextG(c, "★" + lv, x + 36f, y + (small ? 75.5f : 77.38f), 10f, Hex("#ffd23f"), 1.2f);
            // 누르기 (스크롤과 같이 쓰려고 Button 이 아니라 칸 판에 클릭)
            var btn = cell.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => {
                if(done) return;
                picked = idx;
                for(int k = 0; k < n; k++) rings[k].gameObject.SetActive(k == picked);
                var (pd, plv) = items[picked];
                lineTx.text = rewrite ? $"{pd.name} ★{plv} 버리기 → 고르기 {plv}번" : $"{pd.name} → 다음 원정 ★1로 시작";
                lineTx.color = rewrite ? Hex("#ff8a8a") : Hex("#ffd23f");
                btnImg.sprite = MapSprite(rewrite ? "ap_btn_gold" : "ap_btn_green"); btnTx.color = Color.white;
            });
        }

        // 고른 증강 줄 · 버튼 · 아래 글
        Plate(s, "as_bar", 30f, 562f, 300f, 30f, 0f);
        lineTx = PxTextG(s, rewrite ? "버릴 증강을 눌러요" : "가져갈 증강을 눌러요", 180f, 577f, 11.5f, Hex("#9fb0d8"), 1f);
        btnImg = Plate(s, "ap_btn_gray", 80f, 602f, 200f, 42f, 4f);
        btnTx = PxTextG(s, rewrite ? "버리고 다시 고르기" : "가져가기", 180f, 623f, 16f, Hex("#c8d0e6"), 1.6f);
        RlBold(btnTx, AugBtnOl);
        MdHit(s, 80f, 602f, 200f, 42f, () => {
            if(done || picked < 0) return;
            done = true; close();
            onPick?.Invoke(items[picked].d);
        });
        PxTextG(s, rewrite ? "그만두기 (카드는 사라져요)" : "안 가져가기", 180f, 673.5f, 10.5f, Hex("#9fb0d8"), 0f);
        MdHit(s, 110f, 660f, 140f, 28f, () => cancel());

        StartCoroutine(SlideIn(s));
    }
}

// 다시 쓰기 · 데메테르의 씨앗 (증강 v3 풍요 M 카드, 2026-12-02)
public partial class AugmentManager
{
    bool rewritePending;
    string aug3Seed = "";   // 데메테르: 다음 원정에 ★1 로 줄 증강 id (저장)

    // 고를 수 있는 가진 증강 (받은 순서) — 규칙 · 다시 쓰기 · 데메테르 · 무기 · 합체 카드는 빼요
    List<(AugmentDef d, int lv)> OwnedForSelect()
    {
        var list = new List<(AugmentDef d, int lv)>();
        foreach(var id in order) {
            var d = AugmentDefs.Get(id);
            int lv = Level(id);
            if(d == null || lv <= 0) continue;
            if(d.tag == AugTag.Rule || d.id == "rewrite" || d.id == "demeter" || d.grantWeapon != SideWeapon.None || d.fusionCard) continue;
            list.Add((d, lv));
        }
        return list;
    }

    // 다시 쓰기: 받은 뒤 창이 다 닫히면 (LateUpdate) 버릴 증강 고르기 → 그 레벨만큼 고르기 (pendingPulls)
    void TryShowRewrite()
    {
        if(!rewritePending || pullShowing || ui.Busy) return;
        rewritePending = false;
        var items = OwnedForSelect();
        if(items.Count == 0) return;
        pullShowing = true;
        PauseForUI();
        ui.ShowAugSelect(true, items, d => {
            pullShowing = false; ResumeFromUI();
            int lv = Level(d.id);
            levels.Remove(d.id); order.Remove(d.id);
            OnAugmentsChanged();
            ui.RefreshHUD();
            Debug.Log($"[다시 쓰기] {d.name} ★{lv} 버림 → 고르기 {lv}번");
            QueuePull(lv);
        }, () => { pullShowing = false; ResumeFromUI(); Debug.Log("[다시 쓰기] 그만두기"); });
    }

    // 데메테르: 환생 버튼 → 가져갈 증강 고르기 → 환생 (고르든 안 고르든)
    bool TryDemeterBeforeRebirth()
    {
        if(!AugmentDefs.V3 || planetSnap != null || Level("demeter") <= 0) return false;
        var items = OwnedForSelect();
        if(items.Count == 0) return false;
        PauseForUI();
        ui.ShowAugSelect(false, items, d => { ResumeFromUI(); aug3Seed = d.id; Debug.Log($"[데메테르] 다음 원정에 {d.name} ★1"); DoRebirthCore(); },
            () => { ResumeFromUI(); DoRebirthCore(); });
        return true;
    }

    // [개발] X: 다시 쓰기를 받은 것처럼 창 바로 (없으면 카드도 줘요) — 고른 증강을 정말 버리고 고르기가 이어져요
    void DevRewrite()
    {
        var d = AugmentDefs.Get("rewrite");
        if(d != null && Level("rewrite") <= 0) Apply(d, false);
        rewritePending = true;
        if(OwnedForSelect().Count == 0) Debug.Log("[개발] 다시 쓰기: 버릴 증강이 없어요 (F1 로 먼저 받아요)");
    }
    // [개발] Shift+X: 데메테르 창만 (환생은 안 해요) — 고르면 씨앗만 저장 → 다음 환생 출발 때 ★1
    void DevDemeter()
    {
        var items = OwnedForSelect();
        if(items.Count == 0) { Debug.Log("[개발] 데메테르: 가져갈 증강이 없어요 (F1 로 먼저 받아요)"); return; }
        PauseForUI();
        ui.ShowAugSelect(false, items, d => { ResumeFromUI(); aug3Seed = d.id; Debug.Log($"[개발] 데메테르 씨앗 = {d.name} (다음 환생 출발 때 ★1)"); },
            () => { ResumeFromUI(); Debug.Log("[개발] 데메테르: 안 가져가기"); });
    }

    // 새 원정 출발 때 (StartExpeditionAfterSetup)
    void GrantSeedV3(List<string> got)
    {
        if(string.IsNullOrEmpty(aug3Seed)) return;
        var d = AugmentDefs.Get(aug3Seed);
        aug3Seed = "";
        if(d == null || Level(d.id) > 0) return;
        Apply(d, false);
        got.Add(d.name + " (데메테르)");
    }
}
