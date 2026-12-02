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
            // C안 열 이름 '지금' · '강화 성공 시' (10px #9fb0d8 외곽선 없음, 알약 두 개 위 가운데) — 칸 줄 세우기(GridLayoutGroup)에서 빼요
            euStatHead = PxBox("EuStatHead", es.transform, 0f, 0f, 188f, 14f);
            euStatHead.anchorMin = euStatHead.anchorMax = new Vector2(1f, 1f); euStatHead.pivot = new Vector2(1f, 0.5f);
            euStatHead.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            PxTextG(euStatHead, "지금", 35f, 7f, 10f, Hex("#9fb0d8"), 0f);
            PxTextG(euStatHead, "강화 성공 시", 132f, 7f, 10f, Hex("#9fb0d8"), 0f);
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
        euStars.enabled = false;   // 2026-12-03 별 = 그림 (EuStarsUpdate) — 글자 ★ 는 안 써요
        for(int i = 0; i < 10; i++) euStImg[i] = Plate(euBox, "es_empty", 0f, 0f, 20f, 20f, 0f, "EuStar" + i);   // 그림은 EuStarsUpdate 가 장비 창 별로
        euStOv = Plate(euBox, "es_gold", 0f, 0f, 20f, 20f, 0f, "EuStarNext");   // 다음 별: 흐린 목표 별이 차오르듯 깜빡 (별보다 나중 = 위에 그려져요)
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

    // ---- 능력치 줄 C안 (2026-12-02 사용자 "C 로 해 줘", previews/used/equip_stat_C_single.png · tools/ui_preview/equip_stat_preview.js rowsC)
    //  미리보기 값 (줄 폭 308 = 칸 336 − 테두리 2 × 2 − 여백 12 × 2):
    //  | 물건 | 자리 (줄 안 px) | 크기 | 글 · 색 |
    //  | 아이콘 | 가운데 왼쪽 11 | 22 | 정보 창과 같은 IconV3 (EuStatIcon) |
    //  | 이름 | 왼쪽 29 부터 | — | 12px #cfd8ff 외곽선 없음 (EuStatName: 공격력 · 보스 피해 · 골드 획득 ...) |
    //  | 알약 '지금' | 오른쪽 끝에서 188 ~ 118 | 70 × 24 | eu_pill (rgba(160,172,210,.16) · 테두리 1px rgba(255,255,255,.08) · 둥글기 8) · 12.5px 흰색 외곽선 1.6 |
    //  | 알약 '강화 성공 시' | 오른쪽 끝에서 112 ~ 0 (사이 6) | 112 × 24 | eu_pill · 12px #7dff9a 외곽선 1.4 '+3.17 ~ 3.91%' |
    //  | 열 이름 | 칸 위 테두리 2 + 여백 9 + 6 (가운데) | 높이 12 | '지금' · '강화 성공 시' 10px #9fb0d8 |
    //  세로: 줄 간격 p = (칸 높이 − 34) ÷ 줄 수 (34 = 테두리 4 + 여백 18 + 열 이름 12), 첫 줄 가운데 = 11 + p (미리보기 flex space-between 과 같은 자리)
    readonly System.Collections.Generic.Dictionary<Transform, (RectTransform box, TextMeshProUGUI now, TextMeshProUGUI gain)> euStatC = new System.Collections.Generic.Dictionary<Transform, (RectTransform, TextMeshProUGUI, TextMeshProUGUI)>();
    RectTransform euStatHead;

    public static string EuStatIcon(Upgrade_StatsPrefab.StatsType t)
    {
        switch(t) {
            case Upgrade_StatsPrefab.StatsType.Damage: case Upgrade_StatsPrefab.StatsType.DamagePercent: return "IconV3_Stat_Dmg";
            case Upgrade_StatsPrefab.StatsType.AttackSpeed: return "IconV3_Stat_Rate";
            case Upgrade_StatsPrefab.StatsType.BulletSpeed: return "IconV3_Pierce";      // 옛 총알 속도 칸 = 방어 관통 (EquipBalance.Pen)
            case Upgrade_StatsPrefab.StatsType.CritChance: return "IconV3_Stat_CritP";
            case Upgrade_StatsPrefab.StatsType.CritDamage: return "IconV3_Stat_CritD";
            case Upgrade_StatsPrefab.StatsType.StunPercent: return "IconV3_Boss";        // 옛 스턴 칸 = 보스 피해 (EquipBalance.BossMul)
            case Upgrade_StatsPrefab.StatsType.ExtraMoney: return "IconV3_Stat_Gold";
            default: return "IconV3_Stat_Exp";
        }
    }
    // 이름 = 정보 창 능력치와 같게 (InfoSheetUI.IfTotals)
    public static string EuStatName(Upgrade_StatsPrefab.StatsType t)
    {
        switch(t) {
            case Upgrade_StatsPrefab.StatsType.Damage: case Upgrade_StatsPrefab.StatsType.DamagePercent: return "공격력";
            case Upgrade_StatsPrefab.StatsType.AttackSpeed: return "공격 속도";
            case Upgrade_StatsPrefab.StatsType.BulletSpeed: return "방어 관통";
            case Upgrade_StatsPrefab.StatsType.CritChance: return "치명타 확률";
            case Upgrade_StatsPrefab.StatsType.CritDamage: return "치명타 피해";
            case Upgrade_StatsPrefab.StatsType.StunPercent: return "보스 피해";
            case Upgrade_StatsPrefab.StatsType.ExtraMoney: return "골드 획득";
            default: return "경험치 획득";
        }
    }
    // 지금 값 · 강화 성공 때 오르는 양 (Upgrade_StatsPrefab.OnEnable · noChangeText 와 같은 셈: 깡공 = 정수 · 치명 확률 · 보스 피해 = 값 그대로 % · 나머지 = × 100 %)
    static void EuStatVals(Upgrade_StatsPrefab u, out string now, out string gain)
    {
        var r = u.StatsNumberRange; float b = u.BaseStat;
        bool has = r != null && r.Count > 0;
        float lo = has ? r[0] : 0f, hi = has ? r[r.Count - 1] : 0f;
        if(u._type == Upgrade_StatsPrefab.StatsType.Damage) {
            now = ((int)b).ToString("#,0");
            gain = has ? $"+{(int)(b * lo):#,0} ~ {(int)(b * hi):#,0}" : "-";
            return;
        }
        float m = (u._type == Upgrade_StatsPrefab.StatsType.CritChance || u._type == Upgrade_StatsPrefab.StatsType.StunPercent) ? 1f : 100f;
        now = (b * m).ToString("0.0") + "%";
        gain = has ? $"+{b * lo * m:0.##} ~ {b * hi * m:0.##}%" : "-";
    }

    // 능력치 줄 하나: 바탕 숨김 · 아이콘 22 (왼쪽 가운데 11) · 이름 12px #cfd8ff (29 부터) · 원래 값 글은 숨기고 C안 알약 두 개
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
            rt.sizeDelta = new Vector2(22f * K, 22f * K); rt.anchoredPosition = new Vector2(11f * K, 0f);
            im.preserveAspect = true;
            // 예전 덧그림(칼 · 화살표, 아이콘의 자식)은 꺼요 — 정보 창 아이콘과 같게 (2026-12-03 사용자 "치명타 피해 아이콘이 달라")
            if(usp != null) { var sp = Skin(EuStatIcon(usp._type)); if(sp != null) { im.sprite = sp; im.color = Color.white; foreach(var ki in im.GetComponentsInChildren<Image>(true)) if(ki != im) ki.enabled = false; } }
            break;
        }
        if(label != null) {
            var rt = label.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(110f * K, 0f); rt.anchoredPosition = new Vector2(29f * K, 0f);
            label.enableAutoSizing = false; label.fontSize = 12f * K; label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            GameFont(label, false); label.color = Hex("#cfd8ff");
            if(usp != null) label.text = EuStatName(usp._type);
        }
        if(val != null) val.enabled = false;   // 원래 '3.17%~3.91%' 글은 숨기고 아래 알약 글로 (값은 EuStatVals 가 같은 셈으로)
        if(usp != null && !euStatC.ContainsKey(row)) {
            var box = PxBox("EuStatC", row, 0f, 0f, 188f, 24f);
            box.anchorMin = box.anchorMax = new Vector2(1f, 0.5f); box.pivot = new Vector2(1f, 0.5f); box.anchoredPosition = Vector2.zero;
            Plate(box, "eu_pill", 0f, 0f, 70f, 24f, 0f);
            Plate(box, "eu_pill", 76f, 0f, 112f, 24f, 0f);
            var tn = PxTextG(box, "", 35f, 12f, 12.5f, Color.white, 1.6f, TextAlignmentOptions.Center, 64f);
            var tg = PxTextG(box, "", 132f, 12f, 12f, Hex("#7dff9a"), 1.4f, TextAlignmentOptions.Center, 106f);
            foreach(var t in new[] { tn, tg }) { t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMax = t.fontSize; t.fontSizeMin = 7f * K; }
            euStatC[row] = (box, tn, tg);
        }
    }

    // 매 프레임: 줄 글 · 알약 크기 (줄이 많아 간격이 좁으면 알약을 줄여요)
    float euStatP = 29f;   // 마지막 줄 간격 (LateUpdate 에서 다시 칠할 때)
    void EuStatRowsUpdate(float p)
    {
        euStatP = p;
        float s = Mathf.Clamp01((p - 3f) / 24f);
        foreach(var kv in euStatC) {
            if(kv.Key == null || !kv.Key.gameObject.activeSelf) continue;
            var u = kv.Key.GetComponent<Upgrade_StatsPrefab>(); if(u == null) continue;
            EuStatVals(u, out string now, out string gain);
            if(kv.Value.now.text != now) kv.Value.now.text = now;
            if(kv.Value.gain.text != gain) kv.Value.gain.text = gain;
            var sc = new Vector3(s, s, 1f); if(kv.Value.box.localScale != sc) kv.Value.box.localScale = sc;
            if(u.StatsNumber != null && u.StatsNumber.enabled) u.StatsNumber.enabled = false;
            foreach(var t in kv.Key.GetComponentsInChildren<TMP_Text>(true)) {
                if(t == u.StatsNumber || t.transform.IsChildOf(kv.Value.box)) continue;
                string nm = EuStatName(u._type); if(t.text != nm) t.text = nm;
                break;
            }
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
            int n = 0; foreach(Transform r in es) if(r.gameObject.activeSelf && r != euStatHead) n++;
            // C안 (2026-12-02): 열 이름 12 + 줄 n 개. 줄 간격 p = (칸 − 34) ÷ n (미리보기 4줄 = 29) · 최대 34, 남으면 위아래 가운데로 (예전 규칙: 줄이 적으면 가운데)
            float sAvail = statsH - 34f, p = Mathf.Min(34f, sAvail / Mathf.Max(1, n)), off = Mathf.Max(0f, (sAvail - p * n) / 2f);
            var cs = new Vector2(308f * K, p * K); if(grid.cellSize != cs) grid.cellSize = cs;
            if(grid.spacing != Vector2.zero) grid.spacing = Vector2.zero;
            if(grid.constraint != GridLayoutGroup.Constraint.FixedColumnCount || grid.constraintCount != 1) { grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 1; }
            int px = Mathf.RoundToInt(14f * K), py = Mathf.RoundToInt((11f + p / 2f + off) * K);   // 첫 줄 가운데 = 11 + p (+ off)
            if(grid.padding.left != px || grid.padding.top != py || grid.padding.bottom != 0) { grid.padding = new RectOffset(px, px, py, 0); }
            if(grid.childAlignment != TextAnchor.UpperCenter) grid.childAlignment = TextAnchor.UpperCenter;
            if(euStatHead != null) {
                var hp = new Vector2(-14f * K, -(17f + off) * K);   // 열 이름 가운데 = 테두리 2 + 여백 9 + 6
                if(euStatHead.anchoredPosition != hp) euStatHead.anchoredPosition = hp;
                bool on = n > 0; if(euStatHead.gameObject.activeSelf != on) euStatHead.gameObject.SetActive(on);
            }
            EuStatRowsUpdate(p);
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
        EuPaintUpBtn();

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
        // 2026-12-03 사용자 "0성 → 1성 이 왼쪽에 있으니까 이상해" → 별이 대신 말하니까 '0성 → 1성' 글은 빼고 성공 · 실패만 가운데 (equip_star3_preview.js odds: 위 284)
        l1 = "";
        l3 = "";   // 2026-12-03 사용자 "성공 확률만 보여 주고 실패 확률은 보여 주지 마"
        float og = Tuning.Get("equip_up_odds_gap", 24f);
        if(euLvTx.text != l1 || euOkTx.text != l2 || euNoTx.text != l3 || Mathf.Abs(og - euOddsGap) > 0.01f) {
            euLvTx.text = l1; euOkTx.text = l2; euNoTx.text = l3; euOddsGap = og;
            float w2 = NsPrefW(euOkTx, l2) / K;
            // '성공 20.0%' 한 줄 가운데 · 가운데 y = 294 (별 줄이 그림이 되며 2 내려감, 미리보기 equip_star3_preview.js odds 위 284 · 16px)
            var r = euOkTx.rectTransform; r.pivot = new Vector2(0f, 0.5f); r.sizeDelta = new Vector2((w2 + 8f) * K, 16f * 1.6f * K);
            r.anchoredPosition = new Vector2((180f - w2 / 2f) * K, -294f * K);
        }
        EuStarsUpdate(cur);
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
    // 골드 · 다이아 칩 (오른쪽 위) — 2026-12-03 사용자 "이 문구도 업데이트되면 좌우로 막 흔들려":
    //  예전엔 값이 바뀔 때마다 칩을 지우고 새로 만들어서 ① 새 숫자 글이 첫 프레임 글자 사이 0 → 다음 프레임 4 (NlApply) 로 넓어지고
    //  ② 숫자 폭이 매번 달라 오른쪽 기준 칩 · 글 자리가 흔들렸어요 → 한 번만 만들고 글만 바꿔요 (PxTextG = 처음부터 글자 사이 넓힘)
    //  칩 폭은 늘어날 땐 바로, 줄어들 땐 12px 넘게 줄 때만 (949.13M → 949.14M 같은 작은 변화엔 그대로)
    readonly TextMeshProUGUI[] euChipT = new TextMeshProUGUI[2];
    readonly Image[] euChipP = new Image[2], euChipI = new Image[2];
    readonly float[] euChipW = new float[2];
    void EuChips()
    {
        var coinTx = EuFind<TMP_Text>("Group_ResourceBar/Coin/Text (TMP)");
        var gemTx = EuFind<TMP_Text>("Group_ResourceBar/Gem/Text (TMP)");
        string c = coinTx != null ? coinTx.text : "", g = gemTx != null ? gemTx.text : "";
        string key = c + "|" + g;
        if(key == euChipKey) return;
        euChipKey = key;
        if(euChipT[0] == null) {
            foreach(Transform ch in euChips) Destroy(ch.gameObject);
            var coinIc = EuFind<Image>("Group_ResourceBar/Coin/Icon_Coin");
            var gemIc = EuFind<Image>("Group_ResourceBar/Gem/Icon_Gem");
            for(int k = 0; k < 2; k++) {
                euChipP[k] = Plate(euChips, "eu_chip", 0f, 10f, 40f, 24f, 0f);
                var icon = PxAt("Icon", euChips, 0f, 22f, 20f, 20f).gameObject.AddComponent<Image>();
                var src = k == 0 ? gemIc : coinIc;
                icon.sprite = src != null ? src.sprite : null; icon.preserveAspect = true; icon.raycastTarget = false; euChipI[k] = icon;
                euChipT[k] = PxTextG(euChips, k == 0 ? g : c, 0f, 22f, 12f, Color.white, 1.6f, TextAlignmentOptions.Left);
                euChipT[k].rectTransform.pivot = new Vector2(0f, 0.5f);
                euChipW[k] = 0f;
            }
        }
        float right = 350f;
        for(int k = 0; k < 2; k++) {   // 0 = 다이아 (오른쪽) · 1 = 골드
            string txt = k == 0 ? g : c; var t = euChipT[k];
            if(t.text != txt) t.text = txt;
            float tw = NsPrefW(t, txt) / K, need = 2f + 20f + 3f + tw + 9f;
            if(need > euChipW[k] || need < euChipW[k] - 12f) euChipW[k] = need;
            float w = euChipW[k], x = right - w;
            var pr = euChipP[k].rectTransform; pr.sizeDelta = new Vector2(w * K, 24f * K); pr.anchoredPosition = new Vector2(x * K, -10f * K);
            euChipI[k].rectTransform.anchoredPosition = new Vector2((x + 2f + 10f) * K, -22f * K);
            t.rectTransform.anchoredPosition = new Vector2((x + 25f) * K, -22f * K);
            right = x - 6f;
        }
    }

    // 강화 버튼 판 칠하기: 누를 수 있으면 금색, 아니면 회색 판 + 흐린 글
    void EuPaintUpBtn()
    {
        var ub = EuFind<Button>("Button_Upgrade");
        if(ub == null) return;
        if(ub.transition != Selectable.Transition.None) ub.transition = Selectable.Transition.None;
        // 원래 버튼의 색 효과(비활성 = 반투명 회색)가 효과를 끄기 직전에 입혀지면 그대로 굳어서 금색 판이 어둡게 보였어요 (2026-12-02 shot_req_169)
        //  → 판 그림으로만 구분하니까 색 효과는 늘 흰색(그대로)으로 되돌려요
        var tg = ub.targetGraphic;
        if(tg != null && tg.canvasRenderer.GetColor() != Color.white) tg.CrossFadeColor(Color.white, 0f, true, true);
        var ui = ub.GetComponent<Image>(); var sp = MapSprite(ub.interactable ? "eu_btn_gold" : "eu_btn_gray");
        if(ui != null && ui != tg && ui.canvasRenderer.GetColor() != Color.white) ui.CrossFadeColor(Color.white, 0f, true, true);
        if(ui != null && ui.sprite != sp) ui.sprite = sp;
        var ut = ub.GetComponentInChildren<TMP_Text>(true); var uc = ub.interactable ? Color.white : Hex("#9fb0d8");
        if(ut != null && ut.color != uc) ut.color = uc;
    }

    // ---- 강화 별 (2026-12-03 사용자: 장비 창 별 사진 + "여기서 쓰이는 별 똑같이 써 줘" · "장비 창에서 10성 넘으면 표시되는 거 별 똑같이 강화 창에서도")
    //  장비 창 (EquipManager.ChangeStarSetting) 과 같은 그림 · 같은 색: Resources/Prefab/Equips/Star 의 그림 (Assets/Sprites/star.png) 10칸
    //  빈 칸 = 색 (0, 0, 0, .6) · 1 ~ 10성 = 흰색 (그림 그대로 금색) · 11 ~ 20성 = 같은 칸을 왼쪽부터 프리즘 별 es_prism (12-03 B, 예전 (1, 0, .085) 빨강)
    //  미리보기 11성 넘음: previews/used/equip_star6_B_single.png (15성) · equip_star6_B_0_single.png (0성)
    //  미리보기 previews/used/equip_star5_single.png (0성) · equip_star5_12_single.png (12성) · tools/ui_preview/equip_star5_preview.js
    //  자리: 줄 가운데 (180, 265) · 칸 28 · 사이 2 (eu_star_size · eu_star_gap)
    //  다음 별 = 그 칸 위에 목표 색 별이 투명도 0.35 ~ 0.65 로 깜빡 (사용자 "B 처럼 반짝이게 · 오른쪽 위 별은 없애 줘") · 한 바퀴 eu_star_period 1.6초 (q = 0.5 − 0.5 cos)
    readonly Image[] euStImg = new Image[10];
    Image euStOv;   // 다음 별 (흐린 목표 별)
    Sprite euStarSp;
    static readonly Color EuStEmpty = new Color(0f, 0f, 0f, 0.6f), EuStRed = new Color(1f, 0f, 0.085289f, 1f);

    // 11 ~ 20성 프리즘 별 (2026-12-03 사용자 "빨강은 별론데 프리즘 색" → 대각선 파스텔 B, PlanetMap/es_prism · equip_star6_preview.js) — 장비 창도 같은 그림 (EquipManager.ChangeStarSetting)
    Sprite euPrismSp; bool euPrismTried;
    Sprite EuPrismSprite() { if(!euPrismTried) { euPrismTried = true; euPrismSp = MapSprite("es_prism"); } return euPrismSp; }

    Sprite EuStarSprite()
    {
        if(euStarSp != null) return euStarSp;
        var go = Resources.Load<GameObject>("Prefab/Equips/Star");
        var im = go != null ? go.GetComponent<Image>() : null;
        euStarSp = im != null && im.sprite != null ? im.sprite : MapSprite("es_gold");
        return euStarSp;
    }

    void EuStPut(Image im, Color c, float cx, float cy, float s, bool prism = false)
    {
        var sp = prism ? EuPrismSprite() : EuStarSprite(); if(im.sprite != sp) im.sprite = sp;
        if(im.color != c) im.color = c;
        var rt = im.rectTransform;
        var sd = new Vector2(s * K, s * K); if(rt.sizeDelta != sd) rt.sizeDelta = sd;
        var ap = new Vector2((cx - s / 2f) * K, -(cy - s / 2f) * K); if(rt.anchoredPosition != ap) rt.anchoredPosition = ap;
    }

    void EuStarsUpdate(int cur)
    {
        if(euStOv == null) return;
        cur = Mathf.Clamp(cur, 0, 20);
        bool hi = cur >= 10; int n = hi ? cur - 10 : cur;
        bool hasNext = cur < 20;
        // 크기 (2026-12-03 사용자 "별이 좀 작아 조금만 더 크게": 20 · 사이 1 → 24 · 사이 2 → "좀만 더" 28) — Tuning eu_star_size · eu_star_gap
        float s = Mathf.Clamp(Tuning.Get("eu_star_size", 28f), 10f, 34f), gap = Mathf.Clamp(Tuning.Get("eu_star_gap", 2f), 0f, 8f);
        float x0 = 180f - (10f * s + 9f * gap) / 2f, cy = 265f;
        for(int i = 0; i < 10; i++) {
            float cx = x0 + i * (s + gap) + s / 2f;
            bool pr = i < cur - 10 && EuPrismSprite() != null;   // 11 ~ 20성 = 프리즘 별 (그림 없으면 예전 빨강)
            EuStPut(euStImg[i], pr ? Color.white : i < cur - 10 ? EuStRed : i < cur ? Color.white : EuStEmpty, cx, cy, s, pr);
        }
        if(euStOv.gameObject.activeSelf != hasNext) euStOv.gameObject.SetActive(hasNext);
        if(!hasNext) return;
        float per = Mathf.Max(0.2f, Tuning.Get("eu_star_period", 1.6f));
        float q = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / per * Mathf.PI * 2f);
        bool npr = hi && EuPrismSprite() != null;
        var tc = hi && !npr ? EuStRed : Color.white; tc.a = 0.35f + 0.3f * q;
        EuStPut(euStOv, tc, x0 + n * (s + gap) + s / 2f, cy, s, npr);
    }

    // 모든 Update 뒤: 원래 창이 이번 프레임에 바꾼 글(확률 · 경험치)을 따라 써요
    void LateUpdate()
    {
        if(!euBuilt || euPage == null || !euPage.activeInHierarchy || Tuning.Get("equip_up_b", 1f) <= 0f) return;
        EuTexts();
        EuStatRowsUpdate(euStatP);   // 능력치 숫자도 그리기 직전에 (창을 연 프레임에 이전 장비 값이 남지 않게, 2026-12-03)
        // 강화 버튼도 그리기 직전에 한 번 더 (2026-12-02 버그: 창을 다시 열면 닫기 전 금색 판이 남아 잠깐 켜져 보였어요 —
        //  여는 버튼 클릭이 우리 Update 뒤에 처리되는 프레임엔 칠하기가 한 프레임 늦어요)
        EuPaintUpBtn();
    }
}
