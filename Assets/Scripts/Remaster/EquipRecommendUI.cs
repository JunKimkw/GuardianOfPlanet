using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 추천 장착 — 화면 (2026-12-02 사용자: 버튼 자리 "A 로 해 줘" → 카드 "전투용 보스용 두 가지로" → "좋아 이대로 넣어 줘")
//  미리보기 tools/ui_preview/equip_rec_preview.js → previews/used/equip_rec_abc_A선택.png · equip_rec_tabs.png (비교용 single: node equip_rec_preview.js single_fight 등)
//  계산은 EquipRecommend.cs · equip_rec 0 = 버튼 없음 (예전 '분해하기' 하나)
//
// ① 버튼 (장비 창 프리셋 1~4 줄 오른쪽): [추천 장착] 금 er_btn_y · [분해하기] 보라 er_btn_p — 같은 폭, 높이 25, 사이 6, 글 11.5 외곽선 1 (MgEdge)
//    폭 = (프리셋 오른쪽 끝 ~ 장착 칸 판 오른쪽 끝 − 8 − 6) ÷ 2, 52 ~ 92 (화면마다 달라서 매 프레임 재요). 높이 = 장착 칸 판 위 dismantle_btn_up
// ② 카드 (자리 비운 사이 카드와 같은 판 · ✕ · 금 버튼). px (폰 360 × 780), py = 카드 위 (두 탭 중 큰 높이로 가운데 → 탭을 바꿔도 위는 그대로)
//  | 물건 | 자리 · 크기 | 글 · 색 |
//  |---|---|---|
//  | 판 aws_panel | (30, py) 300 × ph · ph = by + 44 + 24 (가장 셈 18) | |
//  | 제목 | 가운데 y py + 28.5 | '추천 장착' 18 흰 외곽선 2 |
//  | ✕ ex_close | (287, py + 13) 30 | |
//  | 탭 판 er_tabs | (48, py + 50) 264 × 30 | |
//  | 탭 er_tab_on (고른 것) | (51 + k × 131, py + 53) 127 × 24 | '전투용' · '보스용' 12.5 · 고른 #3a2400 / 아닌 #cfd8ff |
//  | 요약 (전투용) | 가운데 y py + 96, 조각 사이 5 | '전투력' 11 #9fb0d8 · 지금 13 흰 1.4 · '→' 11 #cfd8ff · 추천 13 #ffd23f 1.4 · '+28%' 11 #7dff9a 1.2 |
//  | 요약 (보스용) | py + 96 / py + 112 | '보스에게 주는 피해' 11 #9fb0d8 · '+41%' 14 #7dff9a 1.4 / '전투력 A → B' 10 #9fb0d8 |
//  | 줄 aws_row | (48, r0 + i × 44) 264 × 40 · r0 = py + 110 (보스용 + 14) | 부위 10 #9fb0d8 (왼 56) · 지금 칸 (88, +5) 30 · '→' 12 #cfd8ff (가운데 128) · 추천 칸 (138, +5) 30 |
//  |   | 이름 왼 176 · 가운데 y +14.05 / 등급 · Lv +27.4 | 이름 12 흰 1.4 · '전설 · Lv.3' 9.5 등급 밝은 색 1 |
//  | 칸 | mg_cell_<등급> + 장비 그림 (×0.72, 왼 ×0.14 · 위 ×0.12) · 빈 칸 er_tile_empty | |
//  | 세트 줄 (새로 맞거나 늘어나는 세트) | (48, r0 + 줄 × 44) 264 × 24 es_bar | 이름 10 흰 1 (왼 + 6.9) · 점 8 (사이 9.8) · 효과 10 #ffe14a 1 · 오른쪽 '새로 맞아요' / 'A개 → B개' 8 #c9b8ff |
//  | 바꿀 게 없음 | (48, r0) 264 × 60 aws_row | '지금이 가장 센 조합이에요' 13 흰 1.4 (+22.3) · '더 센 장비를 얻으면 여기서 바로 바꿔요' 10 #9fb0d8 (+39.5) |
//  | [장착하기] ad_btn_gold (없으면 ad_btn_gray) | (51, by) 258 × 44 · by = 줄 끝 + 14 (세트 줄 있으면 그 아래 + 14 · 없음 칸 아래 + 18) | 15 흰 외곽선 2 (회색일 땐 #c8d0e6) |
public partial class RemasterUI
{
    static bool EqRecOn => Tuning.Get("equip_rec", 1f) > 0f;

    // ---- ① 버튼
    RectTransform rqGs, rqPresets, rqDisHolder, rqRecHolder;
    UnityEngine.Events.UnityAction rqDisAct;
    float rqBtnW = -1f;

    // SetupEquipSortBar 가 '분해하기' 대신 불러요: 장착 칸 판(Group_Slots) 오른쪽 위에 두 버튼
    void RqSetupButtons(RectTransform gs, UnityEngine.Events.UnityAction disAct)
    {
        rqGs = gs;
        rqPresets = gs.parent != null ? gs.parent.Find("Equip Set") as RectTransform : null;
        rqDisAct = disAct;
        rqDisHolder = RqHolder("Dismantle (remaster)");
        rqRecHolder = RqHolder("Recommend (remaster)");
        rqBtnW = -1f;
        RqLayoutButtons();
    }
    RectTransform RqHolder(string name)
    {
        var h = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        h.SetParent(rqGs, false);
        h.anchorMin = h.anchorMax = new Vector2(1f, 1f);
        h.pivot = new Vector2(1f, 0f);
        h.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;   // 장착 칸 판엔 가로 정렬이 있어요
        return h;
    }

    // 매 프레임 (장비 창이 보일 때): 프리셋 끝 ~ 판 끝 사이에 같은 폭 두 개. 폭이 바뀔 때만 다시 그려요
    readonly Vector3[] rqCorners = new Vector3[4];
    void RqLayoutButtons()
    {
        if(rqGs == null || rqDisHolder == null) return;
        const float bh = 25f, gap = 6f, gapL = 8f;
        float avail = -1f;
        if(rqPresets != null) {
            float right = float.MinValue; Vector3 rp = Vector3.zero;
            foreach(Transform ch in rqPresets) {
                var rt = ch as RectTransform;
                if(rt == null || !ch.gameObject.activeSelf) continue;
                rt.GetWorldCorners(rqCorners);
                if(rqCorners[2].x > right) { right = rqCorners[2].x; rp = rqCorners[2]; }
            }
            if(right == float.MinValue) { rqPresets.GetWorldCorners(rqCorners); rp = rqCorners[2]; }
            avail = (rqGs.rect.xMax - rqGs.InverseTransformPoint(rp).x) / K;   // 미리보기 px (장착 칸 판 안)
        }
        float w = avail > 0f ? Mathf.Clamp((avail - gapL - gap) / 2f, 52f, 92f) : 70f;
        w = Mathf.Round(w * 2f) / 2f;
        if(Mathf.Abs(w - rqBtnW) < 0.25f) return;
        rqBtnW = w;
        float up = Tuning.Get("dismantle_btn_up", 20f);
        RqBuildBtn(rqDisHolder, "er_btn_p", "분해하기", w, bh, up, 0f, rqDisAct);
        RqBuildBtn(rqRecHolder, "er_btn_y", "추천 장착", w, bh, up, -(w + gap), () => {
            if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
            ShowEquipRec();
        });
#if UNITY_EDITOR
        Debug.Log($"[추천 장착] 버튼 폭 {w}px (프리셋 끝 ~ 판 끝 {avail:0.#}px)");
#endif
    }
    void RqBuildBtn(RectTransform h, string sprite, string label, float w, float bh, float up, float x, UnityEngine.Events.UnityAction act)
    {
        ClearKids(h);
        h.sizeDelta = new Vector2(w * K, bh * K);
        h.anchoredPosition = new Vector2(x * K, up);
        Plate(h, sprite, 0f, 0f, w, bh, 3f);
        string t = label;
        if(label == "추천 장착" && MeasureG(t, 11.5f) > w - 8f) t = "추천";   // 아주 좁은 화면
        GameFont(PxText(h, t, w / 2f, bh / 2f, 11.5f, Color.white, 1f, MgEdge), true, MgEdge);
        if(act != null) JobHit(h, "Hit", 0f, 0f, w, bh, act);
    }

    // ---- ② 카드
    RectTransform rqLayer, rqCard, rqBody;
    EquipRecommend.Result rqRes0, rqRes1;
    int rqTab;
    float rqPy;
    static readonly string[] RqGradeName = { "일반", "레어", "에픽", "유니크", "전설", "고대" };
    static readonly string[] RqGradeText = { "#82a0ab", "#35fbff", "#ff8aff", "#fffe00", "#ff8f9c", "#ff8d00" };   // 등급 글 = 장비 칸(mg_cell) 그림의 밝은 색

    struct RqLay { public List<int> rows; public bool best, hasSet, hasSet2; public Equips.SetType set, set2; public int setNow, setRec, setNow2, setRec2; public float r0, by, ph; }

    RqLay RqLayoutOf(EquipRecommend.Result r, int tab)
    {
        var L = new RqLay { rows = new List<int>() };
        for(int i = 0; i < 5; i++) if(r.rec[i] != r.now[i]) L.rows.Add(i);
        L.best = L.rows.Count == 0;
        L.r0 = 110f + (tab == 1 ? 14f : 0f);
        if(!L.best) L.hasSet = RqSetChange(r, out L.set, out L.setNow, out L.setRec);
        if(L.hasSet) L.hasSet2 = RqSetChange(r, out L.set2, out L.setNow2, out L.setRec2, L.set);   // 두 번째 세트 줄 (2026-12-04 사용자 A "띠 두 줄")
        L.by = L.best ? L.r0 + 64f + 14f : L.r0 + L.rows.Count * 44f + (L.hasSet ? 24f : -4f) + (L.hasSet2 ? 28f : 0f) + 14f;
        L.ph = L.by + 44f + (L.best ? 18f : 24f);
        return L;
    }

    // 추천에서 새로 맞거나 늘어나는 세트 중 가장 센 것 (skip = 이미 보여 준 세트는 빼고 · 두 번째 줄용)
    static bool RqSetChange(EquipRecommend.Result r, out Equips.SetType set, out int now, out int rec, Equips.SetType skip = Equips.SetType.None)
    {
        var a = new Dictionary<Equips.SetType, int>(); var b = new Dictionary<Equips.SetType, int>();
        for(int i = 0; i < 5; i++) {
            if(r.now[i] != null && r.now[i].equipData.setType != Equips.SetType.None) { var s = r.now[i].equipData.setType; a[s] = (a.TryGetValue(s, out int n) ? n : 0) + 1; }
            if(r.rec[i] != null && r.rec[i].equipData.setType != Equips.SetType.None) { var s = r.rec[i].equipData.setType; b[s] = (b.TryGetValue(s, out int n) ? n : 0) + 1; }
        }
        set = Equips.SetType.None; now = 0; rec = 0; float bp = -1f;
        foreach(var kv in b) {
            int was = a.TryGetValue(kv.Key, out int n) ? n : 0;
            if(kv.Key == skip || kv.Value < 2 || kv.Value <= was || EquipSets.SizeOf(kv.Key) < 2) continue;
            float p = EquipSets.Power(kv.Key, kv.Value);
            if(p > bp) { bp = p; set = kv.Key; now = was; rec = kv.Value; }
        }
        return bp >= 0f;
    }

    public void ShowEquipRec()
    {
        if(!EnsureBuilt()) return;
        float t0 = Time.realtimeSinceStartup;
        rqRes0 = EquipRecommend.Find(false);
        rqRes1 = EquipRecommend.Find(true);
#if UNITY_EDITOR
        Debug.Log($"[추천 장착] 계산 {(Time.realtimeSinceStartup - t0) * 1000f:0}ms · 전투용 {rqRes0.powerNow:0} → {rqRes0.powerRec:0} · 보스용 {rqRes1.bossNow:0} → {rqRes1.bossRec:0}");
#endif
        rqTab = 0;
        try { rqTab = Mathf.Clamp(PlayerPrefs.GetInt("eq_rec_tab", 0), 0, 1); } catch { }
        MapFont();
        if(rqLayer != null) Destroy(rqLayer.gameObject);
        rqLayer = Stretch("EquipRecCard", modalRoot);
        var cv = rqLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f));
        rqLayer.gameObject.AddComponent<GraphicRaycaster>();
        Stretch("Dim", rqLayer).gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var fit = rqLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", rqLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        rqCard = PxBox("Card", frame, 0f, 0f, 360f, 780f);
        rqCard.anchorMin = rqCard.anchorMax = new Vector2(0.5f, 0.5f); rqCard.pivot = new Vector2(0.5f, 0.5f); rqCard.anchoredPosition = Vector2.zero;
        var hit = PxBox("Block", rqCard, 0, 0, 360, 780);
        hit.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        MdHit(rqCard, 0f, 0f, 360f, 780f, () => RqClose());   // 바깥을 눌러도 닫혀요
        rqPy = Mathf.Round(390f - Mathf.Max(RqLayoutOf(rqRes0, 0).ph, RqLayoutOf(rqRes1, 1).ph) / 2f);
        RqBuild();
    }

    void RqClose()
    {
        if(rqLayer != null) Destroy(rqLayer.gameObject);
        rqLayer = null; rqCard = null; rqBody = null;
    }

    void RqBuild()
    {
        if(rqCard == null) return;
        if(rqBody != null) Destroy(rqBody.gameObject);
        rqBody = PxBox("Body", rqCard, 0f, 0f, 360f, 780f);
        var s = rqBody;
        var r = rqTab == 1 ? rqRes1 : rqRes0;
        var L = RqLayoutOf(r, rqTab);
        float py = rqPy;
        Plate(s, "aws_panel", 30f, py, 300f, L.ph, 6f);
        MdHit(s, 30f, py, 300f, L.ph, () => { });   // 판 안은 막기만
        PxTextG(s, "추천 장착", 180f, py + 28.5f, 18f, Color.white, 2f);
        Plate(s, "ex_close", 287f, py + 13f, 30f, 30f, 4f);
        MdHit(s, 283f, py + 9f, 38f, 38f, () => RqClose());
        // 탭
        Plate(s, "er_tabs", 48f, py + 50f, 264f, 30f, 0f);
        for(int k = 0; k < 2; k++) {
            int kk = k; float tx = 51f + k * 131f;
            if(k == rqTab) Plate(s, "er_tab_on", tx, py + 53f, 127f, 24f, 0f);
            PxTextG(s, k == 0 ? "전투용" : "보스용", tx + 63.5f, py + 65f, 12.5f, Hex(k == rqTab ? "#3a2400" : "#cfd8ff"), 0f);
            MdHit(s, tx, py + 50f, 127f, 30f, () => {
                if(rqTab == kk) return;
                rqTab = kk;
                try { PlayerPrefs.SetInt("eq_rec_tab", kk); } catch { }
                if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
                RqBuild();
            });
        }
        // 요약 (전투력 = 정보 창 숫자 · 추천 = 그 숫자 × 점수 비율)
        double pNow = Player.instance != null ? Player.instance.TotalDamagePower : 0;
        double ratioP = r.powerNow > 0 ? r.powerRec / r.powerNow : 1.0;
        if(rqTab == 0) {
            if(L.best) RqSegs(s, py + 96f, ("전투력", 11f, "#9fb0d8", 0f), (KNum(pNow), 13f, "#ffffff", 1.4f));
            else RqSegs(s, py + 96f, ("전투력", 11f, "#9fb0d8", 0f), (KNum(pNow), 13f, "#ffffff", 1.4f), ("→", 11f, "#cfd8ff", 0f), (KNum(pNow * ratioP), 13f, "#ffd23f", 1.4f), (RqPct(ratioP), 11f, "#7dff9a", 1.2f));
        } else {
            double ratioB = r.bossNow > 0 ? r.bossRec / r.bossNow : 1.0;
            if(L.best) RqSegs(s, py + 96f, ("보스에게 주는 피해", 11f, "#9fb0d8", 0f));
            else RqSegs(s, py + 96f, ("보스에게 주는 피해", 11f, "#9fb0d8", 0f), (RqPct(ratioB), 14f, "#7dff9a", 1.4f));
            string pl = L.best || System.Math.Abs(ratioP - 1.0) < 0.0005 ? $"전투력 {KNum(pNow)}" : $"전투력 {KNum(pNow)} → {KNum(pNow * ratioP)}";
            PxTextG(s, pl, 180f, py + 112f, 10f, Hex("#9fb0d8"), 0f);
        }
        float r0 = py + L.r0;
        if(L.best) {
            Plate(s, "aws_row", 48f, r0, 264f, 60f, 0f);
            PxTextG(s, "지금이 가장 센 조합이에요", 180f, r0 + 22.3f, 13f, Color.white, 1.4f);
            PxTextG(s, "더 센 장비를 얻으면 여기서 바로 바꿔요", 180f, r0 + 39.5f, 10f, Hex("#9fb0d8"), 0f);
        } else {
            for(int k = 0; k < L.rows.Count; k++) {
                int i = L.rows[k]; float ry = r0 + k * 44f;
                Plate(s, "aws_row", 48f, ry, 264f, 40f, 0f);
                PxTextG(s, EquipRecommend.PartName(EquipRecommend.Parts[i]), 56f, ry + 20f, 10f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
                RqTile(s, r.now[i], 88f, ry + 5f, 30f);
                PxTextG(s, "→", 128f, ry + 20f, 12f, Hex("#cfd8ff"), 0f);
                RqTile(s, r.rec[i], 138f, ry + 5f, 30f);
                var e = r.rec[i].equipData; int g = Mathf.Clamp((int)e.Grade, 0, 5);
                float fs = 12f, nw = MeasureG(e.EquipName, fs);
                if(nw > 132f) fs = Mathf.Max(9f, fs * 132f / nw);   // 긴 이름은 줄여서 판 안에
                PxTextG(s, e.EquipName, 176f, ry + 14.05f, fs, Color.white, 1.4f, TextAlignmentOptions.Left);
                PxTextG(s, $"{RqGradeName[g]} · Lv.{e.Level}", 176f, ry + 27.4f, 9.5f, Hex(RqGradeText[g]), 1f, TextAlignmentOptions.Left);
            }
            // 세트 줄 (두 번째는 28 아래 · 같은 모양)
            System.Action<float, Equips.SetType, int, int> setRow = (sy, st, setNow, setRec) => {
                float cy = sy + 12f, x = 48f + 6.9f;
                Plate(s, "es_bar", 48f, sy, 264f, 24f, 0f);
                string nm = EquipSets.SetName(st);
                PxTextG(s, nm, x, cy, 10f, Color.white, 1f, TextAlignmentOptions.Left);
                x += MeasureG(nm, 10f) + 5.75f;
                int size = EquipSets.SizeOf(st);
                for(int k = 0; k < size; k++) Plate(s, k < setRec ? "es_pip_on" : "es_pip_off", x + 0.85f + k * 9.8f, cy - 4f, 8f, 8f, 0f);
                x += size * 9.8f + 5.75f;
                PxTextG(s, EquipSets.TierText(st, Mathf.Min(setRec, size)), x, cy, 10f, Hex("#ffe14a"), 1f, TextAlignmentOptions.Left);
                PxTextG(s, setNow < 2 ? "새로 맞아요" : $"{setNow}개 → {setRec}개", 312f - 6.9f, cy, 8f, Hex("#c9b8ff"), 0f, TextAlignmentOptions.Right);
            };
            if(L.hasSet) setRow(r0 + L.rows.Count * 44f, L.set, L.setNow, L.setRec);
            if(L.hasSet2) setRow(r0 + L.rows.Count * 44f + 28f, L.set2, L.setNow2, L.setRec2);
        }
        // [장착하기]
        float by = py + L.by;
        Plate(s, L.best ? "ad_btn_gray" : "ad_btn_gold", 51f, by, 258f, 44f, 4f);
        RlBold(PxTextG(s, "장착하기", 180f, by + 22f, 15f, L.best ? Hex("#c8d0e6") : Color.white, 2f), AugBtnOl);
        if(!L.best) MdHit(s, 51f, by, 258f, 44f, () => {
            if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
            int n = EquipRecommend.Apply(r);
            Debug.Log($"[추천 장착] {(rqTab == 1 ? "보스용" : "전투용")} {n}칸 바꿈");
            RqClose();
        });
    }

    // 가운데 맞춘 한 줄 (조각마다 크기 · 색 · 외곽선)
    void RqSegs(Transform p, float cy, params (string t, float size, string col, float ow)[] segs)
    {
        const float gap = 5f;
        var ws = new float[segs.Length]; float total = gap * (segs.Length - 1);
        for(int i = 0; i < segs.Length; i++) { ws[i] = MeasureG(segs[i].t, segs[i].size); total += ws[i]; }
        float x = 180f - total / 2f;
        for(int i = 0; i < segs.Length; i++) {
            PxTextG(p, segs[i].t, x, cy, segs[i].size, Hex(segs[i].col), segs[i].ow, TextAlignmentOptions.Left);
            x += ws[i] + gap;
        }
    }
    static string RqPct(double ratio)
    {
        double d = (ratio - 1.0) * 100.0;
        string v = System.Math.Abs(d) >= 10 ? d.ToString("0") : d.ToString("0.#");
        return d >= 0 ? "+" + v + "%" : v + "%";
    }

    // 장비 칸 (가방 칸 모양 mg_cell + 그림) · 없으면 빈 칸
    void RqTile(Transform p, EquipFrame f, float x, float y, float sz)
    {
        if(f == null || f.equipData == null) { Plate(p, "er_tile_empty", x, y, sz, sz, 0f); return; }
        int g = Mathf.Clamp((int)f.equipData.Grade, 0, 5);
        Plate(p, "mg_cell_" + MgKey[g], x, y, sz, sz, 0f);
        var irt = PxBox("Icon", p, x + sz * 0.14f, y + sz * 0.12f, sz * 0.72f, sz * 0.72f);
        var im = irt.gameObject.AddComponent<Image>();
        im.sprite = f.equipData.Sprite_Equip; im.preserveAspect = true; im.raycastTarget = false;
    }
}
