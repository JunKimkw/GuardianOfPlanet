using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// 메인 화면 C안 '끌어올리는 서랍' (2026-11-28 사용자: "c로 하자" = previews/main_new.png, tools/ui_preview/main3_preview.js 의 C)
// 1단계: 아래 바 위 손잡이 한 줄 + 서랍 (모험 4칸 · 기지 4칸) + 자동·속도 알약. 위쪽(레벨·자원·원정)은 2단계
// - 원래 메인 버튼 8개(타워·도감·버프·랭킹·패키지·광산·모험·던전)는 숨기고(CanvasGroup), 누르면 원래 버튼을 그대로 눌러 줘요 (창 여는 코드는 원래 것)
// - 자동 공격·속도도 원래 버튼을 숨기고 같은 자리 기능을 작은 알약으로 (누르면 원래 버튼 onClick)
// - 손잡이·서랍은 Canvas/Lobby 안 맨 위 (Lobby 가 꺼지면 같이 꺼지고, 다른 창이 열리면 그 창 뒤로)
// - 좌표는 미리보기 px (360 × 780, 1px = 3단위) 그대로. 미리보기의 아래 바 윗선(y 710)을 게임의 아래 바(Bottom Buttons) 윗선에 맞춰요
// - 튜토리얼 중이거나 main_drawer 0 이면 원래 버튼 그대로
public partial class RemasterUI
{
    GameObject mdLobby;
    Transform mdMiddle;
    RectTransform mdNav;
    Button mdAutoOrig, mdSpeedOrig;
    CanvasGroup mdAutoCg, mdSpeedCg;
    RectTransform mdLayer, mdFrame, mdBase, mdHandleStatus, mdSheet, mdDim;
    Image mdAutoImg;
    TextMeshProUGUI mdSpeedTx;
    readonly List<CanvasGroup> mdHidden = new List<CanvasGroup>();
    string mdStatusKey, mdSheetKey;
    float mdNext;
    bool mdPillsShown;
    TutorialManager mdTut;
    bool mdTutLooked;
    const float MdNavY = 710f;   // 미리보기 아래 바 윗선 (780 - 70)
    static readonly string[] MdHide = { "Packages", "Tower", "Collection", "Buff", "Ranking", "Mine", "Adventure", "Dungeon" };

    void UpdateMainDrawer()
    {
        if(mdLobby == null) {
            mdLobby = GameObject.Find("Canvas/Lobby");
            if(mdLobby == null) return;
            var canvas = mdLobby.transform.parent;
            mdMiddle = mdLobby.transform.Find("Middle");
            mdNav = canvas.Find("Bottom Buttons") as RectTransform;
            var a = canvas.Find("InfiniteStage/Lobby UI Button/AutoFarmActive");
            var s = canvas.Find("InfiniteStage/Lobby UI Button/GameSpeed");
            mdAutoOrig = a != null ? a.GetComponent<Button>() : null;
            mdSpeedOrig = s != null ? s.GetComponent<Button>() : null;
            if(mdAutoOrig != null) mdAutoCg = Cg(mdAutoOrig.gameObject);
            if(mdSpeedOrig != null) mdSpeedCg = Cg(mdSpeedOrig.gameObject);
        }
        if(mdMiddle == null || mdNav == null) return;
        MdNavDots();
        if(!mdTutLooked) { mdTutLooked = true; mdTut = FindAnyObjectByType<TutorialManager>(FindObjectsInactive.Include); }
        bool tutorial = mdTut != null && ((mdTut.Tutorial1 != null && mdTut.Tutorial1.activeInHierarchy) || (mdTut.Tutorial2 != null && mdTut.Tutorial2.activeInHierarchy));
        bool on = Tuning.Get("main_drawer", 1f) > 0f && !tutorial;
        if(!on) { MdTeardown(); return; }
        if(mdLayer == null) MdBuild();

        bool visible = mdLayer.gameObject.activeInHierarchy;
        // 손잡이 자리: 게임 아래 바 윗선 = 미리보기 y 710
        if(visible) MdPlace();
        // 자동·속도: 원래 버튼이 보일 때만 알약으로 바꿔요 (행성·던전 안에선 원래 버튼 그대로)
        bool pills = visible && mdAutoOrig != null && mdAutoOrig.gameObject.activeInHierarchy;
        if(pills != mdPillsShown) {
            mdPillsShown = pills;
            SetCg(mdAutoCg, !pills); SetCg(mdSpeedCg, !pills);
        }
        var pillRoot = mdBase.Find("Pills");
        if(pillRoot != null && pillRoot.gameObject.activeSelf != pills) pillRoot.gameObject.SetActive(pills);
        SpdUpdate(pills);
        if(pills) {
            bool auto = WeaponManager.instance != null && WeaponManager.instance.shootType == WeaponManager.ShootType.AutoShoot;
            var sp = MapSprite(auto ? "md_auto_on" : "md_auto_off");
            if(mdAutoImg.sprite != sp) mdAutoImg.sprite = sp;
            string st = "x" + GameManager.DisplaySpeed.ToString("0.#");
            if(mdSpeedTx.text != st) mdSpeedTx.text = st;
        }
        MtUpdate(visible);   // 2단계 위쪽 (MainTopUI.cs)
        if(!visible || Time.unscaledTime < mdNext) return;
        mdNext = Time.unscaledTime + 0.5f;
        MdBuildStatus();
        if(mdSheet != null && mdSheet.gameObject.activeSelf) MdBuildSheet(false);
        if(mnSheet != null && mnSheet.gameObject.activeSelf) MnBuild(false);
    }

    static CanvasGroup Cg(GameObject go) { var cg = go.GetComponent<CanvasGroup>(); if(cg == null) cg = go.AddComponent<CanvasGroup>(); return cg; }
    static void SetCg(CanvasGroup cg, bool show) { if(cg == null) return; cg.alpha = show ? 1f : 0f; cg.blocksRaycasts = show; cg.interactable = show; }

    void MdTeardown()
    {
        MtTeardown();
        if(mdLayer != null) { Destroy(mdLayer.gameObject); mdLayer = null; }
        foreach(var cg in mdHidden) SetCg(cg, true);
        mdHidden.Clear();
        if(mdPillsShown) { mdPillsShown = false; SetCg(mdAutoCg, true); SetCg(mdSpeedCg, true); }
    }

    void MdBuild()
    {
        // 원래 메인 버튼 숨기기
        foreach(var n in MdHide) {
            var t = mdMiddle.Find(n); if(t == null) continue;
            var cg = Cg(t.gameObject); SetCg(cg, false);
            if(!mdHidden.Contains(cg)) mdHidden.Add(cg);
        }
        if(softCircle == null) { softCircle = MakeHalo(128); softLine = MakeSoftLine(); dotSprite = MakeDot(32); smallRound = MakeRounded(32, 9); }
        MapFont();
        mdLayer = Stretch("MainDrawer", mdLobby.transform);
        mdLayer.SetAsLastSibling();
        var fit = mdLayer.gameObject.AddComponent<RemasterWidthFit>();
        mdFrame = Rect("Frame", mdLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = mdFrame; fit.Apply();
        // 어두운 막 (서랍이 열렸을 때만) — 누르면 닫혀요
        mdDim = Stretch("Dim", mdFrame);
        var dimImg = mdDim.gameObject.AddComponent<Image>(); dimImg.color = new Color(0, 0, 0, 0.5f);
        mdDim.gameObject.AddComponent<Button>().onClick.AddListener(MdClose);
        mdDim.gameObject.SetActive(false);
        // 미리보기 한 장(360 × 780)과 같은 판: 아래 바 윗선을 맞춰 MdPlace 가 올려요
        mdBase = Rect("Base", mdFrame, new Vector2(360 * K, 780 * K), Vector2.zero);
        mdBase.anchorMin = mdBase.anchorMax = new Vector2(0.5f, 0f); mdBase.pivot = new Vector2(0.5f, 0f);

        // ---- 자동 · 속도 알약 (left:10, bottom:134 → 위 616)
        var pills = PxBox("Pills", mdBase, 0, 0, 360, 780);
        mdAutoImg = Plate(pills, "md_auto_off", 10f, 616f, 54f, 30f, 4f);
        PxText(pills, "자동", 37f, 631f, 12f, Color.white, 2f, Navy);
        MdHit(pills, 10f, 616f, 54f, 30f, () => { if(mdAutoOrig != null) mdAutoOrig.onClick.Invoke(); });
        mdSpeedImg = Plate(pills, "md_speed", 70f, 616f, 38f, 30f, 4f);   // 색은 지금 속도 (SpeedPickUI.SpdUpdate)
        mdSpeedTx = PxText(pills, "x1", 89f, 631f, 12f, Color.white, 2f, Navy);
        MdHit(pills, 70f, 616f, 38f, 30f, SpdToggle);   // 2026-11-30 사용자 "B 좋다": 누르면 가속 고르는 판 (SpeedPickUI.cs) — 예전엔 원래 버튼(차례로 바뀜)
        pills.gameObject.SetActive(false);
        mdPillsShown = false;

        // ---- 손잡이 (left 8, 아래 바 위 6, 높이 48)
        float hy = MdNavY - 6f - 48f;   // 656
        var handle = PxBox("Handle", mdBase, 0, 0, 360, 780);
        Plate(handle, "md_handle", 8f, hy, 344f, 48f, 0f);
        Plate(handle, "md_go", 20.5f, hy + 7f, 80f, 34f, 4f);
        MdIcon(handle, "Adventure", 43.5f, hy + 24f, 22f);
        PxText(handle, "모험", 58.5f, hy + 24f, 15f, Color.white, 2f, Navy, TextAlignmentOptions.Left);
        Plate(handle, "md_grip", 309.5f, hy + 14.5f, 30f, 4f, 0f);
        PxText(handle, "올리기", 324.5f, hy + 28f, 10f, Hex("#9fb0d8"));
        mdHandleStatus = PxBox("Status", handle, 0, 0, 360, 780);
        var hit = PxBox("Hit", handle, 8f, hy, 344f, 48f);
        hit.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        hit.gameObject.AddComponent<Button>().onClick.AddListener(MdOpen);
        hit.gameObject.AddComponent<MdSwipe>().onSwipe = up => { if(up) MdOpen(); };

        // ---- 서랍 (열면 아래에서 올라와요)
        mdSheet = PxBox("Sheet", mdBase, 0, 0, 360, 780);
        mdSheet.gameObject.SetActive(false);
        mdStatusKey = mdSheetKey = null;
        MdPlace();
        MdBuildStatus();
        MtBuild();   // 2단계 위쪽 (MainTopUI.cs)
        FullText(mdLayer);
    }

    // 아래 바 윗선 → 판 위치 (화면 크기·안전 영역이 바뀌어도 따라가요)
    static readonly Vector3[] mdCorners = new Vector3[4];
    void MdPlace()
    {
        if(mdNav == null || mdFrame == null) return;
        mdNav.GetWorldCorners(mdCorners);
        float topLocal = mdFrame.InverseTransformPoint(mdCorners[1]).y - mdFrame.rect.yMin;   // 프레임 아래에서 아래 바 윗선까지 (단위)
        float gap = Tuning.Get("drawer_nav_gap", 0f);   // 손잡이를 더 올리거나 내릴 때 (px)
        float y = topLocal + gap * K - (780f - MdNavY) * K;
        if(Mathf.Abs(mdBase.anchoredPosition.y - y) > 0.5f) mdBase.anchoredPosition = new Vector2(0f, y);
    }

    void MdHit(Transform parent, float x, float y, float w, float h, UnityEngine.Events.UnityAction act)
    {
        var hit = PxBox("Hit", parent, x, y, w, h);
        hit.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        hit.gameObject.AddComponent<Button>().onClick.AddListener(() => { if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX(); act(); });
    }

    // 원래 버튼의 아이콘 그림 그대로
    Transform MdBtnRoot(string btn) => btn == "@menu" ? mdLobby.transform.Find("Topbar/PopUp Button") : mdMiddle.Find(btn);
    Sprite MdSprite(string btn) { var t = btn == "@menu" ? mdLobby.transform.Find("Topbar/PopUp Button/Icon") : mdMiddle.Find(btn + "/Icon"); var im = t != null ? t.GetComponent<Image>() : null; return im != null ? im.sprite : null; }
    // 서랍 기지 '버프' 칸 = 빛 고리 행성 + 초록 + (2026-12-02 사용자 "버프 E 로 하는데 좀 더 크게" — previews/used/buff_icon_E_final.png · tools/ui_preview/ui_icons_v3.js Buff E → IconV3_Buff)
    //  다른 칸(34)보다 크게 drawer_buff_icon (40) · 가운데를 (크기 − 34) × 0.35 올려서 아래 '버프' 글자와 안 겹치게 · ui_icon_v3 0 = 예전 지구 그림
    bool MdBuffIcon(Transform parent, float cx, float cy)
    {
        if(!IconV3On) return false;
        var sp = Skin("IconV3_Buff"); if(sp == null) return false;
        float sz = Tuning.Get("drawer_buff_icon", 40f);
        var img = PxAt("Icon", parent, cx, cy - (sz - 34f) * 0.35f, sz, sz).gameObject.AddComponent<Image>();
        img.sprite = sp; img.preserveAspect = true; img.raycastTarget = false;
        return true;
    }
    Image MdIcon(Transform parent, string btn, float cx, float cy, float size)
    {
        var img = PxAt("Icon", parent, cx, cy, size, size).gameObject.AddComponent<Image>();
        img.sprite = MdSprite(btn); img.preserveAspect = true; img.raycastTarget = false;
        if(img.sprite == null) img.color = Color.clear;
        return img;
    }
    bool MdAlert(string btn) { if(btn == "@menu" && mtTopbar != null) return MnAnyAlert();
        if(btn == "Ranking") return PlayerPrefs.GetInt(RankDotKey, 0) == 1;   // 2026-11-30 빨간 점 점검: 씬의 랭킹 버튼엔 알림 오브젝트가 없어서 항상 꺼져 있었어요 → 랭킹 창이 기억한 등급 보상   // 메뉴 점 = 메뉴 안에 남은 칸만 (업적을 뺀 뒤, 2026-11-28)
        var t = btn == "@menu" ? mdLobby.transform.Find("Topbar/PopUp Button/Alert_Dot_Red") : mdMiddle.Find(btn + "/Alert_Circle_s_Red_Icon"); return t != null && t.gameObject.activeSelf; }
    void MdPress(string btn, bool close = true)
    {
        if(close) MdClose();
        var t = MdBtnRoot(btn); if(t == null) return;
        var b = t.GetComponent<Button>();   // ?? 는 Unity 의 '가짜 null' 에서 안 넘어가요 (2026-11-28 점검)
        if(b == null) b = t.GetComponentInChildren<Button>(true);
        if(b != null) b.onClick.Invoke();
    }

    // ---- 상태 (0.5초마다, 바뀔 때만 다시 만들어요)
    int MdTickets() => DungeonManager.instance != null ? DungeonManager.instance.DungeonTicket : 0;
    // 3장 넘게 모으면 6/3 처럼 보여서 (2026-11-28 스크린샷) → 넘으면 "6장"
    // 던전 빨간 점 (2026-11-30 사용자 "던전은 빨간 점 왜 있는 거야" → 2번): 입장권이 새로 채워진 뒤 던전 창을 아직 안 열어 봤을 때만
    //  본 입장권 수(dg_dot_seen)보다 지금이 많으면 점. 던전 창을 열면 지금 수로 · 입장권을 쓰면 줄어든 수로 따라 내려가요
    const string DgSeenKey = "dg_dot_seen";
    bool MdDungeonDot()
    {
        int t = MdTickets(), seen = PlayerPrefs.GetInt(DgSeenKey, -1);
        if(seen > t) { PlayerPrefs.SetInt(DgSeenKey, t); seen = t; }
        return t > 0 && t > seen;
    }
    void MdDungeonSeen() { int t = MdTickets(); if(PlayerPrefs.GetInt(DgSeenKey, -1) != t) PlayerPrefs.SetInt(DgSeenKey, t); }
    string MdTicketText() { int t = MdTickets(); return t > 3 ? $"{t}장" : $"{t}/3"; }
    // 탐험: 완료 / 남은 시간 / 보낼 수 있음
    // 퀘스트 칸: "오늘 3 / 5" (일일 퀘스트 받은 수) · 받을 퀘스트나 열 상자가 있으면 빨간 점
    string MdQuestTag()
    {
        var am = AchievementManager.instance;
        if(am == null || am.DailyQuest_Slider == null) return "오늘의 할 일";
        return $"오늘 {(int)am.DailyQuest_Slider.value} / {(int)am.DailyQuest_Slider.maxValue}";
    }
    bool MdQuestDot()
    {
        var am = AchievementManager.instance;
        if(am == null) return false;
        if(am.ExclmationMark != null && am.ExclmationMark.activeSelf) return true;
        return (am.DailyQuest_presentBox != null && am.DailyQuest_presentBox.interactable && !am.dailyRewarded)
            || (am.WeeklyQuest_presentBox != null && am.WeeklyQuest_presentBox.interactable && !am.weeklyRewarded);
    }
    bool MdTowerHidden => Tuning.Get("tower_hidden", 1f) > 0f;   // 탐험(타워) 숨기기 (2026-11-28 사용자) — 코드는 남겨 둬요, 행성기지에서 비슷하게 다시
    string MdTower(out Color c)
    {
        var tm = TowerManager.Instance;
        c = Hex("#d6e2ff");
        if(tm == null) return "";
        if(tm.HasToReward || (tm.IsTraveling && tm.TimeForAdventure <= 0f)) { c = Hex("#7dffa0"); return "완료"; }
        if(tm.IsTraveling) { var ts = System.TimeSpan.FromSeconds(Mathf.Max(0f, tm.TimeForAdventure)); return ts.TotalHours >= 1 ? $"{(int)ts.TotalHours}:{ts.Minutes:00}:{ts.Seconds:00}" : $"{ts.Minutes:00}:{ts.Seconds:00}"; }
        return "대기";
    }
    int MdCollectionGems()
    {
        var cm = CollectionManager.Instance; if(cm == null || cm.CollectionDatas == null) return 0;
        int sum = 0;
        foreach(var c in cm.CollectionDatas) if(c != null && c.EarnDiamond != null) for(int j = 0; j < c.EarnDiamond.Length && j < CoReward.Length; j++) if(c.EarnDiamond[j] == 1) sum += CoReward[j];
        return sum;
    }
    string MdPlanet()
    {
        if(StageManager.instance == null || StageManager.instance.planets == null) return "";
        int dim = DimOpen(PlanetDimension.Parallel) ? PlanetDimension.Parallel : PlanetDimension.Normal;
        int n = DimCount(dim), done = 0;
        for(int k = 0; k < n; k++) if(PlanetDone(dim, PlanetOf(dim, k))) done++;
        return $"{done} / {n} 지역";
    }

    void MdBuildStatus()
    {
        string tower = MdTower(out var tc);
        int gems = MdCollectionGems();
        bool any = MdAnyAlert();
        string key = MdTickets() + "|" + MdDungeonDot() + "|" + tower + "|" + gems + "|" + any;
        if(key == mdStatusKey) return;
        mdStatusKey = key;
        foreach(Transform ch in mdHandleStatus) Destroy(ch.gameObject);
        // 모험 버튼 뒤 (110) 부터: [아이콘 18] 글자 사이 6
        float x = 110.5f, cy = MdNavY - 6f - 24f;
        void Item(string btn, string text, Color col)
        {
            MdIcon(mdHandleStatus, btn, x + 9f, cy, 18f); x += 18f + 3f;
            PxText(mdHandleStatus, text, x, cy, 12f, col, 0f, null, TextAlignmentOptions.Left); x += MeasureG(text, 12f) + 6f;
        }
        Item("Dungeon", MdTicketText(), Hex("#d6e2ff"));
        if(tower.Length > 0 && !MdTowerHidden) Item("Tower", tower, tc);
        if(gems > 0) Item("Collection", $"+{gems}", Hex("#ffd23f"));
        // 서랍 안에 받을 것 · 할 것이 있으면 손잡이 오른쪽 위에 빨간 점 하나 (2026-11-30 빨간 점 점검: 서랍을 열어야만 알림이 보였어요)
        //  점 = mn_dot 12 · 손잡이 오른쪽 위 모서리에 걸치게 (x 352 - 9, 위 - 4)
        if(any) Plate(mdHandleStatus, "mn_dot", 352f - 9f, MdNavY - 6f - 48f - 4f, 12f, 12f, 0f);
        FullText(mdHandleStatus);
    }
    // 서랍 안 칸 중 하나라도 알림 (던전 입장권 · 도감 · 버프 · 퀘스트 · 메뉴(출석 · 일일 뽑기) · 탐험)
    bool MdAnyAlert()
    {
        if(MdDungeonDot() || MdQuestDot() || MdAlert("Collection") || MdAlert("Buff") || MdAlert("Ranking") || MdAlert("@menu")) return true;
        if(!MdTowerHidden && (MdAlert("Tower") || MdTower(out _) == "완료")) return true;
        return false;
    }

    // 아래 메뉴 알림: 느낌표 동그라미 → 빨간 점 (2026-11-30 사용자 "밑에는 느낌표인데 위에는 그냥 빨간 점인데 다 그냥 빨간 점으로 통일")
    //  원래 알림 오브젝트(Alert_Circle_s_Red_Icon)는 원래 코드가 그대로 켜고 꺼요 → 그 그림만 우리 빨간 점(md_dot)으로 바꾸고 느낌표 · 테두리는 꺼요
    //  크기 nav_dot_px (기본 14px) · 자리는 원래 자리 그대로. 장비 버튼의 '7' 알림은 아무 코드도 안 켜는 멈춘 알림이라 꺼요
    float mdDotNext;
    void MdNavDots()
    {
        if(Time.unscaledTime < mdDotNext || mdNav == null) return;
        mdDotNext = Time.unscaledTime + 0.5f;
        var sp = MapSprite("md_dot");
        if(sp == null) return;
        float px = Tuning.Get("nav_dot_px", 14f) * K;
        foreach(Transform b in mdNav) {
            foreach(Transform a in b) {
                if(a.name == "Alert_Circle_s_Red_Icon") {
                    var img = a.GetComponent<Image>();
                    var rt = a as RectTransform;
                    if(img == null || rt == null) continue;
                    if(img.sprite != sp) {
                        img.sprite = sp; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = Color.white;
                        foreach(Transform c in a) c.gameObject.SetActive(false);   // 느낌표 · 테두리
                    }
                    if(Mathf.Abs(rt.sizeDelta.x - px) > 0.5f) rt.sizeDelta = new Vector2(px, px);
                } else if(a.name == "Alert_Circle_s_Red" && a.gameObject.activeSelf) a.gameObject.SetActive(false);
            }
        }
    }

    void MdOpen()
    {
        if(mdSheet == null || mdSheet.gameObject.activeSelf) return;
        ExClose(); MnClose();   // 원정 창·메뉴 판이 열려 있으면 닫고
        if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
        mdDim.gameObject.SetActive(true);
        mdSheet.gameObject.SetActive(true);
        MdBuildSheet(true);
        // 빨리 닫았다 열면 반쯤 내려간 자리를 제자리로 기억해서 서랍이 낮게 멈췄어요 (2026-11-28 점검) → 앞 움직임을 멈추고 제자리(0)에서 시작
        if(mdSlide != null) StopCoroutine(mdSlide);
        mdSheet.anchoredPosition = Vector2.zero;
        mdSlide = StartCoroutine(SlideIn(mdSheet));
    }
    Coroutine mdSlide;
    TextMeshProUGUI mdTowerTag;
    void MdClose()
    {
        ExClose(); MnClose();   // 어두운 막을 눌러도 원정 창·메뉴 판이 닫혀요
        if(mdSheet == null) return;
        if(mdSlide != null) { StopCoroutine(mdSlide); mdSlide = null; }
        mdSheet.anchoredPosition = Vector2.zero;
        mdSheet.gameObject.SetActive(false);
        mdDim.gameObject.SetActive(false);
    }

    void MdBuildSheet(bool force)
    {
        string planet = MdPlanet(), tower = MdTower(out _);
        bool towerDot = MdAlert("Tower") || tower == "완료";
        string towerState = tower == "완료" || tower == "대기" ? tower : "중";
        if(!force && mdTowerTag != null && towerState == "중" && mdTowerTag.text != tower) mdTowerTag.text = tower;   // 남은 시간만 바꿔요 (다시 만들지 않게 — 2026-11-28 점검: 1초마다 버튼이 새로 만들어져 누른 게 씹혔어요)
        string key = planet + "|" + MdTickets() + MdDungeonDot() + "|" + towerState + "|" + MdQuestTag() + MdQuestDot() + "|" + MdAlert("Collection") + MdAlert("Buff") + MdAlert("Ranking") + MdAlert("Packages") + MdAlert("@menu") + "|" + MdAstKind() + AstDot();
        if(!force && key == mdSheetKey) { MdAstTick(); return; }
        mdSheetKey = key;
        mdAstTx = null;
        foreach(Transform ch in mdSheet) Destroy(ch.gameObject);
        var s = mdSheet;
        // 높이 326 (2026-11-28 사용자: 올라오는 창 높이를 낮춰 줘, 버튼 크기·위치 바꿔도 돼요 → 500 에서 줄이고 칸을 가로형으로)
        float y0 = MdNavY - 326f;   // 384
        var bg = Plate(s, "md_sheet", 0f, y0, 360f, 326f, 0f);
        bg.raycastTarget = true;   // 판을 눌러도 닫히지 않게
        Plate(s, "md_grip2", 158f, y0 + 8f, 44f, 5f, 0f);
        MdHit(s, 130f, y0, 100f, 20f, MdClose);   // 손잡이를 누르면 닫혀요
        s.Find("md_sheet").gameObject.AddComponent<MdSwipe>().onSwipe = up => { if(!up) MdClose(); };
        PxText(s, "모험", 18f, y0 + 28f, 16f, Hex("#ffd23f"), 1.6f, Navy, TextAlignmentOptions.Left);
        // 모험 4칸 (2 × 2, 159 × 80 가로형: 왼쪽 아이콘 · 오른쪽 이름 + 상태, 사이 10)
        // 타워(탐험)는 뺐어요 (2026-11-28 사용자 "탐험 없애자, 행성기지에서 비슷한 기능")
        //  → 위 줄 = 넓은 '행성 모험', 아래 줄 = 던전 · 행성기지(곧 열려요, 나중에 채굴·파견) (사용자 "모험을 가로로 길게 하고 던전이랑 행성기지")
        //  퀘스트는 아래 기지 줄의 패키지 자리로 (패키지는 상점에서). tower_hidden 0 이면 예전 4칸
        bool noTower = MdTowerHidden;
        var cards = noTower
            ? new (string btn, string title, string tag, string col, bool dot)[] {
                ("Adventure", "행성 모험", planet, "gold_w", false),
                ("Dungeon", "던전", "입장권 " + MdTicketText(), "purple", MdDungeonDot()),
                ("@asteroid", "우주 광산", AstTag(), "blue", AstDot()),   // 2026-11-30 '행성기지 · 곧 열려요' → 소행성대 (AsteroidUI.cs)
            }
            : new (string btn, string title, string tag, string col, bool dot)[] {
                ("Adventure", "행성 모험", planet, "gold", false),
                ("Dungeon", "던전", "입장권 " + MdTicketText(), "purple", MdDungeonDot()),
                ("Tower", "타워", tower == "완료" ? "탐험 완료!" : tower == "대기" ? "탐험 보내기" : tower, "blue", towerDot),
                ("Mine", "광산", "곧 행성기지", "gray", false),
            };
        for(int i = 0; i < cards.Length; i++) {
            var c = cards[i];
            float x = 16f + (i % 2) * 169f, y = y0 + 44f + (i / 2) * 90f;
            float cw = 159f;
            if(noTower) { cw = i == 0 ? 328f : 159f; x = i == 0 ? 16f : 16f + (i - 1) * 169f; y = y0 + 44f + (i == 0 ? 0f : 90f); }
            Plate(s, "md_card_" + c.col, x, y, cw, 80f, 4f);
            if(c.btn == "@quest") MnIconAt(s, "Button_Achievement", x + 34f, y + 40f, 48f);   // 원래 메뉴의 업적 아이콘
            else if(c.btn == "@asteroid") AstImg(s, "ast_g3", x + 34f, y + 40f, 46f, 46f);   // 희귀 소행성 그림 (2026-12-01 새 B 그림 · 빛나는 균열 유니크 소행성, 예전 ast_rare)
            else MdIcon(s, c.btn, x + 34f, y + 40f, 48f);
            PxText(s, c.title, x + 64f, y + 28f, 17f, Color.white, 2f, Navy, TextAlignmentOptions.Left);
            bool isTimer = c.btn == "Tower" && tower != "완료" && tower != "대기";
            if(c.btn == "@asteroid") MdAstChip(s, x, y, cw);   // 보석 + 숫자, 칸 안에 꼭 들어가게 (아래 MdAstTick)
            else {
                float tw = Mathf.Max(MeasureG(c.tag, 11f), isTimer ? MeasureG("00:00:00", 11f) : 0f) + 14f;
                Plate(s, "md_tag", x + 64f, y + 44f, tw, 18f, 0f);
                var tagTx = PxText(s, c.tag, x + 64f + tw / 2f, y + 53f, 11f, Color.white);
                if(c.btn == "Tower") mdTowerTag = isTimer ? tagTx : null;
            }
            if(c.dot) Plate(s, "md_dot", x + cw - 23f, y + 6f, 16f, 16f, 0f);
            string b = c.btn;
            if(b == "@quest") MdHit(s, x, y, cw, 80f, () => { MdClose(); MnPress("Button_Achievement"); });   // 원래 메뉴의 업적 버튼 = 퀘스트 A 판
            else if(b == "@asteroid") MdHit(s, x, y, cw, 80f, () => { MdClose(); AstEnter(); });   // 전환 화면 → 소행성대 (AsteroidUI.AstEnter)
            else MdHit(s, x, y, cw, 80f, () => MdPress(b));
        }
        // 기지 4칸 (60, 양 끝 맞춤)
        PxText(s, "기지", 18f, y0 + 236f, 16f, Hex("#ffd23f"), 1.6f, Navy, TextAlignmentOptions.Left);
        // ≡ 메뉴(설정·업적·출석·일일 뽑기)는 다섯째 칸 '메뉴' (원래 ≡ 버튼을 그대로 눌러요). 오른쪽 위로 뺐다가 어색해서 되돌렸어요 (2026-11-27 사용자)
        // 기지 칸을 눌러도 서랍은 그대로 열려 있어요. 메뉴만 서랍을 닫아요 (메뉴 창이 서랍 뒤에 뜨는 옛 UI 라서)
        // 패키지 → 퀘스트 (2026-11-28 사용자 "패키지를 빼고 퀘스트를 패키지에", 패키지는 상점에서 살 수 있어요). tower_hidden 0 이면 예전대로
        var bases = noTower
            ? new (string btn, string title)[] { ("Collection", "도감"), ("Ranking", "랭킹"), ("Buff", "버프"), ("@quest", "퀘스트"), ("@menu", "메뉴") }
            : new (string btn, string title)[] { ("Collection", "도감"), ("Ranking", "랭킹"), ("Buff", "버프"), ("Packages", "패키지"), ("@menu", "메뉴") };
        for(int i = 0; i < bases.Length; i++) {
            float x = 16f + i * (328f - 60f) / (bases.Length - 1), y = y0 + 252f;
            Plate(s, "md_ic", x, y, 60f, 60f, 3f);
            if(bases[i].btn == "@quest") MnIconAt(s, "Button_Achievement", x + 30f, y + 24f, 34f);   // 원래 메뉴의 업적 아이콘
            else if(bases[i].btn == "Buff" && MdBuffIcon(s, x + 30f, y + 24f)) { }   // 새 버프 그림 (없으면 아래 원래 지구 그림)
            else MdIcon(s, bases[i].btn, x + 30f, y + 24f, 34f);
            PxText(s, bases[i].title, x + 30f, y + 46f, 11f, Color.white, 1.6f, Navy);
            if(bases[i].btn == "@quest" ? MdQuestDot() : MdAlert(bases[i].btn)) Plate(s, "md_dot", x + 48f, y - 6f, 14f, 14f, 0f);
            string b = bases[i].btn;
            if(b == "@menu") MdHit(s, x, y, 60f, 60f, MnOpen);   // 메뉴 → 메뉴 판 C (MainTopUI.cs, 2026-11-28 사용자)
            else if(b == "@quest") MdHit(s, x, y, 60f, 60f, () => MnPress("Button_Achievement"));   // 원래 메뉴의 업적 버튼 = 퀘스트 A 판 (서랍은 열어 둬요, 다른 기지 칸처럼)
            else MdHit(s, x, y, 60f, 60f, () => MdPress(b, false));
        }
        FullText(s);
        if(mdAstTx != null) { mdAstBase = mdAstTx.fontSize; mdAstShown = null; MdAstTick(); }   // 글꼴을 바꾼 뒤 크기 · 자리를 맞춰요
    }

    // ---- 서랍 '우주 광산' 칩 A (2026-12-01 사용자 "A 로 하는데 숫자가 밖으로 안 나가게", previews/used/drawer_ast_abc.png)
    //  우주석 보석(GradeIcon_Gem_Off) 높이 13 + "+189,038" 11 · 칩 = 여백 7 + 보석 + 사이 3 + 글 + 여백 7 · 칸 오른쪽 끝에서 8 안쪽까지만
    //  넓으면 ① 게임 큰 숫자 줄임(BigNumber: 10만부터 Sk …) ② 그래도 넓으면 글자를 줄여요. 쌓인 게 없으면 "진열 n / m" (보석 없이)
    //  숫자만 바뀌면 칩만 고쳐요 — 예전엔 숫자가 바뀔 때마다 서랍 전체를 다시 만들어 누른 버튼이 씹힐 수 있었어요
    TextMeshProUGUI mdAstTx; Image mdAstChip, mdAstGem; float mdAstX, mdAstY, mdAstMaxW, mdAstBase; string mdAstShown;
    const float MdGemW = 13f * 29f / 38f;   // 보석 그림 29 × 38 → 높이 13
    string MdAstKind() { var z = AsteroidZone.Instance; return z == null || !z.Loaded ? "-" : z.PendingOre > 0 ? "ore" : AstTag(); }
    void MdAstChip(Transform s, float x, float y, float cw)
    {
        mdAstX = x + 64f; mdAstY = y + 44f; mdAstMaxW = cw - 64f - 8f;
        mdAstChip = Plate(s, "md_tag", mdAstX, mdAstY, 40f, 18f, 0f);
        mdAstGem = PxIcon(s, "GradeIcon_Gem_Off", mdAstX + 7f + MdGemW / 2f, mdAstY + 9f, 13f);
        mdAstTx = PxText(s, AstTag(), mdAstX + 20f, mdAstY + 9f, 11f, Color.white);
        mdAstShown = null;
    }
    void MdAstTick()
    {
        if(mdAstTx == null || mdAstChip == null) return;
        var z = AsteroidZone.Instance;
        long n = z != null && z.Loaded ? z.PendingOre : 0;
        bool gem = n > 0;
        string t = gem ? "+" + n.ToString("N0") : AstTag();
        if(t == mdAstShown) return;
        mdAstShown = t;
        float size = 11f, gw = gem ? MdGemW + 3f : 0f, pad = 14f;
        float tw = MeasureN(t, size);
        if(gem && gw + tw + pad > mdAstMaxW) { t = "+" + BigNumber.Format(n); tw = MeasureN(t, size); }
        if(gw + tw + pad > mdAstMaxW) { size *= Mathf.Max(0.5f, (mdAstMaxW - gw - pad) / Mathf.Max(1f, tw)); tw = MeasureN(t, size); }
        float w = Mathf.Min(mdAstMaxW, gw + tw + pad);
        mdAstChip.rectTransform.sizeDelta = new Vector2(w * K, 18f * K);
        float left = mdAstX + (w - (gw + tw)) / 2f;   // 보석 + 글 묶음을 칩 가운데로
        mdAstGem.gameObject.SetActive(gem);
        mdAstGem.rectTransform.anchoredPosition = new Vector2((left + MdGemW / 2f) * K, -(mdAstY + 9f) * K);
        var trt = mdAstTx.rectTransform;
        trt.sizeDelta = new Vector2((tw + 6f) * K, trt.sizeDelta.y);
        trt.anchoredPosition = new Vector2((left + gw + tw / 2f) * K, -(mdAstY + 9f) * K);
        mdAstTx.alignment = TextAlignmentOptions.Midline;
        mdAstTx.text = t;
        if(mdAstBase > 0f) mdAstTx.fontSize = mdAstBase * size / 11f;
        float ls = Tuning.Get("ui_num_letter_space", 4f);
        mdAstTx.characterSpacing = ls > 0f && System.Text.RegularExpressions.Regex.IsMatch(t, "[0-9]") ? ls : 0f;   // 숫자 사이 (MeasureN 과 같게)
    }
}

// 손잡이를 위로 밀면 열고, 서랍을 아래로 밀면 닫아요
public class MdSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public System.Action<bool> onSwipe;
    float dy;
    public void OnBeginDrag(PointerEventData e) { dy = 0f; }
    public void OnDrag(PointerEventData e) { dy += e.delta.y; }
    public void OnEndDrag(PointerEventData e)
    {
        float need = Screen.height * 0.03f;
        if(dy > need) onSwipe?.Invoke(true);
        else if(dy < -need) onSwipe?.Invoke(false);
    }
}
