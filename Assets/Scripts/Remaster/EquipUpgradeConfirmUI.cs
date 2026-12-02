using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// 장비 강화 "강화할까요?" 확인 창 A (2026-11-28 사용자 "C" = 항상 묻기 → 모양 "A")
// 미리보기: previews/used/equip_up_confirm_A_single.png (tools/ui_preview/equip_up_confirm_preview.js 의 A)
// - 원래 [강화] 버튼은 장면에서 바로 UpgradeEquip 을 불러요 → 그 연결만 끄고, 이 창을 열어요. 창의 [강화] 가 UpgradeEquip 을 불러요
// - 창 (미리보기 px, 화면 위 안전 영역 아래 200 · 가운데, 300 × 330):
//   제목 20px (가운데 26) · 아이콘 64 (18, 50) · N성 → N+1성 17px 노랑 (96, 가운데 67) · 별 15px (96, 가운데 91.5)
//   성공 13px 초록 · 실패 12px 빨강 (가운데 131) · 막대 (18, 149, 264 × 12) · 실패하면 11px (가운데 183)
//   쓰는 강화석 판 (18, 200, 264 × 56) · [취소 127 × 42][강화 127 × 42] (위 272, 사이 10)
// - 실패하면 내려가는지: 지금 성이 10 보다 크면 (원래 UpgradeFailed: Level > 10 이면 능력치를 빼고 1성 내려가요)
public partial class RemasterUI
{
    RectTransform cfRoot, cfWin;
    static readonly System.Text.RegularExpressions.Regex CfPctRe = new System.Text.RegularExpressions.Regex(@"성공\s*확률\s*:\s*([\d.]+)\s*%[\s\S]*?실패\s*확률\s*:\s*([\d.]+)\s*%");

    // EuBuild 에서 한 번: [강화] 의 '바로 강화' 연결을 끄고 확인 창으로
    void CfHook()
    {
        var ub = EuFind<Button>("Button_Upgrade"); if(ub == null) return;
        for(int i = 0; i < ub.onClick.GetPersistentEventCount(); i++)
            if(ub.onClick.GetPersistentMethodName(i) == "UpgradeEquip") ub.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        ub.onClick.AddListener(CfOpen);
    }

    void CfClose() { if(cfRoot != null) cfRoot.gameObject.SetActive(false); }

    void CfOpen()
    {
        if(euPanel == null) return;
        if(cfRoot == null) {
            cfRoot = Stretch("Confirm (remaster)", euPanel);
            // 어두운 막은 창과 따로 (형제) — 부모에 버튼을 달면 창 안을 눌러도 닫혀요 (증강 창에서 겪은 일)
            var dimRt = Stretch("Dim", cfRoot);
            var dim = dimRt.gameObject.AddComponent<Image>(); dim.sprite = MapSprite("eur_white"); dim.color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.62f);
            dimRt.gameObject.AddComponent<Button>().onClick.AddListener(CfClose);   // 바깥을 누르면 취소
            cfWin = new GameObject("Win", typeof(RectTransform)).GetComponent<RectTransform>();
            cfWin.SetParent(cfRoot, false);
            cfWin.anchorMin = cfWin.anchorMax = new Vector2(0.5f, 1f); cfWin.pivot = new Vector2(0.5f, 1f);
            cfWin.sizeDelta = new Vector2(300f * K, 330f * K);
        }
        cfRoot.SetAsLastSibling();
        cfRoot.gameObject.SetActive(true);
        // 전설 · 고대 장비: 성운 광석 줄 (2026-11-30, 소행성대) → 창을 26 늘리고 버튼을 내려요
        var mgrG = euPage != null ? euPage.GetComponent<EquipUpgradeManager>() : null;
        bool needSp = mgrG != null && AsteroidZone.NeedsSpecial(mgrG.UpgradingGrade);
        int spG = mgrG != null ? (int)mgrG.UpgradingGrade : 0;
        int haveSp = AsteroidZone.Instance != null ? AsteroidZone.Instance.Special(spG) : 0;
        float ex = needSp ? 26f : 0f;
        cfWin.sizeDelta = new Vector2(300f * K, (330f + ex) * K);
        GenSafe(euPanel.rect.height, out float st, out _);
        cfWin.anchoredPosition = new Vector2(0f, -(st + 200f * K));
        foreach(Transform ch in cfWin) Destroy(ch.gameObject);
        var w = cfWin;

        // 값: 지금 성 · 성공/실패 % (원래 글에서) · 고른 강화석
        int n = 0; float ok = 0f, no = 100f;
        var lv = EuFind<TMP_Text>("Middle/Upgrade Percent/Level");
        if(lv != null) { var m = EuLvRe.Match(lv.text); if(m.Success) int.TryParse(m.Groups[1].Value, out n); }
        var pc = EuFind<TMP_Text>("Middle/Upgrade Percent/Percent");
        if(pc != null) { var m = CfPctRe.Match(pc.text); if(m.Success) { float.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ok); float.TryParse(m.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out no); } }
        bool risky = EnhanceRules.DropsOnFail(n);   // 10성 넘으면 하락 · 15성 안전 지점은 안 떨어져요 (강화 규칙 v2, 2026-12-02)
        // 강화 보호권 줄 A (2026-12-02 사용자 "A 가 좋다", 미리보기 previews/new/equip_guard_abc.png · tools/ui_preview/equip_guard_preview.js):
        //  떨어질 수 있는 단계만 · 줄 cf_box (18, gy, 264 × 32) gy = 강화석 판 끝 256 + 12 (성운 광석 줄이 있으면 + 32)
        //  방패 Icon_Shield 16 (가운데 x 36) · '강화 보호권' 11.5 흰 1.2 (왼 50) · 'N장' 11.5 #ffd23f (0장 #ff8a8a) · '떨어질 때만 1장' 9.5 #9fb0d8 (오른쪽 232) · 스위치 cf_sw_on/off 38 × 22 (238, gy + 5)
        //  줄을 누르면 켜고 끄기 (0장이면 스위치 흐리게, 안 켜져요) · 켜면 위 경고가 초록 '실패해도 N성 그대로 · 떨어질 때만 보호권 1장' (방패 13)
        //  [취소] [강화] 는 줄 끝 + 14 · 창 높이 = 버튼 위 + 58 (예전 330 + 성운 26 과 같은 여백)
        bool guardOn = risky && EnhanceRules.GuardOn && EnhanceRules.Tickets > 0;
        float gy = 256f + (needSp ? 32f : 12f);
        float by = risky ? gy + 32f + 14f : 272f + ex;
        cfWin.sizeDelta = new Vector2(300f * K, (by + 58f) * K);

        var bg = Plate(w, "cf_win", 0f, 0f, 300f, by + 58f, 8f); bg.raycastTarget = true;   // 창을 눌러도 안 닫혀요
        PxTextG(w, "강화할까요?", 150f, 26f, 20f, Color.white, 2f);
        // 아이콘: 강화 창의 장비 칸을 복사 (64)
        var src = euPanel.Find("Middle/Equip Image/Equip Frame") as RectTransform;
        if(src != null) {
            var cp = Instantiate(src.gameObject, w, false).GetComponent<RectTransform>();
            foreach(var mb in cp.GetComponents<MonoBehaviour>()) if(!(mb is Graphic)) Destroy(mb);
            foreach(var g in cp.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            cp.anchorMin = cp.anchorMax = new Vector2(0f, 1f); cp.pivot = new Vector2(0.5f, 0.5f);
            float s = 64f * K / Mathf.Max(1f, cp.rect.width); cp.localScale = new Vector3(s, s, 1f);
            cp.anchoredPosition = new Vector2((18f + 32f) * K, -(50f + 32f) * K);
        }
        PxTextG(w, $"{n}성 → {n + 1}성", 96f, 67f, 17f, Hex("#ffd23f"), 1.6f, TextAlignmentOptions.Left);
        // 별 (2026-12-03 사용자 "얘도 별 아이콘 바꿔 줘"): 장비 창 · 강화 창과 같은 별 그림 — 빈 칸 (0,0,0,.6) · 1 ~ 10성 금색 · 11 ~ 20성 프리즘 (EuPrismSprite, 없으면 빨강)
        //  왼쪽 96 부터 · 가운데 y 91.5 · 칸 17 · 사이 1 (예전 글자 별 15px 줄과 같은 자리) · 다음 별 = 그 칸 위에 목표 별 반투명 0.5
        {
            Sprite bs = EuStarSprite(), ps = EuPrismSprite();
            Color empty = new Color(0f, 0f, 0f, 0.6f), red = new Color(1f, 0f, 0.085289f, 1f);
            const float ss = 17f, gp = 1f;
            for(int i = 0; i < 10; i++) {
                bool pr = i < n - 10;
                var im = Plate(w, "es_gold", 96f + i * (ss + gp), 91.5f - ss / 2f, ss, ss, 0f, "CfStar" + i);
                im.sprite = pr && ps != null ? ps : bs; im.preserveAspect = true;
                im.color = pr ? (ps != null ? Color.white : red) : i < n ? Color.white : empty;
            }
            if(n < 20) {   // 다음 별
                int k = n % 10; bool hi = n >= 10;
                var im = Plate(w, "es_gold", 96f + k * (ss + gp), 91.5f - ss / 2f, ss, ss, 0f, "CfStarNext");
                im.sprite = hi && ps != null ? ps : bs; im.preserveAspect = true;
                im.color = hi && ps == null ? new Color(red.r, red.g, red.b, 0.5f) : new Color(1f, 1f, 1f, 0.5f);
            }
        }
        // 성공 · 실패 + 막대
        string okS = ok.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), noS = no.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        PxTextG(w, $"성공 {okS}%", 18f, 131f, 13f, Hex("#7dff9a"), 1.4f, TextAlignmentOptions.Left);
        PxTextG(w, $"실패 {noS}%", 282f, 131f, 12f, Hex("#ff8a8a"), 1.2f, TextAlignmentOptions.Right);
        Plate(w, "cf_bar_bg", 18f, 149f, 264f, 12f, 0f);   // 글과 막대 사이를 띄워요 (2026-11-28 사용자: 숫자가 막대에 너무 붙어 있어요) 글 136 → 131 · 막대 147 → 149
        float okW = 260f * Mathf.Clamp01(ok / 100f);
        // 한쪽만 있으면 양 끝이 둥근 그림 (2026-11-28 사용자: 100% 일 때 오른쪽 끝이 이상해요 — 각진 끝이 둥근 테두리 안에 보였어요)
        bool hasOk = okW > 1f, hasNo = 260f - okW > 1f;
        if(hasOk) Plate(w, hasNo ? "cf_bar_ok" : "cf_bar_ok_full", 20f, 151f, Mathf.Max(8f, okW), 8f, 0f);
        if(hasNo) Plate(w, hasOk ? "cf_bar_no" : "cf_bar_no_full", 20f + okW, 151f, Mathf.Max(8f, 260f - okW), 8f, 0f);
        // 실패하면 (보호권을 켰으면 초록 '그대로')
        if(guardOn) {
            string gt = $"실패해도 {n}성 그대로 · 떨어질 때만 보호권 1장";
            float gw = MeasureG(gt, 11f), x0g = 150f - (13f + 4f + gw) / 2f;
            PxIcon(w, "Icon_Shield", x0g + 6.5f, 183f, 13f);
            PxTextG(w, gt, x0g + 17f, 183f, 11f, Hex("#7dff9a"), 1.2f, TextAlignmentOptions.Left);
        }
        else if(risky) {
            // 경고 세모 그림(cf_warn 12 × 11)은 뺐어요 (2026-12-03 사용자 "이상한 화살표 같은 게 있는데" — 작아서 화살표처럼 보였어요) → 글만 가운데
            PxTextG(w, $"실패하면 {n}성 → {n - 1}성, 능력치도 내려가요", 150f, 183f, 11f, Hex("#ff8a8a"), 1.2f);
        }
        else PxTextG(w, "실패해도 별·능력치는 그대로예요", 150f, 183f, 11f, Hex("#9fb0d8"), 0f);
        // 쓰는 강화석 (고른 것만, 오른쪽부터)
        Plate(w, "cf_box", 18f, 200f, 264f, 56f, 0f);
        var used = new List<UpgradeStoneUI>();
        var mgrU = euPage != null ? euPage.GetComponent<EquipUpgradeManager>() : null;
        if(mgrU != null && mgrU.ListedStones != null) foreach(var su in mgrU.ListedStones) if(su != null && su.SelectedAmount > 0) used.Add(su);
        // 4개까지: 한 줄 [쓰는 강화석 ……… 칸들(오른쪽)]. 5개 이상: 글이 칸에 가려져서 (2026-11-28 사용자) 글은 판 위 왼쪽 · 칸은 아래 줄 가운데
        bool two = used.Count >= 5;
        float cs = two ? 30f : used.Count <= 3 ? 40f : 36f, gap = two ? 6f : used.Count <= 3 ? 8f : 4f;
        float cy0 = two ? 238f : 228f;
        PxTextG(w, "쓰는 강화석", 28f, two ? 210f : 228f, 11f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        float x = two ? 150f + (used.Count * cs + (used.Count - 1) * gap) / 2f : 272f;
        for(int i = used.Count - 1; i >= 0; i--) {
            var su = used[i]; x -= cs; float y = cy0 - cs / 2f;
            var chip = Plate(w, "cf_stone", x, y, cs, cs, 3f);
            var sbg = su.transform.Find("Bg"); var sbi = sbg != null ? sbg.GetComponent<Image>() : null; if(sbi != null) { var c = sbi.color; c.a = 1f; chip.color = c; }
            // 그림 칸 이름: 대부분 'Stone Image', 유니크 강화석만 'EquipImage' (2026-11-28 화면 비교: 흰 네모가 나왔어요)
            var simg = su.transform.Find("Stone Image"); if(simg == null) simg = su.transform.Find("EquipImage");
            var sim = simg != null ? simg.GetComponent<Image>() : null;
            var ic = PxAt("Icon", w, x + cs / 2f, y + cs / 2f, cs * 0.6f, cs * 0.6f).gameObject.AddComponent<Image>();
            ic.sprite = sim != null ? sim.sprite : null; ic.preserveAspect = true; ic.raycastTarget = false;
            if(ic.sprite == null) ic.color = Color.clear;   // 그림을 못 찾아도 흰 네모는 안 보이게
            PxTextG(w, "×" + su.SelectedAmount, x + cs - 2f, y + cs - 6f, 10f, Color.white, 1.6f, TextAlignmentOptions.Right);
            x -= gap;
        }
        // 성운 광석 줄 (전설 · 고대만)
        if(needSp) {
            bool okSp = haveSp > 0;
            string spn = AsteroidZone.SpecialName(spG);
            string sp = okSp ? $"{spn} 1개 사용 · 보유 {haveSp}" : $"{spn}이 없어요 · 우주 광산에서 얻어요";   // 2026-12-01 사용자 "우주 광산으로 가자" (예전 소행성대)
            float tw2 = MeasureG(sp, 11f), x2 = 150f - (16f + 4f + tw2) / 2f;
            var spi = AstImg(w, "ast_special" + spG, x2 + 8f, 270f, 16f, 16f); spi.preserveAspect = true;
            PxTextG(w, sp, x2 + 20f, 270f, 11f, okSp ? Hex("#7dff9a") : Hex("#ff8a8a"), 1.2f, TextAlignmentOptions.Left);
        }
        // 강화 보호권 줄 (떨어질 수 있는 단계만, 위 주석 표)
        if(risky) {
            int tk = EnhanceRules.Tickets;
            Plate(w, "cf_box", 18f, gy, 264f, 32f, 0f);
            PxIcon(w, "Icon_Shield", 36f, gy + 16f, 16f);
            PxTextG(w, "강화 보호권", 50f, gy + 16f, 11.5f, Color.white, 1.2f, TextAlignmentOptions.Left);
            PxTextG(w, tk + "장", 50f + MeasureG("강화 보호권", 11.5f) + 6f, gy + 16f, 11.5f, tk > 0 ? Hex("#ffd23f") : Hex("#ff8a8a"), 1.2f, TextAlignmentOptions.Left);
            PxTextG(w, "떨어질 때만 1장", 232f, gy + 16f, 9.5f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Right);
            var swi = Plate(w, guardOn ? "cf_sw_on" : "cf_sw_off", 238f, gy + 5f, 38f, 22f, 0f);
            if(tk <= 0) swi.color = new Color(1f, 1f, 1f, 0.45f);
            MdHit(w, 18f, gy, 264f, 32f, () => {
                if(EnhanceRules.Tickets <= 0) return;   // 0장: 화면에 '0장' · 흐린 스위치로 보여서 알림 없이
                EnhanceRules.GuardOn = !EnhanceRules.GuardOn;
                if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
                CfOpen();   // 다시 그려요 (경고 줄 색 · 스위치)
            });
        }
        // [취소] [강화]
        bool canUp = !needSp || haveSp > 0;
        Plate(w, "eur_btn_gray", 18f, by, 127f, 42f, 4f);
        PxTextG(w, "취소", 81.5f, by + 21f, 15f, Color.white, 2f);
        MdHit(w, 18f, by, 127f, 42f, CfClose);
        Plate(w, canUp ? "eur_btn_gold" : "eur_btn_gray", 155f, by, 127f, 42f, 4f);
        PxTextG(w, "강화", 218.5f, by + 21f, 17f, Color.white, 2f);
        MdHit(w, 155f, by, 127f, 42f, () => { CfClose(); if(mgrU != null) mgrU.UpgradeEquip(); });   // 성운 광석이 없으면 UpgradeEquip 이 안내 창을 띄워요
    }
}
