using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 소행성대 화면 — C 안 (2026-11-30 사용자 "C 좋다, 그 흐름 맞아 적용해줘" · "더 다양하게 실제로 우주에 있는 광석들로 해줘도 돼")
//  미리보기: previews/used/asteroid_ui_abc.png = tools/ui_preview/asteroid_ui_preview.js 의 C · 상점 · 광석 진열대 · 좋은 광석
//   좌표 = 그 미리보기를 크롬에서 연 실제 자리 (tools/ui_preview/_ast_measure.js 로 잰 값, 미리보기 1px = 3단위)
//   판 · 버튼 = 같은 CSS 로 찍은 그림 (render_sprites.js 'ast_*' → Resources/PlanetMap) · 광석 · 소행성 = tools/art (→ Resources/Asteroid)
//  - 원정처럼 위에서 보는 우주 · 원정 우주선(지금 진화 단계)이 화면에 다 보이는 소행성부터 자동 사격
//    일반 소행성은 눌러도 피해가 없어요 (사용자 "클릭을 하는 게 데미지가 들어가게 하지는 말고") · 희귀 소행성만 한 번 눌러 조준
//  - 깨면: 강화석 (상점 '채광량'으로 더 많이) · 가끔 광석 (→ 가방) · 가끔 노랑 우주석
//  - 희귀 소행성: 이 화면을 볼 때만 · 한 번 눌러 조준하면 집중 사격 → 좋은 광석 (+ 노랑 우주석 · 성운 광석 확률)
//  - 위: 원정 화면 위쪽 바와 똑같이 (레벨 · 경험치 · 코인 · 보석, MainTopUI.MtBuildTop2) — '소행성대' 제목 · 우주석 칩은 뺐어요 (사용자)
//  - 아래: 진열 띠 (진열한 광석이 늘 보여요, 누르면 가방) + 바 [상점] [가방] [전투로 돌아가기] — ✕ 없음 (사용자 "X도 없애고")
//  - 들어갈 때 · 나올 때 전환 화면 (TransformTab, 행성 · 던전과 같아요: "소행성대" / "지구")
//  - 원정은 뒤에서 계속 돌아요. 그동안 증강 뽑기 · 룰렛 · 무기 칸 고르기 · 전투 알림은 쌓아 뒀다가 전투로 돌아오면 이어서 (AugmentManager.HoldPopups)
//  - 이 판은 게임 Canvas 의 'Tabs Above Buttons' 바로 아래: 원정 화면 · 아래 메뉴는 덮고, 메시지 · 다른 창은 위로 와요
//  - 시간은 게임 속도와 상관없이 (unscaled) · 좋은 광석 창 · 상점 · 가방이 열려 있으면 소행성은 멈춰요
//
//  미리보기 값 (px, 판 = 360 × 780, 아래는 안전 영역 위 · 위는 안전 영역 아래)
//  | 무엇 | 자리 · 크기 | 글 · 색 |
//  | 위쪽 바 | 원정과 같은 자리 · 같은 그림 (tb2_res · tb2_lv_t1~6 · tb2_bar_bg/xp · tb2_plus) — 안전 영역 × top_safe_mul | 원정과 같아요 |
//  | 진열 띠 | 판 (6, 620, 348, 62) · '진열대' 왼쪽 14 중심 637 · 수입 오른쪽 344 중심 637.5 | 11 #ffd23f · 10.5 #7dff9a |
//  | 띠 칸 | x 12 + 56i, y 642, 52 × 34 · 칸 #1b2250 + 등급색 60% 테두리 · 빈 칸 #141a40 '+' | 배율 9 · 중심 659 |
//  | 아래 바 | 판 (6, 690, 348, 84) · 상점 파랑 (16, 700, 76, 64) · 가방 보라 (100, 700, 76, 64) · 전투로 금색 (214, 700, 134, 64) | 12.5 흰 · 그림 28/28/22 |
//  | 상점 | 판 위 250 · 제목 왼쪽 18 중심 275.5 · 줄 (12, 296 + 62k, 336, 56) · 그림칸 (21, +9, 40) · 이름 왼쪽 69 중심 +20.5 · 효과 +43.5 · 사기 (267, +12, 72, 34) | 16 #ffd23f · 13 흰 · 10.5 #7dff9a · 12 흰 |
//  | 가방 | 판 위 230 · 제목 중심 255.5 · 칸 106 × 102 (14 + 114c, 276 + 110r) · '보관함' 중심 514 · 보관함 칸 526 부터 · 아래 글 중심 763.5 | 16 · 10 이름 · 11 배율 · 9.5 수입 |
//  | 좋은 광석 | 제목 중심 149 · 빛 16줄 (180, 330) 5 × 170 · 둥근 빛 (60, 210, 240) · 띠 y 426 높이 25.25 · 이름 471 · 배율 499.5 · 범위 527.5 · 판 (46, 536, 268, 42) · 버튼 (49, 596, 132, 48) (191, 596, 120, 48) | 17 · 15 · 23 · 16 · 10.5 · 11.5 · 14 |
//  ✕ (회색 ex_close) 는 프로젝트 규칙대로 상점 · 가방 판 오른쪽 위에 더했어요 → 미리보기의 오른쪽 숫자를 ✕ 왼쪽(308)으로 옮겼어요
public partial class RemasterUI
{
    class Ast { public int sizeN = 1; public Image glow, glow2; public RectTransform rt, ring; public Image img; public float x, y, vx, vy, r, hp, maxHp; public RectTransform hpFill, hpBar; public int idx, grade; public bool rare, locked; public float lockT, flash; }
    class AstShot { public RectTransform rt; public float x, y, vx, vy, life, dmg = 1f; public Ast target; }
    class AstFx { public RectTransform rt; public Graphic g; public float x, y, vx, vy, t, dur, s0, s1, fade = 0.6f; public bool fly; public float tx, ty; }

    RectTransform astLayer, astFrame, astRoot, astBase, astPlay, astHud, astStrip, astTop, astBarTop, astPop, astSheet, astSheetBody, astCard, astBeam;
    CanvasGroup astCg;
    Image astShip, astFlame, astSheetHaveIc, astXpFill;
    TextMeshProUGUI astStripRate, astSheetHave, astLvTx;
    readonly TextMeshProUGUI[] astResTx = new TextMeshProUGUI[3];
    ScrollRect astBagSr;
    float astBagPos = 1f;
    readonly List<Ast> asts = new List<Ast>(), astTargets = new List<Ast>();
    readonly List<AstShot> astShots = new List<AstShot>();
    readonly List<AstFx> astFx = new List<AstFx>();
    readonly Dictionary<string, Sprite> astSprites = new Dictionary<string, Sprite>();
    readonly List<(string text, Color color, bool big, int kind)> astHeldToasts = new List<(string, Color, bool, int)>();
    Sprite astFl1, astFl2;
    float astSpawnT, astFireT, astRareT, astFlameT, astUiT, astTopPx, astTopY0, astTransitT = -99f;
    int astRevealSpG, astTestMetSeen;
    bool astTestMetInit;
    float astShotDmg = 1f;
    bool astRevealMeteor, astEntering, astLeaving, astToastReplay;
    string astTopKey, astSheetKind, astShopKey;
    const float AstShipY = 548f, AstPassY = 574f;
    float AstNoseY = 518f;   // 포구 끝 = 총알이 나오는 곳 (채굴선 그림에서 계산, AstBuild)
    Image astMuzzle; float astMuzzleT;
    // 채굴선 좌우 움직임 (2026-12-01 사용자 "우주선은 가운데 고정인데 총알이 180도로 나가서 이상해" → 1번: 노릴 소행성 밑으로 미끄러져 가서 위로 쏴요)
    float astShipX = 180f, astShipV;
    int astDbgRare;   // [개발] V 키 다음 등급   // 쏠 때 포구 불빛 (ast_muzzle)
    readonly List<Ast> astBurstTg = new List<Ast>(); int astBurstLeft, astBurstIdx; float astBurstT, astBurstGap;   // 연사 (한 발씩)   // 지나가는 선: 진열 띠(위 590) 위 (2026-12-01 띠를 높였어요)

    Sprite AstSprite(string n)
    {
        if(astSprites.TryGetValue(n, out var s)) return s;
        s = Resources.Load<Sprite>("Asteroid/" + n);
        astSprites[n] = s;
        return s;
    }
    Image AstImg(Transform parent, string sprite, float cx, float cy, float w = -1f, float h = -1f)
    {
        var sp = AstSprite(sprite);
        if(w < 0f) { w = sp != null ? sp.rect.width : 10f; h = sp != null ? sp.rect.height : 10f; }
        var img = PxAt(sprite, parent, cx, cy, w, h).gameObject.AddComponent<Image>();
        img.sprite = sp; img.raycastTarget = false;
        if(sp == null) img.color = Color.clear;
        return img;
    }
    // 광석 그림: 원래 크기 × s (최대 maxW × maxH 안) — 픽셀 그림이라 비율 그대로
    Vector2 AstOreSize(int id, float s, float maxW = 999f, float maxH = 999f)
    {
        var sp = AstSprite("ast_ore" + id);
        float w = sp != null ? sp.rect.width : 20f, h = sp != null ? sp.rect.height : 20f;
        float k = Mathf.Min(s, Mathf.Min(maxW / w, maxH / h));
        return new Vector2(w * k, h * k);
    }
    Image AstOre(Transform p, int id, float cx, float cy, float s, float maxW = 999f, float maxH = 999f)
    {
        var v = AstOreSize(id, s, maxW, maxH);
        return AstImg(p, "ast_ore" + id, cx, cy, v.x, v.y);
    }
    // 흰 그림을 색으로 칠한 판 (칸 바탕 · 등급 테두리)
    Image AstFill(Transform p, string sprite, float x, float y, float w, float h, Color c) { var im = Plate(p, sprite, x, y, w, h, 0f); im.color = c; return im; }
    static Color AstGradeCol(int g, float a = 1f) => Hex(AsteroidZone.GradeHex[Mathf.Clamp(g, 0, AsteroidZone.G - 1)], a);
    // 배율 색 (미리보기 MULC): x1.85 ↑ 노랑 · 1.6 ↑ 파랑 · 1.3 ↑ 초록 · 나머지 흐린 글
    // 배율 색 (x1 ~ x5, 2026-12-01): x3 ↑ 주황 · x2 ↑ 금 · x1.6 ↑ 파랑 · x1.3 ↑ 초록
    static Color AstMulCol(float m) => Hex(m >= 3f ? "#ff9a2e" : m >= 1.85f ? "#ffd23f" : m >= 1.6f ? "#3ab8ff" : m >= 1.3f ? "#7dff9a" : "#cfd8ff");
    static string AstRate(double r) => r >= 100 ? r.ToString("N0") : r >= 10 ? r.ToString("0.#") : r.ToString("0.##");
    static string AstShort(long c)
    {
        if(c < 1000) return c.ToString();
        if(c < 10000) return (c / 1000.0).ToString("0.0") + "K";
        if(c < 1000000) return (c / 1000.0).ToString("0") + "K";
        if(c < 10000000) return (c / 1e6).ToString("0.0") + "M";
        if(c < 1000000000) return (c / 1e6).ToString("0") + "M";
        return (c / 1e9).ToString("0.0") + "B";
    }
    void AstKill(ref RectTransform rt) { if(rt != null) { Destroy(rt.gameObject); rt = null; } }
    // 아래 기준 판과 같은 자리의 상자 (창 · 좋은 광석)
    RectTransform AstBox(Transform parent)
    {
        var box = Rect("Box", parent, new Vector2(360 * K, 780 * K), Vector2.zero);
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0f); box.pivot = new Vector2(0.5f, 0f);
        box.anchoredPosition = astBase.anchoredPosition;
        return box;
    }

    // ---- 서랍 칸 (MainDrawerUI)
    string AstTag()
    {
        var z = AsteroidZone.Instance;
        if(z == null || !z.Loaded) return "광석 사냥";
        long n = z.PendingOre;
        return n > 0 ? $"우주석 +{n:N0}" : $"진열 {z.Displayed()} / {z.SlotCount}";
    }
    bool AstDot() { var z = AsteroidZone.Instance; return z != null && z.Loaded && z.NearlyFull(); }

    // ---- 들어가기 · 나오기 (전환 화면 = 행성 · 던전과 같은 TransformTab)
    //  서랍에서: 전환 화면 "소행성대" → 다 덮였을 때(ast_fade_wait 1.5초, 던전 · 광산과 같아요) 화면을 켜요
    void AstEnter()
    {
        if(astEntering || astLeaving || (astLayer != null && astLayer.gameObject.activeSelf)) return;
        AugmentManager.HoldPopups = true;   // 들어가는 동안부터 증강 뽑기 · 룰렛은 쌓아 둬요 (원정은 계속)
        var tt = TransformTab.instance;
        if(tt == null || Tuning.Get("ast_fade_in", 1f) <= 0f) { AstOpen(true); return; }
        StartCoroutine(AstEnterRun(tt));
    }
    System.Collections.IEnumerator AstEnterRun(TransformTab tt)
    {
        astEntering = true; astTransitT = Time.unscaledTime;
        tt.gameObject.SetActive(true);
        tt.startFading("우주 광산");   // 2026-12-01 사용자 "우주 광산으로 가자" (예전 소행성대)
        yield return new WaitForSecondsRealtime(TransformTab.CoverSec(Mathf.Max(0f, Tuning.Get("ast_fade_wait", 1.5f))));   // 새 전환 T2 면 다 덮이는 때 (약 0.35초)
        astEntering = false;
        AstOpen(false);
    }
    // [전투로 돌아가기]: 전환 화면 "지구" (행성에서 돌아올 때와 같아요) → 덮였을 때 닫고 → 전환이 끝나면 쌓인 증강 뽑기 · 룰렛 · 알림을 이어서
    void AstLeave()
    {
        if(astLeaving || astEntering) return;
        var tt = TransformTab.instance;
        if(tt == null || Tuning.Get("ast_fade_out", 1f) <= 0f) { AstClose(); AstRelease(); return; }
        StartCoroutine(AstLeaveRun(tt));
    }
    System.Collections.IEnumerator AstLeaveRun(TransformTab tt)
    {
        astLeaving = true; astTransitT = Time.unscaledTime;
        if(astCg != null) astCg.blocksRaycasts = false;   // 덮이는 동안 눌리지 않게
        tt.gameObject.SetActive(true);
        tt.startFading("지구");
        yield return new WaitForSecondsRealtime(TransformTab.CoverSec(Mathf.Max(0f, Tuning.Get("ast_fade_wait", 1.5f))));   // 새 전환 T2 면 다 덮이는 때 (약 0.35초)
        AstClose();
        yield return new WaitForSecondsRealtime(TransformTab.AfterSec(Mathf.Max(0f, Tuning.Get("ast_fade_after", 1.5f))));   // 전환 화면이 걷힐 때까지 (새 T2 면 약 1.1초)
        astLeaving = false;
        if(astLayer == null || !astLayer.gameObject.activeSelf) AstRelease();
    }
    // 전투로 돌아왔어요: 쌓아 둔 증강 뽑기 · 룰렛 · 무기 칸은 AugmentManager.LateUpdate 가 하나씩 이어서 · 알림은 중요한 것만
    void AstRelease()
    {
        AugmentManager.HoldPopups = false;
        AstReplayToasts();
    }
    // 소행성대를 보는 동안 온 전투 알림 (RemasterUI.Toast) — 같은 글은 한 번만
    void AstHoldToast(string text, Color color, bool big, int kind)
    {
        foreach(var t in astHeldToasts) if(t.text == text) return;
        astHeldToasts.Add((text, color, big, kind));
        if(astHeldToasts.Count > 20) astHeldToasts.RemoveAt(0);
    }
    // 돌아와서: 큰 알림(관문 돌파 · 새 구간 등)만 최근 3개까지 (작은 알림은 지난 일이라 버려요 — 알림은 적게)
    void AstReplayToasts()
    {
        var show = new List<(string text, Color color, bool big, int kind)>();
        for(int i = astHeldToasts.Count - 1; i >= 0 && show.Count < 3; i--) if(astHeldToasts[i].big) show.Insert(0, astHeldToasts[i]);
        astHeldToasts.Clear();
        astToastReplay = true;
        foreach(var t in show) Toast(t.text, t.color, t.big, t.kind);
        astToastReplay = false;
    }

    // ---- 열기 · 닫기 (slide: 전환 화면 없이 열 때만 아래에서 올라와요)
    void AstOpen(bool slide)
    {
        if(mdLobby == null || mdNav == null) return;
        var z = AsteroidZone.Instance;
        AugmentManager.HoldPopups = true;
        if(astLayer == null) AstBuild();
        if(z != null) z.Accrue();   // 안 보던 동안 → 받을 것
        AsteroidZone.ScreenOpen = true;
        astLayer.gameObject.SetActive(true);
        AstOrder();
        astCg.alpha = 1f; astCg.blocksRaycasts = true;
        AstClearField();
        AstKill(ref astPop); astRevealQ.Clear(); AstKill(ref astSheet); astCard = null; astSheetBody = null; astSheetKind = null;
        astSpawnT = 0.3f; astFireT = 0.3f;
        AstRareTimer(z != null && z.RareBroken == 0);
        AstPlace();
        // 들어가자마자 화면에 소행성 몇 개 (우주선이 바로 쏴요 — 2026-11-30 사용자 "공격을 완전 나중에 해")
        int pre = Mathf.Clamp(Mathf.RoundToInt(Tuning.Get("ast_start_count", 4f)), 0, 10);
        for(int i = 0; i < pre; i++) AstSpawn(false, UnityEngine.Random.Range(astTopY0 + 90f, 440f));
        astTopKey = null; AstTopRefresh();
        AstStripBuild();
        if(slide) StartCoroutine(SlideIn(astRoot)); else astRoot.anchoredPosition = Vector2.zero;
        AstAway();
    }

    void AstClose()
    {
        AsteroidZone.ScreenOpen = false;
        var z = AsteroidZone.Instance;
        if(z != null) z.Accrue();   // 계산 시각을 지금으로 (보는 동안 받은 건 이미 받았어요)
        if(astLayer == null) return;
        AstClearField();
        AstKill(ref astPop); astRevealQ.Clear(); AstKill(ref astSheet); astCard = null; astSheetBody = null; astSheetKind = null;
        astLayer.gameObject.SetActive(false);
    }

    void AstRareTimer(bool first)
    {
        var z = AsteroidZone.Instance;
        float mul = z != null ? z.RareMul : 1f;
        astRareT = first ? Tuning.Get("ast_rare_first", 15f) : UnityEngine.Random.Range(Tuning.Get("ast_rare_min", 45f), Tuning.Get("ast_rare_max", 120f)) * mul;
    }

    void AstClearField()
    {
        foreach(var a in asts) if(a.rt != null) Destroy(a.rt.gameObject);
        foreach(var s in astShots) if(s.rt != null) Destroy(s.rt.gameObject);
        foreach(var f in astFx) if(f.rt != null && f.s0 >= 0f) Destroy(f.rt.gameObject);
        asts.Clear(); astShots.Clear(); astFx.Clear();
        if(astBeam != null) astBeam.gameObject.SetActive(false);
    }

    // 게임 Canvas 에서 'Tabs Above Buttons' 바로 아래 (원정 화면 · 아래 메뉴는 덮고, 위쪽 창 · 알림은 위로)
    void AstOrder()
    {
        if(astLayer == null) return;
        var canvas = astLayer.parent;
        if(canvas == null) return;
        var above = canvas.Find("Tabs Above Buttons");
        if(above == null) { if(astLayer.GetSiblingIndex() != canvas.childCount - 1) astLayer.SetAsLastSibling(); return; }
        int ai = above.GetSiblingIndex(), ci = astLayer.GetSiblingIndex();
        int target = ci < ai ? ai - 1 : ai;
        if(ci != target) astLayer.SetSiblingIndex(target);
    }

    // ---- 화면 만들기 (한 번)
    void AstBuild()
    {
        if(softCircle == null) { softCircle = MakeHalo(128); softLine = MakeSoftLine(); dotSprite = MakeDot(32); smallRound = MakeRounded(32, 9); }
        MapFont();
        astLayer = Stretch("AsteroidZone", mdNav.parent);
        astCg = astLayer.gameObject.AddComponent<CanvasGroup>();
        var fit = astLayer.gameObject.AddComponent<RemasterWidthFit>();
        astFrame = Rect("Frame", astLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = astFrame; fit.Apply();
        astRoot = Stretch("Root", astFrame);
        // 배경 (360 × 900 칸 → 긴 폰도 덮어요) · 누른 게 뒤 원정 화면으로 안 새게
        var bg = Rect("Bg", astRoot, new Vector2(360 * K, 900 * K), Vector2.zero);
        var bgImg = bg.gameObject.AddComponent<Image>(); bgImg.sprite = AstSprite("ast_bg"); bgImg.raycastTarget = true;
        if(bgImg.sprite == null) bgImg.color = Hex("#10153a");
        // 아래 기준 판 (360 × 780): 화면 아래 + 안전 영역
        astBase = Rect("Base", astRoot, new Vector2(360 * K, 780 * K), Vector2.zero);
        astBase.anchorMin = astBase.anchorMax = new Vector2(0.5f, 0f); astBase.pivot = new Vector2(0.5f, 0f);
        astPlay = PxBox("Play", astBase, 0f, 0f, 360f, 780f);
        // 조준 빛줄기 (희귀 소행성을 누르면)
        astBeam = PxAt("Beam", astPlay, 180f, AstNoseY, 3f, 10f);
        var bi = astBeam.gameObject.AddComponent<Image>(); bi.color = Hex("#7ff6ff", 0.9f); bi.raycastTarget = false;
        astBeam.pivot = new Vector2(0.5f, 0f);
        astBeam.gameObject.SetActive(false);
        // 채굴선 B 플라즈마 커터 + 앞 포신 (2026-12-01 사용자 "소행성대 우주선은 다른 디자인" → previews/used/ast_ship_abc.png B · "끝부분을 총알 나가는 느낌으로")
        //  그림 ast_ship 44 × 81 칸 = 위 2칸 여백 · 배 63 (포구 ~ 꼬리) · 아래 16칸 불꽃 자리 · 불꽃 ast_ship_fl1/2 같은 크기 · 한 칸 = ast_ship_scale(1.6) px
        //  배 아래 끝 = ast_ship_bottom(572 — 2026-12-01 사용자 "채굴선 좀만 올려 줘, 진열대랑 붙어 있어" 587 → 572) → 그림 위 = 아래 끝 − (2 + 배 높이) × 배율 · 포구 끝 = 그림 위 + 2 × 배율
        Sprite shipSp = AstSprite("ast_ship"); astFl1 = AstSprite("ast_ship_fl1"); astFl2 = AstSprite("ast_ship_fl2");
        if(shipSp == null) PixelShip.UiSprites(out shipSp, out astFl1, out astFl2);
        float shk = Tuning.Get("ast_ship_scale", 1.6f);
        float shw = shipSp != null ? shipSp.rect.width * shk : 88f, shh = shipSp != null ? shipSp.rect.height * shk : 88f;
        float shBody = shipSp != null ? shipSp.rect.height - 18f : 49f;
        float shTop = Tuning.Get("ast_ship_bottom", 572f) - (2f + shBody) * shk;
        float shcy = shTop + shh / 2f;
        AstNoseY = shTop + 2f * shk + Tuning.Get("ast_muzzle_dy", 0f);
        astShipX = 180f; astShipV = 0f;
        astFlame = PxAt("Flame", astBase, 180f, shcy, shw, shh).gameObject.AddComponent<Image>();
        astFlame.sprite = astFl1; astFlame.raycastTarget = false; if(astFl1 == null) astFlame.color = Color.clear;
        astShip = PxAt("Ship", astBase, 180f, shcy, shw, shh).gameObject.AddComponent<Image>();
        astShip.sprite = shipSp; astShip.raycastTarget = false; if(shipSp == null) astShip.color = Color.clear;
        // 포구 불빛 11 칸 (가운데 = 포구 끝) · 쏠 때 1 → 0.08초 동안 사라져요
        float mz = 11f * shk * Tuning.Get("ast_muzzle_size", 1.3f);
        astMuzzle = PxAt("Muzzle", astBase, 180f, AstNoseY, mz, mz).gameObject.AddComponent<Image>();
        astMuzzle.sprite = AstSprite("ast_muzzle"); astMuzzle.raycastTarget = false; astMuzzle.color = Color.clear; astMuzzleT = 0f;
        // 아래: 진열 띠 + 바
        astHud = PxBox("Hud", astBase, 0f, 0f, 360f, 780f);
        AstBarBuild();
        // 위: 원정 화면 위쪽 바와 똑같이 (MainTopUI 의 mtTop 과 같은 크기 · 자리)
        astTop = Rect("Top", astRoot, new Vector2(1080, 110 * K), Vector2.zero);
        astTop.anchorMin = astTop.anchorMax = new Vector2(0.5f, 1f); astTop.pivot = new Vector2(0.5f, 1f);
    }

    // 아래 바 4칸 (2026-12-01 사용자 "채굴선 업그레이드 · 상점 · 가방 · 전투로 돌아가기"): 76 · 76 · 76 · 82 × 64, 사이 6 (x 16 · 98 · 180 · 262)
    //  그림 = 같은 CSS 버튼 (ast_b4_ship 초록 · ast_b_shop 파랑 · ast_b_bag 보라 · ast_b4_back 금색). 글 12.5 흰 · 그림 28 (가운데 724.3) · 글 가운데 746.5
    void AstBarBuild()
    {
        var bar = PxBox("Bar", astHud, 0f, 0f, 360f, 780f);
        Plate(bar, "ast_barp", 6f, 690f, 348f, 84f, 4f);
        Plate(bar, "ast_b4_ship", 16f, 700f, 76f, 64f, 4f);
        var shipIc = PxAt("Ship", bar, 54f, 724.31f, 30f, 30f).gameObject.AddComponent<Image>();
        shipIc.sprite = AstSprite("ast_ship_ic") ?? (astShip != null ? astShip.sprite : null); shipIc.preserveAspect = true; shipIc.raycastTarget = false;
        if(shipIc.sprite == null) shipIc.color = Color.clear;
        PxTextG(bar, "채굴선", 54f, 746.5f, 12.5f, Color.white, 1.6f);
        MdHit(bar, 16f, 700f, 76f, 64f, AstOpenShip);
        Plate(bar, "ast_b_shop", 98f, 700f, 76f, 64f, 4f);
        PxIcon(bar, "ItemIcon_Shop", 136f, 724.31f, 28f);
        PxTextG(bar, "상점", 136f, 746.5f, 12.5f, Color.white, 1.6f);
        MdHit(bar, 98f, 700f, 76f, 64f, AstOpenShop);
        Plate(bar, "ast_b_bag", 180f, 700f, 76f, 64f, 4f);
        PxIcon(bar, "ItemIcon_Chest_Gold", 218f, 724.31f, 28f);
        PxTextG(bar, "가방", 218f, 746.5f, 12.5f, Color.white, 1.6f);
        MdHit(bar, 180f, 700f, 76f, 64f, AstOpenBag);
        // 전투로 돌아가기: 폭이 좁아 두 줄 (그림 22 · '전투로' 12.5 · '돌아가기' 10)
        Plate(bar, "ast_b4_back", 262f, 700f, 82f, 64f, 4f);
        PxIcon(bar, "ItemIcon_Gear_Sword", 303f, 719f, 22f);
        PxTextG(bar, "전투로", 303f, 737.2f, 12.5f, Color.white, 1.7f);
        PxTextG(bar, "돌아가기", 303f, 750.1f, 10f, Color.white, 1.3f);
        MdHit(bar, 262f, 700f, 82f, 64f, AstLeave);
    }

    // 진열 띠 (진열한 광석 6칸 · 누르면 가방)
    // 진열 띠 B (2026-12-01 사용자 "B, 우주석 n/초 · 진열대 글을 더 위로, 배경 더 높이" — previews/used/strip_abc.png 의 B)
    //  판 ast_strip2 (6, 590, 348 × 94) · 글 줄 가운데 607 (판 윗선 590 ~ 칸 624 의 가운데, 사용자 "가운데 배치") · 유리 진열장 칸 52 × 50 (x 12 + 56i, y 624): 바탕 + 아래 등급색 빛 + 등급색 테두리(53%) + 위 광택 · 광석 24 (위 7) · 배율 9 (아래 3)
    void AstStripBuild()
    {
        var z = AsteroidZone.Instance;
        if(astHud == null || z == null) return;
        AstKill(ref astStrip);
        astStrip = PxBox("Strip", astHud, 0f, 0f, 360f, 780f);
        astStrip.SetAsFirstSibling();
        Plate(astStrip, "ast_strip2", 6f, 590f, 348f, 94f, 4f);
        PxTextG(astStrip, "진열대", 14f, 607f, 11f, Hex("#ffd23f"), 1.3f, TextAlignmentOptions.Left);
        astStripRate = PxTextG(astStrip, "우주석 +" + AstRate(z.IncomeRate()) + "/초", 344f, 607.5f, 10.5f, Hex("#7dff9a"), 1.2f, TextAlignmentOptions.Right);
        int open = z.SlotCount;
        // 띠는 6칸: 진열한 광석 중 수입 높은 순으로 (진열대가 6칸보다 크면 마지막 칸에 나머지 수 '+N')
        var shown = new List<int>();
        for(int i = 0; i < open; i++) if(z.Slot(i) >= 0) shown.Add(z.Slot(i));
        shown.Sort((a, b) => AsteroidZone.OreRate(b).CompareTo(AsteroidZone.OreRate(a)));
        int more = open > 6 ? shown.Count - 5 : 0;
        for(int i = 0; i < 6; i++) {
            float x = 12f + i * 56f, y = 624f;
            if(more > 0 && i == 5) {
                Plate(astStrip, "ast_vcase", x, y, 52f, 50f, 0f);
                Plate(astStrip, "ast_vgloss", x + 3f, y + 2f, 46f, 9f, 0f);
                PxTextG(astStrip, "+" + more, x + 26f, y + 20f, 14f, Color.white, 1.4f);
                PxTextG(astStrip, (open - shown.Count) > 0 ? "빈 칸 " + (open - shown.Count) : "더 보기", x + 26f, y + 38f, 8.5f, Hex("#9fb0d8"), 0.8f);
                continue;
            }
            int code = i < shown.Count ? shown[i] : -1;
            if(code >= 0) {
                int id = AsteroidZone.OreId(code), g = AsteroidZone.OreGrade[id]; float m = AsteroidZone.OreMul(code);
                Color gc = AstGradeCol(g);
                Plate(astStrip, "ast_vcase", x, y, 52f, 50f, 0f);
                AstFill(astStrip, "ast_vglow", x, y, 52f, 50f, gc);
                AstFill(astStrip, "ast_vring", x, y, 52f, 50f, new Color(gc.r, gc.g, gc.b, 0.53f));
                Plate(astStrip, "ast_vgloss", x + 3f, y + 2f, 46f, 9f, 0f);
                var sz = AstOreSize(id, 1f, 24f, 24f);
                AstOre(astStrip, id, x + 26f, y + 7f + sz.y / 2f, 1f, 24f, 24f);
                PxTextG(astStrip, "x" + m.ToString("0.00"), x + 26f, y + 41f, 9f, AstMulCol(m), 1f);
            } else {
                Plate(astStrip, "ast_vempty", x, y, 52f, 50f, 0f);
                if(i < open) PxTextG(astStrip, "+", x + 26f, y + 25f, 14f, Hex("#5a6683"), 0f);   // 빈 칸
                else { var lk = PxIcon(astStrip, "PictoIcon_Lock_1", x + 26f, y + 25f, 13f); lk.color = new Color(1f, 1f, 1f, 0.35f); }
            }
        }
        MdHit(astStrip, 6f, 590f, 348f, 94f, AstOpenDisplay);
        AstHardPill(z);
    }

    // 소행성 강화 알약 (2026-12-01 사용자 "B 로 하고 C 처럼 표시 · 표시를 진열대 오른쪽 위에", previews/new/ast_hard_final.png · ast_hard_preview.js)
    //  오른쪽 끝 354 · 위 560 · 높이 26 (판 ast_hpill 9칸) · 안: ◀ 24 · 바위 16 · '소행성 Lv.N' 11.5 #ff9a2e · ▶ 24 (사이 5, 판 안 여백 1 + 테두리 1.5)
    //  산 단계가 0 이면 안 보여요
    void AstHardPill(AsteroidZone z)
    {
        if(astStrip == null || z.HardOwned <= 0) return;
        int lv = z.HardLv;
        string t = "소행성 Lv." + lv;
        float tw = MeasureN(t, 11.5f), w = 84f + tw, x0 = 354f - w, cy = 573f;
        Plate(astStrip, "ast_hpill", x0, 560f, w, 26f, 0f);
        AstHardStep(astStrip, x0 + 2.5f, cy - 12f, true, lv > 0, () => { z.SetHardLv(z.HardLv - 1); AstStripBuild(); });
        var rk = AstImg(astStrip, "ast_rock5", x0 + 2.5f + 29f + 8f, cy, 16f, 16f); rk.preserveAspect = true;
        PxTextG(astStrip, t, x0 + 2.5f + 50f, cy, 11.5f, Hex("#ff9a2e"), 1.2f, TextAlignmentOptions.Left);
        AstHardStep(astStrip, x0 + w - 2.5f - 24f, cy - 12f, false, lv < z.HardOwned, () => { z.SetHardLv(z.HardLv + 1); AstStripBuild(); });
    }
    // ◀ ▶ 버튼 24 × 24 (그림 안에 글자, 못 누르면 회색)
    void AstHardStep(Transform p, float x, float y, bool left, bool on, UnityEngine.Events.UnityAction act)
    {
        Plate(p, "ast_b_" + (left ? "left" : "right") + (on ? "" : "_off"), x, y, 24f, 24f, 4f);
        if(on) MdHit(p, x - 4f, y - 4f, 32f, 32f, act);
    }

    // ---- 위쪽 바: 원정 위쪽 바와 같은 모양 (그림 · 좌표 · 글꼴), 내용만 소행성대에 맞게 (2026-11-30 사용자
    //  "골드랑 다이아가 왜 나와 — 같은 상단 UI 는 쓰는데 소행성대에서 필요한 자원을 보여 주고, 왼쪽 레벨은 지금 원정의 스테이지를")
    //  왼쪽: 엠블럼 + 'Stage' 9 #9fe6ff · 숫자 13 흰 (원정 레벨 칸과 같은 짜임, 'Stage' 가 길어서 알약 66 → 84) · 아래 막대 = 이 스테이지 진행 (잡은 적 ÷ 전체)
    //        엠블럼 색 = 스테이지 단계 (lv_tier 50 · 150 · 300 · 600 · 1000 = 원정 관문 · 우주선 진화와 같은 줄)
    //  오른쪽: 원정 자원 알약 tb2_res 78 × 22 세 줄 (y 8 · 34 · 60) — 우주석 · 노랑 우주석 · 성운 광석 (+ 버튼 없음: 살 수 있는 게 아니에요)
    void AstTopRefresh()
    {
        var z = AsteroidZone.Instance;
        if(astTop == null || mdLobby == null || z == null || GameManager.instance == null) return;
        var st = InfiniteStage.Instance;
        string stage = st != null ? st.CurrentStage.ToString() : "1";
        string r0 = MtShort(GameManager.GetOre().ToString("N0")), r1 = MtShort(GameManager.GetParts().ToString("N0")), r2 = "";   // 성운 광석은 가방에서 (2026-12-01)
        string layout = stage.Length + ":" + MtLvTier(stage) + ":" + r0.Length + "," + r1.Length + "," + r2.Length;
        if(layout != astTopKey || astBarTop == null) { astTopKey = layout; AstTopBuild(stage, r0, r1, r2); }
        MtSet(astLvTx, stage); MtSet(astResTx[0], r0); MtSet(astResTx[1], r1); MtSet(astResTx[2], r2);
        // 스테이지 진행 (원정 위쪽 가운데 막대와 같은 계산: 남은 적 글자)
        float prog = 0f;
        if(mtIS == null && mdLobby.transform.parent != null) mtIS = mdLobby.transform.parent.Find("InfiniteStage");
        if(st != null && int.TryParse(MtText(mtIS, "MonsterCount/Text (TMP)"), out int left)) { int total = Mathf.Max(1, st.setEnemyNumber()); prog = Mathf.Clamp01(1f - (float)left / total); }
        if(astXpFill != null) { var rt = astXpFill.rectTransform; float w = 88f * prog; astXpFill.enabled = w >= 4f; if(Mathf.Abs(rt.sizeDelta.x - w * K) > 0.5f) rt.sizeDelta = new Vector2(w * K, rt.sizeDelta.y); }
    }
    void AstTopBuild(string stage, string r0, string r1, string r2)
    {
        AstKill(ref astBarTop);
        var s = astBarTop = PxBox("Bar", astTop, 0f, 0f, 360f, 110f);
        // 왼쪽: 남색 알약 tb2_res (18, 8, 84 × 22) + 엠블럼 tb2_lv_t1~6 34 × 28 (가운데 19, 19) · 글은 엠블럼 오른쪽 36 ~ 알약 끝 102 가운데 (69)
        float ew = 34f;
        Plate(s, "tb2_res", 18f, 8f, 84f, 22f, 0f);
        Plate(s, "tb2_lv_t" + MtLvTier(stage), 19f - ew / 2f, 19f - 14f, ew, 28f, 2f);
        float wl = MeasureN("Stage", 9f), wn = MtW(stage, 13f), lx = 69f - (wl + 3f + wn) / 2f;
        PxText(s, "Stage", lx, 19.5f, 9f, Hex("#9fe6ff"), 1.2f, Navy, TextAlignmentOptions.Left);
        astLvTx = PxText(s, stage, lx + wl + 3f, 19f, 13f, Color.white, 1.8f, Navy, TextAlignmentOptions.Left);
        // 진행 막대: 원정 경험치 막대와 같은 판 tb2_bar_bg (10, 34, 92 × 7) · 채움 tb2_bar_st (원정 스테이지 진행과 같은 초록) 안 88 × 3
        Plate(s, "tb2_bar_bg", 10f, 34f, 92f, 7f, 2f);
        astXpFill = Plate(s, "tb2_bar_st", 12f, 36f, 0f, 3f, 0f);
        // 오른쪽 자원 알약
        string[] vals = { r0, r1, r2 };
        for(int i = 0; i < 2; i++) {
            float y = 8f + i * 26f;
            Plate(s, "tb2_res", 276f, y, 78f, 22f, 0f);
            if(i == 2) { var im = AstImg(s, "ast_special", 276f, y + 11f, 22f, 22f); im.preserveAspect = true; }
            else PxIcon(s, i == 0 ? "GradeIcon_Gem_Off" : "GradeIcon_Gem_On", 276f, y + 11f, 26f);
            astResTx[i] = PxText(s, vals[i], 320f, y + 11f, 12f, Color.white, 1.8f, Navy);   // + 버튼이 없어서 아이콘 오른쪽 ~ 알약 끝 가운데
        }
        FullText(s);
    }

    // 다른 창이 이 화면을 덮었나: 아래 메뉴 페이지(정보 · 강화 · 특성 · 장비 · 뽑기 · 상점 = ButtonGroup.objectsToSwap) 또는
    //  위쪽 창 칸(Canvas/Tabs Above Buttons)에서 평소엔 꺼져 있는 창이 켜졌으면 → 안 보는 중 (숨기고 멈춰요)
    static readonly string[] AstAlwaysOn = { "Equip Tabs - Upgrade, Merge", "Alerts", "Notification" };
    ButtonGroup astNavGroup; Transform astTabsAbove; float astCovT; bool astCovered;
    bool AstCovered()
    {
        if(Time.unscaledTime < astCovT) return astCovered;
        astCovT = Time.unscaledTime + 0.2f;
        bool cov = false;
        if(astNavGroup == null && mdNav != null) astNavGroup = mdNav.GetComponent<ButtonGroup>();
        if(astNavGroup != null && astNavGroup.objectsToSwap != null)
            foreach(var o in astNavGroup.objectsToSwap) if(o != null && o.activeInHierarchy) { cov = true; break; }
        if(!cov) {
            if(astTabsAbove == null && mdNav != null && mdNav.parent != null) astTabsAbove = mdNav.parent.Find("Tabs Above Buttons");
            if(astTabsAbove != null)
                foreach(Transform t in astTabsAbove) { if(!t.gameObject.activeSelf || System.Array.IndexOf(AstAlwaysOn, t.name) >= 0) continue; cov = true; break; }
        }
        astCovered = cov;
        return cov;
    }

    // ---- 매 프레임 (RemasterUI.Update)
    void UpdateAsteroid()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // [시험] (소행성대가 닫혀 있어도) tuning.txt 의 ast_test_meteor_req 숫자를 올리면 운석 1000개 (shot_request 처럼, 2026-12-01 사용자 "테스트로 운석 1000개")
        if(AsteroidZone.Instance != null) {
        int req = Mathf.RoundToInt(Tuning.Get("ast_test_meteor_req", 0f));
        if(!astTestMetInit) { astTestMetInit = true; astTestMetSeen = req; }
        else if(req > astTestMetSeen) { astTestMetSeen = req; AsteroidZone.Instance.AddMeteor(Mathf.RoundToInt(Tuning.Get("ast_test_meteor_n", 1000f))); Debug.Log("[시험] 운석 +" + Tuning.Get("ast_test_meteor_n", 1000f)); if(astSheetKind == "bag") AstSheetBuild(); }
        }
#endif
        // 안전장치: 전환 코루틴이 끊겼으면 (6초) 상태를 풀어요 — 쌓아 둔 증강 뽑기가 영영 안 뜨거나 다시 못 들어가는 일을 막아요
        if((astEntering || astLeaving) && Time.unscaledTime - astTransitT > 6f) astEntering = astLeaving = false;
        if(astLayer == null || !astLayer.gameObject.activeSelf) {
            if(AsteroidZone.ScreenOpen) AsteroidZone.ScreenOpen = false;
            if(AugmentManager.HoldPopups && !astEntering && !astLeaving) AstRelease();   // 닫혔는데 쌓아 두기가 남아 있으면 풀어요
            return;
        }
        AstOrder();
        bool cov = AstCovered();
        float alpha = cov ? 0f : 1f;
        if(astCg != null && astCg.alpha != alpha) { astCg.alpha = alpha; astCg.blocksRaycasts = !cov; }
        bool show = !cov && astLayer.gameObject.activeInHierarchy;
        if(show != AsteroidZone.ScreenOpen) {
            var z0 = AsteroidZone.Instance;
            if(show && z0 != null) z0.Accrue();   // 덮여 있던 동안 = 쉬는 동안
            AsteroidZone.ScreenOpen = show;
            if(show) AstAway();
        }
        if(!show) return;
        var z = AsteroidZone.Instance;
        if(z == null) return;
        AstPlace();
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        // 불꽃 깜빡임
        astFlameT += dt;
        if(astFlameT > 0.09f && astFlame != null) { astFlameT = 0f; astFlame.sprite = astFlame.sprite == astFl1 ? astFl2 : astFl1; }
        if(astMuzzle != null && astMuzzle.sprite != null) {   // 포구 불빛 사라지기
            astMuzzleT = Mathf.Max(0f, astMuzzleT - dt / Mathf.Max(0.01f, Tuning.Get("ast_muzzle_time", 0.08f)));
            astMuzzle.color = new Color(1f, 1f, 1f, astMuzzleT);
            astMuzzle.rectTransform.localScale = Vector3.one * (0.7f + 0.3f * astMuzzleT);
        }
        astUiT += dt;
        if(astUiT > 0.25f) { astUiT = 0f; AstUiTick(z); }
        AstFxUpdate(dt);
        // [개발] V = 희귀(등급) 소행성 바로 나오기 (2026-12-01 사용자 "희귀 소행성 테스트 키"): 누를 때마다 레어 → 에픽 → 유니크 → 전설 → 고대 → 레어 … · Shift+V = 등급 무작위
        if(Debug.isDebugBuild && Input.GetKeyDown(KeyCode.V)) {
            bool sh = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            astDbgRare = astDbgRare % 5 + 1;
            AstSpawn(true, float.NaN, sh ? 0 : astDbgRare);
            Toast("[개발] " + AsteroidZone.GradeName[sh ? asts[asts.Count - 1].grade : astDbgRare] + " 소행성", Color.white, false, 1);
        }
        // 좋은 광석 창이 떠 있어도 뒤에서 계속 쏘고 캐요 (2026-12-01 사용자 "창이 떠도 뒤에서 계속 쏘게") · 창을 안 닫았는데 또 좋은 광석이 나오면
        //  다음 좋은 광석 창은 줄을 서요 (앞 창을 닫으면 다음 창, AstRevealQ) · 광석은 깨는 순간 이미 가방에 들어가요

        // 소행성 나오기
        astSpawnT -= dt;
        if(astSpawnT <= 0f) {
            float s = Mathf.Max(0.2f, Tuning.Get("ast_spawn", 4f) / Mathf.Max(0.1f, z.SpawnMul));   // 처음엔 드물게 · '소행성 유인'으로 더 자주
            astSpawnT = UnityEngine.Random.Range(s * 0.6f, s * 1.4f);
            if(asts.Count < 14) AstSpawn(false);
        }
        astRareT -= dt;
        if(astRareT <= 0f) {
            bool anyRare = false; foreach(var a in asts) if(a.rare) { anyRare = true; break; }
            if(!anyRare) { AstSpawn(true); AstRareTimer(false); }
            else astRareT = 2f;
        }
        // 움직이기 · 지나가기
        for(int i = asts.Count - 1; i >= 0; i--) {
            var a = asts[i];
            if(!a.locked) { a.x += a.vx * dt; a.y += a.vy * dt; }
            if(a.x < 8f || a.x > 352f) a.vx = -a.vx;
            a.rt.anchoredPosition = new Vector2(a.x * K, -a.y * K);
            if(a.flash > 0f) { a.flash -= dt; if(a.img != null) a.img.color = a.flash > 0f ? new Color(1f, 0.85f, 0.85f) : Color.white; }
            if(a.rare && a.ring != null) { float p = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.06f; a.ring.localScale = new Vector3(p, p, 1f); }
            if(a.rare) AstRareGlow(a);
            if(a.hpBar != null) {   // 등급 소행성 체력 막대
                bool showBar = a.locked || a.hp < a.maxHp;
                if(a.hpBar.gameObject.activeSelf != showBar) a.hpBar.gameObject.SetActive(showBar);
                if(showBar && a.hpFill != null) { float w = 38f * Mathf.Clamp01(a.hp / Mathf.Max(1f, a.maxHp)); a.hpFill.sizeDelta = new Vector2(w * K, a.hpFill.sizeDelta.y); }
            }
            if(a.y > AstPassY) { Destroy(a.rt.gameObject); asts.RemoveAt(i); }   // 우주선 뒤로 지나가요 (희귀 소행성도 그냥 지나가요)
        }
        bool beam = false; foreach(var a in asts) if(a.locked) { beam = true; break; }
        if(!beam && astBeam != null && astBeam.gameObject.activeSelf) {
            bool flashing = false; foreach(var f in astFx) if(f.s0 < 0f) { flashing = true; break; }
            if(!flashing) astBeam.gameObject.SetActive(false);
        }
        AstShipMove(dt);
        // 자동 사격: 위쪽 바 아래로 다 보이는 일반 소행성 중 가장 아래 (2026-11-30 사용자 "우주선이 공격을 완전 나중에 해" — 예전엔 y 300 까지 기다렸어요)
        astFireT -= dt;
        if(astFireT <= 0f) {
            astFireT = Mathf.Max(0.05f, Tuning.Get("ast_fire", 0.9f) / Mathf.Max(0.1f, z.FireMul));   // 처음엔 느리게 · '공격 속도'로 빨라져요
            // 2026-12-01 사용자 "사격 범위는 없애고 화면 끝으로 채워" → 화면 위 끝(astTopPx)부터 다 보이면 쏴요 (예전: 위쪽 바 0 + 60)
            float top = astTopPx + Tuning.Get("ast_target_top", 0f);
            astTargets.Clear();
            // 누른 등급 소행성이 있으면 모든 총알이 그쪽으로 (누르기 = 조준, 피해는 총알이 줘요)
            //  2026-12-01 사용자 "희귀 소행성을 눌렀는데 사격 범위 밖이면 아예 안 쏴" → 누른 건 화면에 조금이라도 보이면 바로 쏴요 (위 사격선 top 은 일반 소행성만)
            //  2026-12-01 사용자 "자동으로 쏘게" → 희귀 소행성은 누르지 않아도 보이면 모든 총알이 먼저 그쪽으로
            if(AstFocusOk()) astTargets.Add(astFocus);   // 누른 소행성이 맨 먼저
            else foreach(var a in asts) if(a.rare && a.y + a.r * Tuning.Get("ast_lock_vis", 0.3f) > astTopPx && a.y < AstNoseY - 20f) { astTargets.Add(a); break; }
            if(astTargets.Count == 0) foreach(var a in asts) if(!a.rare && a.y - a.r > top && a.y < AstNoseY - 20f) astTargets.Add(a);
            if(astTargets.Count > 0) {
                astTargets.Sort((p, q) => q.y.CompareTo(p.y));   // 가까운(아래) 것부터
                int all = Mathf.Max(1, z.BulletCount);            // 채굴선 '총알 수' — 여러 발이면 가까운 소행성부터 나눠 쏴요
                int n = Mathf.Min(all, Mathf.Max(1, Mathf.RoundToInt(Tuning.Get("ast_bullet_cap", 10f))));   // 화면엔 최대 10발 · 넘는 만큼은 한 발 피해로 (끝없는 강화)
                astShotDmg = (float)all / n;
                // 2026-12-01 사용자 "4발이면 동시에 말고 빰빰빰빰 간격을 두고" → 포구 하나에서 한 발씩 (간격 ast_burst_gap, 다음 사격 전에 끝나게 줄여요)
                astBurstTg.Clear(); astBurstTg.AddRange(astTargets);
                astBurstLeft = n; astBurstIdx = 0; astBurstT = 0f;
                astBurstGap = Mathf.Min(Mathf.Max(0.01f, Tuning.Get("ast_burst_gap", 0.08f)), astFireT * 0.8f / n);
            }
        }
        // 연사: 한 발씩 (목표가 그새 깨졌으면 남은 목표 중 살아 있는 것, 없으면 멈춰요)
        if(astBurstLeft > 0) {
            astBurstT -= dt;
            while(astBurstLeft > 0 && astBurstT <= 0f) {
                Ast tg = astBurstTg.Count > 0 ? astBurstTg[astBurstIdx % astBurstTg.Count] : null;
                if(tg == null || !asts.Contains(tg)) { tg = null; foreach(var a in astBurstTg) if(asts.Contains(a)) { tg = a; break; } }
                if(tg == null) { astBurstLeft = 0; break; }
                AstFire(tg, 0f);
                astBurstIdx++; astBurstLeft--; astBurstT += astBurstGap;
            }
        }
        // 총알
        for(int i = astShots.Count - 1; i >= 0; i--) {
            var s = astShots[i];
            // 2026-11-30 사용자 "총알이 좀 이상하게 나가" (shot_req_141: 세로 줄 그대로 비스듬히 날아가고, 앞을 겨눠서 빈 곳으로 가 보였어요)
            //  → 살아 있는 목표를 따라가고 (ast_bullet_turn 도/초까지만 꺾여요), 그림은 날아가는 쪽을 봐요
            if(s.target != null && asts.Contains(s.target)) {
                float sp = Mathf.Sqrt(s.vx * s.vx + s.vy * s.vy);
                float want = Mathf.Atan2(s.target.y - s.y, s.target.x - s.x), cur = Mathf.Atan2(s.vy, s.vx);
                float turn = Mathf.Deg2Rad * Tuning.Get("ast_bullet_turn", 90f) * dt;
                float ang = cur + Mathf.Clamp(Mathf.DeltaAngle(cur * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad, -turn, turn);
                s.vx = Mathf.Cos(ang) * sp; s.vy = Mathf.Sin(ang) * sp;
            }
            s.x += s.vx * dt; s.y += s.vy * dt; s.life += dt;
            s.rt.anchoredPosition = new Vector2(s.x * K, -s.y * K);
            s.rt.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan2(s.vx, -s.vy) * Mathf.Rad2Deg);   // 그림 위쪽 = 날아가는 쪽
            bool hit = false;
            if(s.target != null && asts.Contains(s.target)) {
                var t = s.target;
                float dx = t.x - s.x, dy = t.y - s.y;
                if(dx * dx + dy * dy < (t.r + 4f) * (t.r + 4f)) {
                    hit = true;
                    t.hp -= 10f * z.DamageMul * s.dmg; t.flash = 0.06f;   // 총알 피해 10 × 채굴선 '채굴력'
                    if(t.hp <= 0f) AstBreak(t, false);
                }
            }
            if(hit || s.life > 2f || s.y < astTopPx - 30f) { Destroy(s.rt.gameObject); astShots.RemoveAt(i); }
        }
    }

    // 0.25초마다: 위쪽 바 · 띠 수입 · 쉬는 동안 받을 것 · 상점 버튼 (살 수 있게 되면 금색)
    void AstUiTick(AsteroidZone z)
    {
        AstTopRefresh();
        NumLetterSpace(astLayer);   // 숫자 글자 사이 (상점 값 characterSpacing ui_num_letter_space 4) — 2026-12-01 사용자 "숫자들이 너무 붙어 있어 · 계속 말하는 문제"
        if(astStripRate != null) { string t = "우주석 +" + AstRate(z.IncomeRate()) + "/초"; if(astStripRate.text != t) astStripRate.text = t; }
        if(z.PendingOre > 0 || z.PendingStones() > 0) AstAway();
        if(astSheetKind == "shop" && astSheetBody != null) {
            if(AstShopKey(z) != astShopKey) AstSheetBuild();
            else AstHaveRefresh();
        }
    }

    // 화면 자리: 아래 판 = 화면 아래 + 안전 영역 · 위쪽 바 = 원정과 같이 안전 영역 × top_safe_mul · 소행성은 화면 위 끝에서 나와요
    void AstPlace()
    {
        if(astFrame == null) return;
        float H = astFrame.sizeDelta.y;
        GenSafe(H, out float st, out float sb);
        st *= MtSafeMul();
        if(Mathf.Abs(astBase.anchoredPosition.y - sb) > 0.5f) astBase.anchoredPosition = new Vector2(0f, sb);
        if(Mathf.Abs(astTop.anchoredPosition.y + st) > 0.5f) astTop.anchoredPosition = new Vector2(0f, -st);
        astTopPx = -(H - sb - 780f * K) / K;   // 화면 위 끝 (판 px, 0 = 판 위 끝)
        astTopY0 = astTopPx + st / K;          // 위쪽 바의 0 (판 px)
    }

    // y0: 정하면 그 높이에 (들어가자마자 있는 소행성), 아니면 화면 위 끝 밖에서
    void AstSpawn(bool rare, float y0 = float.NaN, int forceGrade = 0)
    {
        var zz = AsteroidZone.Instance;
        var a = new Ast { rare = rare, idx = rare ? -1 : UnityEngine.Random.Range(0, 8) };
        a.grade = rare && zz != null ? (forceGrade > 0 ? Mathf.Clamp(forceGrade, 1, 5) : zz.RollRockGrade()) : 0;   // 등급 소행성: 1 레어 ~ 5 고대 (그림 ast_g1~5, 글자 없이 그림으로 — 사용자 2026-12-01)
        string spName = rare ? "ast_g" + a.grade : "ast_rock" + a.idx;
        var sp = AstSprite(spName);
        float w = sp != null ? sp.rect.width : 20f, h = sp != null ? sp.rect.height : 20f;
        float rs = 1f;
        if(rare && zz != null) { a.sizeN = zz.RollRockSize(); rs = AsteroidZone.RSize(a.sizeN); w *= rs; h *= rs; }   // 크기 랜덤 (그림 · 체력 · 보상)
        a.r = Mathf.Max(w, h) * 0.5f;
        a.x = UnityEngine.Random.Range(30f, 330f);
        a.y = float.IsNaN(y0) ? astTopPx - h : y0;
        a.vy = rare ? Tuning.Get("ast_rare_speed", 42f) : UnityEngine.Random.Range(Tuning.Get("ast_speed_min", 22f), Tuning.Get("ast_speed_max", 40f));
        a.vx = UnityEngine.Random.Range(-6f, 6f);
        // 체력 (2026-12-01 사용자 "처음엔 힘들고 강해지면서 더 좋은 소행성을"): 일반 = 총알 2 · 3 · 5발 · 등급 소행성 = 레어 300 ~ 고대 30,000
        //  등급 소행성은 화면을 지나가는 약 10초 안에 깨야 해요 → 채굴선(총알 수 · 공격력 · 채광 속도)을 키워야 높은 등급을 깨요 (sim/asteroid_power_sim.py)
        float[] rhp = { 0f, 300f, 1200f, 4000f, 12000f, 20000f };
        a.hp = rare ? Tuning.Get("ast_rhp_g" + a.grade, rhp[Mathf.Clamp(a.grade, 1, 5)]) * Mathf.Pow(rs / Mathf.Max(0.1f, Tuning.Get("ast_rsize_hp_base", 0.8f)), Tuning.Get("ast_rsize_hp_pow", 2f)) :   /* 작은 것 = 예전 체력 · 클수록 단단 (sim) */ (a.idx < 3 ? 20f : a.idx < 6 ? 30f : 50f) * Mathf.Max(0.1f, Tuning.Get("ast_hp_mul", 1f)) * (zz != null ? zz.HardHpMul : 1f);   // × 소행성 강화 (일반만)
        a.maxHp = a.hp;   // 총알 1발 = 10 (채굴선 '공격력'으로 늘어요)
        // 상자 안에 그림 (희귀 소행성은 누르기 쉽게 크게)
        float box = Mathf.Max(36f, Mathf.Max(w, h) + 14f) * (rare ? 1.9f : 1f);
        a.rt = PxAt(rare ? "Rare" : "Ast", astPlay, a.x, a.y, box, box);
        if(rare) {
            // 희귀 소행성만 눌러요 (한 번 = 조준 → 우주선이 집중 사격). 일반 소행성은 눌러도 아무 일 없어요 (사용자 "클릭으로 데미지는 넣지 마")
            // 2026-12-01 사용자 "클릭하는 것보다 그냥 자동으로 쏘게" → 누르기 없앴어요 (화면에 보이면 채굴선이 먼저 쏴요, 아래 자동 사격) · ast_rare_tap 1 이면 예전처럼 눌러서 멈추고 조준
            if(Tuning.Get("ast_rare_tap", 0f) > 0f) {
                var hitImg = a.rt.gameObject.AddComponent<Image>(); hitImg.color = new Color(1f, 1f, 1f, 0.001f);
                var btn = a.rt.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => AstTap(a));
            }
            // 빛 (2026-12-01 사용자 "희귀 소행성은 좀 빛나게"): 바깥 큰 등급색 빛 + 안쪽 밝은 빛, 둘 다 숨 쉬듯 커졌다 작아져요 (AstRareGlow)
            var glow = PxAt("Glow", a.rt, box * 0.5f, box * 0.5f, box * 1.3f, box * 1.3f).gameObject.AddComponent<Image>();
            glow.sprite = softCircle; glow.color = AstGradeCol(a.grade, 0.25f + 0.07f * a.grade); glow.raycastTarget = false;   // 등급색 빛 (높을수록 진하게)
            var glow2 = PxAt("Glow2", a.rt, box * 0.5f, box * 0.5f, box * 0.8f, box * 0.8f).gameObject.AddComponent<Image>();
            glow2.sprite = softCircle; glow2.raycastTarget = false;
            a.glow = glow; a.glow2 = glow2;
            if(Tuning.Get("ast_rare_ring", 0f) > 0f) a.ring = AstImg(a.rt, "ast_lock", box * 0.5f, box * 0.5f).rectTransform;   // 노란 조준 고리: 2026-12-01 사용자 "조준하는 록 없애 줘" → 기본 끔 (ast_rare_ring 1 이면 다시)
        }
        a.img = AstImg(a.rt, spName, box * 0.5f, box * 0.5f, w, h);
        // 누르면 우선 표적 (2026-12-01 사용자 "자동으로 다 쏘는 건 맞는데, 누르면 그걸 가장 먼저 때리게") — 피해는 여전히 총알만 (누르기 = 고르기)
        if(a.rt.GetComponent<Button>() == null) {
            var hi = a.rt.gameObject.AddComponent<Image>(); hi.color = new Color(1f, 1f, 1f, 0.001f);
            var bt = a.rt.gameObject.AddComponent<Button>(); bt.transition = Selectable.Transition.None;
            bt.onClick.AddListener(() => AstFocus(a));
        }
        if(rare) {
            // 체력 막대 (누르거나 맞으면 보여요): 남색 판 40 × 5 · 등급색 채움
            a.hpBar = PxBox("Hp", a.rt, box * 0.5f - 20f, box * 0.5f + h * 0.5f + 3f, 40f, 5f);
            a.hpBar.gameObject.AddComponent<Image>().color = Navy;
            a.hpFill = PxBox("Fill", a.hpBar, 1f, 1f, 38f, 3f);
            var fi = a.hpFill.gameObject.AddComponent<Image>(); fi.color = AstGradeCol(a.grade); fi.raycastTarget = false;
            a.hpBar.GetComponent<Image>().raycastTarget = false;
            a.hpBar.gameObject.SetActive(false);
        }
        asts.Add(a);
    }

    // 희귀 소행성 빛: 바깥 = 등급색 (크기 ast_rare_glow_size × 숨쉬기) · 안쪽 = 등급색을 흰색 쪽으로 밝게 · 진하기 ast_rare_glow (높은 등급일수록 진하게)
    void AstRareGlow(Ast a)
    {
        if(a.glow == null) return;
        float t = Time.unscaledTime * Mathf.Max(0.1f, Tuning.Get("ast_rare_glow_speed", 2.6f)) + a.x * 0.05f;
        float br = 0.5f + 0.5f * Mathf.Sin(t);                         // 0 ~ 1 숨쉬기
        float k = Mathf.Max(0f, Tuning.Get("ast_rare_glow", 1f));
        float sz = Tuning.Get("ast_rare_glow_size", 1.75f) * (0.92f + 0.12f * br);
        a.glow.rectTransform.localScale = new Vector3(sz / 1.3f, sz / 1.3f, 1f);
        a.glow.color = AstGradeCol(a.grade, Mathf.Clamp01((0.42f + 0.07f * a.grade) * (0.75f + 0.35f * br) * k));
        if(a.glow2 != null) {
            Color c = Color.Lerp(AstGradeCol(a.grade), Color.white, 0.45f);
            c.a = Mathf.Clamp01((0.35f + 0.05f * a.grade) * (0.6f + 0.5f * br) * k);
            a.glow2.color = c;
            float s2 = 0.95f + 0.1f * br; a.glow2.rectTransform.localScale = new Vector3(s2, s2, 1f);
        }
    }

    // 희귀 소행성 한 번 누르기 = 조준 (피해는 우주선 집중 사격이 줘요)
    Ast astFocus;   // 누른 소행성 (우선 표적)
    void AstFocus(Ast a)
    {
        if(a == null || !asts.Contains(a)) return;
        astFocus = a; a.flash = 0.18f;   // 잠깐 밝게 (고른 표시)
        if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
    }
    bool AstFocusOk() => astFocus != null && asts.Contains(astFocus) && astFocus.y + astFocus.r * 0.3f > astTopPx && astFocus.y < AstNoseY - 20f;
    void AstTap(Ast a)
    {
        if(!a.rare || !asts.Contains(a) || astPop != null || astSheet != null || a.locked) return;
        a.locked = true; a.lockT = 0f;
        if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
    }

    void AstBeamTo(float x, float y)
    {
        if(astBeam == null) return;
        float dx = x - astShipX, dy = AstNoseY - y;
        float len = Mathf.Sqrt(dx * dx + dy * dy);
        astBeam.gameObject.SetActive(true);
        astBeam.anchoredPosition = new Vector2(astShipX * K, -AstNoseY * K);
        astBeam.sizeDelta = new Vector2(3f * K, len * K);
        astBeam.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan2(dx, dy) * Mathf.Rad2Deg);
        var img = astBeam.GetComponent<Image>();
        if(img != null) img.color = Hex("#7ff6ff", 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 40f)));
    }

    // 노릴 소행성 x (누른 희귀 소행성 > 가장 아래 일반 소행성) 쪽으로 미끄러져 가요 — 가속 · 최고 속도 · 기울기
    //  ast_ship_speed 최고 속도 (px/초) · ast_ship_accel 가속 · ast_ship_xmin/xmax 움직이는 범위 · ast_ship_tilt 기울기 (도, 최고 속도일 때)
    void AstShipMove(float dt)
    {
        if(astShip == null) return;
        float top = astTopPx + Tuning.Get("ast_target_top", 0f);
        float tx = astShipX; bool found = false;
        if(AstFocusOk()) { tx = astFocus.x; found = true; }   // 누른 소행성 밑으로
        if(!found) foreach(var a in asts) if(a.rare && a.y + a.r * Tuning.Get("ast_lock_vis", 0.3f) > astTopPx && a.y < AstNoseY - 20f) { tx = a.x; found = true; break; }   // 희귀 소행성 먼저 (자동)
        if(!found) { float best = -1e9f; foreach(var a in asts) if(!a.rare && a.y - a.r > top && a.y < AstNoseY - 20f && a.y > best) { best = a.y; tx = a.x; found = true; } }
        float xmin = Tuning.Get("ast_ship_xmin", 44f), xmax = Tuning.Get("ast_ship_xmax", 316f);
        tx = Mathf.Clamp(tx, xmin, xmax);
        float vmax = Mathf.Max(10f, Tuning.Get("ast_ship_speed", 240f)), acc = Mathf.Max(10f, Tuning.Get("ast_ship_accel", 900f));
        float dist = tx - astShipX;
        float want = Mathf.Clamp(dist * 6f, -vmax, vmax);                 // 가까워지면 천천히 멈춰요
        astShipV = Mathf.MoveTowards(astShipV, want, acc * dt);
        astShipX = Mathf.Clamp(astShipX + astShipV * dt, xmin, xmax);
        float tilt = -astShipV / vmax * Tuning.Get("ast_ship_tilt", 8f);
        foreach(var g in new Graphic[] { astShip, astFlame, astMuzzle }) {
            if(g == null) continue;
            var rt = g.rectTransform; rt.anchoredPosition = new Vector2(astShipX * K, rt.anchoredPosition.y);
            if(g != astMuzzle) rt.localEulerAngles = new Vector3(0f, 0f, tilt);
        }
    }

    static float z0Fire() { var z = AsteroidZone.Instance; return z != null ? z.FireMul : 1f; }
    void AstFire(Ast tg, float off)
    {
        float gx = astShipX + off;
        float sp = Mathf.Max(50f, Tuning.Get("ast_bullet_speed", 380f) * (1f + Tuning.Get("ast_bullet_speed_up", 0.5f) * (z0Fire() - 1f)));   // 총알도 처음엔 느리고 '공격 속도'로 빨라져요
        // 목표가 '총알이 닿을 때 있을 자리'로 곧게 쏴요 (앞을 내다보기 두 번) — 2026-12-01 사용자 "우주선이 움직이면서 총알이 막 휘어서 가" → 꺾임(ast_bullet_turn)은 작게, 겨누기를 정확하게
        float px = tg.x, py = tg.y;
        for(int it = 0; it < 2; it++) { float d = Mathf.Sqrt((px - gx) * (px - gx) + (py - AstNoseY) * (py - AstNoseY)); float tt = d / sp; px = tg.x + tg.vx * tt; py = tg.y + tg.vy * tt; }
        float dx = px - gx, dy = py - AstNoseY;
        float len = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dy * dy));
        var img = AstImg(astPlay, "ast_bullet", gx, AstNoseY);
        img.rectTransform.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg);
        astShots.Add(new AstShot { rt = img.rectTransform, x = gx, y = AstNoseY, vx = dx / len * sp, vy = dy / len * sp, target = tg, dmg = astShotDmg });
        astMuzzleT = 1f;   // 포구 불빛
    }

    void AstBreak(Ast a, bool byTap)
    {
        var z = AsteroidZone.Instance;
        asts.Remove(a);
        float x = a.x, y = a.y;
        if(a.rt != null) Destroy(a.rt.gameObject);
        // 섬광 + 조각
        var boom = AstImg(astPlay, "ast_boom", x, y);
        astFx.Add(new AstFx { rt = boom.rectTransform, g = boom, x = x, y = y, dur = a.rare ? 0.45f : 0.28f, s0 = 0.4f, s1 = a.rare ? 2.2f : 1.3f });
        int nf = a.rare ? 6 : 3;
        for(int k = 0; k < nf; k++) {
            float ang = UnityEngine.Random.value * Mathf.PI * 2f, spd = UnityEngine.Random.Range(40f, 95f);
            var f = AstImg(astPlay, "ast_frag" + (k % 3), x, y);
            astFx.Add(new AstFx { rt = f.rectTransform, g = f, x = x, y = y, vx = Mathf.Cos(ang) * spd, vy = Mathf.Sin(ang) * spd, dur = 0.5f, s0 = 1f, s1 = 1f });
        }
        if(z == null) return;
        if(a.rare) {
            if(astBeam != null) astBeam.gameObject.SetActive(false);
            z.RareBroke();
            float rs = AsteroidZone.RSize(a.sizeN);
            float la = Mathf.Max(0f, Tuning.Get("ast_rsize_luck", 1.2f) * (rs - 1f));   // 클수록 배율이 높게
            float span = AsteroidZone.RSpan(a.sizeN);
            int code = z.RollOreOfGrade(a.grade, la, span, AsteroidZone.RMin(a.sizeN));   // 등급 소행성 = 그 등급 광석 (클수록 배율 폭이 x5 까지)
            bool kept = z.AddOre(code, out long sold);
            int c2 = -1; bool kept2 = false; long sold2 = 0;
            if(a.sizeN >= 3) { c2 = z.RollOreOfGrade(a.grade, la, span, AsteroidZone.RMin(a.sizeN)); kept2 = z.AddOre(c2, out sold2); }   // 거대 = 광석 2개 (창도 두 번, 줄로)
            // 그 등급 성운 광석 (2026-12-01 사용자 "강화는 각 등급에 맞는 광석") — 그 등급 장비를 강화할 때마다 1개
            bool special = UnityEngine.Random.value < Mathf.Clamp01(z.SpecialChance(a.grade) * (Tuning.Get("ast_rsize_spec", 1f) > 0f ? rs : 1f));   // × 크기   // 확률 (상점 '성운 광석 탐지'로 올려요)
            if(special) z.AddSpecial(a.grade, 1);
            astRevealSpG = a.grade;
            int pmin = Mathf.RoundToInt(Tuning.Get("ast_rare_parts_min", 1f)), pmax = Mathf.RoundToInt(Tuning.Get("ast_rare_parts_max", 2f));
            // 노랑 우주석 = 실제 결제 재화 (2026-12-01 사용자 "내 실제 수익이랑 관련 · 너무 확률이 높아") → 가끔만 (ast_rare_parts_chance) · 1 ~ 2개
            int parts = UnityEngine.Random.value < Mathf.Clamp01(Tuning.Get("ast_rare_parts_chance", 0.08f)) ? UnityEngine.Random.Range(pmin, Mathf.Max(pmin, pmax) + 1) : 0;
            z.GiveParts(parts);
            bool met = z.RollMeteorDrop(Tuning.Get("ast_meteor_grade_mul", 3f) * a.grade);   // 등급 소행성은 운석도 더 자주
            if(met) z.AddMeteor(1);
            astRevealMeteor = met;
            // 에픽 이하 광석은 창 없이 '광석 획득' 알림만 (2026-12-01 사용자 "에픽 이하 광석은 애니메이션 없애고 광석 획득으로 · 광석 이미지도") — 유니크 ↑ 는 좋은 광석 창
            int rg = AstRevealGrade();
            if(AsteroidZone.OreGradeOf(code) >= rg) AstReveal(code, kept, sold, parts, special);
            else {
                AstOreFly(code, kept, sold, x, y);
                float fy = y + 22f;
                if(special) { AstFloat("+1 " + AsteroidZone.SpecialName(astRevealSpG), AstGradeCol(astRevealSpG), x, fy, 10.5f, 1.2f); fy += 14f; }
                if(parts > 0) { AstFloat("+" + parts + " 노랑 우주석", Hex("#ffd23f"), x, fy, 10.5f, 1.2f); fy += 14f; }
                if(met) AstFloat("+1 운석", Hex("#ffb35a"), x, fy, 10.5f, 1.2f);
                astRevealMeteor = false;
            }
            if(c2 >= 0) { if(AsteroidZone.OreGradeOf(c2) >= rg) AstReveal(c2, kept2, sold2, 0, false); else AstOreFly(c2, kept2, sold2, x + 24f, y + 8f); }   // 거대: 두 번째 광석
            return;
        }
        // 일반 소행성: 우주석 (늘) · 강화석 (채광량) · 가끔 광석 · 가끔 노랑 우주석
        //  우주석 = 회색 보석 + '+N' 이 소행성 자리에서 떠올라요 (2026-12-01 사용자 "깰 때 우주석도 주고 얼마 주는지 표시")
        long ko = z.KillOre(a.idx >= 6);
        if(ko > 0) {
            var oi = PxIcon(astPlay, "GradeIcon_Gem_Off", x - 10f, y + 10f, 13f);
            astFx.Add(new AstFx { rt = oi.rectTransform, g = oi, x = x - 10f, y = y + 10f, vy = -22f, dur = 0.8f, s0 = 1f, s1 = 1f });
            AstFloat("+" + AstShort(ko), Hex("#dfe6ff"), x + 2f + MeasureN("+" + AstShort(ko), 10.5f) / 2f, y + 10f, 10.5f, 0.8f, -22f);
        }
        int n = z.RollStones(a.idx >= 6, out int sg);
        if(n > 0) { z.GiveStone(sg, n); AstStonePop(sg, n, x, y); }
        if(z.RollOreDrop()) {
            int code = z.RollOre(false);
            bool kept = z.AddOre(code, out long sold);
            if(AsteroidZone.OreGradeOf(code) >= AstRevealGrade()) AstReveal(code, kept, sold, 0, false);
            else AstOreFly(code, kept, sold, x, y);
        }
        if(z.RollMeteorDrop(a.idx >= 6 ? Tuning.Get("ast_big_mul", 1.6f) : 1f)) {   // 운석: 가방으로 날아가요 (가방에서 깨요)
            z.AddMeteor(1);
            var mi = AstImg(astPlay, "ast_meteor", x, y, 22f, 20f);   // 새 운석 그림 (39 × 36) → 예전 크기로 (2026-12-01)
            AstFly(mi, x, y, 218f, 724.31f, 0.8f);
            AstFloat("+1 운석", Hex("#ffb35a"), x, y - 16f, 11f, 1.1f);
        }
        int pn = z.RollPartsDrop() ? z.HardCount(1) : 0;   // × 소행성 강화 보상
        if(pn > 0) {   // 노랑 우주석: 그림과 +N 이 떠올라요
            z.GiveParts(pn);
            var ic = PxIcon(astPlay, "GradeIcon_Gem_On", x + 8f, y - 4f, 14f);
            astFx.Add(new AstFx { rt = ic.rectTransform, g = ic, x = x + 8f, y = y - 4f, vy = -26f, dur = 0.9f, s0 = 1f, s1 = 1f });
            AstFloat("+" + pn, Hex("#ffd23f"), x + 20f, y - 4f, 11f, 0.9f);
        }
    }

    // ---- 떠오르는 것들
    TextMeshProUGUI AstFloat(string text, Color col, float x, float y, float size = 12f, float dur = 0.8f, float vy = -26f, float fade = 0.6f, Transform parent = null)
    {
        var t = PxTextG(parent != null ? parent : astPlay, text, x, y, size, col, size >= 12f ? 1.6f : 1.2f);
        astFx.Add(new AstFx { rt = t.rectTransform, g = t, x = x, y = y, vy = vy, dur = dur, s0 = 1f, s1 = 1f, fade = fade });
        return t;
    }
    // 그림이 (tx, ty) 로 날아가요 (판 px)
    void AstFly(Graphic g, float x, float y, float tx, float ty, float dur = 0.7f)
    {
        astFx.Add(new AstFx { rt = g.rectTransform, g = g, x = x, y = y, vy = -24f, dur = dur, s0 = 1f, s1 = 0.8f, fly = true, tx = tx, ty = ty, fade = 0.85f });
    }
    void AstStonePop(int g, int n, float x, float y)
    {
        // 2026-12-01 사용자 "파란색 보라색 재료가 나와 — UI 가 이상해" → 게임의 진짜 강화석 그림 (장비 강화 · 뽑기 결과와 같은 StoneSprite), 없으면 예전 ast_stone
        var im = AstImg(astPlay, "ast_stone" + g, x - 6f, y, 16f, 22f);
        var real = StoneSprite(AsteroidZone.TypeOf(g));
        if(real != null) { im.sprite = real; im.color = Color.white; im.preserveAspect = true; im.rectTransform.sizeDelta = new Vector2(20f * K, 20f * K); }
        astFx.Add(new AstFx { rt = im.rectTransform, g = im, x = x - 6f, y = y, vy = -28f, dur = 0.9f, s0 = 1f, s1 = 1f });
        AstFloat("+" + n, AstGradeCol(g), x + 8f, y, 12f, 0.9f, -28f);
    }
    // 작은 광석: 이름이 떠오르고 그림은 가방으로 날아가요
    // 좋은 광석 창 기준 등급 (2026-12-01 사용자 "지금 깰 수 있는 소행성 중 제일 높은 등급을 기준으로"): 이 등급 이상이면 큰 창, 아래는 '광석 획득' 알림
    //  = 채굴선이 깰 수 있는 가장 높은 등급 소행성 (최소 레어) · ast_reveal_grade 를 1 ~ 5 로 넣으면 그 등급으로 고정 (0 = 자동)
    int AstRevealGrade()
    {
        int fix = Mathf.RoundToInt(Tuning.Get("ast_reveal_grade", 0f));
        if(fix > 0) return fix;
        var z = AsteroidZone.Instance;
        // 2026-12-01 사용자 "전설 · 고대도 유니크 이상은 뜨게" → 기준은 유니크(ast_reveal_cap 3)보다 높아지지 않아요
        return Mathf.Clamp(z != null ? z.MaxBreakableGrade() : 1, 1, Mathf.Clamp(Mathf.RoundToInt(Tuning.Get("ast_reveal_cap", 3f)), 1, 5));
    }
    // 광석 획득 (2026-12-01 사용자 "가방으로 날아가는 애니메이션 없애고 '광석 획득'으로 · 광석 이미지도 넣어 줘"):
    //  그 자리에서 광석 그림(최대 26) + 오른쪽에 '이름 획득' (등급색) · '배율' 이 같이 천천히 떠올라 사라져요 · 가방이 가득이면 '팔았어요 +N'
    void AstOreFly(int code, bool kept, long sold, float x, float y)
    {
        int id = AsteroidZone.OreId(code), g = AsteroidZone.OreGrade[id];
        float m = AsteroidZone.OreMul(code);
        string t = kept ? AsteroidZone.OreName[id] + " 획득" : $"가방이 가득 차 팔았어요 +{sold:N0}";
        float tw = MeasureN(t, 11f), ix = x - (26f + 4f + tw) / 2f + 13f;
        var im = AstOre(astPlay, id, ix, y, 1f, 26f, 26f);
        astFx.Add(new AstFx { rt = im.rectTransform, g = im, x = ix, y = y, vy = -18f, dur = 1.4f, s0 = 1f, s1 = 1f, fade = 0.7f });
        AstFloat(t, AstGradeCol(g), ix + 13f + 4f + tw / 2f, y - 4f, 11f, 1.4f, -18f, 0.7f);
        if(kept) AstFloat("x" + m.ToString("0.00"), AstMulCol(m), ix + 13f + 4f + MeasureN("x" + m.ToString("0.00"), 9.5f) / 2f, y + 9f, 9.5f, 1.4f, -18f, 0.7f);
    }
    // 자리를 비운 동안 쌓인 것 받기 (진열대 우주석 + 느린 채광 강화석) → 가운데 글
    void AstAway()
    {
        var z = AsteroidZone.Instance;
        if(z == null || astPlay == null || (z.PendingOre <= 0 && z.PendingStones() <= 0)) return;
        var st = new long[AsteroidZone.G];
        long ore = z.Collect(st), stones = 0;
        foreach(var v in st) stones += v;
        if(ore <= 0 && stones <= 0) return;
        string line = (ore > 0 ? $"우주석 +{ore:N0}" : "") + (ore > 0 && stones > 0 ? " · " : "") + (stones > 0 ? $"강화석 +{stones:N0}" : "");
        AstFloat("자리를 비운 동안", Hex("#cfd8ff"), 180f, 250f, 12f, 3f, -6f, 0.75f);
        AstFloat(line, Hex("#ffd23f"), 180f, 272f, 15f, 3f, -6f, 0.75f);
    }

    void AstFxUpdate(float dt)
    {
        for(int i = astFx.Count - 1; i >= 0; i--) {
            var f = astFx[i];
            f.t += dt;
            float k = Mathf.Clamp01(f.t / Mathf.Max(0.01f, f.dur));
            if(f.s0 < 0f) {   // 빛줄기 잠깐 (끄기만)
                if(k >= 1f) { if(f.rt != null) { bool keep = false; foreach(var a in asts) if(a.locked) { keep = true; break; } if(!keep) f.rt.gameObject.SetActive(false); } astFx.RemoveAt(i); }
                continue;
            }
            if(f.rt == null) { astFx.RemoveAt(i); continue; }
            if(f.fly) {
                float e = k * k;
                f.rt.anchoredPosition = new Vector2(Mathf.Lerp(f.x, f.tx, e) * K, -Mathf.Lerp(f.y + f.vy * k, f.ty, e) * K);
            } else {
                f.x += f.vx * dt; f.y += f.vy * dt;
                f.rt.anchoredPosition = new Vector2(f.x * K, -f.y * K);
            }
            float s = Mathf.Lerp(f.s0, f.s1, k);
            f.rt.localScale = new Vector3(s, s, 1f);
            if(f.g != null) { var c = f.g.color; c.a = k < f.fade ? 1f : 1f - (k - f.fade) / Mathf.Max(0.01f, 1f - f.fade); f.g.color = c; }
            if(k >= 1f) { Destroy(f.rt.gameObject); astFx.RemoveAt(i); }
        }
    }

    // ---- 좋은 광석 (도파민 순간): 에픽 이상 · 희귀 소행성
    // 좋은 광석 창 줄 (2026-12-01 사용자 "두 개 캐면 화면 하나 뜨고, 그거 받으면 또 하나 더 뜨게"): 창이 떠 있으면 기다렸다가 닫으면 다음 창
    class AstRevealReq { public int code, parts, spG; public bool kept, special, meteor; public long sold; }
    readonly List<AstRevealReq> astRevealQ = new List<AstRevealReq>();
    void AstReveal(int code, bool kept, long sold, int parts, bool special)
    {
        // 아래 바 창을 보는 중이면 창을 띄우지 않고 가방으로만 (보던 창이 가려지지 않게)
        if(astSheet != null) { astRevealMeteor = false; AstStripBuild(); return; }
        if(astPop != null) {   // 앞 창이 아직 떠 있어요 → 줄에 (광석은 이미 가방에 들어가 있어요)
            astRevealQ.Add(new AstRevealReq { code = code, kept = kept, sold = sold, parts = parts, special = special, spG = astRevealSpG, meteor = astRevealMeteor });
            astRevealMeteor = false;
            return;
        }
        var z = AsteroidZone.Instance;
        AstKill(ref astPop);
        astPop = Stretch("Reveal", astRoot);
        var dim = Stretch("Dim", astPop).gameObject.AddComponent<Image>(); dim.color = new Color(5f / 255f, 6f / 255f, 20f / 255f, 0.78f); dim.raycastTarget = true;
        var box = AstBox(astPop);
        int id = AsteroidZone.OreId(code), g = AsteroidZone.OreGrade[id];
        float m = AsteroidZone.OreMul(code), baseR = AsteroidZone.OreBase(id);
        Color gc = AstGradeCol(g);
        PxTextG(box, "좋은 광석을 찾았어요!", 180f, 149f, 17f, Color.white, 2f);
        if(parts > 0 || special || astRevealMeteor) PxTextG(box, "소행성 보상 · 노랑 우주석 +" + parts + (special ? " · " + AsteroidZone.SpecialName(astRevealSpG) + " +1" : "") + (astRevealMeteor ? " · 운석 +1" : ""), 180f, 172f, 11f, Hex("#cfd8ff"), 1.2f);
        astRevealMeteor = false;
        // 뒤 빛줄기 16개 (돌지 않아요) + 둥근 빛 — 등급 색
        var raySp = MapSprite("ast_ray");
        for(int i = 0; i < 16; i++) {
            var ray = PxAt("Ray", box, 180f, 330f, 5f, 170f);
            ray.pivot = new Vector2(0.5f, 1f); ray.anchoredPosition = new Vector2(180f * K, -330f * K);
            ray.localEulerAngles = new Vector3(0f, 0f, -i * 22.5f);
            var ri = ray.gameObject.AddComponent<Image>(); ri.sprite = raySp; ri.color = gc; ri.raycastTarget = false;
        }
        Plate(box, "ast_halo", 60f, 210f, 240f, 240f, 0f).color = gc;
        var ore = AstOre(box, id, 180f, 330f, 4f, 112f, 120f);
        StartCoroutine(AstPopIn(ore.rectTransform));
        // 등급 띠 (✦ 는 그림 — 미원 글꼴에 없어요)
        string gn = AsteroidZone.GradeName[g];
        float nw = MeasureN(gn, 15f), pw = 34f + 12.25f * 2f + 3.89f * 2f + nw, px = 180f - pw / 2f;
        Plate(box, "ast_pill_fill", px, 426f, pw, 25.25f, 0f).color = gc;
        Plate(box, "ast_pill_ring", px, 426f, pw, 25.25f, 0f);
        float c0 = px + 17f;
        AstSpark(box, c0 + 6.125f, 438.63f);
        PxTextG(box, gn, c0 + 12.25f + 3.89f + nw / 2f, 438.63f, 15f, Color.white, 1.8f);
        AstSpark(box, c0 + 12.25f + 3.89f + nw + 3.89f + 6.125f, 438.63f);
        PxTextG(box, AsteroidZone.OreName[id], 180f, 471f, 23f, Color.white, 2.2f);
        string ml = "x" + m.ToString("0.00") + (m >= 3f ? " — 엄청난 배율!!" : m >= 1.85f ? " — 대박 배율!" : m >= 1.6f ? " — 좋은 배율" : "");
        PxTextG(box, ml, 180f, 499.5f, 16f, AstMulCol(m), 1.8f);
        // 배율 범위 글은 뺐어요 (2026-12-01 사용자 "배율 범위 문구는 없애 줘" — 이제 x1 ~ x5 라 틀리기도 했어요)
        Plate(box, "ast_rpanel", 46f, 536f, 268f, 42f, 4f);
        string made = "진열하면 우주석 +" + AstRate(baseR * m) + "/초";   // (기본 × 배율) 계산 글은 뺐어요 (2026-12-01 사용자 "4 × 1.07 도 없애 줘")
        float mw = MeasureN(made, 11.5f), mx = 180f - (18f + 5f + mw) / 2f;
        PxIcon(box, "GradeIcon_Gem_Off", mx + 9f, 557f, 18f);
        PxTextG(box, made, mx + 23f, 557f, 11.5f, Hex("#7dff9a"), 1.2f, TextAlignmentOptions.Left);
        // 버튼: 왼쪽 진열대에 올리기 (보라) · 오른쪽 계속 채광 (금색)
        // 버튼 하나 [확인] (2026-12-01 사용자 "그냥 확인으로 · 넣는 건 직접 할게 · 버튼 둘 다 없애고 확인만") — 광석은 이미 가방에 있어요 · 진열은 진열대 창에서
        //  광고 카드와 같은 금색 판 ad_btn_gold 258 × 44 (가운데 180) · 가방이 가득 차 팔렸으면 아래 작은 글
        Plate(box, "ad_btn_gold", 51f, 598f, 258f, 44f, 4f);
        PxTextG(box, "확인", 180f, 620f, 15f, Color.white, 2f);
        MdHit(box, 51f, 598f, 258f, 44f, AstRevealClose);
        if(!kept) PxTextG(box, "가방이 가득 차서 팔았어요 +" + AstShort(sold), 180f, 658f, 10.5f, Hex("#ff8a8a"), 1.2f);
        if(SoundManager.Instance != null) SoundManager.Instance.Invoke("playBuffSFX", 0.05f);
    }
    void AstSpark(Transform p, float cx, float cy)
    {
        var im = PxAt("Spark", p, cx, cy, 17f, 21f).gameObject.AddComponent<Image>();   // 13 × 17 + 여백 2
        im.sprite = MapSprite("ast_spark"); im.raycastTarget = false;
        if(im.sprite == null) im.color = Color.clear;
    }
    System.Collections.IEnumerator AstPopIn(RectTransform rt)
    {
        float t = 0f;
        while(rt != null && t < 0.35f) {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.35f), s = k < 0.7f ? Mathf.Lerp(0.2f, 1.15f, k / 0.7f) : Mathf.Lerp(1.15f, 1f, (k - 0.7f) / 0.3f);
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        if(rt != null) rt.localScale = Vector3.one;
    }
    void AstRevealClose()
    {
        AstKill(ref astPop);
        if(astRevealQ.Count > 0 && astSheet == null) {   // 다음 좋은 광석
            var r = astRevealQ[0]; astRevealQ.RemoveAt(0);
            astRevealSpG = r.spG; astRevealMeteor = r.meteor;
            AstReveal(r.code, r.kept, r.sold, r.parts, r.special);
        }
    }

    // ---- 상점 · 가방 창 (아래에서 올라와요)
    void AstOpenShop() => AstOpenSheet("shop");
    void AstOpenShip() => AstOpenSheet("ship");
    void AstOpenBag() => AstOpenSheet("bag");
    void AstOpenDisplay() => AstOpenSheet("display");
    void AstOpenSheet(string kind)
    {
        if(astPop != null) return;
        AstKill(ref astSheet); astCard = null;
        astSheetKind = kind; astShopKey = null; astBagPos = 1f; astShopPos = 1f;
        astSheet = Stretch("Sheet", astRoot);
        var dim = Stretch("Dim", astSheet).gameObject.AddComponent<Image>(); dim.color = new Color(0f, 0f, 0f, 0.45f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(AstCloseSheet);
        var box = AstBox(astSheet);
        astSheetBody = PxBox("Body", box, 0f, 0f, 360f, 780f);
        AstSheetBuild();
        StartCoroutine(SlideIn(astSheetBody));
    }
    void AstSheetBuild()
    {
        if(astSheetBody == null) return;
        if(astSheetKind == "shop" || astSheetKind == "ship") AstShopBuild(astSheetBody);
        else if(astSheetKind == "bag") AstBag2Build(astSheetBody);
        else AstBagBuild(astSheetBody);   // 진열대 (띠를 누르면)
    }
    void AstCloseSheet() { astSellMode = false; astSellSel.Clear(); AstKill(ref astSheet); astCard = null; astSheetBody = null; astSheetKind = null; AstStripBuild(); }
    // 판 아래 (안전 영역 · 긴 폰) 를 판 끝 색으로 채워요
    void AstFiller(Transform s)
    {
        var f = PxBox("Fill", s, 0f, 779f, 360f, 220f).gameObject.AddComponent<Image>();
        f.color = Hex("#1a1f44"); f.raycastTarget = true;
    }

    // ---- 채굴선 업그레이드 A · 소행성 상점 A (2026-12-01 사용자 "채굴선 A · 상점 A", previews/new/ship_shop_abc.png · tools/ui_preview/ship_shop_preview.js)
    //  판 = ast_sheet_tall (위 170 ~ 780). 제목 줄 가운데 196 · 가진 우주석 (✕ 왼쪽 308) · ✕ (318, 181)
    //  채굴선: 능력 카드 (12, 216, 336 × 118: 채굴선 92 · 능력 4칸 104 × 44) · '깰 수 있는 소행성' 5칸 (12, 364, 64 × 84) · 다음 목표 (12, 456, 336 × 30) · 강화 줄 4개 (12, 496 + 66i, 336 × 62)
    //  상점: 묶음 머리 (채굴 #3ab8ff · 광석 #c48cff · 진열대 · 가방 #7dff9a) + 줄 (336 × 58, 왼쪽 색 띠 4 · 단계 눈금 10칸) · 스크롤
    static readonly Dictionary<int, string> AstUpIcon = new Dictionary<int, string> {
        { 0, "ItemIcon_Gear_Sword" }, { 1, "stone_core1" }, { 2, "ItemIcon_Star_Purple" }, { 3, "@ast_g3" }, { 4, "ItemIcon_Chest_Gold" }, { 5, "ItemIcon_Calendar" },
        { 6, "@ast_bullet" }, { 7, "ItemIcon_Gear_Sword" }, { 8, "@ast_ore9" }, { 9, "GradeIcon_Gem_Off" }, { 10, "PictoIcon_Clock_1" }, { 11, "ItemIcon_Chest_Gold" },
        { 12, "@ast_meteor" }, { 13, "@ast_stone3" }, { 14, "GradeIcon_Gem_On" }, { 15, "@ast_rock5" }, { 16, "@ast_special3" } };
    static readonly Dictionary<int, string> AstUpCol = new Dictionary<int, string> { { 6, "#3ab8ff" }, { 7, "#ff8a8a" }, { 0, "#7dff9a" }, { 8, "#c48cff" } };
    const float AstSheetTop = 170f;
    float astHaveY = 196f;
    ScrollRect astShopSr; float astShopPos = 1f;
    string AstShopKey(AsteroidZone z)
    {
        long ore = GameManager.instance != null ? GameManager.GetOre() : 0;
        var sb = new System.Text.StringBuilder();
        for(int k = 0; k < AsteroidZone.UpName.Length; k++) { long c = z.UpCostN(k, k == 17 ? 1 : astBuyN); sb.Append(z.UpLevel(k)).Append(c < 0 ? 'm' : ore >= c ? 'y' : 'n'); }
        sb.Append('h').Append(z.HardLv).Append('x').Append(astBuyN);
        return sb.ToString();
    }
    // 채굴선 초당 피해 · 화면을 지나가는 동안 줄 수 있는 피해 (등급 소행성 체력과 비교)
    float AstDps(AsteroidZone z) => z.BulletCount * 10f * z.DamageMul * z.FireMul / Mathf.Max(0.05f, Tuning.Get("ast_fire", 0.9f));
    float AstPassTime() => Tuning.Get("ast_lane_px", 520f) / Mathf.Max(1f, Tuning.Get("ast_rare_speed", 42f)) * 0.85f;
    static float AstRockHp(int g) { float[] d = { 0f, 300f, 1200f, 4000f, 12000f, 20000f }; return Tuning.Get("ast_rhp_g" + g, d[Mathf.Clamp(g, 1, 5)]); }

    void AstShopBuild(RectTransform s)
    {
        if(astShopSr != null) astShopPos = astShopSr.verticalNormalizedPosition;
        astShopSr = null;
        foreach(Transform ch in s) Destroy(ch.gameObject);
        var z = AsteroidZone.Instance; if(z == null) return;
        astShopKey = AstShopKey(z);
        bool ship = astSheetKind == "ship";
        float T0 = AstSheetTop;
        var bg = Plate(s, "ast_sheet_tall", 0f, T0, 360f, 610f, 0f); bg.raycastTarget = true;
        AstFiller(s);
        PxTextG(s, ship ? "채굴선 업그레이드" : "소행성 상점", 18f, T0 + 25.5f, 16f, Hex("#ffd23f"), 1.6f, TextAlignmentOptions.Left);
        astHaveY = T0 + 26f;
        // 가진 우주석 글은 뺐어요 (2026-12-01 사용자 "어차피 오른쪽 위에 표시돼 있어" — 화면 위쪽 바 우주석 칸)
        astSheetHave = null; astSheetHaveIc = null;
        Plate(s, "ex_close", 318f, T0 + 11f, 30f, 30f, 4f);
        MdHit(s, 314f, T0 + 7f, 38f, 38f, AstCloseSheet);
        if(ship) AstShipBody(s, z, T0); else AstShopBody(s, z, T0);
    }

    // 채굴선 A
    void AstShipBody(RectTransform s, AsteroidZone z, float T0)
    {
        float dps = AstDps(z), can = dps * AstPassTime();
        // 능력 카드
        float cy = T0 + 46f;
        Plate(s, "ast_card", 12f, cy, 336f, 118f, 0f);
        var glow = PxAt("Glow", s, 70f, cy + 64f, 104f, 104f).gameObject.AddComponent<Image>();
        glow.sprite = softCircle; glow.color = Hex("#3ab8ff", 0.25f); glow.raycastTarget = false;
        var im = PxAt("Ship", s, 70f, cy + 58f, 92f, 92f).gameObject.AddComponent<Image>();
        im.sprite = AstSprite("ast_ship_ic") ?? (astShip != null ? astShip.sprite : null); im.preserveAspect = true; im.raycastTarget = false;
        if(im.sprite == null) im.color = Color.clear;
        string[,] st = { { "한 번에", z.BulletCount + "발", "#3ab8ff" }, { "채굴력", "+" + Mathf.RoundToInt((z.DamageMul - 1f) * 100f) + "%", "#ff8a8a" },
                         { "연사", (z.FireMul / Mathf.Max(0.05f, Tuning.Get("ast_fire", 0.9f))).ToString("0.0") + "발/초", "#7dff9a" }, { "초당 피해", AstShort((long)dps), "#ffd23f" } };
        for(int i = 0; i < 4; i++) {
            float x = 130f + (i % 2) * 110f, y = cy + 10f + (i / 2) * 50f;
            Plate(s, "ast_stat", x, y, 104f, 44f, 0f);
            PxTextG(s, st[i, 0], x + 9f, y + 13f, 9.5f, Hex("#9fb0d8"), 1f, TextAlignmentOptions.Left);
            PxTextG(s, st[i, 1], x + 9f, y + 30f, 14f, Hex(st[i, 2]), 1.5f, TextAlignmentOptions.Left);
        }
        // 깰 수 있는 소행성
        float ly = T0 + 174f;
        PxTextG(s, "깰 수 있는 소행성", 18f, ly + 7f, 12f, Hex("#ffd23f"), 1.3f, TextAlignmentOptions.Left);
        int next = 0;
        for(int g = 1; g <= 5; g++) {
            float x = 12f + (g - 1) * 68f, y = ly + 20f;
            bool ok = can >= AstRockHp(g);
            if(!ok && next == 0) next = g;
            AstFill(s, "ast_gcell", x, y, 64f, 84f, Hex(ok ? "#232a5a" : "#151a3c"));
            AstFill(s, "ast_gring", x, y, 64f, 84f, ok ? AstGradeCol(g) : Navy);
            var gi = AstImg(s, "ast_g" + g, x + 32f, y + 30f, 30f, 30f); gi.preserveAspect = true;
            if(!ok) gi.color = new Color(0.45f, 0.45f, 0.5f, 0.8f);
            PxTextG(s, AsteroidZone.GradeName[g], x + 32f, y + 56f, 10f, AstGradeCol(g), 1.1f);
            PxTextG(s, ok ? "깰 수 있어요" : "체력 " + AstShort((long)AstRockHp(g)), x + 32f, y + 71f, 8.5f, ok ? Hex("#7dff9a") : Hex("#9fb0d8"), 1f);
        }
        // 다음 목표
        float gy = T0 + 286f;
        Plate(s, "ast_goal", 12f, gy, 336f, 30f, 0f);
        if(next > 0) {
            float need = AstRockHp(next) / AstPassTime();
            PxTextG(s, "다음: " + AsteroidZone.GradeName[next], 22f, gy + 15f, 10.5f, AstGradeCol(next), 1.1f, TextAlignmentOptions.Left);
            Plate(s, "tb2_bar_bg", 96f, gy + 11f, 150f, 8f, 2f);
            var f = Plate(s, "tb2_bar_st", 98f, gy + 13f, 146f * Mathf.Clamp01(dps / need), 4f, 0f); f.color = AstGradeCol(next);
            PxTextG(s, "초당 피해 " + AstShort((long)dps) + " / " + AstShort((long)Mathf.Ceil(need)), 338f, gy + 15f, 9.5f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Right);
        } else PxTextG(s, "모든 등급 소행성을 깰 수 있어요!", 180f, gy + 15f, 11f, Hex("#7dff9a"), 1.2f);
        // 강화 줄 4개
        long ore = GameManager.instance != null ? GameManager.GetOre() : 0;
        AstBuySel(s, T0 + 324f);   // 한 번에 올리기 +1 · +5 · +10 (2026-12-01 사용자)
        for(int r = 0; r < AsteroidZone.ShipUps.Length; r++) {
            int k = AsteroidZone.ShipUps[r];
            AstUpRow(s, z, k, 12f, T0 + 362f + r * 61f, 58f, AstUpCol.TryGetValue(k, out var c) ? c : "#3ab8ff", ore, true);
        }
    }

    // 상점 A: 묶음 + 단계 눈금 (스크롤)
    void AstShopBody(RectTransform s, AsteroidZone z, float T0)
    {
        string[] gcol = { "#3ab8ff", "#c48cff", "#7dff9a" };
        float viewTop = T0 + 58f, viewH = 772f - viewTop;   // 흐림(약 10)이 제목 줄(~T0+41)과 안 겹치게
        float rowsH = AstHardCardH + AstBuySelH; foreach(var gr in AsteroidZone.ShopGroups) rowsH += 22f + gr.ids.Length * 64f + 6f;
        float fade = Mathf.Max(0f, Tuning.Get("scroll_fade", 30f)), fp = fade / K;
        var vp = PxBox("View", s, 0f, viewTop - fp, 360f, viewH + fp * 2f);
        vp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        var rm = vp.gameObject.AddComponent<RectMask2D>(); rm.softness = new Vector2Int(0, Mathf.Max(1, Mathf.RoundToInt(fade)));
        var content = PxBox("Rows", vp, 0f, 0f, 360f, rowsH + fp * 2f);
        var sr = vp.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40f;
        sr.viewport = vp; sr.content = content;
        astShopSr = sr;
        long ore = GameManager.instance != null ? GameManager.GetOre() : 0;
        float y = fp;
        AstBuySel(content, y); y += AstBuySelH;
        AstHardCard(content, z, y, ore); y += AstHardCardH;
        for(int gi = 0; gi < AsteroidZone.ShopGroups.Length; gi++) {
            var gr = AsteroidZone.ShopGroups[gi];
            var dia = PxAt("Dot", content, 18f, y + 10f, 7f, 7f); dia.localEulerAngles = new Vector3(0f, 0f, 45f);
            var di = dia.gameObject.AddComponent<Image>(); di.color = Hex(gcol[gi]); di.raycastTarget = false;
            PxTextG(content, gr.name, 28f, y + 10f, 12f, Hex(gcol[gi]), 1.3f, TextAlignmentOptions.Left);
            y += 22f;
            foreach(int k in gr.ids) { AstUpRow(content, z, k, 12f, y, 58f, gcol[gi], ore, false); y += 64f; }
            y += 6f;
        }
        Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = Mathf.Clamp01(astShopPos);
    }

    // 소행성 강화 B 카드 (2026-12-01 사용자 "B", previews/new/ast_hard_final.png · tools/ui_preview/ast_hard_preview.js) — 카드 위 끝 y 기준 px
    //  카드 (12, y, 336 × 132) ast_hcard · 빛 ast_hglow (18, y+4, 92) · 바위 ast_g4 72 (가운데 64, y+48) · 'Lv.N' 15 #ff9a2e (53, y+108.6)
    //  '소행성 강화' 14 흰 (120, y+17) · 두 칸 ast_hstat 100 × 44 (120 · 226, y+36): 이름 9.5 #9fb0d8 (+8, +14) · 값 13 (+8, +28) + ' → 다음' 9.5 #cfd8ff
    //  ◀ (120, y+94) · '쓰는 단계 N' 11.5 흰 · ▶ (사이 6) · 사기 ast_b_buy78 (262, y+90, 78 × 34) · 아래 설명 9.5 #9fb0d8 (180, y+145.5) · 다음 묶음은 y+162
    const float AstHardCardH = 162f;
    void AstHardCard(Transform p, AsteroidZone z, float y, long ore)
    {
        const int K17 = 17;
        int own = z.HardOwned, use = z.HardLv;
        Plate(p, "ast_hcard", 12f, y, 336f, 132f, 4f);
        Plate(p, "ast_hglow", 18f, y + 4f, 92f, 92f, 0f);
        var rk = AstImg(p, "ast_g4", 64f, y + 48f, 72f, 72f); rk.preserveAspect = true;
        PxTextG(p, "Lv." + own, 65f, y + 108.6f, 15f, Hex("#ff9a2e"), 1.6f);
        PxTextG(p, "소행성 강화", 120f, y + 17f, 14f, Color.white, 1.5f, TextAlignmentOptions.Left);
        // 권장 채굴력 (고른 단계, 2026-12-01 사용자 "각 레벨마다 권장 채굴력 · '권장 채굴력: n%' 로")
        //  권장 초당 피해(HardRecDps) ÷ 지금 총알 수 · 공격 속도로 낸 피해 → 필요한 채굴력 % (채굴선 창 '채굴력 +N%' 와 같은 숫자)
        //  지금 채굴력이 넘으면 초록, 모자라면 빨강 (총알 수 · 공격 속도를 올리면 권장 %가 내려가요)
        float basePer = z.BulletCount * 10f * z.FireMul / Mathf.Max(0.05f, Tuning.Get("ast_fire", 0.9f));
        int recPct = Mathf.Max(0, Mathf.CeilToInt((z.HardRecDps(use) / Mathf.Max(0.01f, basePer) - 1f) * 100f));
        int myPct = Mathf.RoundToInt((z.DamageMul - 1f) * 100f);
        PxTextG(p, "권장 채굴력: +" + recPct.ToString("N0") + "%", 340f, y + 18f, 10f, myPct >= recPct ? Hex("#7dff9a") : Hex("#ff8a8a"), 1.1f, TextAlignmentOptions.Right);
        string[] lab = { "소행성 체력", "보상" }; string[] col = { "#ff8a8a", "#7dff9a" };
        // 2026-12-01 사용자 "다음 단계 말고 현재 단계만" → 지금 고른 단계(◀ ▶)의 값만
        float[] now = { AsteroidZone.HardHpAt(use), AsteroidZone.HardRewAt(use) };
        for(int i = 0; i < 2; i++) {
            float sx = 120f + i * 106f, sy = y + 36f;
            Plate(p, "ast_hstat", sx, sy, 100f, 44f, 0f);
            PxTextG(p, lab[i], sx + 8f, sy + 14f, 9.5f, Hex("#9fb0d8"), 1f, TextAlignmentOptions.Left);
            string v = "×" + AsteroidZone.MulStr(now[i]);
            PxTextG(p, v, sx + 8f, sy + 28f, 13f, Hex(col[i]), 1.4f, TextAlignmentOptions.Left);
        }
        // 쓰는 단계 ◀ N ▶
        float ry = y + 94f;
        string ut = "단계 " + use;   // 2026-12-01 사용자 "쓰는 단계 말고 그냥 단계 1 단계 2"
        float uw = MeasureN(ut, 11.5f);
        AstHardStep(p, 120f, ry, true, use > 0, () => { z.SetHardLv(z.HardLv - 1); AstSheetBuild(); AstStripBuild(); });
        PxTextG(p, ut, 150f, ry + 12f, 11.5f, Color.white, 1.2f, TextAlignmentOptions.Left);
        AstHardStep(p, 150f + uw + 6f, ry, false, use < own, () => { z.SetHardLv(z.HardLv + 1); AstSheetBuild(); AstStripBuild(); });
        // 사기
        long cost = z.UpCost(K17);
        bool can = cost >= 0 && ore >= cost;
        float bx = 262f, by = y + 90f;
        Plate(p, can ? "ast_b_buy78" : "ast_b_buy78_off", bx, by, 78f, 34f, 4f);
        string ct = AstShort(cost);
        float tw = MeasureN(ct, 12f), x0 = bx + 39f - (15f + 2f + tw) / 2f;
        PxIcon(p, "GradeIcon_Gem_Off", x0 + 7.5f, by + 17f, 15f);
        PxTextG(p, ct, x0 + 17f, by + 17f, 12f, can ? Color.white : Hex("#c8d0e6"), 1.5f, TextAlignmentOptions.Left);
        if(can) MdHit(p, bx, by, 78f, 34f, () => { AstBuy(K17); AstStripBuild(); });
        PxTextG(p, "강할수록 보상이 좋아요 · 안 깨지면 ◀ 로 낮춰요", 180f, y + 145.5f, 9.5f, Hex("#9fb0d8"), 0f);
    }

    // 글 폭 + 숫자 글자 사이 (NumLetterSpace 가 숫자 있는 글에 characterSpacing 을 넣어서 그만큼 넓어져요)
    float MeasureN(string text, float size)
    {
        float w = MeasureG(text, size);
        float ls = Tuning.Get("ui_num_letter_space", 4f);
        if(ls <= 0f || string.IsNullOrEmpty(text) || text.StartsWith("ID") || text.Length > 24) return w;
        foreach(char ch in text) if(ch >= '0' && ch <= '9') return w + text.Length * size * ls / 100f;
        return w;
    }

    // 한 번에 올리기 (2026-12-01 사용자 "얘도 +1 +5 +10") — 무기 강화 창의 ×1 · ×10 · ×100 (PageSlideUI, buyamt A) 과 같은 모양
    //  왼쪽 '한 번에 올리기' 12 #cfd8ff 외곽선 1.2 (18, y+16) · 오른쪽 판 bq_group 168 × 32 (180, y) 안 칸 52 × 26 (안쪽 3 · 사이 3)
    //  고른 칸 = bq_on 금색 + 흰 글 13 외곽선 1.4 · 안 고른 칸 = 글만 #cfd8ff 13
    int astBuyN = 1;
    const float AstBuySelH = 40f;
    void AstBuySel(Transform p, float y)
    {
        PxTextG(p, "한 번에 올리기", 18f, y + 16f, 12f, Hex("#cfd8ff"), 1.2f, TextAlignmentOptions.Left);
        Plate(p, "bq_group", 180f, y, 168f, 32f, 0f);
        int[] ns = { 1, 5, 10 };
        for(int i = 0; i < 3; i++) {
            int n = ns[i]; float cx = 180f + 3f + i * 55f;
            bool on = astBuyN == n;
            if(on) Plate(p, "bq_on", cx, y + 3f, 52f, 26f, 0f);
            PxTextG(p, "+" + n, cx + 26f, y + 16f, 13f, on ? Color.white : Hex("#cfd8ff"), on ? 1.4f : 0f);
            MdHit(p, cx, y, 52f, 32f, () => { if(astBuyN == n) return; astBuyN = n; AstSheetBuild(); });
        }
    }

    // 강화 한 줄 (채굴선 62 · 상점 58): 그림 칸 · 이름 + Lv · 효과 · 단계 눈금 10칸 (10단계마다 한 바퀴) · 사기
    void AstUpRow(Transform p, AsteroidZone z, int k, float x, float y, float h, string col, long ore, bool ship)
    {
        Color c = Hex(col);
        Plate(p, h >= 62f ? "ast_row62" : "ast_row58", x, y, 336f, h, 0f);
        if(!ship) {
            AstFill(p, "ast_tint58", x, y, 336f, h, new Color(c.r, c.g, c.b, 1f));
            AstFill(p, "ast_stripe", x + 1.5f, y + 8f, 4f, h - 16f, c);   // 줄 테두리 안쪽 · 오른쪽 끝 둥근 띠
        }
        float ic = y + h / 2f;
        // 업그레이드 아이콘 (2026-12-01 사용자 "아이콘 일관성 · 박스 없이", previews/new/upicon18.png · tools/ui_preview/upicon_hq.js → render_sprites upi_{번호})
        //  박스(ast_ibox) 없이 아이콘만 40 × 40 (가운데 x+31) · 그림이 없으면 예전 칸 + 아이콘
        var upi = MapSprite("upi_" + k);
        if(upi != null && Tuning.Get("ast_upicon_new", 1f) > 0f) {
            // 2026-12-01 사용자 "1번 (어두운 칸)": 남색 칸 42 + 묶음 색 빛 아주 옅게 · 아이콘 44 (칸 밖으로 살짝) — ast_upicon_box 0 이면 칸 없이 40
            bool box = Tuning.Get("ast_upicon_box", 1f) > 0f;
            if(box) {
                Plate(p, "ast_ibox", x + 10f, ic - 21f, 42f, 42f, 0f);
                AstFill(p, "ast_ibox42", x + 10f, ic - 21f, 42f, 42f, new Color(c.r, c.g, c.b, Tuning.Get("ast_upicon_glow", 0.35f)));
            }
            float isz = box ? Tuning.Get("ast_upicon_size", 36f) : 40f;
            var ui = PxAt("UpIcon", p, x + 31f, ic, isz, isz).gameObject.AddComponent<Image>();
            ui.sprite = upi; ui.preserveAspect = true; ui.raycastTarget = false;
        } else {
            Plate(p, "ast_ibox", x + 10f, ic - 21f, 42f, 42f, 0f);
            AstFill(p, "ast_ibox42", x + 10f, ic - 21f, 42f, 42f, new Color(c.r, c.g, c.b, 0.7f));
            string icon = AstUpIcon.TryGetValue(k, out var nm) ? nm : "ItemIcon_Star_Purple";
            if(icon.StartsWith("@")) { var im = AstImg(p, icon.Substring(1), x + 31f, ic, 28f, 28f); im.preserveAspect = true; }
            else PxIcon(p, icon, x + 31f, ic, 30f);
        }
        int lv = z.UpLevel(k), mx = AsteroidZone.UpMax[k];
        string nmTx = AsteroidZone.UpName[k];
        float nw = MeasureN(nmTx, 13f);
        PxTextG(p, nmTx, x + 60f, y + h * 0.34f, 13f, Color.white, 1.4f, TextAlignmentOptions.Left);   // 눈금을 빼서 두 줄을 가운데로
        PxTextG(p, "Lv." + lv + (lv >= mx ? " MAX" : ""), x + 60f + nw + 5f, y + h * 0.34f + 1f, 11f, c, 1.2f, TextAlignmentOptions.Left);
        PxTextG(p, z.UpEffect(k, astBuyN), x + 60f, y + h * 0.67f, 10.5f, Hex("#7dff9a"), 1.1f, TextAlignmentOptions.Left);
        // 단계 눈금은 뺐어요 (2026-12-01 사용자 "다 채워도 의미가 없으니까" — 끝없는 강화)
        long cost = z.UpCostN(k, astBuyN);   // +1 · +5 · +10 (남은 단계까지)
        bool max = cost < 0, can = !max && ore >= cost;
        float bx = x + 336f - 8f - 72f, by = ic - 17f;
        Plate(p, can ? "ast_b_buy" : "ast_b_buy_off", bx, by, 72f, 34f, 4f);
        if(max) PxTextG(p, "MAX", bx + 36f, by + 17f, 12f, Color.white, 1.5f);
        else {
            string ct = AstShort(cost);
            float tw = MeasureN(ct, 12f), x0 = bx + 36f - (15f + 2f + tw) / 2f;
            PxIcon(p, "GradeIcon_Gem_Off", x0 + 7.5f, by + 17f, 15f);
            PxTextG(p, ct, x0 + 17f, by + 17f, 12f, can ? Color.white : Hex("#c8d0e6"), 1.5f, TextAlignmentOptions.Left);
        }
        if(can) MdHit(p, bx, by, 72f, 34f, () => AstBuy(k));
    }
    void AstHaveRefresh(bool force = false)
    {
        if(astSheetHave == null || GameManager.instance == null) return;
        string t = GameManager.GetOre().ToString("N0");
        if(astSheetHave.text == t && !force) return;
        astSheetHave.text = t;
        // 숫자 글자 사이 (게임의 다른 숫자와 같게, 2026-12-01 사용자 "숫자끼리 너무 가까워") — 넓어진 만큼 그림도 왼쪽으로
        float ls = Tuning.Get("ui_num_letter_space", 4f);
        astSheetHave.characterSpacing = ls;
        float w = MeasureN(t, 12f) + t.Length * 12f * ls / 100f;
        if(astSheetHaveIc != null) astSheetHaveIc.rectTransform.anchoredPosition = new Vector2((308f - w - 3f - 8f) * K, -astHaveY * K);
    }
    void AstBuy(int k)
    {
        var z = AsteroidZone.Instance;
        if(z == null || !z.UpgradeN(k, k == 17 ? 1 : astBuyN)) return;
        if(SoundManager.Instance != null) SoundManager.Instance.Invoke("playBuffSFX", 0.02f);
        if(k == 4) AstStripBuild();   // 진열대 칸
        AstSheetBuild();
    }

    // 진열대 창 A (2026-12-01 사용자 "A" — previews/used/display_abc.png 의 A): 요약 카드 + 유리 칸 4열 + 보관함 목록 ([올리기])
    //  판 ast_sheet_tall (위 170) · 제목 '광석 진열대' · ✕
    //  요약 (12, 218, 336 × 64): 우주석 그림 30 (41, 250) · '초당 우주석' 10 #9fb0d8 · '+N / 초' 20 #7dff9a · 오른쪽 '진열' · 'n / m칸' 15
    //  아래는 한 스크롤 (위 292 ~): 유리 칸 80 × 86 (x 12 + 85c, 사이 6) · 열린 칸 + 줄을 채울 만큼 잠긴 칸 · '보관함' 13 #ffd23f + '초당 높은 순'
    //   보관함 줄 336 × 54 (사이 6): 왼쪽 등급 띠 · 그림 칸 44 · 이름 12.5 + 등급 · 배율 11 + 초당 10 · [올리기] 66 × 32 (보라, 더 좋아지지 않으면 회색)
    void AstBagBuild(RectTransform s)
    {
        if(astBagSr != null) astBagPos = astBagSr.verticalNormalizedPosition;
        astBagSr = null;
        foreach(Transform ch in s) Destroy(ch.gameObject);
        var z = AsteroidZone.Instance; if(z == null) return;
        float T0 = AstSheetTop;
        var bg = Plate(s, "ast_sheet_tall", 0f, T0, 360f, 610f, 0f); bg.raycastTarget = true;
        AstFiller(s);
        PxTextG(s, "광석 진열대", 18f, T0 + 25.5f, 16f, Hex("#ffd23f"), 1.6f, TextAlignmentOptions.Left);
        Plate(s, "ex_close", 318f, T0 + 11f, 30f, 30f, 4f);
        MdHit(s, 314f, T0 + 7f, 38f, 38f, AstCloseSheet);
        // [최고 조합] (2026-12-01 사용자): 초당 높은 광석으로 진열대를 채워요 · 이미 최고면 회색
        bool best = z.IsBestArranged();
        Plate(s, best ? "ast_btn_gray" : "ast_btn_gold", 206f, T0 + 13f, 100f, 26f, 4f);
        PxTextG(s, best ? "최고 조합이에요" : "최고 조합", 256f, T0 + 26f, best ? 10.5f : 12f, best ? Hex("#c8d0e6") : Color.white, 1.4f);
        if(!best) MdHit(s, 206f, T0 + 11f, 100f, 30f, () => {
            if(!z.AutoArrange()) return;
            if(SoundManager.Instance != null) SoundManager.Instance.Invoke("playBuffSFX", 0.02f);
            AstSheetBuild(); AstStripBuild();
        });
        // 요약 카드
        int open = z.SlotCount;
        float sy = T0 + 48f;
        Plate(s, "ast_dsum", 12f, sy, 336f, 64f, 0f);
        PxIcon(s, "GradeIcon_Gem_Off", 41f, sy + 32f, 30f);
        PxTextG(s, "초당 우주석", 66f, sy + 22f, 10f, Hex("#9fb0d8"), 1f, TextAlignmentOptions.Left);
        PxTextG(s, "+" + AstRate(z.IncomeRate()) + " / 초", 66f, sy + 41f, 20f, Hex("#7dff9a"), 1.8f, TextAlignmentOptions.Left);
        PxTextG(s, "진열", 334f, sy + 22f, 10f, Hex("#9fb0d8"), 1f, TextAlignmentOptions.Right);
        PxTextG(s, z.Displayed() + " / " + open + "칸", 334f, sy + 41f, 15f, Color.white, 1.5f, TextAlignmentOptions.Right);
        // 스크롤 (칸 + 보관함)
        int cells = Mathf.Min(AsteroidZone.MaxSlots, Mathf.Max(4, ((open + (open < AsteroidZone.MaxSlots ? 1 : 0) + 3) / 4) * 4));
        var inv = z.Inventory;
        int caseRows = (cells + 3) / 4;
        float viewTop = sy + 64f + 16f, viewH = 772f - viewTop;
        float contentH = caseRows * 92f + 30f + Mathf.Max(1, inv.Count) * 60f + 10f;
        float fade = Mathf.Max(0f, Tuning.Get("scroll_fade", 30f)), fp = fade / K;
        var vp = PxBox("View", s, 0f, viewTop - fp, 360f, viewH + fp * 2f);
        vp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        var rm = vp.gameObject.AddComponent<RectMask2D>(); rm.softness = new Vector2Int(0, Mathf.Max(1, Mathf.RoundToInt(fade)));
        var content = PxBox("Rows", vp, 0f, 0f, 360f, contentH + fp * 2f);
        var sr = vp.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40f;
        sr.viewport = vp; sr.content = content;
        astBagSr = sr;
        float y0 = fp;
        for(int i = 0; i < cells; i++) {
            float x = 12f + (i % 4) * 85f, y = y0 + (i / 4) * 92f;
            int k = i, code = i < open ? z.Slot(i) : -1;
            if(i >= open) { Plate(content, "ast_dempty", x, y, 80f, 86f, 0f); var lk = PxIcon(content, "PictoIcon_Lock_1", x + 40f, y + 36f, 16f); lk.color = new Color(1f, 1f, 1f, 0.35f); PxTextG(content, "상점에서", x + 40f, y + 58f, 9f, Hex("#5a6683"), 0f); continue; }
            if(code < 0) { Plate(content, "ast_dempty", x, y, 80f, 86f, 0f); PxTextG(content, "+", x + 40f, y + 36f, 18f, Hex("#5a6683"), 0f); PxTextG(content, "빈 칸", x + 40f, y + 58f, 9f, Hex("#5a6683"), 0f); continue; }
            int id = AsteroidZone.OreId(code), g = AsteroidZone.OreGrade[id]; float m = AsteroidZone.OreMul(code);
            Color gc = AstGradeCol(g);
            Plate(content, "ast_dcase", x, y, 80f, 86f, 0f);
            AstFill(content, "ast_dglow", x, y, 80f, 86f, gc);
            AstFill(content, "ast_dring", x, y, 80f, 86f, new Color(gc.r, gc.g, gc.b, 0.53f));
            Plate(content, "ast_dgloss", x + 4f, y + 3f, 72f, 12f, 0f);
            AstOre(content, id, x + 40f, y + 25f, 1.4f, 34f, 34f);
            PxTextG(content, "x" + m.ToString("0.00"), x + 40f, y + 52.3f, 11f, AstMulCol(m), 1.2f);
            PxTextG(content, "+" + AstRate(AsteroidZone.OreRate(code)) + "/초", x + 40f, y + 69.5f, 9.5f, Hex("#7dff9a"), 1f);
            MdHit(content, x, y, 80f, 86f, () => AstCardOpen(z.Slot(k), k));
        }
        y0 += caseRows * 92f + 4f;
        PxTextG(content, "보관함 " + inv.Count + " / " + z.InvCap, 18f, y0 + 10f, 13f, Hex("#ffd23f"), 1.3f, TextAlignmentOptions.Left);
        PxTextG(content, "초당 높은 순", 342f, y0 + 11f, 10f, Hex("#9fb0d8"), 1f, TextAlignmentOptions.Right);
        y0 += 24f;
        if(inv.Count == 0) PxTextG(content, "아직 광석이 없어요 · 소행성을 깨면 가끔 나와요", 180f, y0 + 26f, 11f, Hex("#9fb0d8"), 0f);
        for(int i = 0; i < inv.Count; i++) AstDispInvRow(content, z, inv[i], y0 + i * 60f);
        Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = Mathf.Clamp01(astBagPos);
    }
    // 보관함 줄 (진열대 창): 누르면 광석 창 · [올리기] 는 바로 진열 (더 좋아지지 않으면 회색)
    void AstDispInvRow(Transform p, AsteroidZone z, int code, float y)
    {
        int id = AsteroidZone.OreId(code), g = AsteroidZone.OreGrade[id]; float m = AsteroidZone.OreMul(code);
        Color gc = AstGradeCol(g);
        Plate(p, "ast_row54", 12f, y, 336f, 54f, 0f);
        MdHit(p, 12f, y, 260f, 54f, () => AstCardOpen(code, -1));
        AstFill(p, "ast_stripe", 13.5f, y + 8f, 4f, 38f, gc);
        Plate(p, "ast_ibox44", 24f, y + 5f, 44f, 44f, 0f);
        AstFill(p, "ast_ibox42", 24f, y + 5f, 44f, 44f, new Color(gc.r, gc.g, gc.b, 0.6f));
        AstOre(p, id, 46f, y + 27f, 1.2f, 32f, 32f);
        string nm = AsteroidZone.OreName[id];
        PxTextG(p, nm, 76f, y + 15f, 12.5f, Color.white, 1.3f, TextAlignmentOptions.Left);
        PxTextG(p, AsteroidZone.GradeName[g], 76f + MeasureN(nm, 12.5f) + 5f, y + 16f, 10f, gc, 1f, TextAlignmentOptions.Left);
        string mt = "x" + m.ToString("0.00");
        PxTextG(p, mt, 76f, y + 37f, 11f, AstMulCol(m), 1.2f, TextAlignmentOptions.Left);
        PxTextG(p, "+" + AstRate(AsteroidZone.OreRate(code)) + "/초", 76f + MeasureN(mt, 11f) + 8f, y + 37f, 10f, Hex("#7dff9a"), 1f, TextAlignmentOptions.Left);
        bool can = z.CanImprove(code);
        Plate(p, can ? "ast_b_up" : "ast_b_up_off", 274f, y + 11f, 66f, 32f, 4f);
        PxTextG(p, "올리기", 307f, y + 27f, 12f, can ? Color.white : Hex("#c8d0e6"), 1.4f);
        if(can) MdHit(p, 274f, y + 11f, 66f, 32f, () => { int ix = z.InvIndexOf(code); if(ix >= 0) z.PlaceFromInv(ix); AstSheetBuild(); AstStripBuild(); });
    }
    // 광석 칸 106 × 102: 그림(36칸 가운데) · 이름 · 배율 · 초당 (미리보기 진열대 칸)
    void AstCell(Transform p, float x, float y, int code, UnityEngine.Events.UnityAction tap)
    {
        // 칸 = 진열 띠와 같은 유리 진열장 B (2026-12-01 사용자 "얘도 바꿔 줘"): 바탕 + 아래 등급색 빛 + 등급색 테두리(53%) + 위 광택
        if(code < 0) {
            Plate(p, "ast_vemptyL", x, y, 106f, 102f, 0f);
            PxTextG(p, "+ 빈 칸", x + 53f, y + 51f, 11f, Hex("#5a6683"), 0f);
            return;
        }
        int id = AsteroidZone.OreId(code), g = AsteroidZone.OreGrade[id];
        float m = AsteroidZone.OreMul(code);
        Color gc = AstGradeCol(g);
        Plate(p, "ast_vcaseL", x, y, 106f, 102f, 0f);
        AstFill(p, "ast_vglowL", x, y, 106f, 102f, gc);
        AstFill(p, "ast_vringL", x, y, 106f, 102f, new Color(gc.r, gc.g, gc.b, 0.53f));
        Plate(p, "ast_vglossL", x + 4f, y + 3f, 98f, 16f, 0f);
        AstOre(p, id, x + 53f, y + 31.97f, 1.4f, 40f, 36f);
        PxTextG(p, AsteroidZone.OreName[id], x + 53f, y + 56.72f, 10f, AstGradeCol(g), 1.1f);
        PxTextG(p, "x" + m.ToString("0.00"), x + 53f, y + 69.79f, 11f, AstMulCol(m), 1.3f);
        PxTextG(p, "+" + AstRate(AsteroidZone.OreRate(code)) + "/초", x + 53f, y + 82.58f, 9.5f, Hex("#7dff9a"), 1f);
        if(tap != null) MdHit(p, x, y, 106f, 102f, tap);
    }
    void AstCellLocked(Transform p, float x, float y)
    {
        Plate(p, "ast_vemptyL", x, y, 106f, 102f, 0f);
        var lk = PxIcon(p, "PictoIcon_Lock_1", x + 53f, y + 42f, 20f); lk.color = new Color(1f, 1f, 1f, 0.35f);
        PxTextG(p, "상점에서 열어요", x + 53f, y + 68f, 10f, Hex("#5a6683"), 0f);
    }

    // ---- 광석 창 (가방에서 누르면): 이름 · 등급 · 배율 · 진짜 우주 이야기 + 진열하기 / 내리기 · 팔기
    void AstCardOpen(int code, int slot)
    {
        var z = AsteroidZone.Instance;
        if(astSheet == null || z == null || code < 0) return;
        AstKill(ref astCard);
        astCard = Stretch("Card", astSheet);
        var dim = Stretch("Dim", astCard).gameObject.AddComponent<Image>(); dim.color = new Color(0f, 0f, 0f, 0.5f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => AstKill(ref astCard));
        var b = PxBox("Body", AstBox(astCard), 0f, 0f, 360f, 780f);
        const float Y = 300f;
        Plate(b, "ast_apanel", 30f, Y, 300f, 236f, 4f).raycastTarget = true;
        Plate(b, "ex_close", 292f, Y + 8f, 30f, 30f, 4f);
        MdHit(b, 288f, Y + 4f, 38f, 38f, () => AstKill(ref astCard));
        int id = AsteroidZone.OreId(code), g = AsteroidZone.OreGrade[id];
        float m = AsteroidZone.OreMul(code);
        AstOre(b, id, 180f, Y + 50f, 2.5f, 90f, 64f);
        PxTextG(b, AsteroidZone.OreName[id], 180f, Y + 102f, 17f, Color.white, 1.8f);
        PxTextG(b, $"<color={AsteroidZone.GradeHex[g]}>{AsteroidZone.GradeName[g]}</color> · <color=#{ColorUtility.ToHtmlStringRGB(AstMulCol(m))}>x{m:0.00}</color>", 180f, Y + 124f, 12f, Color.white, 1.3f);
        PxTextG(b, (slot >= 0 ? "진열 중 · 우주석 +" : "진열하면 우주석 +") + AstRate(AsteroidZone.OreRate(code)) + "/초", 180f, Y + 144f, 11.5f, Hex("#7dff9a"), 1.2f);
        string desc = AsteroidZone.OreDesc[id];
        float ds = 10.5f * Mathf.Min(1f, 272f / Mathf.Max(1f, MeasureN(desc, 10.5f)));
        PxTextG(b, desc, 180f, Y + 164f, ds, Hex("#cfd8ff"), 0f);
        float by = Y + 182f;
        // 왼쪽: 진열하기 (보라) · 진열 중이면 내리기 (파랑)
        if(slot >= 0) {
            Plate(b, "ast_b_act_blue", 46f, by, 128f, 44f, 4f);
            PxTextG(b, "내리기", 110f, by + 22f, 14f, Color.white, 1.8f);
            MdHit(b, 46f, by, 128f, 44f, () => { z.Unslot(slot); AstAfterChange(); });
        } else {
            bool can = z.CanImprove(code);
            Plate(b, can ? "ast_b_act" : "ast_b_act_gray", 46f, by, 128f, 44f, 4f);
            PxTextG(b, can ? "진열하기" : "진열된 광석이 더 좋아요", 110f, by + 22f, can ? 14f : 11f, can ? Color.white : Hex("#c8d0e6"), 1.8f);
            if(can) MdHit(b, 46f, by, 128f, 44f, () => { int ix = z.InvIndexOf(code); if(ix >= 0) z.PlaceFromInv(ix); AstAfterChange(); });
        }
        // 오른쪽: 팔기 (금색) — 유니크 이상은 한 번 더 눌러야 팔아요
        long price = AsteroidZone.SellPrice(code);
        Plate(b, "ast_b_act_gold", 186f, by, 128f, 44f, 4f);
        var sell = PxBox("Sell", b, 0f, 0f, 360f, 780f);
        string pl = "+" + AstShort(price);
        float w = MeasureN("팔기", 14f) + 6f + 15f + 2f + MeasureN(pl, 12f), x0 = 250f - w / 2f;
        PxTextG(sell, "팔기", x0, by + 22f, 14f, Color.white, 1.8f, TextAlignmentOptions.Left);
        float ix0 = x0 + MeasureN("팔기", 14f) + 6f;
        PxIcon(sell, "GradeIcon_Gem_Off", ix0 + 7.5f, by + 22f, 15f);
        PxTextG(sell, pl, ix0 + 17f, by + 22f, 12f, Color.white, 1.5f, TextAlignmentOptions.Left);
        var again = PxTextG(b, "한 번 더 누르면 팔아요", 250f, by + 22f, 11.5f, Color.white, 1.5f);
        again.gameObject.SetActive(false);
        bool armed = false;
        MdHit(b, 186f, by, 128f, 44f, () => {
            if(g >= 3 && !armed) { armed = true; sell.gameObject.SetActive(false); again.gameObject.SetActive(true); return; }
            if(slot >= 0) z.Unslot(slot);
            int ix = z.InvIndexOf(code);
            long got = ix >= 0 ? z.Sell(ix) : 0;
            AstAfterChange();
            if(got > 0) AstFloat($"우주석 +{got:N0}", Hex("#ffd23f"), 180f, 214f, 14f, 1.2f, -20f, 0.6f, astSheetBody);   // 가방 판 위 (판을 다시 그린 뒤)
        });
    }
    // 운석 깨기 (가방 [운석] 탭): 하나씩 · 모두 — 얻은 것은 아이콘 칸으로 (2026-12-01 사용자 "깨지는 UI 바꿔 줘 · 최근 얻은 거 문구 말고 아이콘으로")
    //  깰 때: 운석이 흔들리고 펑 + 조각이 튀고, 얻은 것 아이콘이 운석에서 튀어나와 아래 칸으로 날아가요. 최근 칸 6 × 2 (새 것이 앞)
    //  하나 깼는데 에픽 이상 광석이면 '좋은 광석' 창
    struct AstMetItem { public int kind; public long amount; public int code; }   // kind 0 우주석 · 1 광석 · 2 노랑 우주석
    readonly List<AstMetItem> astMetLog = new List<AstMetItem>();
    readonly List<AstMetItem> astMetNew = new List<AstMetItem>();   // 방금 깬 것 (날아가는 연출)
    void AstOpenMeteor() => AstOpenMeteors(1);
    void AstOpenMeteors(int count)
    {
        var z = AsteroidZone.Instance;
        if(z == null) return;
        long ore = 0, parts = 0; int got = 0, reveal = -1; bool revealKept = false; long revealSold = 0;
        if(astMetPend.Count > 0) { AstMetLogAdd(astMetPend); astMetPend.Clear(); }   // 앞 연출이 끝나기 전에 또 깼으면 앞 결과부터 기록
        astMetNew.Clear();
        var ores = new List<AstMetItem>();
        var spec = new SortedDictionary<int, int>();   // 성운 광석 등급 → 개수
        for(int i = 0; i < count; i++) {
            if(!z.OpenMeteor(out int kind, out long amount, out int code, out bool kept, out long sold)) break;
            got++;
            // 운석 자리엔 마지막 하나만 (2026-12-01 사용자 "10개 깨면 10개 다 표시하지 말고 마지막 하나만")
            astMetLast = kind == 1 && !kept ? new AstMetItem { kind = 0, amount = sold } : new AstMetItem { kind = kind, amount = kind == 1 ? 1 : amount, code = code };
            if(kind == 0) ore += amount;
            else if(kind == 2) parts += amount;
            else if(kind == 3) { spec[code] = (spec.TryGetValue(code, out int sc) ? sc : 0) + 1; }
            else if(kept) {
                ores.Add(new AstMetItem { kind = 1, code = code, amount = 1 });
                if(count == 1 && AsteroidZone.OreGradeOf(code) >= AstRevealGrade()) { reveal = code; revealKept = kept; revealSold = sold; }
            } else ore += sold;   // 가방이 가득 차 판 값은 우주석으로 합쳐 보여요
        }
        if(got <= 0) return;
        ores.Sort((a, b) => AsteroidZone.OreRate(b.code).CompareTo(AsteroidZone.OreRate(a.code)));   // 좋은 광석이 앞
        if(ore > 0) astMetNew.Add(new AstMetItem { kind = 0, amount = ore });
        if(parts > 0) astMetNew.Add(new AstMetItem { kind = 2, amount = parts });
        foreach(var kv in spec) astMetNew.Insert(0, new AstMetItem { kind = 3, code = kv.Key, amount = kv.Value });   // 성운 광석은 맨 앞
        // 광석은 제일 좋은 것 하나만 보여요 (2026-12-01 사용자) — 나머지는 가방에 들어가고 개수만 '광석 N개 더'
        if(ores.Count > 0) astMetNew.Add(ores[0]);
        astMetMoreOres = Mathf.Max(0, ores.Count - 1);
        // '최근 얻은 것' 에는 깨지는 연출이 끝난 뒤 넣어요 (AstMetAnim → AstMetLogAdd, 2026-12-01 사용자 "애니메이션이 다 끝나고 재료가 나오게")
        astMetPend.Clear(); astMetPend.AddRange(astMetNew);
        astMetPop = true;
        if(SoundManager.Instance != null) SoundManager.Instance.Invoke("playBuffSFX", 0.02f);
        AstSheetBuild(); AstStripBuild();
        if(reveal >= 0) AstReveal(reveal, revealKept, revealSold, 0, false);
    }
    bool astMetPop;
    RectTransform astMetGrid; float astMetGridY;
    AstMetItem astMetLast;
    int astMetMoreOres;   // 보여 주지 않은 광석 수 (가방에)   // 마지막으로 깬 운석 하나의 결과 (운석 자리에 보여요)
    readonly List<AstMetItem> astMetPend = new List<AstMetItem>();   // 연출 중이라 아직 기록에 안 넣은 것
    void AstMetGridDraw()
    {
        if(astMetGrid == null) return;
        foreach(Transform ch in astMetGrid) Destroy(ch.gameObject);
        float ly = astMetGridY;
        if(astMetLog.Count == 0) PxTextG(astMetGrid, "아직 없어요 · 소행성을 깨면 가끔 운석이 나와요", 180f, ly + 80f, 10f, Hex("#9fb0d8"), 0f);
        for(int i = 0; i < astMetLog.Count; i++) AstMetCell(astMetGrid, 22f + (i % 5) * 66f, ly + 31f + (i / 5) * 70f, astMetLog[i]);   // 칸 52 × 60 · 사이 14 / 10
    }
    // 아이콘 칸 하나 (50 × 58): 그림 + 아래 개수 · 광석은 등급색 테두리 + 배율
    void AstMetCell(Transform p, float x, float y, AstMetItem it)
    {
        // 칸 A: 바탕 (#232a5a) + 아래에서 등급색 빛 · 그림 28 (위 6) · 아래 알약에 개수 / 배율
        bool ore = it.kind == 1;
        Color c = ore ? AstGradeCol(AsteroidZone.OreGradeOf(it.code)) : it.kind == 3 ? AstGradeCol(it.code) : it.kind == 2 ? Hex("#ffd23f") : Hex("#9fb4c0");
        Plate(p, "ast_rec_cell", x, y, 52f, 60f, 0f);
        AstFill(p, "ast_rec_glow", x, y, 52f, 60f, c);
        AstMetIcon(p, it, x + 26f, y + 20f, 28f);
        Plate(p, "ast_rec_pill", x + 4f, y + 41f, 44f, 15f, 0f);
        string t = ore ? "x" + AsteroidZone.OreMul(it.code).ToString("0.00") : "+" + AstShort(it.amount);
        PxTextG(p, t, x + 26f, y + 48.5f, 9f, ore || it.kind == 3 ? c : Color.white, 1f);
    }
    void AstMetLogAdd(List<AstMetItem> items)
    {
        AstMetLogLoad();
        for(int i = items.Count - 1; i >= 0; i--) astMetLog.Insert(0, items[i]);
        while(astMetLog.Count > 10) astMetLog.RemoveAt(astMetLog.Count - 1);   // 최근 얻은 것 최대 10 (2026-12-01 사용자)
        // 저장에도 (껐다 켜도 남게)
        var z = AsteroidZone.Instance; if(z == null) return;
        z.MetLogKind.Clear(); z.MetLogCode.Clear(); z.MetLogAmt.Clear();
        foreach(var it in astMetLog) { z.MetLogKind.Add(it.kind); z.MetLogCode.Add(it.code); z.MetLogAmt.Add(it.amount); }
    }
    // 저장에서 불러오기 (처음 한 번)
    bool astMetLogLoaded;
    void AstMetLogLoad()
    {
        var z = AsteroidZone.Instance;
        if(astMetLogLoaded || z == null || !z.Loaded) return;
        astMetLogLoaded = true;
        astMetLog.Clear();
        for(int i = 0; i < z.MetLogKind.Count; i++) astMetLog.Add(new AstMetItem { kind = z.MetLogKind[i], code = z.MetLogCode[i], amount = z.MetLogAmt[i] });
    }
    Graphic AstMetIcon(Transform p, AstMetItem it, float cx, float cy, float size)
    {
        // 우주석 · 노랑 우주석 = 위쪽 바와 같은 보석 아이콘 (2026-12-01 사용자: 픽셀 보석은 광석처럼 보여 헷갈렸어요) — 원본이 작아 최대 40
        if(it.kind == 0 || it.kind == 2) return PxIcon(p, it.kind == 2 ? "GradeIcon_Gem_On" : "GradeIcon_Gem_Off", cx, cy, Mathf.Min(size, 40f));
        string sp = it.kind == 3 ? "ast_special" + it.code : "ast_ore" + AsteroidZone.OreId(it.code);
        var spr = AstSprite(sp);
        float w = spr != null ? spr.rect.width : 24f, h = spr != null ? spr.rect.height : 24f;
        float k = Mathf.Max(1f, Mathf.Floor(size / Mathf.Max(w, h)));
        return AstImg(p, sp, cx, cy, w * k, h * k);
    }
    // 흔들기 (깰 때)
    System.Collections.IEnumerator AstShake(RectTransform rt, float dur = 0.22f, float amp = 5f)
    {
        if(rt == null) yield break;
        Vector2 home = rt.anchoredPosition; float t = 0f;
        while(rt != null && t < dur) {
            t += Time.unscaledDeltaTime;
            float k = 1f - t / dur;
            rt.anchoredPosition = home + new Vector2(UnityEngine.Random.Range(-amp, amp), UnityEngine.Random.Range(-amp, amp)) * K * k;
            yield return null;
        }
        if(rt != null) rt.anchoredPosition = home;
    }
    // [운석] 탭: 큰 운석 (누르면 깨져요) · 개수 · 나오는 것 비율 · [깨기] [모두 깨기] · 최근 얻은 것 (아이콘 칸)
    void AstMeteorTab(RectTransform s, AsteroidZone z, float top)
    {
        int n = z.Meteors;
        float cy = top + 100f;
        var glow = PxAt("Glow", s, 180f, cy, 200f, 200f).gameObject.AddComponent<Image>();
        glow.sprite = softCircle; glow.color = Hex("#ffb35a", n > 0 ? 0.35f : 0.12f); glow.raycastTarget = false;
        var big = AstImg(s, "ast_meteor", 180f, cy, 92f, 85f); big.preserveAspect = true;   // 새 운석 그림 (2026-12-01)
        if(n <= 0) big.color = new Color(1f, 1f, 1f, 0.35f);
        if(n > 0) MdHit(s, 120f, cy - 60f, 120f, 120f, AstOpenMeteor);
        PxTextG(s, "운석 × " + n.ToString("N0"), 180f, cy + 72f, 18f, n > 0 ? Hex("#ffb35a") : Hex("#9fb0d8"), 1.8f);
        int maxG = z.MaxBreakableGrade();
        float w0 = Tuning.Get("ast_met_w_ore", 65f), w1 = Tuning.Get("ast_met_w_rock", 20f), w2 = Tuning.Get("ast_met_w_parts", 4f), w3 = maxG > 0 ? Tuning.Get("ast_met_w_special", 5f) : 0f, sum = Mathf.Max(1f, w0 + w1 + w2 + w3);
        string odds = $"우주석 {w0 / sum * 100f:0}% · 광석 {w1 / sum * 100f:0}% · 노랑 {w2 / sum * 100f:0}%" + (w3 > 0f ? $" · 성운 광석 {w3 / sum * 100f:0.#}% (~{AsteroidZone.GradeName[maxG]})" : "");
        PxTextG(s, odds, 180f, cy + 94f, 9.5f, Hex("#cfd8ff"), 1f);
        float by = cy + 108f;
        bool can = n > 0;
        Plate(s, can ? "ast_b_go" : "ast_b_place_off", 46f, by, 120f, 48f, 4f);
        PxTextG(s, "깨기", 106f, by + 24f, 15f, can ? Color.white : Hex("#c8d0e6"), 1.8f);
        if(can) MdHit(s, 46f, by, 120f, 48f, AstOpenMeteor);
        // 10개 깨기 (2026-12-01 사용자 "모두 깨기하면 뭐가 나온지 확인 안 되니까 10개로") — 나온 것을 다 볼 수 있게
        int all = Mathf.Min(n, Mathf.Max(1, Mathf.RoundToInt(Tuning.Get("ast_met_open_all", 10f))));
        Plate(s, can ? "ast_b_place" : "ast_b_place_off", 180f, by, 132f, 48f, 4f);
        PxTextG(s, can ? $"{all}개 깨기" : "10개 깨기", 246f, by + 24f, 14f, can ? Color.white : Hex("#c8d0e6"), 1.8f);
        if(can) MdHit(s, 180f, by, 132f, 48f, () => AstOpenMeteors(all));
        // 최근 얻은 것: 아이콘 칸 5 × 2 = 최대 10 (50 × 58 · 사이 16 · 가운데 맞춤)
        float ly = by + 62f;
        // 판 A (2026-12-01 사용자 "A", previews/used/recent_abc.png): 336 × 175 움푹 들어간 판 · 제목 (24, +16)
        Plate(s, "ast_rec_panel", 12f, ly, 336f, 175f, 0f);
        PxTextG(s, "최근 얻은 것", 24f, ly + 16f, 11f, Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Left);
        AstMetLogLoad();
        astMetGrid = PxBox("MetGrid", s, 0f, 0f, 360f, 780f); astMetGridY = ly;
        AstMetGridDraw();
        // 방금 깬 연출 (2026-12-01 사용자 "운석이 깨지는 애니메이션 · 얻은 건 운석 자리에"): 금 가기 → 깨짐 → 그 자리에 얻은 것 → 다시 운석
        if(astMetPop) {
            astMetPop = false;
            var stage = PxBox("MetStage", s, 0f, 0f, 360f, 780f);
            StartCoroutine(AstMetAnim(stage, big, glow, cy, new List<AstMetItem>(astMetNew), new List<AstMetItem>(astMetNew), n > 0));   // 다 보여요 (한 줄)
            astMetNew.Clear();
        }
    }
    // 운석 깨지는 연출 (시간은 게임 속도와 상관없이)
    //  0 ~ 0.3초 금 가기: 떨림 + 하얗게 달아오름 + 조금 커짐 · 0.3초 깨짐: 사라지고 섬광 + 조각 10개
    //  0.3 ~ 0.6초 얻은 것: 운석 자리에 빛 + 아이콘(하나면 크게 · 여럿이면 모아서) + 이름 · 개수가 톡 · 1.6초에 흐려지고 다시 운석
    System.Collections.IEnumerator AstMetAnim(RectTransform stage, Image meteor, Image glow, float cy, List<AstMetItem> items, List<AstMetItem> logItems, bool more)
    {
        if(meteor == null) yield break;
        var mrt = meteor.rectTransform; Vector2 home = mrt.anchoredPosition;
        float t = 0f, crack = Mathf.Max(0.05f, Tuning.Get("ast_met_crack", 0.2f));   // 금 가기 시간
        while(t < crack) {
            if(mrt == null) yield break;
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / crack);
            mrt.anchoredPosition = home + new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * (2f + 4f * k) * K;
            float sc = 1f + 0.15f * k; mrt.localScale = new Vector3(sc, sc, 1f);
            meteor.color = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.6f), k);
            if(glow != null) glow.color = Hex("#ffb35a", 0.35f + 0.4f * k);
            yield return null;
        }
        if(stage == null || mrt == null) yield break;
        // 깨짐
        meteor.enabled = false;
        var bm = AstImg(stage, "ast_boom", 180f, cy, 33f, 33f);
        astFx.Add(new AstFx { rt = bm.rectTransform, g = bm, x = 180f, y = cy, dur = 0.4f, s0 = 1.6f, s1 = 4.6f });
        for(int k = 0; k < 10; k++) {
            float ang = k / 10f * Mathf.PI * 2f + UnityEngine.Random.Range(-0.25f, 0.25f), spd = UnityEngine.Random.Range(90f, 170f);
            var f = AstImg(stage, "ast_frag" + (k % 3), 180f, cy);
            astFx.Add(new AstFx { rt = f.rectTransform, g = f, x = 180f, y = cy, vx = Mathf.Cos(ang) * spd, vy = Mathf.Sin(ang) * spd, dur = 0.6f, s0 = 2.4f, s1 = 1.6f });
        }
        // 조각이 다 흩어질 때까지 기다렸다가 (깨지는 연출이 끝난 뒤) 얻은 것
        float wait = 0f;
        while(wait < Tuning.Get("ast_met_reveal_delay", 0.25f)) { if(stage == null) yield break; wait += Time.unscaledDeltaTime; yield return null; }
        AstMetLogAdd(logItems); astMetPend.Clear(); AstMetGridDraw();
        // 얻은 것 (운석 자리)
        // 결과 묶음은 운석 가운데가 기준점 (예전: 화면 크기 상자의 왼쪽 위가 기준이라 왼쪽 위에서 날아왔어요 — 사용자)
        var rewC = PxAt("RewardC", stage, 180f, cy, 360f, 300f);
        var rew = PxBox("Reward", rewC, 0f, 150f - cy, 360f, 780f);   // 안쪽 좌표는 그대로 (운석 = (180, cy))
        Color main = Hex("#ffb35a");
        if(items.Count > 0) { var f0 = items[0]; main = f0.kind == 1 ? AstGradeCol(AsteroidZone.OreGradeOf(f0.code)) : f0.kind == 3 ? AstGradeCol(f0.code) : f0.kind == 2 ? Hex("#ffd23f") : Hex("#cfd8ff"); }
        var halo = PxAt("Halo", rew, 180f, cy, 170f, 170f).gameObject.AddComponent<Image>();
        halo.sprite = softCircle; halo.color = new Color(main.r, main.g, main.b, 0.55f); halo.raycastTarget = false;
        if(items.Count == 1) {
            var it = items[0];
            AstMetIcon(rew, it, 180f, cy - 6f, 64f);
            string nm = it.kind == 0 ? "우주석 +" + it.amount.ToString("N0") : it.kind == 2 ? "노랑 우주석 +" + it.amount.ToString("N0") : it.kind == 3 ? AsteroidZone.SpecialName(it.code) + " +" + it.amount
                : AsteroidZone.OreName[AsteroidZone.OreId(it.code)] + "  x" + AsteroidZone.OreMul(it.code).ToString("0.00");
            PxTextG(rew, nm, 180f, cy + 40f, 14f, main, 1.6f);
            if(it.kind == 1) PxTextG(rew, AsteroidZone.GradeName[AsteroidZone.OreGradeOf(it.code)], 180f, cy - 44f, 11f, main, 1.3f);
            if(astMetMoreOres > 0) PxTextG(rew, "광석 " + astMetMoreOres + "개 더 · 가방에", 180f, cy + 60f, 10.5f, Hex("#cfd8ff"), 1.1f);
        } else {
            // 여럿: 운석 자리에 한 줄로 다 (2026-12-01 사용자 "다 표시하는 건 좋은데 한 줄에") — 칸 사이는 개수에 맞춰 (최대 46)
            int m = Mathf.Min(10, items.Count), rows = 1;
            float gap = Mathf.Min(46f, 340f / Mathf.Max(1, m));
            for(int i = 0; i < m; i++) {
                float x = 180f + (i - (m - 1) * 0.5f) * gap, y = cy - 4f;
                AstMetIcon(rew, items[i], x, y, 32f);
                var it = items[i];
                string lb = it.kind == 1 ? "x" + AsteroidZone.OreMul(it.code).ToString("0.00") : "+" + AstShort(it.amount);
                PxTextG(rew, lb, x, y + 20f, 9f, it.kind == 1 ? AstGradeCol(AsteroidZone.OreGradeOf(it.code)) : it.kind == 3 ? AstGradeCol(it.code) : Color.white, 1.1f);
            }
            if(items.Count > m) PxTextG(rew, "외 " + (items.Count - m) + "개", 180f, cy + rows * 24f + 14f, 10f, Hex("#cfd8ff"), 1f);
            if(astMetMoreOres > 0) PxTextG(rew, "광석 " + astMetMoreOres + "개 더 · 가방에", 180f, cy + 40f, 10.5f, Hex("#cfd8ff"), 1.1f);
        }
        StartCoroutine(AstPopIn(rewC));
        // 기다렸다가 흐려지고 다시 운석
        float hold = 1.3f; t = 0f;
        while(t < hold) { if(rew == null) yield break; t += Time.unscaledDeltaTime; yield return null; }
        var cg = rewC.gameObject.AddComponent<CanvasGroup>();
        t = 0f;
        while(t < 0.3f) { if(rew == null) yield break; t += Time.unscaledDeltaTime; cg.alpha = 1f - t / 0.3f; yield return null; }
        if(rewC != null) Destroy(rewC.gameObject);
        if(mrt == null || !more) yield break;
        meteor.enabled = true; meteor.color = Color.white; mrt.anchoredPosition = home;
        if(glow != null) glow.color = Hex("#ffb35a", 0.35f);
        StartCoroutine(AstPopIn(mrt));
    }
    // ---- 가방 A (2026-12-01 사용자 "가방은 진열대랑 다른 UI 로, 설명도 · 성운 광석은 가방에" → previews/new/bag_abc.png 의 A)
    //  판 ast_sheet_tall (위 170) · 제목 '가방' · 오른쪽 '광석 n / 칸' · 탭 [광석 n | 재료 m] (12, 214, 336 × 32)
    //  광석: 등급 거르기 알약 (y 254) · 줄 336 × 64 (왼쪽 등급 띠 · 그림 48 · 이름 + 등급 · 설명 한 줄 · 오른쪽 배율 · 초당) · 누르면 광석 창 (진열 · 팔기)
    //  재료: 운석 (깨기) · 성운 광석 레어 ~ 고대 (설명: 그 등급 장비 강화에 1개)
    int astBagTab, astBagFilter = -1;
    ScrollRect astBag2Sr; float astBag2Pos = 1f;
    void AstBag2Build(RectTransform s)
    {
        if(astBag2Sr != null) astBag2Pos = astBag2Sr.verticalNormalizedPosition;
        astBag2Sr = null;
        if(astBagTab > 2) astBagTab = 0;
        foreach(Transform ch in s) Destroy(ch.gameObject);
        var z = AsteroidZone.Instance; if(z == null) return;
        float T0 = AstSheetTop;
        var bg = Plate(s, "ast_sheet_tall", 0f, T0, 360f, 610f, 0f); bg.raycastTarget = true;
        AstFiller(s);
        var inv = z.Inventory;
        PxTextG(s, "가방", 18f, T0 + 25.5f, 16f, Hex("#ffd23f"), 1.6f, TextAlignmentOptions.Left);
        // 선택 판매 (2026-12-01 사용자 "하나씩 하기 너무 귀찮다") — 광석 탭에서만
        if(astBagTab == 0) {
            Plate(s, astSellMode ? "ast_btn_gray" : "ast_btn_purple", 70f, T0 + 13f, 84f, 26f, 4f);
            PxTextG(s, astSellMode ? "고르기 끝" : "선택 판매", 112f, T0 + 26f, 11.5f, Color.white, 1.3f);
            MdHit(s, 70f, T0 + 11f, 84f, 30f, () => { astSellMode = !astSellMode; astSellSel.Clear(); astSellArmed = false; AstSheetBuild(); });
        } else astSellMode = false;
        PxTextG(s, "광석 " + inv.Count + " / " + z.InvCap, 308f, T0 + 26f, 11f, Hex("#9fb0d8"), 1.1f, TextAlignmentOptions.Right);
        Plate(s, "ex_close", 318f, T0 + 11f, 30f, 30f, 4f);
        MdHit(s, 314f, T0 + 7f, 38f, 38f, AstCloseSheet);
        // 탭
        // 탭 셋 (2026-12-01 사용자 "광석 · 재료 · 운석 이렇게 상단 바를 나눠서, 운석을 누르면 운석 깨는 화면만")
        string[] tabs = { "광석 " + inv.Count, "재료 " + z.SpecialTotal, "운석 " + z.Meteors };
        Plate(s, "ast_goal", 12f, T0 + 50f, 336f, 32f, 0f);
        Plate(s, astBagTab == 2 ? "ast_btn_gold" : "ast_btn_blue", 15f + astBagTab * 110f, T0 + 53f, 110f, 26f, 4f);
        for(int t = 0; t < 3; t++) {
            int tt = t;
            PxTextG(s, tabs[t], 70f + t * 110f, T0 + 66f, 12f, astBagTab == t ? Color.white : Hex("#9fb0d8"), astBagTab == t ? 1.3f : 1f);
            MdHit(s, 12f + t * 112f, T0 + 50f, 112f, 32f, () => { astBagTab = tt; astBag2Pos = 1f; AstSheetBuild(); });
        }
        float listTop = T0 + 90f;   // ✕(그림자까지 ~T0+45) 와 탭 줄이 겹쳐서 6 내렸어요 (2026-12-01 사용자)
        if(astBagTab == 2) { AstMeteorTab(s, z, listTop); return; }
        if(astBagTab == 0) {
            // 등급 거르기 (전체 · 고대 ~ 일반)
            float x = 12f;
            for(int f = -1; f < AsteroidZone.G; f++) {
                int g = f < 0 ? -1 : AsteroidZone.G - 1 - f;
                string t = g < 0 ? "전체" : AsteroidZone.GradeName[g];
                float w = MeasureN(t, 10f) + 18f;
                bool on = astBagFilter == g;
                // 고른 것만 켜져요 (금색 버튼 · 흰 글) · 나머지는 꺼진 칩 (흐린 글) — 2026-12-01 사용자
                if(on) Plate(s, "ast_btn_gold", x, listTop, w, 22f, 4f);
                else Plate(s, "ast_chip", x, listTop, w, 22f, 0f).color = new Color(1f, 1f, 1f, 0.6f);
                Color tc = g < 0 ? Hex("#cfd8ff") : AstGradeCol(g);
                PxTextG(s, t, x + w / 2f, listTop + 11f, 10f, on ? Color.white : new Color(tc.r, tc.g, tc.b, 0.45f), on ? 1.4f : 0.6f);
                int gg = g;
                MdHit(s, x, listTop - 2f, w, 26f, () => { astBagFilter = gg; astBag2Pos = 1f; AstSheetBuild(); });
                x += w + 5f;
            }
            listTop += 40f;   // 거르기 줄 아래 + 흐림 여백
        }
        // 목록 (스크롤)
        var rows = new List<System.Action<Transform, float>>();
        if(astBagTab == 0) {
            for(int i = 0; i < inv.Count; i++) {
                int code = inv[i];
                if(astBagFilter >= 0 && AsteroidZone.OreGradeOf(code) != astBagFilter) continue;
                int idx = i;
                rows.Add((p, y) => AstBagOreRow(p, y, code, idx));
            }
        } else {
            for(int g = AsteroidZone.SpecialFrom; g < AsteroidZone.G; g++) {   // 쓰는 등급만 (2026-12-01 에픽부터)
                int gg = g;
                rows.Add((p, y) => AstBagMatRow(p, y, "ast_special" + gg, AsteroidZone.SpecialName(gg), z.Special(gg),
                    AsteroidZone.GradeName[gg] + " 장비를 강화할 때마다 1개 · " + AsteroidZone.GradeName[gg] + " 소행성에서 나와요", AstGradeCol(gg), null));
            }
        }
        if(astBagTab != 0) listTop += 12f;   // 탭 아래 + 흐림 여백
        float bottom = astSellMode ? 700f : 772f;   // 선택 판매: 아래에 판매 바
        float viewH = bottom - listTop, rowsH = rows.Count * 70f;
        float fade = Mathf.Max(0f, Tuning.Get("scroll_fade", 30f)), fp = fade / K;
        var vp = PxBox("View", s, 0f, listTop - fp, 360f, viewH + fp * 2f);
        vp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        var rm = vp.gameObject.AddComponent<RectMask2D>(); rm.softness = new Vector2Int(0, Mathf.Max(1, Mathf.RoundToInt(fade)));
        var content = PxBox("Rows", vp, 0f, 0f, 360f, rowsH + fp * 2f);
        var sr = vp.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40f;
        sr.viewport = vp; sr.content = content;
        astBag2Sr = sr;
        for(int i = 0; i < rows.Count; i++) rows[i](content, fp + i * 70f);
        if(rows.Count == 0) PxTextG(s, astBagTab == 0 ? "광석이 없어요 · 소행성을 깨면 가끔 나와요" : "재료가 없어요", 180f, listTop + 60f, 11f, Hex("#9fb0d8"), 0f);
        Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = Mathf.Clamp01(astBag2Pos);
        if(astSellMode) AstSellBar(s, z);
    }
    // ---- 선택 판매: 고른 줄(그때 가방 자리 · 광석 코드) → [모두 선택] · N개 · 합계 · [판매] (유니크 이상이 있으면 한 번 더)
    bool astSellMode, astSellArmed;
    readonly Dictionary<int, int> astSellSel = new Dictionary<int, int>();   // 가방 자리 → 광석 코드
    void AstSellBar(RectTransform s, AsteroidZone z)
    {
        long sum = 0; bool rare = false;
        foreach(var kv in astSellSel) { sum += AsteroidZone.SellPrice(kv.Value); if(AsteroidZone.OreGradeOf(kv.Value) >= 3) rare = true; }
        Plate(s, "ast_barp", 6f, 704f, 348f, 64f, 4f);
        Plate(s, "ast_btn_blue", 16f, 714f, 92f, 44f, 4f);
        PxTextG(s, "모두 선택", 62f, 736f, 12.5f, Color.white, 1.4f);
        MdHit(s, 16f, 714f, 92f, 44f, () => {
            var inv = z.Inventory;
            for(int i = 0; i < inv.Count; i++) if(astBagFilter < 0 || AsteroidZone.OreGradeOf(inv[i]) == astBagFilter) astSellSel[i] = inv[i];
            astSellArmed = false; AstSheetBuild();
        });
        PxTextG(s, astSellSel.Count + "개 선택", 172f, 727f, 11.5f, Hex("#cfd8ff"), 1.1f);
        PxIcon(s, "GradeIcon_Gem_Off", 142f, 746f, 14f);
        PxTextG(s, "+" + AstShort(sum), 152f, 746f, 12f, Hex("#ffd23f"), 1.3f, TextAlignmentOptions.Left);
        bool can = astSellSel.Count > 0;
        Plate(s, can ? "ast_b_go" : "ast_b_place_off", 226f, 712f, 120f, 48f, 4f);
        PxTextG(s, "판매", 286f, 736f, 15f, can ? Color.white : Hex("#c8d0e6"), 1.6f);
        // 유니크 이상이 섞이면 확인 창 [취소] [판매] (2026-12-01 사용자 "버튼을 바꾸지 말고 확인 창을 띄워 줘")
        System.Action sell = () => {
            long got = 0;
            foreach(var kv in astSellSel) { int ix = z.InvIndexOf(kv.Value); if(ix >= 0) got += z.Sell(ix); }
            astSellSel.Clear(); astSellArmed = false;
            AstSheetBuild(); AstStripBuild();
            if(got > 0 && astSheetBody != null) AstFloat($"우주석 +{got:N0}", Hex("#ffd23f"), 180f, 690f, 14f, 1.2f, -20f, 0.6f, astSheetBody);
            if(SoundManager.Instance != null) SoundManager.Instance.Invoke("playBuffSFX", 0.02f);
        };
        if(can) MdHit(s, 226f, 712f, 120f, 48f, () => {
            if(!rare) { sell(); return; }
            int nRare = 0; foreach(var kv in astSellSel) if(AsteroidZone.OreGradeOf(kv.Value) >= 3) nRare++;
            ShowMessage("정말 팔까요?", $"유니크 이상 광석 {nRare}개가 들어 있어요\n{astSellSel.Count}개를 팔고 우주석 +{sum:N0} 을 받아요", "판매", () => sell(), cancel: "취소");
        });
    }
    // 광석 한 줄 (설명 한 줄 · 누르면 광석 창)
    void AstBagOreRow(Transform p, float y, int code, int idx)
    {
        int id = AsteroidZone.OreId(code), g = AsteroidZone.OreGrade[id];
        float m = AsteroidZone.OreMul(code);
        Color gc = AstGradeCol(g);
        Plate(p, "ast_row62", 12f, y, 336f, 64f, 0f);
        AstFill(p, "ast_stripe", 13.5f, y + 8f, 4f, 48f, gc);   // 줄 테두리 안쪽 · 오른쪽 끝 둥근 띠
        Plate(p, "ast_ibox", 22f, y + 8f, 48f, 48f, 0f);
        AstFill(p, "ast_ibox42", 22f, y + 8f, 48f, 48f, new Color(gc.r, gc.g, gc.b, 0.7f));
        AstOre(p, id, 46f, y + 32f, 1.4f, 36f, 36f);
        string nm = AsteroidZone.OreName[id];
        PxTextG(p, nm, 78f, y + 14f, 12.5f, Color.white, 1.3f, TextAlignmentOptions.Left);
        PxTextG(p, AsteroidZone.GradeName[g], 78f + MeasureN(nm, 12.5f) + 5f, y + 15f, 10f, gc, 1f, TextAlignmentOptions.Left);
        string d = AsteroidZone.OreDesc[id];
        float ds = 9f * Mathf.Min(1f, 186f / Mathf.Max(1f, MeasureN(d, 9f)));
        PxTextG(p, d, 78f, y + 33f, ds, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        PxTextG(p, "x" + m.ToString("0.00"), 338f, y + 16f, 13f, AstMulCol(m), 1.4f, TextAlignmentOptions.Right);
        PxTextG(p, "+" + AstRate(AsteroidZone.OreRate(code)) + "/초", 338f, y + 33f, 9.5f, Hex("#7dff9a"), 1f, TextAlignmentOptions.Right);
        if(astSellMode) {
            // 고르기 = 선택 판매 A (2026-12-01 사용자 "A", previews/used/sell_select_abc.png): 고른 줄 = 금색 테두리 + 은은한 금빛 (ast_sel_on, 여백 8) · 왼쪽 위 (16, +4) 동그란 체크 20
            bool on = astSellSel.ContainsKey(idx);
            if(on) Plate(p, "ast_sel_on", 12f, y, 336f, 64f, 8f);
            Plate(p, on ? "ast_chk_on" : "ast_chk_off", 16f, y + 4f, 20f, 20f, 0f);
            if(on) PxIcon(p, "PictoIcon_Check_1", 26f, y + 14f, 14f).sprite = SkinRaw("PictoIcon_Check_1");   // ✓ 는 미원 글꼴에 없어요 → 게임 체크 그림 (고르기 칸 위 흰 체크 그대로)
            MdHit(p, 12f, y, 336f, 64f, () => { if(!astSellSel.Remove(idx)) astSellSel[idx] = code; astSellArmed = false; AstSheetBuild(); });
        } else {
            PxTextG(p, "진열 · 팔기", 338f, y + 51f, 9f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Right);
            MdHit(p, 12f, y, 336f, 64f, () => AstCardOpen(code, -1));
        }
    }
    // 재료 한 줄 (운석 · 성운 광석)
    void AstBagMatRow(Transform p, float y, string sprite, string name, int n, string desc, Color c, UnityEngine.Events.UnityAction act)
    {
        Plate(p, "ast_row62", 12f, y, 336f, 64f, 0f);
        AstFill(p, "ast_stripe", 13.5f, y + 8f, 4f, 48f, c);
        Plate(p, "ast_ibox", 22f, y + 8f, 48f, 48f, 0f);
        AstFill(p, "ast_ibox42", 22f, y + 8f, 48f, 48f, new Color(c.r, c.g, c.b, 0.7f));
        var im = AstImg(p, sprite, 46f, y + 32f, 32f, 32f); im.preserveAspect = true;
        if(n <= 0) im.color = new Color(1f, 1f, 1f, 0.4f);
        PxTextG(p, name, 78f, y + 14f, 12.5f, Color.white, 1.3f, TextAlignmentOptions.Left);
        PxTextG(p, "× " + n, 78f + MeasureN(name, 12.5f) + 6f, y + 15f, 12f, c, 1.3f, TextAlignmentOptions.Left);
        float ds = 9f * Mathf.Min(1f, (act != null ? 186f : 256f) / Mathf.Max(1f, MeasureN(desc, 9f)));
        PxTextG(p, desc, 78f, y + 36f, ds, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        if(act != null) {
            Plate(p, "ast_b_buy", 268f, y + 15f, 72f, 34f, 4f);
            PxTextG(p, "깨기", 304f, y + 32f, 13f, Color.white, 1.5f);
            MdHit(p, 268f, y + 15f, 72f, 34f, act);
        }
    }
    void AstAfterChange() { AstKill(ref astCard); AstSheetBuild(); AstStripBuild(); }
}
