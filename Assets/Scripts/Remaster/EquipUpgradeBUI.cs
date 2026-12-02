using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 장비 강화 창 B 2차 (2026-11-28 사용자 "B 좋다" — previews/used/equip_up_abc_B선택.png · tools/ui_preview/equip_up_preview.js 의 B)
// - 원래 창(Canvas/Tabs Above Buttons/Equip Tabs - Upgrade, Merge/Upgrade - Tab/Upgrade Panel)은 그대로 두고
//   눌러야 하는 것(능력치 줄 · 강화석 6칸 · 자동 선택 · 강화 · 전부 취소 · 뒤로)은 원래 물건을 미리보기 자리로 옮겨 써요 (기능은 원래 코드)
//   글로만 보여 주는 것(등급 · 이름 · 0성 → 1성 · 성공/실패 · 경험치 막대 · 별 · 골드/다이아)은 원래 글을 숨기고 같은 값을 따라 써요
// - 좌표 = 미리보기 px (폭 360, 1px = 3단위), 화면 위 안전 영역 아래가 0. 키 큰 화면이면 남는 높이를 능력치 칸 · 사이 간격에 나눠요 (강화 버튼 밑이 비지 않게)
// - 뒤로 버튼 대신 왼쪽 위 회색 ✕ (원래 뒤로 버튼을 눌러요). equip_up_b 0 이면 꺼요 (이미 바꾼 건 다시 시작해야 돌아가요)
public partial class RemasterUI
{
    GameObject euPage;
    RectTransform euPanel, euBox, euChips;
    bool euBuilt;
    TextMeshProUGUI euName, euGrade, euLvTx, euOkTx, euNoTx, euBarTx, euStars;
    float euOddsGap = -1f;   // 0성 → 1성 · 성공 · 실패 사이 (마지막으로 놓은 값)
    Image euPill, euBarFill;
    string euChipKey;
    float euChipNext;
    static readonly Regex EuLvRe = new Regex(@"(\d+)\s*성\s*>\s*(\d+)\s*성");
    static readonly Regex EuPctRe = new Regex(@"성공\s*확률\s*:\s*([\d.]+)\s*%[\s\S]*?실패\s*확률\s*:\s*([\d.]+)\s*%");

    void UpdateEquipUpB()
    {
        if(Tuning.Get("equip_up_b", 1f) <= 0f) return;
        if(euPage == null) { euPage = GenFindPage("Upgrade - Tab", "Equip Tabs - Upgrade, Merge"); if(euPage == null) return; }
        if(!euPage.activeInHierarchy) return;
        if(euPanel == null) { euPanel = euPage.transform.Find("Upgrade Panel") as RectTransform; if(euPanel == null) return; }
        if(!euBuilt) { EuBuild(); euBuilt = true; }
        EuLayout();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // [개발] Tuning dev_guard_req 숫자를 1 올리면 강화 보호권 +5 (강화 창이 열려 있을 때, 2026-12-02 — 얻는 곳이 아직 없어서)
        float gq = Tuning.Get("dev_guard_req", 0f);
        if(float.IsNaN(euGuardSeen)) euGuardSeen = gq;
        else if(gq != euGuardSeen) {
            euGuardSeen = gq;
            EnhanceRules.Tickets += 5;
            Toast($"[개발] 강화 보호권 +5 ({EnhanceRules.Tickets}장)", Color.white);
            if(cfRoot != null && cfRoot.gameObject.activeSelf) CfOpen();
        }
#endif
    }
    float euGuardSeen = float.NaN;

    T EuFind<T>(string p) where T : Component { var t = euPanel.Find(p); return t != null ? t.GetComponent<T>() : null; }
    void EuOff(string p) { var im = EuFind<Image>(p); if(im != null) im.enabled = false; }
    void EuOffTx(string p) { var t = EuFind<TMP_Text>(p); if(t != null) t.enabled = false; }
    void EuHide(string p) { var t = euPanel.Find(p); if(t != null) SetCg(Cg(t.gameObject), false); }
    TextMeshProUGUI EuText(string s, float cx, float cy, float size, Color c, float ow, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var t = PxText(euBox, s, cx, cy, size, c, ow, Navy, align);
        GameFont(t, ow > 0f);   // 미리보기와 같은 원래 게임 글꼴
        t.color = c;
        return t;
    }

    void EuBuild()
    {
        MapFont();
        // 바탕: 남색 (미리보기 radial-gradient(circle at 50% 25%, #26306e, #10153a 75%))
        var bg = Stretch("Bg (remaster)", euPanel);
        var bgi = bg.gameObject.AddComponent<Image>(); bgi.sprite = MapSprite("eu_bg"); bgi.raycastTarget = true;
        bg.SetAsFirstSibling();
        // 원래 장식 · 글 숨기기
        EuOff("PanelGlow"); EuOff("Pattern");
        EuHide("Group_ResourceBar"); EuHide("Button_Back"); EuHide("Middle/Upgrade Bar Slider");
        EuOff("Middle/UpgradeEquip Grade"); EuOffTx("Middle/UpgradeEquip Grade/Text (TMP)");
        EuOff("Middle/UpgradeEquip Name"); EuOffTx("Middle/UpgradeEquip Name/Text_Name");
        EuOff("Middle/Equip Image");
        EuOff("Middle/Upgrade Percent"); EuOffTx("Middle/Upgrade Percent/Level"); EuOffTx("Middle/Upgrade Percent/Percent");
        EuOff("Upgrade Stone Tb");
        // 능력치 칸: 어두운 판 + 줄마다 [아이콘 · 이름 ……… 값]
        var es = EuFind<Image>("Middle/Equip Stats");
        if(es != null) {
            es.sprite = MapSprite("eu_box"); es.type = Image.Type.Sliced; es.pixelsPerUnitMultiplier = 1f; es.color = Color.white;
            foreach(Transform row in es.transform) EuRow(row);
        }
        // 버튼 3개 (자동 선택 파랑 84 × 44 · 강화 금색 152 × 60 · 전부 취소 회색 84 × 44)
        EuButton("Buttons /AutoSelect", "eu_btn_blue", 12f);
        EuButton("Button_Upgrade", "eu_btn_gold", 24f);
        EuButton("Buttons /Deselect", "eu_btn_gray", 12f);

        // 우리 판 (화면 위 안전 영역 아래, 폭 1080)
        euBox = new GameObject("UpgradeB (remaster)", typeof(RectTransform)).GetComponent<RectTransform>();
        euBox.SetParent(euPanel, false);
        euBox.SetSiblingIndex(1);   // 바탕 바로 위, 원래 물건들 아래
        euBox.anchorMin = euBox.anchorMax = new Vector2(0.5f, 1f); euBox.pivot = new Vector2(0.5f, 1f);
        // ✕ (왼쪽 위 10, 8, 30 × 30) → 원래 뒤로 버튼
        Plate(euBox, "ex_close", 10f, 8f, 30f, 30f, 4f);
        MdHit(euBox, 6f, 4f, 38f, 38f, () => { var b = EuFind<Button>("Button_Back"); if(b != null) b.onClick.Invoke(); });
        // 골드 · 다이아 칩 (오른쪽 위)
        euChips = PxBox("Chips", euBox, 0f, 0f, 360f, 40f);
        // 등급 알약 (가운데, 위 46 · 높이 19) · 이름 (19px)
        euPill = Plate(euBox, "eq_grade_pill", 150f, 46f, 60f, 19f, 3f);
        euGrade = EuText("", 180f, 55.5f, 11f, Color.white, 1.2f);
        euName = EuText("", 180f, 82f, 19f, Color.white, 2f);
        // 아이콘 뒤 빛 (148, 가운데 180 · 174)
        Plate(euBox, "eu_glow", 106f, 100f, 148f, 148f, 0f);
        // 별 10개 (가운데 263, 18px)
        euStars = PxText(euBox, "", 180f, 263f, 18f, Color.white, 1f, Navy, TextAlignmentOptions.Center, 300f);
        euStars.richText = true;
        // 0성 → 1성 · 성공 · 실패 (가운데 292)
        euLvTx = EuText("", 0f, 292f, 13f, Hex("#cfd8ff"), 1.2f, TextAlignmentOptions.Left);
        euOkTx = EuText("", 0f, 292f, 16f, Hex("#7dff9a"), 1.6f, TextAlignmentOptions.Left);
        euNoTx = EuText("", 0f, 292f, 12f, Hex("#ff8a8a"), 1.2f, TextAlignmentOptions.Left);
        // 경험치 막대 (24, 310, 312 × 20)
        Plate(euBox, "eu_bar_bg", 24f, 310f, 312f, 20f, 0f);
        euBarFill = Plate(euBox, "eu_bar_fill", 26f, 312f, 308f, 16f, 0f);
        euBarTx = EuText("", 180f, 320f, 11f, Color.white, 1.6f);
        euChipKey = null;
        CfHook();   // [강화] → "강화할까요?" 확인 창 (EquipUpgradeConfirmUI.cs)
    }

    // 능력치 줄 하나: 바탕 숨김 · 아이콘 20 (왼쪽 가운데 10) · 이름 12px #cfd8ff (27 부터) · 값 13px 흰색 (오른쪽 끝)
    void EuRow(Transform row)
    {
        var bgi = row.GetComponent<Image>(); if(bgi != null) bgi.enabled = false;
        var usp = row.GetComponent<Upgrade_StatsPrefab>();
        TMP_Text val = usp != null ? usp.StatsNumber : null, label = null;
        foreach(var t in row.GetComponentsInChildren<TMP_Text>(true)) if(t != val) { label = t; break; }
        foreach(Transform c in row) {
            var im = c.GetComponent<Image>();
            if(im == null || c.GetComponent<TMP_Text>() != null) continue;
            var rt = (RectTransform)c;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(20f * K, 20f * K); rt.anchoredPosition = new Vector2(10f * K, 0f);
            im.preserveAspect = true;
            break;
        }
        if(label != null) {
            var rt = label.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(180f * K, 0f); rt.anchoredPosition = new Vector2(27f * K, 0f);
            label.enableAutoSizing = false; label.fontSize = 12f * K; label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            GameFont(label, false); label.color = Hex("#cfd8ff");
        }
        if(val != null) {
            var rt = val.rectTransform;
            rt.anchorMin = new Vector2(1f, 0f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(200f * K, 0f); rt.anchoredPosition = Vector2.zero;
            val.enableAutoSizing = false; val.fontSize = 13f * K; val.alignment = TextAlignmentOptions.MidlineRight;
            val.textWrappingMode = TextWrappingModes.NoWrap;
            GameFont(val, true); val.color = Color.white;
        }
    }

    void EuButton(string path, string sprite, float textPx)
    {
        var t = euPanel.Find(path); if(t == null) return;
        var im = t.GetComponent<Image>();
        if(im != null) { im.sprite = MapSprite(sprite); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; im.color = Color.white; }
        var tx = t.GetComponentInChildren<TMP_Text>(true);
        if(tx != null) {
            var rt = tx.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(4f * K, 4f * K); rt.offsetMax = new Vector2(-4f * K, -4f * K);   // 그림자 여백 4 안쪽 = 보이는 버튼
            tx.enableAutoSizing = false; tx.fontSize = textPx * K; tx.alignment = TextAlignmentOptions.Center;
            tx.characterSpacing = 0f; tx.textWrappingMode = TextWrappingModes.NoWrap;
            GameFont(tx, true); tx.color = Color.white;
        }
    }

    // 원래 물건을 우리 판의 미리보기 자리로 (가운데 cx, cy · 크기 w × h px)
    void EuPut(RectTransform rt, float cx, float cy, float w, float h)
    {
        if(rt == null) return;
        var c = new Vector2(0.5f, 0.5f);
        if(rt.anchorMin != c || rt.anchorMax != c) { rt.anchorMin = c; rt.anchorMax = c; }
        if(rt.pivot != c) rt.pivot = c;
        float sc = euBox.lossyScale.x / Mathf.Max(1e-5f, rt.parent.lossyScale.x);
        var size = new Vector2(w * K * sc, h * K * sc);
        if((rt.sizeDelta - size).sqrMagnitude > 0.01f) rt.sizeDelta = size;
        var wp = euBox.TransformPoint(new Vector3(cx * K - 540f, -cy * K, 0f));
        if(((Vector2)rt.position - (Vector2)wp).sqrMagnitude > 1e-4f) rt.position = new Vector3(wp.x, wp.y, rt.position.z);
    }

    void EuLayout()
    {
        // 판 자리: 위 안전 영역 아래부터 아래 안전 영역 위까지
        float Hc = euPanel.rect.height;
        GenSafe(Hc, out float st, out float sb);
        float availU = Mathf.Max(100f, Hc - st - sb), avail = availU / K;
        // 높이 나누기: 미리보기는 강화 버튼 줄 아래 끝 652 + 아래 여백 16 = 668
        float e = avail - 668f, k = 1f;
        float statsTop = 344f, statsH = 150f, gapA = 16f, gapB = 30f;
        if(e >= 0f) { statsTop += e * 0.15f; statsH += e * 0.6f; gapA += e * 0.1f; gapB += e * 0.15f; }
        else {
            float d = -e, a = Mathf.Min(d, 40f); statsH -= a; d -= a;
            float b = Mathf.Min(d, 22f); gapA -= b * 8f / 22f; gapB -= b * 14f / 22f; d -= b;
            if(d > 0f) k = avail / (avail + d);   // 그래도 모자라면 판을 조금 줄여요
        }
        if(Mathf.Abs(euBox.localScale.x - k) > 0.0001f) euBox.localScale = new Vector3(k, k, 1f);
        var bs = new Vector2(1080f, availU / k); if(euBox.sizeDelta != bs) euBox.sizeDelta = bs;
        var bp = new Vector2(0f, -st); if(euBox.anchoredPosition != bp) euBox.anchoredPosition = bp;
        float stonesTop = statsTop + statsH + gapA, btnTop = stonesTop + 52f + gapB;

        // 아이콘 (가운데 180 · 174, 128)
        var img = euPanel.Find("Middle/Equip Image") as RectTransform;
        EuPut(img, 180f, 174f, 128f, 128f);
        var fr = img != null ? img.Find("Equip Frame") as RectTransform : null;
        if(fr != null && fr.rect.width > 1f) { float s = 128f * K / fr.rect.width; if(Mathf.Abs(fr.localScale.x - s) > 0.001f) fr.localScale = new Vector3(s, s, 1f); }
        // 능력치 칸 (12 ~ 348) · 줄 높이 = (칸 - 위아래 10) ÷ 4 이상
        var es = euPanel.Find("Middle/Equip Stats") as RectTransform;
        EuPut(es, 180f, statsTop + statsH / 2f, 336f, statsH);
        // 원래는 내용에 맞춰 크기가 바뀌는 칸(ContentSizeFitter)이라 꺼요 — 안 끄면 우리 크기와 매 프레임 싸워요
        var esFit = es != null ? es.GetComponent<ContentSizeFitter>() : null; if(esFit != null && esFit.enabled) esFit.enabled = false;
        var grid = es != null ? es.GetComponent<GridLayoutGroup>() : null;
        if(grid != null) {
            int n = 0; foreach(Transform r in es) if(r.gameObject.activeSelf) n++;
            // 줄 높이: 칸을 줄 수로 나누되 최대 40px. 줄이 적으면 칸 세로 가운데에 모아요 (2026-11-28 화면 비교: 2줄이면 위에 몰려 아래가 비었어요)
            float rowH = Mathf.Min(40f, (statsH - 20f) / Mathf.Max(1, n));
            var cs = new Vector2(308f * K, rowH * K); if(grid.cellSize != cs) grid.cellSize = cs;
            if(grid.spacing != Vector2.zero) grid.spacing = Vector2.zero;
            if(grid.constraint != GridLayoutGroup.Constraint.FixedColumnCount || grid.constraintCount != 1) { grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 1; }
            int px = Mathf.RoundToInt(14f * K), py = Mathf.RoundToInt(10f * K);
            if(grid.padding.left != px || grid.padding.top != py) { grid.padding = new RectOffset(px, px, py, py); }
            if(grid.childAlignment != TextAnchor.MiddleCenter) grid.childAlignment = TextAnchor.MiddleCenter;
            // 값 '0.25%~0.3%' → '0.25% ~ 0.3%' (미리보기처럼 띄어 써요)
            foreach(Transform r in es) {
                var u = r.GetComponent<Upgrade_StatsPrefab>(); var vt = u != null ? u.StatsNumber : null;
                if(vt != null && vt.text.Contains("~") && !vt.text.Contains(" ~ ")) vt.text = vt.text.Replace("~", " ~ ");
            }
        }
        // 강화석 6칸 (12 ~ 348, 높이 52) — 칸은 원래 크기, 사이를 벌려 양 끝을 맞춰요. 흐림·여백 없음 (6칸이 다 보여요)
        var tb = euPanel.Find("Upgrade Stone Tb") as RectTransform;
        EuPut(tb, 180f, stonesTop + 26f, 336f, 56f);
        var stones = euPanel.Find("Upgrade Stone Tb/Viewport/Stones") as RectTransform;
        if(stones != null) {
            var stFit = stones.GetComponent<ContentSizeFitter>(); if(stFit != null && stFit.enabled) stFit.enabled = false;
            if(stones.anchorMin != Vector2.zero || stones.anchorMax != Vector2.one) { stones.anchorMin = Vector2.zero; stones.anchorMax = Vector2.one; stones.pivot = new Vector2(0.5f, 0.5f); }
            if(stones.sizeDelta != Vector2.zero) stones.sizeDelta = Vector2.zero;
            if(stones.anchoredPosition != Vector2.zero) stones.anchoredPosition = Vector2.zero;
            var hl = stones.GetComponent<HorizontalLayoutGroup>();
            int cnt = 0; float cw = 0f; foreach(RectTransform c in stones) { if(!c.gameObject.activeSelf) continue; cnt++; cw = c.rect.width; }
            if(hl != null && cnt > 1) {
                float sp = (stones.rect.width - cnt * cw) / (cnt - 1);
                if(Mathf.Abs(hl.spacing - sp) > 0.5f) hl.spacing = sp;
                if(hl.padding.left != 0 || hl.padding.right != 0) { hl.padding.left = 0; hl.padding.right = 0; }
                if(hl.childAlignment != TextAnchor.MiddleCenter) hl.childAlignment = TextAnchor.MiddleCenter;
            }
            var rm = stones.parent != null ? stones.parent.GetComponent<RectMask2D>() : null;
            if(rm != null && rm.softness != Vector2Int.zero) rm.softness = Vector2Int.zero;
        }
        // 버튼 줄 (자동 선택 84 · 강화 152 · 전부 취소 84, 사이 8) — 그림자 여백 4 씩 더한 크기
        EuPut(euPanel.Find("Buttons /AutoSelect") as RectTransform, 54f, btnTop + 30f, 92f, 52f);
        EuPut(euPanel.Find("Button_Upgrade") as RectTransform, 180f, btnTop + 30f, 160f, 68f);
        EuPut(euPanel.Find("Buttons /Deselect") as RectTransform, 306f, btnTop + 30f, 92f, 52f);
        // 강화 버튼: 강화석을 안 골랐으면 원래 코드가 누르기를 막아요 (interactable) → 그때는 회색 판 + 흐린 글 (2026-11-28 사용자: 처음 들어가면 강화 버튼이 켜져 보여요)
        //  원래 '흐리게' 색 효과는 금색 위에서 잘 안 보여서 끄고, 판 그림으로 구분해요
        var ub = EuFind<Button>("Button_Upgrade");
        if(ub != null) {
            if(ub.transition != Selectable.Transition.None) ub.transition = Selectable.Transition.None;
            var ui = ub.GetComponent<Image>(); var sp = MapSprite(ub.interactable ? "eu_btn_gold" : "eu_btn_gray");
            if(ui != null && ui.sprite != sp) ui.sprite = sp;
            var ut = ub.GetComponentInChildren<TMP_Text>(true); var uc = ub.interactable ? Color.white : Hex("#9fb0d8");
            if(ut != null && ut.color != uc) ut.color = uc;
        }

        // 글 따라 쓰기는 LateUpdate 에서 (원래 창이 Update 에서 바꾼 확률 글을 같은 프레임에 읽어요)
        if(Time.unscaledTime >= euChipNext) { euChipNext = Time.unscaledTime + 0.25f; EuChips(); }
        UpdateEquipUpResult();   // 결과 창 B + 임팩트 (EquipUpgradeResultUI.cs)
    }

    void EuTexts()
    {
        // 등급 · 이름 (원래 글 그대로)
        var gtx = EuFind<TMP_Text>("Middle/UpgradeEquip Grade/Text (TMP)");
        var gim = EuFind<Image>("Middle/UpgradeEquip Grade");
        var ntx = EuFind<TMP_Text>("Middle/UpgradeEquip Name/Text_Name");
        string g = gtx != null ? gtx.text : "";
        if(euGrade.text != g) {
            euGrade.text = g;
            float w = euGrade.GetPreferredValues(g).x / K + 24f;
            var pr = euPill.rectTransform; pr.sizeDelta = new Vector2((w + 6f) * K, (19f + 6f) * K); pr.anchoredPosition = new Vector2((180f - w / 2f - 3f) * K, -(46f - 3f) * K);
        }
        if(gim != null) { var c = gim.color; c.a = 1f; if(euPill.color != c) euPill.color = c; }
        string nm = ntx != null ? ntx.text : "";
        if(euName.text != nm) euName.text = nm;
        // 0성 → 1성 · 성공 · 실패 (원래 글에서 숫자만)
        var lv = EuFind<TMP_Text>("Middle/Upgrade Percent/Level");
        var pc = EuFind<TMP_Text>("Middle/Upgrade Percent/Percent");
        int cur = 0;
        string l1 = "", l2 = "", l3 = "";
        if(lv != null) { var m = EuLvRe.Match(lv.text); if(m.Success) { int.TryParse(m.Groups[1].Value, out cur); l1 = $"{m.Groups[1].Value}성 → {m.Groups[2].Value}성"; } }
        // 성은 고른 장비에서 바로 (원래 글은 창이 열린 다음 프레임에 바뀌어서 처음에 이전 장비 별이 잠깐 보였어요 — 2026-11-28 사용자)
        var selE = EquipManager.Instance != null ? EquipManager.Instance.SelectedEquip : null;
        if(selE != null && selE.equipData != null) { cur = selE.equipData.Level; l1 = $"{cur}성 → {cur + 1}성"; }
        if(pc != null) { var m = EuPctRe.Match(pc.text); if(m.Success) { l2 = $"성공 {m.Groups[1].Value}%"; l3 = $"실패 {m.Groups[2].Value}%"; } }
        // 세 글 사이 = equip_up_odds_gap px (2026-11-28 사용자 "숫자들이 너무 가깝다": 14 → 24, 미리보기 equip_up_preview.js 도 같이)
        float og = Tuning.Get("equip_up_odds_gap", 24f);
        if(euLvTx.text != l1 || euOkTx.text != l2 || euNoTx.text != l3 || Mathf.Abs(og - euOddsGap) > 0.01f) {
            euLvTx.text = l1; euOkTx.text = l2; euNoTx.text = l3; euOddsGap = og;
            float w1 = NsPrefW(euLvTx, l1) / K, w2 = NsPrefW(euOkTx, l2) / K, w3 = NsPrefW(euNoTx, l3) / K;
            float x = 180f - (w1 + og + w2 + og + w3) / 2f;
            // 글자 크기가 달라서 아래 끝(밑줄)을 맞춰요: 가운데 y = 292 + (16 - 크기) × 0.35
            void Set(TextMeshProUGUI t, float px, float size, float w) { var r = t.rectTransform; r.pivot = new Vector2(0f, 0.5f); r.sizeDelta = new Vector2((w + 8f) * K, size * 1.6f * K); r.anchoredPosition = new Vector2(px * K, -(292f + (16f - size) * 0.35f) * K); }
            Set(euLvTx, x, 13f, w1); x += w1 + og;
            Set(euOkTx, x, 16f, w2); x += w2 + og;
            Set(euNoTx, x, 12f, w3);
        }
        // 별 10개: 금색 = 지금 성 (10 까지), 그 위 10 ~ 20 성은 빨강으로 다시 칠해요 (원래 장비 창 별과 같은 규칙)
        var sb = new System.Text.StringBuilder();
        for(int i = 0; i < 10; i++) {
            string col = i < cur - 10 ? "#ff4f5e" : i < cur ? "#ffd23f" : "#141a44";
            sb.Append("<color=").Append(col).Append(">★</color>");
            if(i < 9) sb.Append("<space=0.1em>");
        }
        string stars = sb.ToString(); if(euStars.text != stars) euStars.text = stars;
        // 경험치 막대 (원래 막대 값)
        var sl = EuFind<Slider>("Middle/Upgrade Bar Slider");
        if(sl != null) {
            float p = sl.maxValue > 0f ? Mathf.Clamp01(sl.value / sl.maxValue) : 0f;
            float fw = 308f * p;
            if(euBarFill.enabled != fw > 1f) euBarFill.enabled = fw > 1f;
            var fs = new Vector2(Mathf.Max(16f, fw) * K, 16f * K); if(euBarFill.rectTransform.sizeDelta != fs) euBarFill.rectTransform.sizeDelta = fs;
            string bt = $"{(long)sl.value:N0} / {(long)sl.maxValue:N0}";
            if(euBarTx.text != bt) euBarTx.text = bt;
        }
    }

    // 골드 · 다이아 칩 (오른쪽 위 10, 높이 24): [아이콘 20 · 글 12px], 다이아가 오른쪽 끝
    void EuChips()
    {
        var coinTx = EuFind<TMP_Text>("Group_ResourceBar/Coin/Text (TMP)");
        var gemTx = EuFind<TMP_Text>("Group_ResourceBar/Gem/Text (TMP)");
        string c = coinTx != null ? coinTx.text : "", g = gemTx != null ? gemTx.text : "";
        string key = c + "|" + g;
        if(key == euChipKey) return;
        euChipKey = key;
        foreach(Transform ch in euChips) Destroy(ch.gameObject);
        var coinIc = EuFind<Image>("Group_ResourceBar/Coin/Icon_Coin");
        var gemIc = EuFind<Image>("Group_ResourceBar/Gem/Icon_Gem");
        float right = 350f;
        foreach(var (txt, ic) in new[] { (g, gemIc), (c, coinIc) }) {
            var t = PxText(euChips, txt, 0f, 0f, 12f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left);
            GameFont(t, true); t.color = Color.white;
            float tw = NsPrefW(t, txt) / K, w = 2f + 20f + 3f + tw + 9f, x = right - w;
            var chip = Plate(euChips, "eu_chip", x, 10f, w, 24f, 0f); chip.transform.SetAsFirstSibling();
            var icon = PxAt("Icon", euChips, x + 2f + 10f, 22f, 20f, 20f).gameObject.AddComponent<Image>();
            icon.sprite = ic != null ? ic.sprite : null; icon.preserveAspect = true; icon.raycastTarget = false;
            var r = t.rectTransform; r.pivot = new Vector2(0f, 0.5f); r.anchoredPosition = new Vector2((x + 25f) * K, -22f * K);
            right = x - 6f;
        }
    }

    // 모든 Update 뒤: 원래 창이 이번 프레임에 바꾼 글(확률 · 경험치)을 따라 써요
    void LateUpdate()
    {
        if(!euBuilt || euPage == null || !euPage.activeInHierarchy || Tuning.Get("equip_up_b", 1f) <= 0f) return;
        EuTexts();
    }
}
