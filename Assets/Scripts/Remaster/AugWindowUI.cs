using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 증강 상세 창 A — 탭 세 개 [가진 증강 · 계열 세트 · 조합] (2026-11-27 사용자 "증강창은 A 좋다 보기 편하다")
// 미리보기: previews/used/augwin_A.png (tools/ui_preview/augwin2_preview.js). 좌표는 미리보기 px (360 × 780, 1px = 3단위)
// - 아래에서 올라오는 판 (높이 640). 원정 창 [자세히]·행성 창 '증강' 에서 열어요 (ShowAugmentList)
// - '처치 · 누적 피해' 는 머리줄에서 빼고 '계열 세트' 탭 맨 위 요약 칸으로 (사용자: "다른 곳으로 옮겨 줘")
// - aug_window_new 0 이면 예전 창 (RemasterUI.ShowAugmentListOld)
public partial class RemasterUI
{
    RectTransform awLayer, awBase, awSheet, awBody;
    int awTab;
    string awSelId;
    Coroutine awSlide;
    // 2026-11-28 사용자: 닫기 밑 여백이 너무 많아요 → 판 높이 640 → 600 (닫기 아래 20)
    // 판 높이: 폰 비율이면 600. 화면이 짧으면 가로는 꽉 채운 채로 높이만 줄여요 (가운데 스크롤 칸이 짧아져요) — 2026-11-28 사용자 "가로는 꽉 채워도 돼, A안이랑 똑같이"
    float awH = 600f;
    static readonly Vector3[] awCorners = new Vector3[4];
    float AwY0 => 780f - awH;   // 판 윗선
    const float AwB = 780f;     // 판 아랫선 (설명 판 · 닫기는 아래 기준)

    void ShowAugmentListNew()
    {
        mgr.PauseForUI();
        AwCloseNow();
        MapFont();
        awLayer = Stretch("AugWindow", modalRoot);
        // 어두운 막은 판과 따로 (형제). 부모에 버튼을 달면 판 안을 눌러도 클릭이 부모로 올라가 닫혔어요 (2026-11-27 사용자)
        var dimRt = Stretch("Dim", awLayer);
        dimRt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.5f);
        dimRt.gameObject.AddComponent<Button>().onClick.AddListener(AwClose);
        var fit = awLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", awLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        awBase = Rect("Base", frame, new Vector2(360 * K, 780 * K), Vector2.zero);
        awBase.anchorMin = awBase.anchorMax = new Vector2(0.5f, 0f); awBase.pivot = new Vector2(0.5f, 0f);
        GenSafe(frame.sizeDelta.y, out _, out float sb);
        awBase.anchoredPosition = new Vector2(0f, sb);   // 홈 바 위로
        // 화면이 짧으면 판이 맨 위까지 올라가요 (2026-11-28 스크린샷) → 판이 화면 세로의 aug_window_max(0.77)까지만 오게 높이를 줄여요 (최소 420)
        float visU = awLayer.rect.height / Mathf.Max(0.0001f, frame.localScale.y);   // 보이는 높이 (프레임 단위)
        awH = Mathf.Clamp((Tuning.Get("aug_window_max", 0.77f) * visU - sb) / K, 420f, 600f);
        // 원정 창에서 열면 원정 창과 윗선을 똑같이 (2026-11-28 사용자 "원정 창이랑 높이 똑같이")
        var exBg = exSheet != null && exSheet.gameObject.activeInHierarchy ? exSheet.Find("ex_sheet") as RectTransform : null;
        if(exBg != null) {
            exBg.GetWorldCorners(awCorners);
            float topU = awBase.InverseTransformPoint(awCorners[1]).y;   // 판 바닥(기준점)에서 원정 창 윗선까지 (단위)
            awH = Mathf.Clamp(topU / K, 300f, 700f);
        }
        awSheet = PxBox("Sheet", awBase, 0, 0, 360, 780);
        awTab = 0; awSelId = null;
        AwBuild();
        awSlide = StartCoroutine(SlideIn(awSheet));
    }

    void AwClose()
    {
        if(awLayer == null) return;
        AwCloseNow();
        if(mgr != null) mgr.ResumeFromUI();
    }
    void AwCloseNow()
    {
        if(awSlide != null) { StopCoroutine(awSlide); awSlide = null; }
        if(awLayer != null) Destroy(awLayer.gameObject);
        awLayer = null; awSheet = null; awBody = null;
    }

    void AwBuild()
    {
        foreach(Transform ch in awSheet) Destroy(ch.gameObject);
        var s = awSheet;
        float y0 = AwY0;
        // 판 (+ 아래 홈 바 자리까지 같은 색)
        MtSolid(s, 0f, 780f, 360f, 160f, Hex("#1a1f44")).raycastTarget = true;
        var bg = Plate(s, "aw_sheet", 0f, y0, 360f, awH, 0f);
        bg.raycastTarget = true;   // 판을 눌러도 닫히지 않게
        bg.gameObject.AddComponent<MdSwipe>().onSwipe = up => { if(!up) AwClose(); };
        // 제목 위 손잡이 막대는 뺐어요 (2026-11-28 사용자: 서랍 말고는 다 없애). 아래로 밀면 닫히는 건 그대로
        bool planet = mgr.InPlanetRun;
        PxText(s, planet ? "이 행성의 증강" : "이번 원정의 증강", 180f, y0 + 28f, 19f, Color.white, 2f, Navy);
        Plate(s, "ex_close", 318f, y0 + 12f, 30f, 30f, 4f);
        MdHit(s, 314f, y0 + 8f, 38f, 38f, AwClose);
        string bless = planet ? $"행성 Lv.{mgr.PlanetLevel}" : "축복: " + (mgr.Blessing >= 0 ? AugmentDefs.GodName((AugTag)mgr.Blessing) : "없음");
        PxText(s, bless, 16f, y0 + 55f, 11f, Hex("#cfd8ff"), 1.2f, Navy, TextAlignmentOptions.Left);

        // 데이터
        var ids = mgr.OwnedOrder;
        var tags = new List<AugTag>();
        foreach(var t in AugmentDefs.MainTags) if(mgr.TagCount(t) > 0) tags.Add(t);
        tags.Sort((a, b) => mgr.TagCount(b).CompareTo(mgr.TagCount(a)));
        var combos = new List<int>();
        for(int i = 0; i < AugmentDefs.Combos.Length; i++) {
            var c = AugmentDefs.Combos[i];
            if(mgr.TagCount(c.a) > 0 && mgr.TagCount(c.b) > 0) combos.Add(i);
        }
        combos.Sort((a, b) => mgr.ComboTier(b).CompareTo(mgr.ComboTier(a)));

        // 탭 (16, 70, 328 × 32 · 안쪽 3 · 사이 3)
        Plate(s, "aw_tabs", 16f, y0 + 70f, 328f, 32f, 0f);
        string[] names = { $"가진 증강 {ids.Count}", $"계열 세트 {tags.Count}", $"조합 {combos.Count}" };
        float tw = (328f - 6f - 6f) / 3f;
        for(int k = 0; k < 3; k++) {
            float x = 16f + 3f + k * (tw + 3f);
            if(k == awTab) Plate(s, "aw_tab_on", x, y0 + 73f, tw, 26f, 0f);
            PxText(s, names[k], x + tw / 2f, y0 + 86f, 12f, k == awTab ? Hex("#3a2400") : Hex("#cfd8ff"));
            int kk = k;
            MdHit(s, x, y0 + 73f, tw, 26f, () => { if(awTab != kk) { awTab = kk; AwBuild(); } });
        }

        if(awTab == 0) AwOwned(s, ids);
        else if(awTab == 1) AwSets(s, tags);
        else AwCombos(s, combos);

        // 닫기 (120, 546, 120 × 34)
        // 닫기·설명 판을 아래로 (2026-11-28 사용자): 닫기 아래 여백 12
        Plate(s, "aw_btn_gray", 120f, AwB - 46f, 120f, 34f, 4f);
        PxText(s, "닫기", 180f, AwB - 29f, 15f, Color.white, 2f, Navy);
        MdHit(s, 120f, AwB - 46f, 120f, 34f, AwClose);
        GameFontAll(s);   // 미리보기 크기·미원 글꼴 그대로 (예전 CrispTexts 는 0.82 배로 줄이고 글꼴이 섞였어요 — 2026-11-28 화면 비교 shot_req_40)
    }

    // 세로 스크롤 판 (미리보기 px). content 안 좌표는 content 왼쪽 위 기준
    RectTransform AwScroll(Transform s, float x, float y, float w, float h, float contentH)
    {
        var view = PxBox("View", s, x, y, w, h);
        view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        // 끝이 칼같이 잘려 보여서 (2026-11-28 사용자) 위아래 10px 를 부드럽게 흐려요. 그래서 보는 칸을 위아래 10px 씩 넓히고 내용을 10px 내려 놓아요
        view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, Mathf.RoundToInt(10f * K));
        var content = PxBox("Content", view, 0, 0, w, Mathf.Max(h, contentH));
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view; sr.content = content; sr.horizontal = false;
        sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40f;
        return content;
    }

    // 계열 배지 (색 · 첫 글자)
    void AwBadge(Transform s, AugTag t, float x, float y, float size)
    {
        Plate(s, "aw_badge", x, y, size, size, 0f).color = AugmentDefs.TagColor(t);
        PxText(s, AugmentDefs.TagName(t).Substring(0, 1), x + size / 2f, y + size / 2f, size * 0.5f, Color.white, 1.2f, Navy);
    }
    Sprite AwIcon(AugmentDef d) => d != null && !string.IsNullOrEmpty(d.icon) ? Resources.Load<Sprite>("AugmentIcons/" + d.icon) : null;
    void AwIconOrBadge(Transform s, AugmentDef d, float cx, float cy, float size)
    {
        var sp = AwIcon(d);
        if(sp != null) {
            var img = PxAt("Icon", s, cx, cy, size, size).gameObject.AddComponent<Image>();
            img.sprite = sp; img.preserveAspect = true; img.raycastTarget = false;
        } else AwBadge(s, d.tag, cx - size * 0.4f, cy - size * 0.4f, size * 0.8f);
    }
    // 글자가 칸보다 길면 줄여요
    float AwFit(string t, float size, float w) => Mathf.Min(size, size * w / Mathf.Max(1f, MeasureText(t, size)));

    // ---- 탭 1: 가진 증강 (4칸 격자 76 × 88, 사이 8) + 아래 설명 판
    void AwOwned(Transform s, IReadOnlyList<string> ids)
    {
        float y0 = AwY0;
        if(awSelId == null && ids.Count > 0) awSelId = ids[0];
        int rows = (ids.Count + 4) / 5;
        // 보는 칸: 위 114 ~ 설명 판 위 (선택 테두리 3px 가 안 잘리게 4px 넓혀요)
        var c = AwScroll(s, 12f, y0 + 104f, 336f, (AwB - 154f) - (y0 + 104f), rows * 80f + 20f);
        if(ids.Count == 0) PxText(s, "아직 증강이 없어요\n스테이지를 넘으면 하나씩 얻어요", 180f, (y0 + 104f + AwB - 154f) / 2f, 13f, Hex("#9fb0d8"));
        for(int i = 0; i < ids.Count; i++) {
            var d = AugmentDefs.Get(ids[i]); if(d == null) continue;
            int lv = mgr.Level(d.id);
            float x = 4f + (i % 5) * 66.5f, y = 10f + (i / 5) * 80f;
            bool sel = ids[i] == awSelId;
            Plate(c, "aw_cell5_bg", x, y, 62f, 74f, 4f);
            if(sel) Plate(c, "aw_cell5_sel", x, y, 62f, 74f, 3f);
            else Plate(c, "aw_cell5_ring", x, y, 62f, 74f, 0f).color = AugmentDefs.GradeColor(d.grade);
            var dot = Plate(c, "aw_dot8", x + 5.5f, y + 5.5f, 8f, 8f, 0f); dot.color = AugmentDefs.TagColor(d.tag);
            AwIconOrBadge(c, d, x + 31f, y + 24.75f, 30f);
            PxText(c, d.name, x + 31f, y + 46.4f, AwFit(d.name, 9f, 57f), Color.white, 1.2f, Navy);
            PxText(c, "★" + lv, x + 31f, y + 58.6f, 9f, Hex("#ffd23f"), 1.2f, Navy);
            string id = ids[i];
            MdHit(c, x, y, 62f, 74f, () => { awSelId = id; AwBuild(); });
        }
        // 설명 판 (16, 430, 328 × 96)
        float py = AwB - 152f;
        Plate(s, "aw_desc", 16f, py, 328f, 96f, 4f);
        var sd = awSelId != null ? AugmentDefs.Get(awSelId) : null;
        if(sd == null) { PxText(s, "증강을 누르면 설명이 보여요", 180f, py + 48f, 12f, Hex("#9fb0d8")); return; }
        int slv = mgr.Level(sd.id);
        AwIconOrBadge(s, sd, 50.5f, py + 24.5f, 44f);
        float x0 = 80.5f;
        PxText(s, sd.name, x0, py + 21.5f, 15f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left); x0 += MeasureText(sd.name, 15f) + 5f;
        PxText(s, "★" + slv, x0, py + 22.5f, 12f, Hex("#ffd23f"), 1.2f, Navy, TextAlignmentOptions.Left); x0 += MeasureText("★" + slv, 12f) + 5f;
        string tagLine = sd.tag == AugTag.Weapon ? $"무기 전용 · {AugmentDefs.WeaponName(sd.requiredWeapon)}" : $"{AugmentDefs.TagName(sd.tag)} · {AugmentDefs.GradeName(sd.grade)}";
        PxText(s, tagLine, x0, py + 23f, 10f, Color.Lerp(AugmentDefs.TagColor(sd.tag), Color.white, 0.25f), 1.2f, Navy, TextAlignmentOptions.Left);
        var t = PxText(s, sd.describe(slv), 80.5f, py + 38.5f + 25f, 12f, Hex("#e6efff"), 1f, Navy, TextAlignmentOptions.Left, 251f);
        t.rectTransform.sizeDelta = new Vector2(251f * K, 50f * K);
        t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Ellipsis;
        t.alignment = TextAlignmentOptions.TopLeft; t.lineSpacing = 12f;
    }

    // ---- 탭 2: 계열 세트 — 맨 위 요약 (처치 · 누적 피해) + 계열마다 카드 (2 · 4 · 6 · 8 효과 2 × 2)
    void AwSets(Transform s, List<AugTag> tags)
    {
        float y0 = AwY0;
        // 카드 목록 (보는 칸 152 ~ 532)
        var c = AwScroll(s, 12f, y0 + 104f, 336f, (AwB - 52f) - (y0 + 104f), tags.Count * 108f + 20f);
        if(tags.Count == 0) { PxText(s, "같은 계열 증강을 2개 모으면 세트 효과가 켜져요", 180f, y0 + 260f, 12f, Hex("#9fb0d8")); return; }
        int[] tiers = { 2, 4, 6, 8 };
        for(int i = 0; i < tags.Count; i++) {
            var t = tags[i]; int n = mgr.TagCount(t); Color col = AugmentDefs.TagColor(t);
            float cx = 4f, cyy = 10f + i * 108f;
            Plate(c, "aw_setcard", cx, cyy, 328f, 100f, 4f);
            // 머리: 배지 22 · 이름 개수 14 · 2/4/6/8 점 14
            float hx = cx + 2.5f + 10f, hy = cyy + 2.5f + 8f;
            AwBadge(c, t, hx, hy, 22f); hx += 22f + 6f;
            string nm = $"{AugmentDefs.TagName(t)} {n}";
            PxText(c, nm, hx, hy + 11f, 14f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left); hx += MeasureText(nm, 14f) + 6f;
            foreach(int tr in tiers) {
                bool on = n >= tr;
                var dimg = Plate(c, on ? "aw_dot14_on" : "aw_dot14_off", hx, hy + 4f, 14f, 14f, 0f);
                if(on) dimg.color = col;
                PxText(c, tr.ToString(), hx + 7f, hy + 11f, 8f, on ? Navy : Hex("#8a93b8"));
                hx += 14f + 3f;
            }
            // 저주 카드: 머리 오른쪽에 처치 · 누적 피해 (처치할수록 쌓이는 저주 효과라서 여기, 2026-11-28 사용자)
            if(t == AugTag.Curse) {
                string ks = $"처치 {mgr.ExpeditionKills:N0}" + (mgr.CurseStackTotal > 0 ? $" · 누적 피해 +{mgr.CurseStackTotal * 100:0.#}%" : "");
                float rw = cx + 328f - 2.5f - 12f - hx;
                PxText(c, ks, cx + 328f - 2.5f - 12f, hy + 11f, AwFit(ks, 10f, rw), Hex("#d9b3ff"), 1.2f, Navy, TextAlignmentOptions.Right);
            }
            // 효과 2 × 2 (150.5 × 24, 사이 6)
            for(int k = 0; k < 4; k++) {
                bool on = n >= tiers[k];
                float ex = cx + 2.5f + 8f + (k % 2) * 156.5f, ey = cyy + 2.5f + 36f + (k / 2) * 30f;
                var timg = Plate(c, on ? "aw_tier_on" : "aw_tier_off", ex, ey, 150.5f, 24f, 0f);
                if(on) timg.color = col;
                PxText(c, tiers[k].ToString(), ex + 7.5f, ey + 12f, 10f, on ? Color.white : Hex("#6b6f8a"), on ? 1.2f : 0f, Navy, TextAlignmentOptions.Left);
                string e = AugmentDefs.SynergyText(t, tiers[k]);
                float ew = 150.5f - 7.5f - MeasureText(tiers[k].ToString(), 10f) - 5f - 6f;
                PxText(c, e, ex + 7.5f + MeasureText(tiers[k].ToString(), 10f) + 5f, ey + 12f, AwFit(e, 9f, ew), on ? Color.white : Hex("#7a80a0"), on ? 1f : 0f, Navy, TextAlignmentOptions.Left);
            }
        }
    }

    // ---- 탭 3: 조합 — 두 계열을 모두 가진 조합 (켜짐 금색 / 아직 회색 + 필요 개수)
    void AwCombos(Transform s, List<int> combos)
    {
        float y0 = AwY0;
        var c = AwScroll(s, 12f, y0 + 104f, 336f, (AwB - 52f) - (y0 + 104f), combos.Count * 78f + 20f);
        if(combos.Count == 0) { PxText(s, "서로 다른 두 계열을 각각 2개씩 모으면 켜져요", 180f, y0 + 260f, 12f, Hex("#9fb0d8")); return; }
        for(int i = 0; i < combos.Count; i++) {
            var cd = AugmentDefs.Combos[combos[i]];
            int tier = mgr.ComboTier(combos[i]);
            bool on = tier > 0;
            float x = 4f, y = 10f + i * 78f;
            Plate(c, on ? "aw_combo_on" : "aw_combo_off", x, y, 328f, 70f, 4f);
            float hx = x + 12.5f, hy = y + 2.5f + 8f + 9f;
            string mark = on ? "●" : "○";
            PxText(c, mark, hx, hy, 11f, on ? Hex("#ffd23f") : Hex("#6b6f8a"), 0f, null, TextAlignmentOptions.Left); hx += MeasureText(mark, 11f) + 6f;
            string nm = $"{cd.god} · {cd.name}{(tier == 2 ? " 2단계" : "")}";
            PxText(c, nm, hx, hy, 14f, on ? Color.white : Hex("#9fb0d8"), on ? 1.6f : 1f, Navy, TextAlignmentOptions.Left);
            // 오른쪽 칩 [배지 16 · 개수/필요]
            int need = tier == 0 ? 2 : 4;
            float rx = x + 328f - 2.5f - 8f;
            foreach(var t in new[] { cd.b, cd.a }) {
                int n = mgr.TagCount(t);
                string txt = tier == 2 ? n.ToString() : $"{n}/{need}";
                float cw = 2f + 16f + 3f + MeasureText(txt, 10f) + 6f;
                rx -= cw;
                Plate(c, "aw_chip", rx, y + 9.5f, cw, 20f, 0f);
                AwBadge(c, t, rx + 2f, y + 11.5f, 16f);
                PxText(c, txt, rx + 21f, y + 19.5f, 10f, n >= need || tier == 2 ? Color.white : Hex("#ff8a8a"), 1f, Navy, TextAlignmentOptions.Left);
                rx -= 4f;
            }
            string eff = tier == 2 ? cd.tier2 : cd.tier1;
            PxText(c, eff, x + 12.5f, y + 47.5f, AwFit(eff, 11f, 303f), on ? Hex("#e6efff") : Hex("#7a80a0"), on ? 1f : 0f, Navy, TextAlignmentOptions.Left);
        }
    }
}
