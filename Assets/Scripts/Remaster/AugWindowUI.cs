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
    static int awSort;   // 가진 증강 정렬: 0 최신 · 1 세트 · 2 등급 (창을 닫아도 기억)
    string awSelId;
    float awOwnScrollY;
    bool awPaused;        // 이 창이 게임을 멈췄나 (행성 한 판 중에만 멈춰요)
    RectTransform awOwnContent;   // 가진 증강 스크롤 내용 (다시 그릴 때 자리 지키기)

    // 이 창이 열린 채 증강을 받으면 목록을 바로 다시 그려요 (2026-12-02: 이제 증강 고르기가 이 창 위에 바로 떠서)
    public void AwRefreshIfOpen()
    {
        if(awLayer == null || awSheet == null || awSaved != null) return;
        if(awOwnContent != null) awOwnScrollY = awOwnContent.anchoredPosition.y;
        AwBuild();
    }   // 가진 증강 칸을 눌러 다시 그릴 때 지켜 둘 스크롤 자리 (0 = 맨 위)
    Coroutine awSlide;
    // 2026-11-28 사용자: 닫기 밑 여백이 너무 많아요 → 판 높이 640 → 600 (닫기 아래 20)
    // 판 높이: 폰 비율이면 600. 화면이 짧으면 가로는 꽉 채운 채로 높이만 줄여요 (가운데 스크롤 칸이 짧아져요) — 2026-11-28 사용자 "가로는 꽉 채워도 돼, A안이랑 똑같이"
    float awH = 600f;
    static readonly Vector3[] awCorners = new Vector3[4];
    float AwY0 => AwB - awH;    // 판 윗선
    float AwB => awCenter ? 390f + awH / 2f : 780f;   // 판 아랫선 (설명 판 · 닫기는 아래 기준). 가운데 창이면 화면 가운데 기준

    // 행성에 기억된 증강 보기 (2026-11-30 사용자: "행성 증강 창 옛날 거야" → "지금 쓰는 자세히 보기 증강 창이랑 똑같이" + "창이 가운데에")
    //  같은 칸 · 같은 설명 판. 데이터만 저장된 행성 런 (레벨 = run.augLevels). 탭은 '가진 증강' 하나, 아래 [닫기] [증강 초기화]
    //  판 = aw_panel (360 × 높이, x 0, 네 모서리 둥글게) · 높이 planet_aug_h 540 · 커지며 나타나기
    bool awCenter;
    Dictionary<string, int> awSaved;      // null = 지금 원정/행성 (mgr)
    List<string> awSavedIds;
    string awSavedTitle, awSavedSub;
    Action awSavedReset, awSavedAfter;
    RectTransform awAsk;   // [증강 초기화] 확인 창
    int AwLv(string id) => awSaved != null ? (awSaved.TryGetValue(id, out int v) ? v : 0) : mgr.Level(id);
    int AwTagCnt(AugTag t)
    {
        if(awSaved == null) return mgr.TagCount(t);
        int n = 0;
        foreach(var id in awSavedIds) { var d = AugmentDefs.Get(id); if(d != null && d.tag == t) n++; }
        return n;
    }
    public void ShowSavedAugs(string title, string sub, List<string> ids, List<int> lvs, Action reset, Action after)
    {
        awSaved = new Dictionary<string, int>(); awSavedIds = new List<string>();
        for(int i = 0; ids != null && i < ids.Count; i++) {
            if(AugmentDefs.Get(ids[i]) == null || awSaved.ContainsKey(ids[i])) continue;
            awSaved[ids[i]] = lvs != null && i < lvs.Count ? lvs[i] : 1; awSavedIds.Add(ids[i]);
        }
        awSavedTitle = title; awSavedSub = sub; awSavedReset = reset; awSavedAfter = after;
        awCenter = true;
        AwOpen();
    }

    void ShowAugmentListNew()
    {
        awSaved = null; awSavedIds = null; awSavedReset = null; awSavedAfter = null; awCenter = false;
        AwOpen();
    }

    void AwOpen()
    {
        if(awSaved == null) mgr.MarkUnlocksSeen();   // 증강 v3 6단계: 새로 열린 증강 빨간 점 끄기
        // 원정 중엔 멈추지 않아요 (2026-12-02 사용자 "밑에서 어떤 창을 켜도 원정 스테이지는 멈추지 마" — 증강 고르기 · 룰렛은 이 창이 닫힌 뒤에, PopupQueueUI)
        //  행성 한 판 중엔 예전처럼 멈춰요
        if(!awPaused && mgr.InPlanetRun) { mgr.PauseForUI(); awPaused = true; }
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
        if(awCenter) {
            // 가운데 창: 기준 판을 화면 가운데에 (프레임 780 의 가운데 = 화면 가운데)
            awBase.anchorMin = awBase.anchorMax = awBase.pivot = new Vector2(0.5f, 0.5f);
            awBase.anchoredPosition = Vector2.zero;
            awH = Mathf.Clamp(Mathf.Min(Tuning.Get("planet_aug_h", 540f), visU / K - 60f), 380f, 600f);
        } else if(exBg != null) {
            exBg.GetWorldCorners(awCorners);
            float topU = awBase.InverseTransformPoint(awCorners[1]).y;   // 판 바닥(기준점)에서 원정 창 윗선까지 (단위)
            awH = Mathf.Clamp(topU / K, 300f, 700f);
        }
        awSheet = PxBox("Sheet", awBase, 0, 0, 360, 780);
        awTab = 0; awSelId = null;
        AwBuild();
        awSlide = StartCoroutine(awCenter ? PopIn(awBase, 1f) : SlideIn(awSheet));
    }

    // [증강 초기화] 확인 창 (화면 가운데 300 × 190, 판 aw_panel · 버튼 127 × 42 사이 10 · 장비 강화 확인 창과 같은 틀)
    //  제목 '증강을 초기화할까요?' 19 (+30) · '{행성}에 기억된 증강 N개가 모두 사라져요' 13 #cfd8ff (+68) · '되돌릴 수 없어요' 12 #ff8a8a (+92)
    //  [취소] 회색 (18, +124) · [초기화] 빨강 (155, +124). 바깥을 누르면 취소
    void AwResetAsk()
    {
        if(awBase == null || awSavedReset == null) return;
        AwAskClose();
        awAsk = PxBox("ResetAsk", awBase, 0f, 0f, 360f, 780f);
        var dim = PxBox("Dim", awAsk, 0f, -200f, 360f, 1180f);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(AwAskClose);
        const float W = 300f, H = 190f;
        var w = PxAt("Win", awAsk, 180f, 390f, W, H);
        Plate(w, "aw_panel", 0f, 0f, W, H, 6f).raycastTarget = true;   // 창을 눌러도 안 닫혀요
        string pn = awSavedTitle != null && awSavedTitle.EndsWith("의 증강") ? awSavedTitle.Substring(0, awSavedTitle.Length - 4) : "이 행성";
        PxText(w, "증강을 초기화할까요?", W / 2f, 30f, 19f, Color.white, 2f, Navy);
        PxText(w, $"{pn}에 기억된 증강 {awSavedIds.Count}개가 모두 사라져요", W / 2f, 68f, 13f, Hex("#cfd8ff"), 1.2f, Navy);
        PxText(w, "되돌릴 수 없어요", W / 2f, 92f, 12f, Hex("#ff8a8a"), 1.2f, Navy);
        Plate(w, "aw_btn_gray", 18f, 124f, 127f, 42f, 4f);
        PxText(w, "취소", 18f + 63.5f, 145f, 15f, Color.white, 2f, Navy);
        MdHit(w, 18f, 124f, 127f, 42f, AwAskClose);
        Plate(w, "aw_btn_red", 155f, 124f, 127f, 42f, 4f);
        PxText(w, "초기화", 155f + 63.5f, 145f, 15f, Color.white, 2f, Navy);
        MdHit(w, 155f, 124f, 127f, 42f, () => {
            var r = awSavedReset; awSavedReset = null;
            AwAskClose();
            r?.Invoke();   // 먼저 지우고 닫아요 (닫을 때 부르는 after 가 행성 창을 새로 그려요)
            AwClose();
        });
        GameFontAll(awAsk);
        StartCoroutine(PopIn(w, 1f));
    }
    void AwAskClose() { if(awAsk != null) Destroy(awAsk.gameObject); awAsk = null; }

    void AwClose()
    {
        if(awLayer == null) return;
        AwCloseNow();
        if(awPaused && mgr != null) mgr.ResumeFromUI();
        awPaused = false;
        var after = awSavedAfter; awSavedAfter = null;
        after?.Invoke();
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
        Image bg;
        // 폭 360 (자세히 보기 창과 같은 안쪽 여백 16 · ✕ 오른쪽 12). 344 로 했더니 ✕·설명 판이 테두리에 붙었어요 (shot_req_126)
        if(awCenter) bg = Plate(s, "aw_panel", 0f, y0, 360f, awH, 6f);
        else {
            MtSolid(s, 0f, 780f, 360f, 160f, Hex("#1a1f44")).raycastTarget = true;
            bg = Plate(s, "aw_sheet", 0f, y0, 360f, awH, 0f);
        }
        bg.raycastTarget = true;   // 판을 눌러도 닫히지 않게
        bg.gameObject.AddComponent<MdSwipe>().onSwipe = up => { if(!up) AwClose(); };
        // 제목 위 손잡이 막대는 뺐어요 (2026-11-28 사용자: 서랍 말고는 다 없애). 아래로 밀면 닫히는 건 그대로
        bool planet = mgr.InPlanetRun;
        bool saved = awSaved != null;
        PxText(s, saved ? awSavedTitle : planet ? "이 행성의 증강" : "이번 원정의 증강", 180f, y0 + 28f, 19f, Color.white, 2f, Navy);
        Plate(s, "ex_close", 318f, y0 + 12f, 30f, 30f, 4f);
        MdHit(s, 314f, y0 + 8f, 38f, 38f, AwClose);
        string bless = saved ? awSavedSub : planet ? $"행성 Lv.{mgr.PlanetLevel}" : !AugmentManager.BlessingsOn ? "" : "축복: " + (mgr.Blessing >= 0 ? AugmentDefs.GodName((AugTag)mgr.Blessing) : "없음");   // 축복 없앰 (12-02) = 원정은 빈 줄
        PxText(s, bless, 16f, y0 + 55f, 11f, Hex("#cfd8ff"), 1.2f, Navy, TextAlignmentOptions.Left);

        // 데이터
        IReadOnlyList<string> ids = saved ? awSavedIds : mgr.OwnedOrder;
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
        bool v3 = AugmentDefs.V3;
        string[] names = { $"가진 증강 {ids.Count}", v3 ? $"시너지 {tags.Count}" : $"계열 세트 {tags.Count}", $"조합 {combos.Count}" };
        int tabN = saved ? 1 : v3 ? 2 : 3;   // 기억된 증강은 '가진 증강' 탭 하나 · 증강 v3 는 조합 탭이 없어요
        if(awTab >= tabN) awTab = 0;
        if(saved) awTab = 0;
        float tw = (328f - 6f - 3f * (tabN - 1)) / tabN;
        for(int k = 0; k < tabN; k++) {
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
        if(saved && awSavedReset != null && ids.Count > 0) {
            // 기억된 증강: [닫기] 회색 (52) · [증강 초기화] 빨강 (188) → 확인 창 (2026-11-30 사용자 "정말 초기화? 말고 창 뜨게")
            Plate(s, "aw_btn_gray", 52f, AwB - 46f, 120f, 34f, 4f);
            PxText(s, "닫기", 112f, AwB - 29f, 15f, Color.white, 2f, Navy);
            MdHit(s, 52f, AwB - 46f, 120f, 34f, AwClose);
            Plate(s, "aw_btn_red", 188f, AwB - 46f, 120f, 34f, 4f);
            PxText(s, "증강 초기화", 248f, AwB - 29f, 14f, Color.white, 2f, Navy);
            MdHit(s, 188f, AwB - 46f, 120f, 34f, AwResetAsk);
        } else {
            Plate(s, "aw_btn_gray", 120f, AwB - 46f, 120f, 34f, 4f);
            PxText(s, "닫기", 180f, AwB - 29f, 15f, Color.white, 2f, Navy);
            MdHit(s, 120f, AwB - 46f, 120f, 34f, AwClose);
        }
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
    // 증강 v3 카드 아이콘 100장 (12-02 사용자 "A 로 100개 다", tools/ui_preview/aug_icons_v3.js) 를 먼저 · 없으면 예전 그림 (aug_icon_v3 0 = 예전만)
    Sprite AwIcon(AugmentDef d)
    {
        if(d == null) return null;
        if(AugmentDefs.V3 && Tuning.Get("aug_icon_v3", 1f) > 0f) { var v = Resources.Load<Sprite>("AugIconV3/" + d.id); if(v != null) return v; }
        return !string.IsNullOrEmpty(d.icon) ? Resources.Load<Sprite>("AugmentIcons/" + d.icon) : null;
    }
    void AwIconOrBadge(Transform s, AugmentDef d, float cx, float cy, float size)
    {
        var sp = AwIcon(d);
        if(sp != null) {
            var img = PxAt("Icon", s, cx, cy, size, size).gameObject.AddComponent<Image>();
            img.sprite = sp; img.preserveAspect = true; img.raycastTarget = false;
        } else AwBadge(s, d.tag, cx - size * 0.4f, cy - size * 0.4f, size * 0.8f);
    }
    static string AwCellBg(AugGrade g) => g == AugGrade.Gold ? "aw_cell5_bg_gold" : g == AugGrade.Prism ? "aw_cell5_bg_prism" : "aw_cell5_bg_silver";
    // 글자가 칸보다 길면 줄여요
    float AwFit(string t, float size, float w) => Mathf.Min(size, size * w / Mathf.Max(1f, MeasureG(t, size)));

    // ---- 탭 1: 가진 증강 (4칸 격자 76 × 88, 사이 8) + 아래 설명 판
    void AwOwned(Transform s, IReadOnlyList<string> ids)
    {
        float y0 = AwY0;
        // 정렬 (2026-11-28 사용자 "가진 증강 보는 거에서 정렬도 넣어 줘 — 최신, 세트 순서, 등급 순서")
        //  최신 = 늦게 얻은 것부터 · 세트 = 많이 모은 계열부터 계열끼리 (계열 안에선 등급 높은 것부터) · 등급 = 프리즘 → 골드 → 실버 (같으면 레벨 높은 것부터)
        //  모양 = 장비 창 정렬 줄과 같은 알약 (so_chip_on/off), 탭 아래 오른쪽 끝
        var list = new List<string>(ids);
        if(awSort == 0) list.Reverse();
        else if(awSort == 1) {
            var order = new List<string>(ids);
            list.Sort((a, b) => {
                var da = AugmentDefs.Get(a); var db = AugmentDefs.Get(b); if(da == null || db == null) return 0;
                int c0 = AwTagCnt(db.tag).CompareTo(AwTagCnt(da.tag)); if(c0 != 0) return c0;
                int c1 = ((int)da.tag).CompareTo((int)db.tag); if(c1 != 0) return c1;
                int c2 = ((int)db.grade).CompareTo((int)da.grade); if(c2 != 0) return c2;
                return order.IndexOf(b).CompareTo(order.IndexOf(a));
            });
        } else {
            var order = new List<string>(ids);
            list.Sort((a, b) => {
                var da = AugmentDefs.Get(a); var db = AugmentDefs.Get(b); if(da == null || db == null) return 0;
                int c0 = ((int)db.grade).CompareTo((int)da.grade); if(c0 != 0) return c0;
                int c1 = AwLv(b).CompareTo(AwLv(a)); if(c1 != 0) return c1;
                return order.IndexOf(b).CompareTo(order.IndexOf(a));
            });
        }
        ids = list;
        string[] sorts = { "최신", "세트", "등급" };
        float chipW = 46f, chipH = 19.4f, chipGap = 3.4f, chipX0 = 344f - (sorts.Length * chipW + (sorts.Length - 1) * chipGap), chipY = y0 + 108f;
        for(int k = 0; k < sorts.Length; k++) {
            float x = chipX0 + k * (chipW + chipGap);
            bool on = k == awSort;
            Plate(s, on ? "so_chip_on" : "so_chip_off", x, chipY, chipW, chipH, on ? 2f : 0f);
            PxText(s, sorts[k], x + chipW / 2f, chipY + chipH / 2f, 9.5f, on ? Color.white : Hex("#cfe2ff"), on ? 1f : 0f, Navy);
            int kk = k;
            MdHit(s, x, chipY, chipW, chipH, () => { if(awSort != kk) { awSort = kk; AwBuild(); } });
        }
        PxText(s, "정렬", chipX0 - 6f, chipY + chipH / 2f, 10f, Hex("#9fb0d8"), 0f, null, TextAlignmentOptions.Right);
        if(awSelId == null && ids.Count > 0) awSelId = ids[0];
        int rows = (ids.Count + 4) / 5;
        // 보는 칸: 정렬 줄 아래 ~ 설명 판 위 (선택 테두리 3px 가 안 잘리게 4px 넓혀요)
        float vTop = y0 + 132f;
        var c = AwScroll(s, 12f, vTop, 336f, (AwB - 154f) - vTop, rows * 80f + 20f);
        awOwnContent = c;
        // 칸을 눌러 다시 그려도 스크롤 자리 그대로 (2026-12-02 사용자 "스크롤 내려서 하나 자세히 보면 맨 위로 올라가")
        if(awOwnScrollY > 0f) c.anchoredPosition = new Vector2(c.anchoredPosition.x, awOwnScrollY);
        awOwnScrollY = 0f;
        if(ids.Count == 0) PxText(s, awSaved != null ? "아직 기억된 증강이 없어요\n맵을 클리어하면 그때까지 고른 증강이 남아요" : "아직 증강이 없어요\n스테이지를 넘으면 하나씩 얻어요", 180f, (vTop + AwB - 154f) / 2f, 13f, Hex("#9fb0d8"));
        for(int i = 0; i < ids.Count; i++) {
            var d = AugmentDefs.Get(ids[i]); if(d == null) continue;
            int lv = AwLv(d.id);
            float x = 4f + (i % 5) * 66.5f, y = 10f + (i / 5) * 80f;
            bool sel = ids[i] == awSelId;
            Plate(c, AwCellBg(d.grade), x, y, 62f, 74f, 4f);   // 등급별 바탕 (2026-11-28 사용자 "실버 골드 프리즘 구분이 잘 안 가")
            if(sel) Plate(c, "aw_cell5_sel_red", x, y, 62f, 74f, 3f);
            else Plate(c, "aw_cell5_ring", x, y, 62f, 74f, 0f).color = AugmentDefs.GradeColor(d.grade);
            bool kwIcon = Tuning.Get("kw_pill", 1f) > 0f;
            if(!kwIcon) { var dot = Plate(c, "aw_dot8", x + 5.5f, y + 5.5f, 8f, 8f, 0f); dot.color = AugmentDefs.TagColor(d.tag); }
            AwIconOrBadge(c, d, x + 31f, y + 24.75f, 30f);
            if(kwIcon) {
                // 키워드 아이콘만 (원 없이, 카드 그림 위) — 2026-12-02 사용자 "칸에서는 B 처럼" (previews/new/keyword_badge_more.png F 의 칸) · 왼쪽 위 3 · 15 칸에 아이콘 17.7
                var kic = PxAt("Kw", c, x + 10.5f, y + 10.5f, 17.7f, 17.7f).gameObject.AddComponent<Image>();
                kic.sprite = Skin(AugmentDefs.TagPic(d.tag)); kic.preserveAspect = true; kic.raycastTarget = false;
            }
            PxText(c, d.name, x + 31f, y + 46.4f, AwFit(d.name, 9f, 57f), Color.white, 1.2f, Navy);
            PxText(c, "★" + lv, x + 31f, y + 58.6f, 9f, Hex("#ffd23f"), 1.2f, Navy);
            string id = ids[i];
            MdHit(c, x, y, 62f, 74f, () => { awSelId = id; awOwnScrollY = c.anchoredPosition.y; AwBuild(); });
        }
        // 설명 판 (16, 430, 328 × 96)
        float py = AwB - 152f;
        Plate(s, "aw_desc", 16f, py, 328f, 96f, 4f);
        var sd = awSelId != null ? AugmentDefs.Get(awSelId) : null;
        if(sd == null) { PxText(s, "증강을 누르면 설명이 보여요", 180f, py + 48f, 12f, Hex("#9fb0d8")); return; }
        int slv = AwLv(sd.id);
        AwIconOrBadge(s, sd, 50.5f, py + 48f, 44f);   // 설명 판(높이 96) 세로 가운데 (2026-11-28 사용자 "증강 아이콘이 중간이 아니야")
        float x0 = 80.5f;
        PxText(s, sd.name, x0, py + 21.5f, 15f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left); x0 += MeasureG(sd.name, 15f) + 5f;
        PxText(s, "★" + slv, x0, py + 22.5f, 12f, Hex("#ffd23f"), 1.2f, Navy, TextAlignmentOptions.Left); x0 += MeasureG("★" + slv, 12f) + 5f;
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
        // 증강 v3: 시너지 3단계 (2 · 4 · 6) = 한 줄에 하나씩 3줄 (예전 2 · 4 · 6 · 8 = 2 × 2)
        int[] tiers = AugmentDefs.SetTiers;
        bool oneCol = tiers.Length != 4;
        float cardH = oneCol ? 36f + tiers.Length * 30f + 4f : 100f;
        var c = AwScroll(s, 12f, y0 + 104f, 336f, (AwB - 52f) - (y0 + 104f), tags.Count * (cardH + 8f) + 20f);
        if(tags.Count == 0) { PxText(s, AugmentDefs.V3 ? "같은 키워드 증강을 2개 모으면 시너지가 켜져요" : "같은 계열 증강을 2개 모으면 세트 효과가 켜져요", 180f, y0 + 260f, 12f, Hex("#9fb0d8")); return; }
        for(int i = 0; i < tags.Count; i++) {
            var t = tags[i]; int n = mgr.TagCount(t); Color col = AugmentDefs.TagColor(t);
            float cx = 4f, cyy = 10f + i * (cardH + 8f);
            Plate(c, "aw_setcard", cx, cyy, 328f, cardH, 4f);
            // 머리: 배지 22 · 이름 개수 14 · 2/4/6/8 점 14
            float hx = cx + 2.5f + 10f, hy = cyy + 2.5f + 8f;
            AwBadge(c, t, hx, hy, 22f); hx += 22f + 6f;
            string nm = $"{AugmentDefs.TagName(t)} {n}";
            PxText(c, nm, hx, hy + 11f, 14f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left); hx += MeasureG(nm, 14f) + 6f;
            foreach(int tr in tiers) {
                bool on = n >= tr && AugmentDefs.SynergyReady(t);   // 효과가 아직 없는 시너지는 켜짐 표시 안 해요 (증강 v3 3단계)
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
            // 카드를 누르면 이 계열의 가진 증강 + 남은 증강 창 (2026-11-28 사용자, 미리보기 A)
            { var tt = t; MdHit(c, cx, cyy, 328f, cardH, () => AwTagPop(tt, null)); }
            // 효과 2 × 2 (150.5 × 24, 사이 6) · v3 = 한 줄에 하나 (307 × 24)
            for(int k = 0; k < tiers.Length; k++) {
                bool on = n >= tiers[k] && AugmentDefs.SynergyReady(t);
                float tw = oneCol ? 307f : 150.5f;
                float ex = cx + 2.5f + 8f + (oneCol ? 0f : (k % 2) * 156.5f), ey = cyy + 2.5f + 36f + (oneCol ? k : k / 2) * 30f;
                var timg = Plate(c, on ? "aw_tier_on" : "aw_tier_off", ex, ey, tw, 24f, 0f);
                if(on) timg.color = col;
                PxText(c, tiers[k].ToString(), ex + 7.5f, ey + 12f, 10f, on ? Color.white : Hex("#6b6f8a"), on ? 1.2f : 0f, Navy, TextAlignmentOptions.Left);
                string e = AugmentDefs.SynergyText(t, tiers[k]);
                float ew = tw - 7.5f - MeasureG(tiers[k].ToString(), 10f) - 5f - 6f;
                PxText(c, e, ex + 7.5f + MeasureG(tiers[k].ToString(), 10f) + 5f, ey + 12f, AwFit(e, 9f, ew), on ? Color.white : Hex("#7a80a0"), on ? 1f : 0f, Navy, TextAlignmentOptions.Left);
            }
        }
    }

    // ---- 계열 창 (미리보기 A = previews/used/aug_tag_abc_A선택.png · aug_tag_A_single.png · tools/ui_preview/aug_tag_preview.js)
    //  창 332 × 470 (판 위 150, 가운데) · 테두리 3 안쪽 기준 좌표 (px):
    //  머리: 배지 26 (14, 12) · 계열 이름 17 흰색 · 신 이름 11 #cfd8ff (외곽선 없음) · 닫기 ✕ 30 (오른쪽 10, 위 9)
    //  진행 막대 (14, 52, 298 × 8, 계열 색) · 오른쪽 아래 "N / 전체 · 다음 세트까지 M" 10 #cfd8ff
    //  "가진 증강 N" (14, 82) 12 흰색 + 11 #9fb0d8 · 칸 62 × 74 (14, 104), 사이 4, 한 줄 4칸 — 가진 증강 탭 칸과 같은 그림 (등급 테두리 · ★)
    //  "남은 증강 N · 원정 중 고르기에 나와요" (14, 192) 12 #cfd8ff · 흐린 칸 at_cell_dim (14, 214) · 등급 글 (등급 색 70%)
    //  설명 판 at_desc (14, 390, 298 × 64): 이름 13 · 등급 10 · "아직 없음" 또는 ★N · 설명 11 #e6efff
    //  칸이 많으면 줄 수만큼 창이 길어지고 위로 올라가요. 칸을 누르면 그 증강 설명. 밖(어두운 막)·✕ 누르면 닫혀요
    RectTransform awTagRoot;
    void AwTagPop(AugTag tag, string sel)
    {
        if(awTagRoot != null) Destroy(awTagRoot.gameObject);
        if(awBase == null) return;
        if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
        var all = AugmentDefs.All.FindAll(d => d.Has(tag) && d.fusion < 0 && (!AugmentDefs.Cut(d.id) || mgr.Level(d.id) > 0));   // 뺀 증강은 가진 것만 (2026-12-01) · v3 두 번째 키워드도
        all.Sort((a, b) => a.grade != b.grade ? ((int)a.grade).CompareTo((int)b.grade) : 0);
        var own = all.FindAll(d => mgr.Level(d.id) > 0);
        var rest = all.FindAll(d => mgr.Level(d.id) <= 0);
        if(sel == null) sel = rest.Count > 0 ? rest[0].id : own.Count > 0 ? own[0].id : null;
        int ownRows = Mathf.Max(1, (own.Count + 3) / 4), restRows = Mathf.Max(1, (rest.Count + 3) / 4);
        float extra = (ownRows - 1) * 78f + (restRows - 2) * 78f;
        float W = 332f, Hh = 470f + extra, top = Mathf.Max(60f, 150f - extra / 2f);
        awTagRoot = PxBox("TagPop", awBase, 0f, 0f, 360f, 780f);
        var root = awTagRoot;
        // 어두운 막 (형제 · 창 밖을 누르면 닫혀요)
        var dim = PxBox("Dim", root, -400f, -800f, 1160f, 2400f);
        dim.gameObject.AddComponent<Image>().color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.6f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => { if(awTagRoot != null) Destroy(awTagRoot.gameObject); awTagRoot = null; });
        float ox = 14f, oy = top;
        var win = Plate(root, "at_win", ox, oy, W, Hh, 8f, "Win"); win.raycastTarget = true;   // 창을 눌러도 안 닫히게
        float x0 = ox + 3f, y0 = oy + 3f, iw = W - 6f;   // 테두리 안쪽
        Color tc = AugmentDefs.TagColor(tag);
        // 머리
        AwBadge(root, tag, x0 + 14f, y0 + 12f, 26f);
        float hx = x0 + 14f + 26f + 8f;
        string tn = AugmentDefs.TagName(tag);
        PxTextG(root, tn, hx, y0 + 25f, 17f, Color.white, 1.6f, TextAlignmentOptions.Left); hx += MeasureG(tn, 17f) + 8f;
        PxTextG(root, AugmentDefs.GodName(tag), hx, y0 + 26f, 11f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        Plate(root, "ex_close", x0 + iw - 10f - 30f, y0 + 9f, 30f, 30f, 4f);
        MdHit(root, x0 + iw - 10f - 34f, y0 + 5f, 38f, 38f, () => { if(awTagRoot != null) Destroy(awTagRoot.gameObject); awTagRoot = null; });
        // 진행 막대
        int n = own.Count, tot = Mathf.Max(1, all.Count);
        Plate(root, "at_bar_bg", x0 + 14f, y0 + 52f, iw - 28f, 8f, 0f);
        if(n > 0) Plate(root, "at_bar_fill", x0 + 14f, y0 + 52f, Mathf.Max(8f, (iw - 28f) * n / tot), 8f, 0f).color = tc;
        int nx = 0; foreach(int tr in AugmentDefs.SetTiers) if(tr > mgr.TagCount(tag)) { nx = tr; break; }
        string setWord = AugmentDefs.V3 ? "시너지" : "세트";
        string prog = $"{n} / {all.Count}" + (nx > 0 ? $" · 다음 {setWord}까지 {nx - mgr.TagCount(tag)}" : $" · {setWord} 모두 켜짐");
        PxTextG(root, prog, x0 + iw - 14f, y0 + 69f, 10f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Right);
        // 칸 하나 (가진 = 등급 테두리 · ★ / 남은 = 흐린 칸 · 등급 글)
        void Cell(AugmentDef d, float x, float y, bool has)
        {
            bool on = d.id == sel;
            if(has) {
                Plate(root, AwCellBg(d.grade), x, y, 62f, 74f, 4f);
                if(on) Plate(root, "aw_cell5_sel_red", x, y, 62f, 74f, 3f);
                else Plate(root, "aw_cell5_ring", x, y, 62f, 74f, 0f).color = AugmentDefs.GradeColor(d.grade);
            } else {
                Plate(root, "at_cell_dim", x, y, 62f, 74f, 0f).color = on ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0.85f);
                if(on) Plate(root, "aw_cell5_sel_red", x, y, 62f, 74f, 3f);
            }
            int before = root.childCount;
            AwIconOrBadge(root, d, x + 31f, y + 24.75f, 30f);
            if(!has) for(int k = before; k < root.childCount; k++) { var g = root.GetChild(k).GetComponent<Graphic>(); if(g != null) g.color = new Color(0.55f, 0.57f, 0.69f, 0.75f); }
            string nm = d.name;
            PxTextG(root, nm, x + 31f, y + 46.4f, AwFit(nm, 9f, 57f), has ? Color.white : Hex("#8a90b0"), has ? 1.2f : 0f);
            if(has) PxTextG(root, "★" + mgr.Level(d.id), x + 31f, y + 58.6f, 9f, Hex("#ffd23f"), 1.2f);
            else if(!mgr.UnlockedV3(d)) {   // 증강 v3 6단계: 잠긴 카드 (자물쇠 · 잠김)
                PxIcon(root, "Icon_Lock03", x + 52f, y + 10f, 12f);
                PxTextG(root, "잠김", x + 31f, y + 58.6f, 8.5f, Hex("#7d8bb5"), 0f);
            }
            else { var gc = AugmentDefs.GradeColor(d.grade); gc.a = 0.7f; PxTextG(root, AugmentDefs.GradeName(d.grade), x + 31f, y + 58.6f, 8.5f, gc, 0f); }
            string id = d.id;
            MdHit(root, x, y, 62f, 74f, () => AwTagPop(tag, id));
        }
        // 가진 증강
        float sy = y0 + 82f;
        PxTextG(root, "가진 증강", x0 + 14f, sy + 8f, 12f, Color.white, 1.2f, TextAlignmentOptions.Left);
        PxTextG(root, own.Count.ToString(), x0 + 14f + MeasureG("가진 증강", 12f) + 6f, sy + 8.5f, 11f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        float cy0 = y0 + 104f;
        if(own.Count == 0) PxTextG(root, "아직 없어요", x0 + 14f, cy0 + 37f, 11f, Hex("#7d8bb5"), 0f, TextAlignmentOptions.Left);
        for(int i = 0; i < own.Count; i++) Cell(own[i], x0 + 14f + (i % 4) * 66f, cy0 + (i / 4) * 78f, true);
        // 남은 증강
        float ry = cy0 + ownRows * 78f + 10f;
        string rl = "남은 증강";
        PxTextG(root, rl, x0 + 14f, ry + 8f, 12f, Hex("#cfd8ff"), 1.2f, TextAlignmentOptions.Left);
        PxTextG(root, $"{rest.Count} · 원정 중 고르기에 나와요", x0 + 14f + MeasureG(rl, 12f) + 6f, ry + 8.5f, 11f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        float cy1 = ry + 22f;
        if(rest.Count == 0) PxTextG(root, "이 계열 증강을 모두 가졌어요", x0 + 14f, cy1 + 37f, 11f, Hex("#7dff9a"), 0f, TextAlignmentOptions.Left);
        for(int i = 0; i < rest.Count; i++) Cell(rest[i], x0 + 14f + (i % 4) * 66f, cy1 + (i / 4) * 78f, false);
        // 설명 판 (창 아래 끝에서 16 위)
        float py = y0 + (Hh - 6f) - 10f - 64f;   // 설명 판: 창 안쪽 아래 끝에서 10 위 (미리보기 390 = 464 - 10 - 64)
        Plate(root, "at_desc", x0 + 14f, py, iw - 28f, 64f, 0f);
        var sd = sel != null ? AugmentDefs.Get(sel) : null;
        if(sd != null) {
            int lv = mgr.Level(sd.id);
            float dx = x0 + 14f + 10f;
            PxTextG(root, sd.name, dx, py + 16f, 13f, Color.white, 1.4f, TextAlignmentOptions.Left); dx += MeasureG(sd.name, 13f) + 6f;
            string gn = AugmentDefs.GradeName(sd.grade);
            PxTextG(root, gn, dx, py + 17f, 10f, AugmentDefs.GradeColor(sd.grade), 1f, TextAlignmentOptions.Left); dx += MeasureG(gn, 10f) + 6f;
            if(lv > 0) PxTextG(root, "★" + lv, dx, py + 17f, 10f, Hex("#ffd23f"), 1f, TextAlignmentOptions.Left);
            else PxTextG(root, mgr.UnlockedV3(sd) ? "아직 없음" : "잠김", dx, py + 17f, 10f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
            string lockTx = mgr.UnlockText(sd);   // 6단계: 여는 조건 (노랑, 설명 위 한 줄)
            var dt = PxTextG(root, (lockTx.Length > 0 ? "<color=#ffd23f>" + lockTx + "</color>\n" : "") + sd.describe(Mathf.Max(1, lv)), x0 + 14f + 10f, py + 44f, 11f, Hex("#e6efff"), 0f, TextAlignmentOptions.Left, iw - 28f - 20f);
            dt.rectTransform.sizeDelta = new Vector2((iw - 48f) * K, 34f * K);
            dt.textWrappingMode = TextWrappingModes.Normal; dt.overflowMode = TextOverflowModes.Ellipsis; dt.alignment = TextAlignmentOptions.TopLeft;
        }
        GameFontAll(root);   // 배지 글자 등 PxText 로 만든 것도 미리보기 글꼴로
    }

    // ---- 계열 화면 = 정리안 A2 (2026-11-28 사용자 "A 좋아", previews/used/aug_ux_abc_A선택.png · aug_ux_preview.js A2). 원정 창 '내 계열' 타일을 누르면
    //  아래에서 올라오는 판 (aw_sheet) · 제목 "저주 계열" 18 · ✕
    //  줄 (14, 46): 계열 그림 30 · "N개 가짐" 13 #ffd23f · "M개면 다음 세트" 10 #9fb0d8
    //  카드 "세트 효과" (16, 86, 328 × 140): 2·4·6·8 줄 22 (사이 4) — 켜진 줄 = 계열 색 + "켜짐" #7dff9a
    //  카드 "증강 N개 중 M개" (16, 226): 4칸 (52 높이, 사이 5) — 가진 것 = 밝은 테두리 · ★ / 없는 것 = 점선 · "아직"
    //  카드 "함께 켜지는 조합" (#2a2a4a): 이 계열이 들어간 조합 한 줄씩 (#ffd23f)
    RectTransform tsLayer;
    void ShowTagSheet(AugTag tag)
    {
        if(tsLayer != null) Destroy(tsLayer.gameObject);
        if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
        MapFont();
        tsLayer = Stretch("TagSheet", modalRoot);
        var dimRt = Stretch("Dim", tsLayer);
        dimRt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.5f);
        dimRt.gameObject.AddComponent<Button>().onClick.AddListener(TsClose);
        var fit = tsLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", tsLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var bse = Rect("Base", frame, new Vector2(360 * K, 780 * K), Vector2.zero);
        bse.anchorMin = bse.anchorMax = new Vector2(0.5f, 0f); bse.pivot = new Vector2(0.5f, 0f);
        GenSafe(frame.sizeDelta.y, out _, out float sb);
        bse.anchoredPosition = new Vector2(0f, sb);
        var s = PxBox("Sheet", bse, 0, 0, 360, 780);

        var all = AugmentDefs.All.FindAll(d => d.Has(tag) && d.fusion < 0 && (!AugmentDefs.Cut(d.id) || mgr.Level(d.id) > 0));   // 뺀 증강은 가진 것만 (2026-12-01) · v3 두 번째 키워드도
        all.Sort((a, b) => ((int)a.grade).CompareTo((int)b.grade));
        var own = all.FindAll(d => mgr.Level(d.id) > 0);
        var rest = all.FindAll(d => mgr.Level(d.id) <= 0);
        var list = new List<AugmentDef>(own); list.AddRange(rest);
        var combos = new List<ComboDef>();
        foreach(var c in AugmentDefs.Combos) if(c.a == tag || c.b == tag) combos.Add(c);
        int cnt = mgr.TagCount(tag);
        Color col = AugmentDefs.TagColor(tag);
        int rows = Mathf.Max(1, (list.Count + 3) / 4);
        float cellsH = 30f + rows * 57f - 5f + 10f;
        float comboH = combos.Count > 0 ? 25f + Mathf.Min(3, combos.Count) * 15f + 6f : 0f;
        float contentH = 234f + cellsH + (comboH > 0 ? 8f + comboH : 0f) + 20f;
        float y0 = 780f - contentH - 12f;   // 판 윗선 (아래는 화면 끝까지)
        // 판
        MtSolid(s, 0f, 780f, 360f, 160f, Hex("#1a1f44")).raycastTarget = true;
        var bg = Plate(s, "aw_sheet", 0f, y0, 360f, 780f - y0, 0f); bg.raycastTarget = true;
        bg.gameObject.AddComponent<MdSwipe>().onSwipe = up => { if(!up) TsClose(); };
        string tn = AugmentDefs.TagName(tag);
        PxTextG(s, tn + (AugmentDefs.V3 ? " 키워드" : " 계열"), 180f, y0 + 22f, 18f, Color.white, 2f);
        Plate(s, "ex_close", 318f, y0 + 9f, 30f, 30f, 4f);
        MdHit(s, 314f, y0 + 5f, 38f, 38f, TsClose);
        // 줄: 그림 · N개 가짐 · 다음 세트
        Plate(s, "ux_ic_bg", 16f, y0 + 46f, 30f, 30f, 0f).color = col;
        var ic = PxAt("TagIcon", s, 31f, y0 + 61f, 21.6f, 21.6f).gameObject.AddComponent<Image>();
        ic.sprite = Skin(AugmentDefs.TagPic(tag)); ic.preserveAspect = true; ic.raycastTarget = false;
        Plate(s, "ux_ic_ring", 16f, y0 + 46f, 30f, 30f, 0f);
        string has = $"{cnt}개 가짐";
        PxTextG(s, has, 54f, y0 + 61f, 13f, Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Left);
        int[] tiers = AugmentDefs.SetTiers;   // 증강 v3 = 2 · 4 · 6
        string setWord = AugmentDefs.V3 ? "시너지" : "세트";
        int nx = 0; foreach(int tr in tiers) if(tr > cnt) { nx = tr; break; }
        PxTextG(s, nx > 0 ? $"{nx}개면 다음 {setWord}" : $"{setWord} 모두 켜짐", 54f + MeasureG(has, 13f) + 8f, y0 + 61.5f, 10f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        // 세트 효과
        float sy = y0 + 86f;
        Plate(s, "ux_card", 16f, sy, 328f, 140f, 0f);   // 132 → 140: 8개 줄 아래 여백 10 (2026-11-28 사용자 "8개짜리가 UI 밑이랑 너무 붙어 있어")
        PxTextG(s, AugmentDefs.V3 ? "시너지" : "세트 효과", 28f, sy + 15f, 12f, Color.white, 1.4f, TextAlignmentOptions.Left);
        for(int k = 0; k < tiers.Length; k++) {
            bool on = cnt >= tiers[k] && AugmentDefs.SynergyReady(tag);
            float ry = sy + 30f + k * 26f;
            var rimg = Plate(s, on ? "ux_row_on" : "ux_row_off", 26f, ry, 308f, 22f, 0f);
            if(on) rimg.color = col;
            string lab = tiers[k] + "개";
            Color tc = on ? Color.white : Hex("#7d8bb5");
            PxTextG(s, lab, 34f, ry + 11f, 10f, tc, on ? 1f : 0f, TextAlignmentOptions.Left);
            string e = AugmentDefs.SynergyText(tag, tiers[k]);
            float ex = 34f + MeasureG(lab, 10f) + 8f;
            PxTextG(s, e, ex, ry + 11f, AwFit(e, 10f, 326f - ex - (on ? 30f : 0f)), tc, on ? 1f : 0f, TextAlignmentOptions.Left);
            if(on) PxTextG(s, "켜짐", 326f, ry + 11f, 9f, Hex("#7dff9a"), 1f, TextAlignmentOptions.Right);
        }
        // 증강 칸
        float cy = sy + 140f + 8f;
        Plate(s, "ux_card", 16f, cy, 328f, cellsH, 0f);
        PxTextG(s, $"증강 {all.Count}개 중 {own.Count}개", 28f, cy + 15f, 12f, Color.white, 1.4f, TextAlignmentOptions.Left);
        float cw = (328f - 20f - 15f) / 4f;
        for(int i = 0; i < list.Count; i++) {
            var d = list[i]; int lv = mgr.Level(d.id); bool hv = lv > 0;
            float x = 26f + (i % 4) * (cw + 5f), y = cy + 30f + (i / 4) * 57f;
            Plate(s, hv ? "ux_cell_on" : "ux_cell_off", x, y, cw, 52f, 0f);
            PxTextG(s, d.name, x + cw / 2f, y + 19f, AwFit(d.name, 9f, cw - 6f), hv ? Color.white : Hex("#7d8bb5"), hv ? 1f : 0f);
            PxTextG(s, hv ? "★" + lv : "아직", x + cw / 2f, y + 35f, 8.5f, hv ? Hex("#ffd23f") : Hex("#6b7194"), hv ? 1f : 0f);
        }
        // 조합
        if(comboH > 0f) {
            float oy = cy + cellsH + 8f;
            Plate(s, "ux_card_combo", 16f, oy, 328f, comboH, 0f);
            PxTextG(s, "함께 켜지는 조합", 28f, oy + 14f, 11f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Left);
            for(int k = 0; k < combos.Count && k < 3; k++) {
                var c = combos[k];
                string ln = $"{AugmentDefs.TagName(c.a)} + {AugmentDefs.TagName(c.b)} → {c.name}: {c.tier1}";
                PxTextG(s, ln, 28f, oy + 32f + k * 15f, AwFit(ln, 10f, 304f), Hex("#ffd23f"), 1f, TextAlignmentOptions.Left);
            }
        }
        GameFontAll(s);
        StartCoroutine(SlideIn(s));
    }
    void TsClose()
    {
        if(tsLayer != null) Destroy(tsLayer.gameObject);
        tsLayer = null;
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
            PxText(c, mark, hx, hy, 11f, on ? Hex("#ffd23f") : Hex("#6b6f8a"), 0f, null, TextAlignmentOptions.Left); hx += MeasureG(mark, 11f) + 6f;
            string nm = $"{cd.god} · {cd.name}{(tier == 2 ? " 2단계" : "")}";
            PxText(c, nm, hx, hy, 14f, on ? Color.white : Hex("#9fb0d8"), on ? 1.6f : 1f, Navy, TextAlignmentOptions.Left);
            // 오른쪽 칩 [배지 16 · 개수/필요]
            int need = tier == 0 ? 2 : 4;
            float rx = x + 328f - 2.5f - 8f;
            foreach(var t in new[] { cd.b, cd.a }) {
                int n = mgr.TagCount(t);
                string txt = tier == 2 ? n.ToString() : $"{n}/{need}";
                float cw = 2f + 16f + 3f + MeasureG(txt, 10f) + 6f;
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
