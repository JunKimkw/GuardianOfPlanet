using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 출석 보상 A · 일일 뽑기 A (2026-11-28 사용자 "출석 A · 일일 뽑기 A", 여백 줄이고 돌림판 내리기)
//  미리보기: tools/ui_preview/others_preview.js 의 AA · DA → previews/used/attend_A_single.png · dgacha_A_single.png
//  그림: render_sprites.js 의 at_* · ad_btn_* · dw_* (같은 CSS 를 크롬으로 찍은 것)
// - 원래 창(Tabs Above Buttons/Attendance Tab · Daily Gacha)은 켜 둔 채 판·배경만 숨기고 그 위에 이 판을 얹어요.
//   원래 팝업(출석 'Reward Tab' = 받기/광고 2배, 뽑기 'Reward Tab' = 결과, 'Ads Tab' = 광고 보기)은 그대로 이 판 위에 떠요.
// - 출석: 칸 그림·글자 = 원래 칸(AttendanceData)의 것. [오늘 받기] = 원래 CheckForDailyReward (받기 / 광고 2배 팝업)
// - 일일 뽑기: 돌림판은 원래 돌림판(rouletteTransform)이 도는 각도를 그대로 따라 돌아요 → 멈춘 칸과 받는 보상이 늘 같아요.
//   칸 그림·글자 = 원래 칸(Pocket 1~8), 자리 = 원래 칸의 각도. [무료로 돌리기] = 원래 Draft, [한 번 더] = 원래 Draft(광고 창) → 광고를 보면 바로 돌려요
// - attend_sheet_a / dgacha_sheet_a 0 이면 원래 창 그대로
//
// 미리보기 값 (px, 360 × 780, 아래 바 윗선 710)
//  출석: 판 위 252 · 높이 458 (at_sheet) · 제목 18 · ✕ 318,+9 30 · '9일째 출석' 13 노랑 16,+56 · '매달 1일에 처음부터' 10.5 #9fb0d8 오른쪽 344
//        칸 6 × 5: x 12 + c × 56.83 (폭 51.83) · y +72 + r × 61 (높이 56) · 날짜 8.5 · 아이콘 30 (스페셜 32) · 글자 9 · 받은 날 45% + 체크 26
//        [오늘 받기] 180 × 44 가운데 · 위 +390 · 글자 17
//  뽑기: 판 위 306 · 높이 404 (dw_sheet) · 설명 11 #cfd8ff +50.6 · 돌림판 220 (왼 70, 위 +92, 칸 반지름 74.8, 칸 아이콘 34) · 화살표 18 × 20 (+80) · 가운데 60
//        버튼 150 × 44 · 위 +336 · 왼 24 / 184 · 글자 14 / 12 (광고 아이콘 16)
public partial class RemasterUI
{
    const float AtTop = 252f, AtH = 458f, DwTop = 306f, DwH = 404f;

    class SheetHost
    {
        public GameObject page;
        public RectTransform layer, frame, baseRt, dim, body;
        public string key;
        public string[] keep = AgKeep;      // 숨기지 않을 원래 팝업
        public string closePath = "Button_Close";
        public readonly List<CanvasGroup> hidden = new List<CanvasGroup>();
    }
    readonly SheetHost atHost = new SheetHost(), dwHost = new SheetHost();
    RectTransform dwSpin;
    readonly List<RectTransform> dwPockets = new List<RectTransform>();
    float dwSpinBaseZ;
    bool dwAutoSpin;
    static readonly string[] AgKeep = { "Reward Tab", "Ads Tab" };

    void UpdateAttendGacha()
    {
        AgUpdate(atHost, "Attendance Tab", Tuning.Get("attend_sheet_a", 1f) > 0f, AtBuild, AtKey);
        AgUpdate(dwHost, "Daily Gacha", Tuning.Get("dgacha_sheet_a", 1f) > 0f, DwBuild, DwKey);
        DwFollowSpin();
    }

    void AgUpdate(SheetHost h, string pageName, bool on, System.Action build, System.Func<string> key)
    {
        if(h.page == null) { h.page = GenFindPage(pageName, "Tabs Above Buttons"); if(h.page == null) return; }
        if(!on || !h.page.activeInHierarchy) {
            if(h.layer != null) { Destroy(h.layer.gameObject); h.layer = null; h.key = null; }
            if(!on) foreach(var cg in h.hidden) if(cg != null) { cg.alpha = 1f; cg.blocksRaycasts = true; }
            return;
        }
        bool fresh = h.layer == null;
        if(fresh) AgMakeLayer(h);
        AgPlace(h);
        string k = key();
        if(fresh || k != h.key) { h.key = k; build(); }
    }

    void AgMakeLayer(SheetHost h)
    {
        var host = h.page.transform;
        // 원래 판·배경은 숨겨요 (팝업만 남겨요)
        foreach(Transform t in host) {
            if(System.Array.IndexOf(h.keep, t.name) >= 0) continue;
            var cg = t.GetComponent<CanvasGroup>(); if(cg == null) cg = t.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.blocksRaycasts = false;
            if(!h.hidden.Contains(cg)) h.hidden.Add(cg);
        }
        h.layer = Stretch("SheetA", host);
        int idx = host.childCount - 1;
        foreach(var n in h.keep) { var t = host.Find(n); if(t != null) idx = Mathf.Min(idx, t.GetSiblingIndex()); }
        h.layer.SetSiblingIndex(idx);   // 원래 팝업보다 아래
        var fit = h.layer.gameObject.AddComponent<RemasterWidthFit>();
        h.frame = Rect("Frame", h.layer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = h.frame; fit.Apply();
        // 어두운 막 (아래 바 위까지) — 누르면 닫혀요
        h.dim = Stretch("Dim", h.frame);
        h.dim.gameObject.AddComponent<Image>().color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.45f);
        h.dim.gameObject.AddComponent<Button>().onClick.AddListener(() => AgClose(h));
        h.baseRt = Rect("Base", h.frame, new Vector2(360 * K, 780 * K), Vector2.zero);
        h.baseRt.anchorMin = h.baseRt.anchorMax = new Vector2(0.5f, 0f); h.baseRt.pivot = new Vector2(0.5f, 0f);
        h.key = null;
        // 열 때 원래 창이 바로 띄우는 출석 팝업은 [오늘 받기] 를 누를 때 띄워요
        if(h == atHost && AttendanceCheck.Instance != null && AttendanceCheck.Instance.priceTab != null) AttendanceCheck.Instance.priceTab.SetActive(false);
    }

    // 미리보기 710 = 게임 아래 바 윗선 (서랍과 같은 방법)
    //  원래 창이 아래에서 올라오는 동안(PageSlideUI)엔 그 이동만큼 빼고 재요 — 안 빼면 매 프레임 제자리로 되돌려서(한 프레임 늦게)
    //  판이 위에 떴다가 내려오는 것처럼 보였어요 (2026-11-28 사용자: "아래에서 위로가 아니라 위에서 아래로 내려온다")
    void AgPlace(SheetHost h)
    {
        float navTop = 0f;
        if(mdNav != null && h.frame != null) {
            mdNav.GetWorldCorners(mdCorners);
            Vector3 corner = mdCorners[1];
            var prt = (RectTransform)h.page.transform;
            if(slideHome.TryGetValue(h.page, out var home) && prt.parent != null) {
                float dy = prt.anchoredPosition.y - home.y;   // 올라오는 중이면 음수 (아래에 있어요)
                corner += prt.parent.TransformVector(new Vector3(0f, dy, 0f));   // 제자리일 때의 아래 바 자리 (판도 같이 올라와요)
            }
            navTop = h.frame.InverseTransformPoint(corner).y - h.frame.rect.yMin;
        } else {
            GenSafe(h.frame.sizeDelta.y, out _, out float b);
            navTop = 70f * K + b;
        }
        float y = navTop - (780f - MdNavY) * K;
        if(Mathf.Abs(h.baseRt.anchoredPosition.y - y) > 0.5f) h.baseRt.anchoredPosition = new Vector2(0f, y);
        if(Mathf.Abs(h.dim.offsetMin.y - navTop) > 0.5f) h.dim.offsetMin = new Vector2(0f, navTop);
    }

    void AgClose(SheetHost h)
    {
        if(h.page == null) return;
        var c = h.page.transform.Find(h == dwHost ? "Roulette/Button_Close" : h.closePath);
        var b = c != null ? c.GetComponent<Button>() : null;
        if(b != null) b.onClick.Invoke(); else h.page.SetActive(false);
    }

    RectTransform AgBody(SheetHost h, float top, float height, string sheet, string title)
    {
        if(h.body != null) Destroy(h.body.gameObject);
        h.body = PxBox("Body", h.baseRt, 0, 0, 360, 780);
        var bg = Plate(h.body, sheet, 0f, top, 360f, height, 0f);
        bg.raycastTarget = true;   // 판을 눌러도 닫히지 않게
        PxTextG(h.body, title, 180f, top + 23f, 18f, Color.white, 2f);
        Plate(h.body, "ex_close", 318f, top + 9f, 30f, 30f, 4f);
        MdHit(h.body, 314f, top + 5f, 38f, 38f, () => AgClose(h));
        return h.body;
    }

    // 버튼 (ad_btn_* 판 + 글자, 꺼지면 회색 판 · 누르지 않음)
    void AgBtn(Transform s, float x, float y, float w, float h, string color, string text, float size, Sprite icon, UnityEngine.Events.UnityAction act)
    {
        Plate(s, "ad_btn_" + color, x, y, w, h, 4f);
        float tw = MeasureG(text, size), iw = icon != null ? 16f + 3f : 0f, x0 = x + w / 2f - (tw + iw) / 2f;
        if(icon != null) {
            var im = PxAt("Icon", s, x0 + 8f, y + h / 2f, 16f, 16f).gameObject.AddComponent<Image>();
            im.sprite = icon; im.preserveAspect = true; im.raycastTarget = false;
        }
        PxTextG(s, text, x0 + iw, y + h / 2f, size, Color.white, 2f, TextAlignmentOptions.Left);
        if(act != null) MdHit(s, x, y, w, h, act);
    }

    // ---------------- 출석
    string AtKey()
    {
        var ac = AttendanceCheck.Instance;
        if(ac == null) return "";
        return ac.RewardedCount + "|" + ac.CanClaimToday + "|" + ac.AttendanceDatas.Count;
    }

    void AtBuild()
    {
        var ac = AttendanceCheck.Instance;
        if(ac == null) return;
        var s = AgBody(atHost, AtTop, AtH, "at_sheet", "출석 보상");
        float T = AtTop;
        int done = ac.RewardedCount;
        bool can = ac.CanClaimToday;
        PxTextG(s, $"{done + (can ? 1 : 0)}일째 출석", 16f, T + 56f, 13f, Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Left);
        PxTextG(s, "매달 1일에 처음부터", 344f, T + 54.5f, 10.5f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Right);
        float cw = (336f - 25f) / 6f;
        var list = ac.AttendanceDatas;
        for(int i = 0; i < list.Count && i < 30; i++) {
            var d = list[i];
            if(d == null) continue;
            int c = i % 6, r = i / 6;
            float x = 12f + c * (cw + 5f), y = T + 72f + r * 61f;
            bool got = i < done, today = can && i == done, big = d._RewardType == AttendanceData.AttedanceData.SpecialGacha;
            var cell = PxBox("Day" + (i + 1), s, 0, 0, 360, 780);
            if(got) cell.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
            Plate(cell, today ? "at_cell_today" : big ? "at_cell_big" : "at_cell", x, y, cw, 56f, 0f);
            PxTextG(cell, (i + 1).ToString(), x + 6f, y + 8f, 8.5f, today ? Hex("#3a2400") : Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
            float isz = big ? 32f : 30f;   // 2026-11-28 사용자: 보상 그림이 너무 작아 (22·26 → 30·32)
            var im = PxAt("Icon", cell, x + cw / 2f, y + 22.2f, isz, isz).gameObject.AddComponent<Image>();
            im.sprite = d.Reward_Image != null ? d.Reward_Image.sprite : null; im.preserveAspect = true; im.raycastTarget = false;
            if(im.sprite == null) im.color = Color.clear;
            string n = d.Reward_Text != null ? d.Reward_Text.text : d.RewardAmount.ToString();
            PxTextG(cell, n, x + cw / 2f, y + (big ? 44f : 43f), 9f, Color.white, 1f);
            if(got) {
                var ck = PxAt("Check", s, x + cw / 2f, y + 28f, 26f, 26f).gameObject.AddComponent<Image>();
                ck.sprite = Skin("PictoIcon_Check_1"); ck.preserveAspect = true; ck.raycastTarget = false;
                ck.color = new Color(1f, 1f, 1f, 0.45f);
            }
        }
        if(can) AgBtn(s, 90f, T + 390f, 180f, 44f, "gold", "오늘 받기", 17f, null, () => ac.CheckForDailyReward());
        else AgBtn(s, 90f, T + 390f, 180f, 44f, "gray", "내일 또 받아요", 17f, null, null);
    }

    // ---------------- 일일 뽑기
    string DwKey()
    {
        var dm = DailyRewardManager.instance;
        if(dm == null) return "";
        return dm.Ticket + "|" + dm.AdsUsedToday + "|" + dm.DraftingSet;
    }

    void DwBuild()
    {
        var dm = DailyRewardManager.instance;
        if(dm == null) return;
        var s = AgBody(dwHost, DwTop, DwH, "dw_sheet", "일일 뽑기");
        float T = DwTop, cx = 180f, cy = T + 92f + 110f;
        PxTextG(s, "하루 한 번 무료 · 광고 보면 한 번 더", 180f, T + 50.6f, 11f, Hex("#cfd8ff"));

        // 도는 판: 칸 + 원래 칸의 그림·글자 (원래 칸 각도 그대로)
        dwSpin = PxAt("Spin", s, cx, cy, 220f, 220f);
        dwPockets.Clear();
        var pockets = new List<Transform>();
        var grp = dwHost.page.transform.Find("Roulette/Group_Pockets");
        if(grp != null) foreach(Transform p in grp) if(p.name.StartsWith("Pocket")) pockets.Add(p);
        var rt = dm.rouletteTransform;
        Vector3 ctr = Vector3.zero;
        foreach(var p in pockets) ctr += rt.InverseTransformPoint(p.position);
        if(pockets.Count > 0) ctr /= pockets.Count;
        float firstAng = 0f;
        // 칸 그림은 가운데 기준으로 돌려요 (Plate 는 왼쪽 위 기준이라 돌리면 판이 밀려 테두리 밖으로 나왔어요 — shot_req_65)
        var seg = PxAt("Seg", dwSpin, 110f, 110f, 210f, 210f).gameObject.AddComponent<Image>();
        seg.sprite = MapSprite("dw_wheel_seg"); seg.raycastTarget = false;
        for(int i = 0; i < pockets.Count; i++) {
            var v = rt.InverseTransformPoint(pockets[i].position) - ctr;
            float ang = Mathf.Atan2(v.x, v.y);   // 위에서 시계 방향
            if(i == 0) firstAng = ang * Mathf.Rad2Deg;
            float px = 110f + Mathf.Sin(ang) * 74.8f, py = 110f - Mathf.Cos(ang) * 74.8f;
            // 아이콘 + 글자 한 묶음 (36 × 36, 가운데 = 칸 자리). 돌림판이 돌아도 묶음은 반대로 돌려 늘 똑바로 서요 (2026-11-28 사용자)
            var pk = PxAt("Pocket" + (i + 1), dwSpin, px, py, 44f, 48f);   // 아이콘 24 → 34 (2026-11-28 사용자: 너무 작아)
            dwPockets.Add(pk);
            var ic = pockets[i].Find("ItemIcon");
            var src = ic != null ? ic.GetComponent<Image>() : null;
            var im = PxAt("Icon", pk, 22f, 17f, 34f, 34f).gameObject.AddComponent<Image>();
            im.sprite = src != null ? src.sprite : null; im.preserveAspect = true; im.raycastTarget = false;
            if(im.sprite == null) im.color = Color.clear;
            var tx = pockets[i].Find("Text (TMP)");
            var tt = tx != null ? tx.GetComponent<TMP_Text>() : null;
            PxTextG(pk, tt != null ? tt.text : "", 22f, 39.8f, 9f, Color.white, 1f);
        }
        // 칸 그림은 칸 가운데가 위(0°)에 오게 찍었어요 → 원래 칸 자리에 맞춰 돌려 둬요
        float off = Mathf.Repeat(firstAng, 45f);
        seg.rectTransform.localEulerAngles = new Vector3(0f, 0f, -off);
        dwSpinBaseZ = 0f;
        Plate(s, "dw_wheel_ring", cx - 110f, cy - 110f, 220f, 220f, 12f);
        Plate(s, "dw_center", cx - 30f, cy - 30f, 60f, 60f, 0f);
        PxTextG(s, "돌리기", cx, cy, 12f, Color.white, 1.4f);
        Plate(s, "dw_pointer", cx - 9f, T + 80f, 18f, 20f, 0f);

        // 버튼
        bool spinning = dm.DraftingSet;
        bool free = dm.Ticket > 0 && !spinning;
        bool adOk = dm.Ticket <= 0 && dm.AdsUsedToday < 1 && !spinning;
        UnityEngine.Events.UnityAction spin = () => { if(!dm.DraftingSet && dm.Ticket > 0) dm.Draft(); };
        if(free) MdHit(s, cx - 30f, cy - 30f, 60f, 60f, spin);
        AgBtn(s, 24f, T + 336f, 150f, 44f, free ? "gold" : "gray", spinning ? "돌리는 중" : dm.Ticket > 0 ? "무료로 돌리기" : "내일 또 무료", 14f, null, free ? spin : null);
        Sprite adIcon = null;
        if(dm.AdsIcon_Obj != null) { var ai = dm.AdsIcon_Obj.GetComponentInChildren<Image>(true); if(ai != null) adIcon = ai.sprite; }
        AgBtn(s, 184f, T + 336f, 150f, 44f, adOk ? "purple" : "gray", $"한 번 더 ({1 - Mathf.Clamp(dm.AdsUsedToday, 0, 1)}/1)", 12f, adIcon,
            adOk ? (UnityEngine.Events.UnityAction)(() => { dwAutoSpin = true; dm.Draft(); }) : null);   // 표가 없으면 원래 Draft 가 광고 창을 띄워요
        DwFollowSpin();
    }

    // 원래 돌림판 각도를 따라 돌아요 + 광고를 보고 표가 생기면 바로 돌려요
    void DwFollowSpin()
    {
        var dm = DailyRewardManager.instance;
        if(dm == null || dwHost.layer == null) { dwAutoSpin = false; return; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(Input.GetKeyDown(KeyCode.T) && !dm.DraftingSet) dm.Ticket++;   // [개발] 일일 뽑기 창이 열려 있을 때 T = 무료 표 +1 (2026-11-28 사용자: 다 써서 확인을 못 해요)
        if(Input.GetKeyDown(KeyCode.Y) && !dm.DraftingSet) dm.DebugResetAds();   // [개발] Y = 광고 한 번 더 다시 (표가 0 일 때 보라 버튼 → 광고 창)
#endif
        if(dwSpin != null && dm.rouletteTransform != null) {
            float z = dm.rouletteTransform.localEulerAngles.z + dwSpinBaseZ;
            dwSpin.localEulerAngles = new Vector3(0f, 0f, z);
            foreach(var pk in dwPockets) if(pk != null) pk.localEulerAngles = new Vector3(0f, 0f, -z);   // 칸 그림은 똑바로
        }
        if(dwAutoSpin) {
            bool adOpen = dm.Ads_Tab != null && dm.Ads_Tab.activeSelf;
            if(dm.Ticket > 0 && !dm.DraftingSet && !adOpen) { dwAutoSpin = false; dm.Draft(); }
            else if(!adOpen && dm.Ticket <= 0) dwAutoSpin = false;   // 광고 창을 그냥 닫았어요
        }
    }
}
