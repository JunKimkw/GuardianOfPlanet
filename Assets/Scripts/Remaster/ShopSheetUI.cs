using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 상점 A — 새로 그리기 (2026-11-28 사용자 "기존 UI 를 재탕해서 이러는 것 같은데 그냥 아예 처음부터", "밑에 바 UI 도 다르다")
//  미리보기: tools/ui_preview/shop2_preview.js — 패키지 탭 = A (previews/used/shop2_A_single.png), 장비·사냥·재화 = TABS (previews/new/shop2_tabs.png)
//  그림: render_sprites.js 의 sh_* (+ ad_btn_gold · adc_chip)
// - 전체 화면. 원래 상점(Tabs Above Buttons/Shop)은 켜 둔 채 지붕·배경·아래 바·탭 내용을 숨기고, 원래 팝업(Tabs/Popup_Buy · 다이아 부족)은 이 판 위에 그대로
// - 상품 = 원래 상점에서 그때그때 읽어요 (이름 · 값 · 그림 · 구성품 칸 색 · 세일 · 1회 한정 · 켜짐). 사기 = 원래 상품 버튼 onClick (결제 처리 그대로)
//   패키지 탭: 광고 차단 카드 · 구역 띠(Title_Tapered) · 패키지 카드(리본 제목 · 세일 별 · 구성품 칸 · 줄 그은 값 → 금색 값)
//   장비 탭: 줄 (그림 · 이름 · 설명 · 금색 값) · 사냥 탭: 칸 (다이아로 사기 / 바로 사기) · 재화 탭: 구역 띠 + 칸
// - 위 = 재화 3 (+ = 원래 + 버튼) · 아래 = 뒤로 + 탭 4 (고른 탭 금색). 안전 영역 안
// - shop_sheet_a 0 이면 원래 상점 (그때는 ShopRestyleUI 의 색만 바꾸기를 써요)
//
// 미리보기 값 (px, 폭 360): 위 띠 62 (재화 칸 110.67 × 28, 위 22, 사이 6, 아이콘 24, + 22) · 아래 띠 62 (뒤로 52 × 48, 탭 67 × 48, 사이 6, 아이콘 22, 글 11)
//  광고 카드 332 × 92 · 구역 띠 312 × 26 (글 13 노랑) · 패키지 카드 332 × 124 (리본 13.5 · 세일 44 · 칸 50, 사이 10, 위 +30 · 1회 한정 9.5 · 값 86 × 28) · 간격 20
//  칸 106 × 100 (사이 7 · 8, 아이콘 36, 수량 13.5, 값 92 × 26) · 줄 332 × 58 (아이콘 칸 40, 이름 13.5, 설명 10, 값 86 × 32)
public partial class RemasterUI
{
    GameObject spPage;
    RectTransform spLayer, spFrame, spTop, spBottom, spView, spContent;
    ScrollRect spScroll;
    int spTab = -1, spLastOrigTab = -1;
    string spKey;
    float spNext, spSafeT = -1f, spSafeB = -1f, spTopShift;
    readonly List<CanvasGroup> spHidden = new List<CanvasGroup>();
    readonly TMP_Text[] spResTx = new TMP_Text[3];
    static readonly string[] SpPages = { "Packages", "Equips", "Auto Farm", "Resource" };
    static readonly string[] SpTabNames = { "패키지", "장비", "가속", "재화" };   // 2026-11-30 자동 사냥 → 가속 시간
    static readonly string[] SpTabBtns = { "Package", "Equips", "Auto attack", "Diamond" };
    static readonly string[] SpTabIcons = { "ItemIcon_Gift_Red", "ItemIcon_Gear_Ring", "Icon_Sword01", "ItemIcon_Gem_Diamond_Purple" };
    static readonly string[] SpResNames = { "Coin", "Gem", "Parts" };
    // 재화 + 를 누르면 그 재화 칸으로 바로 스크롤 (2026-11-30 사용자 "골드 + 누르면 골드가 있는 스크롤 위치 상점에, 다이아는 다이아 있는 곳으로")
    //  SpBuild 가 '골드' · '다이아' · '우주석' 칸(이 처음 나오는 구역 띠)의 y 를 적어 두고, 요청이 있으면 그 자리로 옮겨요 (2초 안에 못 찾으면 그만)
    static readonly string[] SpJumpLbl = { "골드", "다이아", "노랑 우주석" };
    readonly Dictionary<string, float> spJumpY = new Dictionary<string, float>();
    string spJumpTo;
    float spJumpUntil, spLastSecY = -1f;
    // 다른 곳에서 상점을 열 때 처음 보여 줄 탭 (가속 고르기 '상점' → 가속 탭 2, 2026-11-30)
    int spPendingTab = -1;
    public void ShopOpenTab(int tab) { spPendingTab = tab; spKey = null; spNext = 0f; }
    // 구역 이름으로 (가속 고르기: x2 → "2배 가속" · x2.5 → "2.5배 가속" 구역, 2026-11-30 사용자)
    public void ShopJumpToLabel(string lbl) { spJumpTo = lbl; spJumpUntil = Time.unscaledTime + 2f; spKey = null; spNext = 0f; }
    public void ShopJumpTo(int res)
    {
        spJumpTo = SpJumpLbl[Mathf.Clamp(res, 0, 2)];
        spJumpUntil = Time.unscaledTime + 2f;
        spKey = null; spNext = 0f;
    }
    void SpDoJump()
    {
        if(spJumpTo == null) return;
        if(Time.unscaledTime > spJumpUntil) { spJumpTo = null; return; }
        if(!spJumpY.TryGetValue(spJumpTo, out float y) || spContent == null || spView == null) return;
        float maxY = Mathf.Max(0f, spContent.sizeDelta.y - spView.rect.height);
        spContent.anchoredPosition = new Vector2(spContent.anchoredPosition.x, Mathf.Clamp((y - 6f) * K, 0f, maxY));
        if(spScroll != null) spScroll.velocity = Vector2.zero;
        spJumpTo = null;
    }

    void UpdateShopSheet()
    {
        bool on = Tuning.Get("shop_sheet_a", 1f) > 0f;
        if(spPage == null) { spPage = GenFindPage("Shop", "Tabs Above Buttons"); if(spPage == null) return; }
        if(!on || !spPage.activeInHierarchy) {
            if(spLayer != null) { Destroy(spLayer.gameObject); spLayer = null; spKey = null; spTab = -1; }
            if(!on) foreach(var cg in spHidden) if(cg != null) { cg.alpha = 1f; cg.blocksRaycasts = true; }
            return;
        }
        if(spLayer == null) SpMake();
        SpSafe();
        // 원래 코드가 탭을 바꾸면(재화 + 버튼 → 재화 탭 등) 따라가요
        int orig = SpOrigTab();
        if(orig >= 0 && orig != spLastOrigTab) { spLastOrigTab = orig; if(spTab != orig) { spTab = orig; spKey = null; } }
        if(spPendingTab >= 0) { spTab = spPendingTab; spPendingTab = -1; spKey = null; SpBuildBottom(); if(spScroll != null) spScroll.verticalNormalizedPosition = 1f; }
        if(Time.unscaledTime < spNext && spKey != null) return;
        spNext = Time.unscaledTime + 0.4f;
        SpRes();
        string k = SpKey();
        if(k != spKey) { spKey = k; SpBuild(); }
    }

    Transform SpTabs => spPage != null ? spPage.transform.Find("Tabs") : null;
    int SpOrigTab()
    {
        var tabs = SpTabs; if(tabs == null) return -1;
        for(int i = 0; i < SpPages.Length; i++) { var p = tabs.Find(SpPages[i]); if(p != null && p.gameObject.activeSelf) return i; }
        return -1;
    }

    void SpMake()
    {
        var host = spPage.transform;
        // 원래 지붕·배경·아래 바·뒤로 · 탭 내용은 숨겨요 (팝업은 남겨요)
        foreach(Transform t in host) if(t.name != "Tabs") SpHide(t);
        var tabs = SpTabs;
        if(tabs != null) foreach(var n in SpPages) { var p = tabs.Find(n); if(p != null) SpHide(p); }
        MapFont();
        spLayer = Stretch("ShopA", host);
        int ti = tabs != null ? tabs.GetSiblingIndex() : host.childCount - 1;
        spLayer.SetSiblingIndex(ti);   // 원래 Tabs(팝업) 보다 아래
        var fit = spLayer.gameObject.AddComponent<RemasterWidthFit>();
        spFrame = Rect("Frame", spLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = spFrame; fit.Apply();
        var bg = Stretch("Bg", spFrame).gameObject.AddComponent<Image>();
        bg.sprite = MapSprite("sh_bg"); bg.raycastTarget = true;   // 뒤 화면을 못 누르게
        // 목록 (스크롤)
        spView = Stretch("View", spFrame);
        spView.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        var rm = spView.gameObject.AddComponent<RectMask2D>();
        rm.softness = new Vector2Int(0, Mathf.Max(1, Mathf.RoundToInt(Tuning.Get("scroll_fade", 30f))));
        spScroll = spView.gameObject.AddComponent<ScrollRect>();
        spScroll.horizontal = false; spScroll.vertical = true; spScroll.movementType = ScrollRect.MovementType.Elastic; spScroll.scrollSensitivity = 40f;
        spScroll.viewport = spView;
        spContent = Rect("Content", spView, new Vector2(1080, 100), Vector2.zero);
        spContent.anchorMin = spContent.anchorMax = new Vector2(0.5f, 1f); spContent.pivot = new Vector2(0.5f, 1f); spContent.anchoredPosition = Vector2.zero;
        spScroll.content = spContent;
        // 위 · 아래 띠
        spTop = Rect("Top", spFrame, new Vector2(1080, 62 * K), Vector2.zero);
        spTop.anchorMin = spTop.anchorMax = new Vector2(0.5f, 1f); spTop.pivot = new Vector2(0.5f, 1f);
        spBottom = Rect("Bottom", spFrame, new Vector2(1080, 62 * K), Vector2.zero);
        spBottom.anchorMin = spBottom.anchorMax = new Vector2(0.5f, 0f); spBottom.pivot = new Vector2(0.5f, 0f);
        spTab = SpOrigTab(); if(spTab < 0) spTab = 0;
        spLastOrigTab = spTab;
        spKey = null; spSafeT = spSafeB = -1f;
    }

    void SpHide(Transform t)
    {
        var cg = t.GetComponent<CanvasGroup>(); if(cg == null) cg = t.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f; cg.blocksRaycasts = false;
        if(!spHidden.Contains(cg)) spHidden.Add(cg);
    }

    // 안전 영역: 위 띠는 노치 아래로, 아래 띠는 홈 막대 위로 (띠 바탕은 화면 끝까지)
    void SpSafe()
    {
        GenSafe(spFrame.sizeDelta.y, out float t, out float b);
        if(Mathf.Abs(t - spSafeT) < 0.5f && Mathf.Abs(b - spSafeB) < 0.5f) return;
        spSafeT = t; spSafeB = b;
        // 위: 노치가 있으면 재화 칸 위 여백 22 를 shop_top_pad(6)까지 줄여요 (띠를 안전 영역 쪽으로 올려요) · 아래: 홈 바 여백은 shop_safe_bottom_mul(0.5) 만큼만
        //  (2026-12-02 사용자 "상점은 위에 밑에 여백이 너무 많아" — 아이폰: 노치 약 43 + 22 · 홈 바 약 31 + 7. 홈 바는 맨 아래 약 12px 라 반이면 안 겹쳐요)
        float tPx = t / K;
        spTopShift = tPx > 0f ? Mathf.Min(tPx, Mathf.Max(0f, 22f - Tuning.Get("shop_top_pad", 6f))) : 0f;
        float b2 = b * Mathf.Clamp01(Tuning.Get("shop_safe_bottom_mul", 0.5f));
        spTop.sizeDelta = new Vector2(1080, (62f - spTopShift) * K + t);
        spBottom.sizeDelta = new Vector2(1080, 62 * K + b2);
        spView.offsetMax = new Vector2(0, -((62f - spTopShift) * K + t));
        spView.offsetMin = new Vector2(0, 62 * K + b2);
        SpBuildTop(); SpBuildBottom();
    }

    // ---- 위 띠: 재화 3 (원래 글을 따라 써요) + '+' = 원래 + 버튼
    void SpBuildTop()
    {
        foreach(Transform ch in spTop) Destroy(ch.gameObject);
        float t = spSafeT / K;
        var fill = Stretch("Fill", spTop).gameObject.AddComponent<Image>(); fill.color = Hex("#1a1f44"); fill.raycastTarget = false;
        var band = PxBox("Band", spTop, 0, t - spTopShift, 360, 62);
        Plate(band, "sh_top", 0, 0, 360, 62, 0f);
        var bar = spPage.transform.Find("Top_Roof/Group_ResourceBar");
        string[] icons = { "ResourceBar_Single_Icon_Coin", "ResourceBar_Single_Icon_Gem", "GradeIcon_Gem_On" };
        string[] plus = { "sh_plus_gold", "sh_plus_purple", "sh_plus_blue" };
        float cw = (344f - 12f) / 3f;
        for(int i = 0; i < 3; i++) {
            float x = 8f + i * (cw + 6f), y = 22f;
            Plate(band, "sh_res", x, y, cw, 28f, 0f);
            var src = bar != null ? bar.Find(SpResNames[i]) : null;
            var ic = src != null ? src.GetComponentInChildren<Image>() : null;
            Sprite isp = null;
            if(src != null) foreach(var im in src.GetComponentsInChildren<Image>(true)) if(im.name.StartsWith("Icon") && im.transform.parent == src) { isp = im.sprite; break; }
            var iim = PxAt("Icon", band, x + 3f + 12f, y + 14f, 24f, 24f).gameObject.AddComponent<Image>();
            iim.sprite = isp != null ? isp : Skin(icons[i]); iim.preserveAspect = true; iim.raycastTarget = false;
            if(iim.sprite == null) iim.color = Color.clear;
            spResTx[i] = PxTextG(band, "", x + (cw - 22f - 3f + 27f) / 2f, y + 14f, 12f, Color.white, 1.6f);
            Plate(band, plus[i], x + cw - 3f - 22f, y + 3f, 22f, 22f, 0f);
            PxTextG(band, "+", x + cw - 3f - 11f, y + 13.5f, 14f, Color.white, 1.6f);
            var pb = src != null ? src.Find("Button") : null;
            var btn = pb != null ? pb.GetComponent<Button>() : null;
            int ri = i;
            if(btn != null) MdHit(band, x + cw - 3f - 26f, y - 2f, 30f, 32f, () => { ShopJumpTo(ri); btn.onClick.Invoke(); });
        }
        // (GameFontAll 은 부르지 않아요 — PxTextG 가 이미 게임 글꼴 + 테두리. 다시 부르면 테두리가 지워져요, shot_req_88)
        SpRes();
    }
    void SpRes()
    {
        var bar = spPage != null ? spPage.transform.Find("Top_Roof/Group_ResourceBar") : null;
        for(int i = 0; i < 3; i++) {
            if(spResTx[i] == null) continue;
            var src = bar != null ? bar.Find(SpResNames[i]) : null;
            string v = "";
            if(src != null) foreach(var tx in src.GetComponentsInChildren<TMP_Text>(true)) { v = tx.text; break; }
            if(spResTx[i].text != v) spResTx[i].text = v;
        }
    }

    // ---- 아래 띠: 뒤로 + 탭 4
    void SpBuildBottom()
    {
        foreach(Transform ch in spBottom) Destroy(ch.gameObject);
        var fill = Stretch("Fill", spBottom).gameObject.AddComponent<Image>(); fill.color = Hex("#1a1f44"); fill.raycastTarget = true;
        var band = PxBox("Band", spBottom, 0, 0, 360, 62);
        Plate(band, "sh_bottom", 0, 0, 360, 62, 0f);
        Plate(band, "sh_back", 8f, 7f, 52f, 48f, 4f);
        var backIc = spPage.transform.Find("Button_Back/Icon")?.GetComponent<Image>();   // 원래 뒤로 아이콘 (미원 글꼴엔 ↩ 가 없어 □ 로 나왔어요)
        var bim = PxAt("Back", band, 34f, 31f, 26f, 26f).gameObject.AddComponent<Image>();
        bim.sprite = backIc != null ? backIc.sprite : null; bim.preserveAspect = true; bim.raycastTarget = false; if(bim.sprite == null) bim.color = Color.clear;
        MdHit(band, 8f, 7f, 52f, 48f, SpClose);
        var bottom = spPage.transform.Find("Bottom");
        float tw = (360f - 16f - 52f - 6f * 4f) / 4f;
        for(int i = 0; i < 4; i++) {
            float x = 8f + 52f + 6f + i * (tw + 6f);
            bool on = i == spTab;
            Plate(band, on ? "sh_tab_on" : "sh_tab_off", x, 7f, tw, 48f, 4f);
            var ob = bottom != null ? bottom.Find(SpTabBtns[i]) : null;
            Sprite isp = null;
            isp = Skin(SpTabIcons[i]);   // 미리보기와 같은 색 아이콘 (2026-11-29 사용자: 밑 바가 미리보기랑 달라요 — 원래 흰 아이콘이었어요)
            if(isp == null && ob != null) foreach(var im in ob.GetComponentsInChildren<Image>(true)) if(im.name.StartsWith("Icon")) { isp = im.sprite; break; }
            var iim = PxAt("Icon", band, x + tw / 2f, 7f + 17f, 22f, 22f).gameObject.AddComponent<Image>();
            iim.sprite = isp; iim.preserveAspect = true; iim.raycastTarget = false; if(isp == null) iim.color = Color.clear;
            PxTextG(band, SpTabNames[i], x + tw / 2f, 7f + 37f, 11f, Color.white, 1.4f);
            int k = i;
            MdHit(band, x, 7f, tw, 48f, () => { if(spTab == k) return; spTab = k; spKey = null; spNext = 0f; SpBuildBottom(); if(spScroll != null) spScroll.verticalNormalizedPosition = 1f; });
        }
        // (GameFontAll 안 불러요: 테두리가 지워져요)
    }

    void SpClose()
    {
        var back = spPage != null ? spPage.transform.Find("Button_Back") : null;
        var b = back != null ? back.GetComponent<Button>() : null;
        if(b != null) b.onClick.Invoke(); else if(spPage != null) spPage.SetActive(false);
    }

    // 바뀌면 다시 그려요: 탭 + 지금 탭 상품들의 켜짐 (1회 한정을 사면 꺼져요) + 타이머 글
    string SpKey()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(spTab).Append('|');
        var page = SpTabs != null ? SpTabs.Find(SpPages[Mathf.Clamp(spTab, 0, 3)]) : null;
        if(page != null) foreach(var b in page.GetComponentsInChildren<Button>(true)) sb.Append(b.gameObject.activeSelf ? '1' : '0');
        return sb.ToString();
    }

    // ---------------- 목록 만들기
    static TMP_Text SpTx(Transform root, string name)
    {
        if(root == null) return null;
        foreach(var t in root.GetComponentsInChildren<TMP_Text>(true)) if(t.name == name) return t;
        return null;
    }
    // 예전 '자동 사냥' 이름 → '가속' (2026-11-30 사용자 "패키지 이름도 바꿔야지": 자동 사냥 시간이 이제 가속 시간이라서)
    // 재화 이름 (2026-11-30 사용자): 회색 보석(광석) = 우주석 · 노란 보석(우주석) = 노랑 우주석 — 씬에 적힌 옛 이름을 화면에서만 바꿔요
    static string SpClean(string s) => (s ?? "").Replace("'", "").Replace("자동 사냥", "가속").Replace("자동사냥", "가속")
        .Replace("노랑 우주석", "\u0001").Replace("우주석", "\u0001").Replace("광석", "우주석").Replace("\u0001", "노랑 우주석").Trim();
    static bool SpActive(Transform t) { for(var p = t; p != null; p = p.parent) { if(!p.gameObject.activeSelf) { if(System.Array.IndexOf(SpPages, p.name) >= 0) return true; return false; } if(p.name == "Tabs") return true; } return true; }

    void SpBuild()
    {
        foreach(Transform ch in spContent) Destroy(ch.gameObject);
        var tabs = SpTabs; if(tabs == null) return;
        var page = tabs.Find(SpPages[spTab]);
        if(page == null) return;
        var c = PxBox("List", spContent, 0f, 0f, 360f, 2000f);
        float y = 14f;
        spJumpY.Clear(); spLastSecY = -1f;
        if(spTab == 0) {
            // 목록 묶음(Offers …)이 여러 개 — 켜진 묶음만 차례로 (shot_req_86: 첫 묶음이 원래 꺼진 '다이아 패키지'였어요)
            // 구역 띠는 그 아래에 실제 상품이 나올 때만 그려요 (2026-11-30 사용자 "제품 없으면 숨겨 줘": 다 산 '초보자 이벤트' 등 빈 띠가 남았어요)
            var content = page.Find("Viewport/Content");
            string pendingTitle = null;
            if(content != null) foreach(Transform grp in content) {
                if(!grp.gameObject.activeSelf) continue;
                foreach(Transform ch in grp) {
                    if(!ch.gameObject.activeSelf || ch.name.StartsWith("-")) continue;
                    if(ch.name == "Title_Tapered") { pendingTitle = SpClean(ch.GetComponentInChildren<TMP_Text>(true)?.text); continue; }
                    bool ad = ch.name == "No Ads Package", pk = !ad && ch.Find("Buy Button") != null;
                    if(!ad && !pk) continue;
                    if(pendingTitle != null) { y = SpSection(c, y, pendingTitle); pendingTitle = null; }
                    y = ad ? SpAdCard(c, ch, y) : SpPackage(c, ch, y);
                }
            }
        } else if(spTab == 1 && Tuning.Get("shop_equip_c", 1f) > 0f) {
            y = SpEquipC(c, page, y);
        } else {
            // 장비 · 사냥 · 재화: 원래 목록을 차례로 훑어요 — 구역 띠(Title_Tapered) · 칸(Text_Price) · 줄(Buy Button/Title_03)
            var items = new List<(int kind, Transform t, string head)>();   // 0 띠 · 1 칸 · 2 줄
            SpWalk(page, items);
            if(spTab == 2) {
                // 사냥: 다이아로 사기 / 바로 사기 로 나눠요
                var dia = items.FindAll(it => it.kind == 1 && SpDiaPrice(it.t) && !SpSpeedPerm(it.t));
                var won = items.FindAll(it => it.kind == 1 && !SpDiaPrice(it.t) && !SpSpeedPerm(it.t));
                if(dia.Count > 0) { y = SpSection(c, y, "2배 가속"); y = SpGrid(c, y, dia); }   // 2026-11-30 사용자 "이름도": 다이아로 사기 → 2배 가속
                if(won.Count > 0) { y = SpSection(c, y, "2.5배 가속"); y = SpGrid(c, y, won); }   // 현금 상품 = 2.5배 가속 (IAPManager)
            } else {
                var run = new List<(int kind, Transform t, string head)>();
                string pend = null;   // 띠는 상품이 나올 때만 (빈 구역 숨기기, 2026-11-30)
                foreach(var it in items) {
                    if(it.kind == 0) { if(run.Count > 0) { y = SpGrid(c, y, run); run.Clear(); } pend = it.head; continue; }
                    if(pend != null) { if(run.Count > 0) { y = SpGrid(c, y, run); run.Clear(); } y = SpSection(c, y, pend); pend = null; }
                    if(it.kind == 1) { run.Add(it); continue; }
                    if(run.Count > 0) { y = SpGrid(c, y, run); run.Clear(); }
                    y = SpRow(c, it.t, y);
                }
                if(run.Count > 0) y = SpGrid(c, y, run);
            }
        }
        y += 10f;
        c.sizeDelta = new Vector2(360 * K, y * K);
        spContent.sizeDelta = new Vector2(1080, y * K);
        SpDoJump();
        // (GameFontAll 안 불러요: 테두리가 지워져요)
    }

    void SpWalk(Transform t, List<(int kind, Transform t, string head)> items)
    {
        foreach(Transform ch in t) {
            if(!ch.gameObject.activeSelf) continue;
            if(ch.name.StartsWith("To Package") || ch.name.StartsWith("Popup")) continue;
            if(ch.name == "Title_Tapered") { items.Add((0, ch, SpClean(ch.GetComponentInChildren<TMP_Text>(true)?.text))); continue; }
            bool btn = ch.GetComponent<Button>() != null;
            if(btn && SpTx(ch, "Text_Price") != null) { items.Add((1, ch, null)); continue; }
            if(btn && SpTx(ch, "Title_03") != null) { items.Add((2, ch, null)); continue; }
            SpWalk(ch, items);
        }
    }
    // t 에서 item 까지 모두 켜져 있나 (item 위쪽은 안 봐요)
    static bool SpOnIn(Transform t, Transform item)
    {
        for(var p = t; p != null; p = p.parent) { if(!p.gameObject.activeSelf) return false; if(p == item) return true; }
        return true;
    }
    // 예전 영구 '게임 속도 2배' 상품은 더 안 팔아요 (2026-11-30 사용자: 2배 · 2.5배 모두 시간제로 · 산 사람은 2배 가속 100시간)
    static bool SpSpeedPerm(Transform item) => (SpTx(item, "Text_Name")?.text ?? "").Contains("속도") || (SpTx(item, "Text_Num")?.text ?? "").Contains("속도") || (SpTx(item, "Text_Num")?.text ?? "").ToUpperInvariant().Contains("SPEED");
    static bool SpDiaPrice(Transform item)
    {
        var gp = item.Find("Group_Price");
        if(gp == null) foreach(var tr in item.GetComponentsInChildren<Transform>(true)) if(tr.name == "Group_Price") { gp = tr; break; }
        if(gp == null) return !(SpTx(item, "Text_Price")?.text ?? "").Contains("원");
        foreach(var im in gp.GetComponentsInChildren<Image>(true)) if(im.sprite != null && im.sprite.name.Contains("Gem")) return true;
        return !(SpTx(item, "Text_Price")?.text ?? "").Contains("원");
    }
    // 상품 그림: Group_Price 밖의 아이콘 (Icon… · ItemIcon · Stone Image · Equip Image)
    static Image SpIcon(Transform item)
    {
        Image best = null; float area = 0f;
        foreach(var im in item.GetComponentsInChildren<Image>(true)) {
            if(im.sprite == null) continue;
            bool inPrice = false; for(var p = im.transform; p != null && p != item; p = p.parent) if(p.name == "Group_Price" || p.name.StartsWith("Buy")) { inPrice = true; break; }
            if(inPrice) continue;
            string n = im.name;
            if(!(n.StartsWith("Icon") || n.StartsWith("ItemIcon") || n.Contains("Image") && !n.StartsWith("Image_") || n.StartsWith("Equip"))) continue;
            float a = im.rectTransform.rect.width * im.rectTransform.rect.height;
            if(a > area) { area = a; best = im; }
        }
        return best;
    }

    float SpSection(Transform c, float y, string title)
    {
        if(string.IsNullOrEmpty(title)) return y;
        y += 4f;
        spLastSecY = y;
        Plate(c, "sh_sec", 24f, y, 312f, 26f, 0f);
        PxTextG(c, title, 180f, y + 13f, 13f, Hex("#ffd23f"), 1.4f);
        return y + 26f + 22f;   // 다음 카드 리본(-12)까지 여유
    }

    float SpAdCard(Transform c, Transform pk, float y)
    {
        float x = 14f, h = 92f, ix = x + 3f, iy = y + 3f;
        Plate(c, "sh_card", x, y, 332f, h, 4f);
        Image icon = null; foreach(var im in pk.GetComponentsInChildren<Image>(true)) if(im.sprite != null && im.sprite.name.Contains("AdBlock")) { icon = im; break; }
        var ii = PxAt("Icon", c, ix + 14f + 24f, iy + 10f + 24f, 48f, 48f).gameObject.AddComponent<Image>();
        ii.sprite = icon != null ? icon.sprite : null; ii.preserveAspect = true; ii.raycastTarget = false; if(ii.sprite == null) ii.color = Color.clear;
        PxTextG(c, "광고 차단", ix + 14f + 24f, iy + 66f, 12.5f, Color.white, 1.6f);
        PxTextG(c, "광고 시청 없이 광고 보상을", ix + 90f, iy + 14f + 8.1f, 12f, Color.white, 1.6f, TextAlignmentOptions.Left);
        PxTextG(c, "바로 받아요", ix + 90f, iy + 14f + 8.1f + 16.2f, 12f, Color.white, 1.6f, TextAlignmentOptions.Left);
        string price = SpClean(SpTx(pk, "Title_03")?.text);
        SpPrice(c, x + 332f - 3f - 12f - 92f, y + h - 3f - 10f - 30f, 92f, 30f, price, false, 13f);
        var b = pk.GetComponent<Button>();
        if(b != null) MdHit(c, x, y, 332f, h, () => SpBuy(b, SpInfoOne("광고 차단", price, icon != null ? icon.sprite : null, Hex("#3aa0ff"), "광고 차단", "구매함")));
        return y + h + 14f;
    }

    // 패키지 카드 (미리보기 A pkA)
    float SpPackage(Transform c, Transform pk, float y)
    {
        float x = 14f, h = 124f, ix = x + 3f, iy = y + 3f;
        Plate(c, "sh_card", x, y, 332f, h, 4f);
        // 리본 제목 (원래 리본 색)
        var rib = pk.Find("Title_Ribbon03");
        string title = SpClean(rib != null ? rib.GetComponentInChildren<TMP_Text>(true)?.text : "");
        if(!string.IsNullOrEmpty(title)) {
            float rw = MeasureG(title, 13.5f) + 44f;
            var ri = Plate(c, "sh_ribbon", 180f - rw / 2f, y - 12f, rw, 26f, 3f);
            var rimg = rib.GetComponent<Image>();
            if(rimg != null) { Color rc = rimg.color; rc = Color.Lerp(rc, Color.white, 0.15f); rc.a = 1f; ri.color = rc; }
            PxTextG(c, title, 180f, y + 1f, 13.5f, Color.white, 1.6f);
        }
        // 세일 별
        var sale = pk.Find("Label_Badge01_Red");
        if(sale != null && sale.gameObject.activeSelf) {
            var lines = SpClean(sale.GetComponentInChildren<TMP_Text>(true)?.text).Split('\n');
            string l1 = lines[0].Trim(), l2 = lines.Length > 1 ? lines[1].Trim() : "";
            if(l1.Contains("%")) {
                // 할인(80% 세일) = 빨간 동그라미
                Plate(c, "sh_sale", x - 12f, y - 14f, 44f, 44f, 0f);
                float f1 = Mathf.Min(11f, 11f * 36f / Mathf.Max(1f, MeasureG(l1, 11f)));
                PxTextG(c, l1, x - 12f + 22f, y - 14f + (l2.Length > 0 ? 17f : 22f), f1, Color.white, 1.6f);
                if(l2.Length > 0) PxTextG(c, l2, x - 12f + 22f, y - 14f + 29f, Mathf.Min(9.5f, 9.5f * 36f / Mathf.Max(1f, MeasureG(l2, 9.5f))), Color.white, 1.4f);
            } else {
                // 이름표(베스트 · 신규 유저 추천 · 빠른 성장 · 최고 혜택) = 왼쪽 위 금색 띠 (2026-11-28 사용자: 80% 할인이랑 디자인 다르게)
                string lb = l1;   // 둘째 줄 '세일'은 빼요 (이름표엔 안 어울려요)
                float lw = MeasureG(lb, 11f) + 18f;
                Plate(c, "sh_label", x - 4f, y - 9f, lw, 22f, 0f);
                PxTextG(c, lb, x - 4f + lw / 2f, y - 9f + 11f, 11f, Hex("#3a2400"));
            }
        }
        // 구성품 칸 (원래 칸 색 · 그림 · 수량 · '레전더리 확정' 띠)
        var chest = pk.Find("InnerBg/Group_Chest");
        var tiles = new List<Transform>();
        if(chest != null) foreach(Transform t in chest) if(t.gameObject.activeSelf && t.Find("Bg") != null) tiles.Add(t);
        float ts = 50f, gap = 10f, tot = tiles.Count * ts + Mathf.Max(0, tiles.Count - 1) * gap, tx0 = 180f - tot / 2f, ty = iy + 30f;
        for(int i = 0; i < tiles.Count; i++) SpTile(c, tiles[i], tx0 + i * (ts + gap), ty, ts);
        // 1회 한정
        var lim = pk.Find("Label_Ribbon_Hologram");
        string lt = SpClean(lim != null ? lim.GetComponentInChildren<TMP_Text>(true)?.text : "").Replace(" 판매", "");
        if(!string.IsNullOrEmpty(lt)) {
            float lw = MeasureG(lt, 9.5f) + 16f;
            Plate(c, "adc_chip", ix + 8f, y + h - 3f - 8f - 17f, lw, 17f, 0f);
            SpCenterV(PxTextG(c, lt, ix + 8f + lw / 2f, y + h - 3f - 8f - 8.5f, 9.5f, Hex("#cfd8ff")));   // 글씨가 칩 아래로 앉아 위가 넓어 보였어요 → 올려요 (2026-11-29 사용자)
        }
        // 남은 시간 (행성 클리어 패키지)
        var timer = pk.Find("BorderFrame_Oval46_Timer");
        if(timer != null && timer.gameObject.activeSelf) {   // activeInHierarchy 는 원래 탭이 꺼져 있어 늘 false
            string tt = SpClean(timer.GetComponentInChildren<TMP_Text>(true)?.text);
            if(!string.IsNullOrEmpty(tt)) PxTextG(c, tt, x + 332f - 3f - 10f, iy + 10f, 10f, Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Right);
        }
        // 값: 줄 그은 원래 값 → 금색 값 버튼
        string oldP = SpClean(pk.Find("Buy Button/Title_01") != null && pk.Find("Buy Button/Title_01").gameObject.activeSelf ? SpTx(pk.Find("Buy Button"), "Title_01")?.text : "");
        string newP = SpClean(SpTx(pk.Find("Buy Button"), "Title_03")?.text);
        float px = x + 332f - 3f - 10f - 86f, py = y + h - 3f - 7f - 28f;
        SpPrice(c, px, py, 86f, 28f, newP, false, 13f);
        if(!string.IsNullOrEmpty(oldP)) {
            PxTextG(c, "→", px - 6f, py + 14f, 12f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Right);
            PxTextG(c, oldP, px - 6f - 16f, py + 14f, 11f, Hex("#ff8a8a"), 0f, TextAlignmentOptions.Right).characterSpacing = Tuning.Get("shop_price_cspace", 4f);
            float ow = MeasureG(oldP, 11f) + Mathf.Max(0, oldP.Length - 1) * 11f * Tuning.Get("shop_price_cspace", 4f) / 100f;   // 글꼴에 취소선이 안 나와서 선을 직접 (shot_req_86) · 넓힌 글자 사이만큼 더
            var line = PxBox("Strike", c, px - 6f - 16f - ow, py + 14f - 0.75f, ow, 1.5f).gameObject.AddComponent<Image>();
            line.color = Hex("#ff8a8a"); line.raycastTarget = false;
        }
        var b = pk.GetComponent<Button>();
        if(b != null) MdHit(c, x, y, 332f, h, () => SpBuy(b, SpInfoTiles(title, newP, chest)));
        return y + h + 20f;
    }

    void SpTile(Transform c, Transform t, float x, float y, float s)
    {
        var bgi = t.Find("Bg")?.GetComponent<Image>();
        var tile = Plate(c, "sh_tile", x, y, s, s, 0f);
        if(bgi != null) { var tc = bgi.color; tc.a = 1f; tile.color = tc; }
        Image icon = null;
        foreach(var im in t.GetComponentsInChildren<Image>(true)) {
            if(im.sprite == null) continue;
            string n = im.name;
            if(n == "ItemIcon" || n == "Stone Image" || n == "EquipImage" || n.StartsWith("Icon")) { icon = im; break; }
        }
        bool speed = t.name.Contains("AutoAttack");   // 예전 자동 사냥 칸 = 이제 2.5배 가속 (2026-11-30 사용자 "자동 사냥 있는 패키지들 다 바꿔야 해" → "2.5배로")
        if(icon != null || speed) {
            var ii = PxAt("Icon", c, x + s / 2f, y + s / 2f, s * 0.66f, s * 0.66f).gameObject.AddComponent<Image>();
            ii.sprite = speed ? Skin("Icon_Timer") : icon.sprite; ii.preserveAspect = true; ii.raycastTarget = false; ii.color = speed ? Color.white : SpIconColor(icon.color);
        }
        // 수량 (칸 바로 아래 글)
        string amt = "";
        foreach(Transform ch in t) { var tx = ch.GetComponent<TMP_Text>(); if(tx != null && ch.gameObject.activeSelf) { amt = SpClean(tx.text); break; } }
        if(!string.IsNullOrEmpty(amt)) PxTextG(c, amt, x + s - 3f, y + s - 10f, 10.5f, Color.white, 1.4f, TextAlignmentOptions.Right);   // 3px 위로 (2026-11-28 사용자: 개수 표시가 좀 낮아)
        // '레전더리 확정' 띠 (원래 Image 아래 글)
        var tagT = t.Find("Image");
        var tagTx = tagT != null && tagT.gameObject.activeSelf ? tagT.GetComponentInChildren<TMP_Text>(true) : null;
        if(speed || (tagTx != null && !string.IsNullOrEmpty(tagTx.text))) {
            string tg = speed ? "2.5배 가속" : SpClean(tagTx.text);
            float tw = MeasureG(tg, 8f) + 10f;
            Plate(c, "sh_tag_red", x + s / 2f - tw / 2f, y - 6f, tw, 13f, 0f);
            PxTextG(c, tg, x + s / 2f, y - 6f + 6.5f, 8f, Color.white, 1f);
        }
    }

    // 원래 장비 그림은 검은 실루엣(색 #000) → 본래 색으로 (2026-11-29 shot_req_92: 장비 지원 패키지 칸이 검게 나왔어요)
    static Color SpIconColor(Color c) => c.r + c.g + c.b < 0.15f ? new Color(1f, 1f, 1f, c.a) : c;

    // 값 버튼: 원 = 금색 · 다이아 = 파랑 + 다이아 그림
    void SpPrice(Transform c, float x, float y, float w, float h, string price, bool dia, float fs)
    {
        Plate(c, dia ? "sh_btn_blue" : "ad_btn_gold", x, y, w, h, 4f);
        if(dia) {
            float tw = MeasureG(price, fs), x0 = x + w / 2f - (14f + 3f + tw) / 2f;
            var gi = PxAt("Gem", c, x0 + 7f, y + h / 2f, 14f, 14f).gameObject.AddComponent<Image>();
            gi.sprite = Skin("ItemIcon_Gem_Diamond_Purple"); gi.preserveAspect = true; gi.raycastTarget = false;
            PxTextG(c, price, x0 + 17f, y + h / 2f, fs, Color.white, 1.6f, TextAlignmentOptions.Left).characterSpacing = Tuning.Get("shop_price_cspace", 4f);
        } else PxTextG(c, price, x + w / 2f, y + h / 2f, fs, Color.white, 1.6f).characterSpacing = Tuning.Get("shop_price_cspace", 4f);   // 값 글자 사이 (2026-11-28 사용자: 원화 숫자가 너무 붙어 있어요)
    }

    // 칸 3개씩 (미리보기 cellA)
    float SpGrid(Transform c, float y, List<(int kind, Transform t, string head)> run)
    {
        float w = 106f, h = 110f;   // 100 → 110: 시간 글씨와 값 버튼 사이 여백 (2026-11-28 사용자: 10분 · 150 사이가 너무 붙어 있어요)
        for(int i = 0; i < run.Count; i++) {
            var it = run[i].t;
            float x = 14f + (i % 3) * (w + 7f), cy = y + (i / 3) * (h + 8f);
            // 표시(베스트 · 세일중 · BEST): 상품 안에서 켜져 있는지만 봐요 — 원래 탭 내용은 꺼져 있어서 activeInHierarchy 는 늘 false 였어요 (shot_req_91)
            var tv = SpTx(it, "Text_Value");
            string tag = tv != null && SpOnIn(tv.transform, it) ? SpClean(tv.text) : "";
            Plate(c, string.IsNullOrEmpty(tag) ? "sh_cell" : "sh_card_gold", x, cy, w, h, 4f);
            var icon = SpIcon(it);
            bool speedTab = spTab == 2;   // 가속 탭: 원래 칼 그림(자동 공격) 대신 노란 스톱워치 (2026-11-30 사용자 "아이콘도 바꿔 줘")
            if(icon != null || speedTab) {
                var ii = PxAt("Icon", c, x + w / 2f, cy + 3f + 26f, 36f, 36f).gameObject.AddComponent<Image>();
                ii.sprite = speedTab ? Skin("Icon_Timer") : icon.sprite; ii.preserveAspect = true; ii.raycastTarget = false; ii.color = speedTab ? Color.white : SpIconColor(icon.color);
            }
            string name = SpClean(SpTx(it, "Text_Name")?.text);
            string num = SpClean(SpTx(it, "Text_Num")?.text);
            // 자동 사냥: 이름("자동사냥 1시간")에서 시간만 크게
            if(!string.IsNullOrEmpty(name) && name.StartsWith("가속")) { num = name.Replace("가속", "").Trim(); name = SpDiaPrice(it) ? "2배 가속" : "2.5배 가속"; }   // 자동 사냥 시간 = 이제 2배 가속 시간 (2026-11-30)
            // 이름이 있고 수량 글이 영어뿐이면(게임 속도 2배 + "SPEED") 이름을 크게 하나만 (shot_req_91: SPEED 가 값 버튼에 겹쳤어요)
            if(!string.IsNullOrEmpty(name) && System.Text.RegularExpressions.Regex.IsMatch(num ?? "", @"^[A-Za-z\s]*$")) { num = name.Replace("게임 ", ""); name = ""; }
            if(!string.IsNullOrEmpty(name)) PxTextG(c, name, x + w / 2f, cy + 3f + 49f, 10.5f, Hex("#cfd8ff"));
            PxTextG(c, num, x + w / 2f, cy + 3f + (string.IsNullOrEmpty(name) ? 55f : 62f), 13.5f, Color.white, 1.6f);
            string price = SpClean(SpTx(it, "Text_Price")?.text);
            SpPrice(c, x + 7f, cy + h - 3f - 7f - 24f, w - 14f, 24f, price, SpDiaPrice(it), 12f);
            if(!string.IsNullOrEmpty(tag)) {
                float tw = MeasureG(tag, 10f) + 14f;
                Plate(c, "sh_corner", x - 3f, cy - 3f, tw, 18f, 0f);
                PxTextG(c, tag, x - 3f + tw / 2f, cy - 3f + 9f, 10f, Color.white, 1.4f);
            }
            var b = it.GetComponent<Button>();
            string lbl = spTab == 2 ? (num.Contains("속도") ? "게임 속도 2배" : SpDiaPrice(it) ? "2배 가속" : "2.5배 가속") : (icon != null && icon.sprite != null && (icon.sprite.name.Contains("Coin") || icon.sprite.name.Contains("Gold")) ? "골드" : icon != null && icon.sprite != null && (icon.sprite.name.Contains("Gem") || icon.sprite.name.Contains("Diamond")) ? "다이아" : "노랑 우주석");
            if(!spJumpY.ContainsKey(lbl)) spJumpY[lbl] = spLastSecY >= 0f ? spLastSecY : cy - 20f;   // 그 재화 칸이 처음 나오는 구역 띠
            string amt = num.Contains("속도") ? "구매함" : "+" + num;
            string pr = SpDiaPrice(it) ? "다이아 " + price : price;
            Sprite isp = spTab == 2 ? Skin("Icon_Timer") : icon != null ? icon.sprite : null;
            if(b != null) MdHit(c, x, cy, w, h, () => SpBuy(b, SpInfoOne(lbl + " " + num, pr, isp, Hex("#2c3570"), lbl, amt)));
        }
        int rows = (run.Count + 2) / 3;
        return y + rows * (h + 8f) + 10f;
    }

    // ---------------- 장비 탭 C (2026-11-29 사용자 "C 로" — previews/used/shop_equip_C_single.png, shop_equip_preview.js 의 C)
    //  장비 지원 패키지 = 금색 테두리 카드 (원래 리본 색 · 오른쪽 위 '유니크 이상 확정' · 구성품 칸 · 1회 한정 · 금색 값)
    //  장비 뽑기 = 줄 332 × 70: 왼쪽 장비 색 띠 · 빛나는 그림 52 · 이름 14 + 수량 12 금색 · 등급 칩(원래 글에 있는 등급만) · 금색 값 88 × 32 · 간격 8
    //  원래 장비 그림은 검은 실루엣(색 #000) → 흰색으로 (그림 본래 색)
    static string SpEquipColor(string sprite)
    {
        string n = (sprite ?? "").ToLowerInvariant();
        if(n.StartsWith("ring")) return "#ff7ad9";
        if(n.StartsWith("necklace")) return "#7ad9ff";
        if(n.StartsWith("material")) return "#ffd23f";
        if(n.StartsWith("shield")) return "#7dff9a";
        if(n.StartsWith("book")) return "#c08bff";
        return "#9fb0d8";
    }
    // 칩·띠 안 글씨: 칸이 아니라 실제 그려진 글자 모양(textBounds)의 가운데를 칸 가운데에 (2026-11-29 사용자: "얘네 너무 중간 위치가 아니야")
    //  글꼴마다 글자 위아래 여백이 달라서 고정 숫자(-1.5)로 옮기면 칸마다 어긋났어요. shop_chip_text_dy = 그 뒤 더 옮길 값(px, 기본 0)
    float SpChipDy => 0f;
    TMP_Text SpCenterV(TMP_Text t)
    {
        if(t == null) return t;
        t.ForceMeshUpdate();
        var b = t.textBounds;
        if(b.size.y > 0.01f) t.rectTransform.anchoredPosition -= new Vector2(0f, b.center.y);
        t.rectTransform.anchoredPosition += new Vector2(0f, -Tuning.Get("shop_chip_text_dy", 0f) * K);
        return t;
    }

    float SpEquipC(Transform c, Transform page, float y)
    {
        var items = new List<(int kind, Transform t, string head)>();
        SpWalk(page, items);
        var support = items.FindAll(it => it.kind == 2 && it.t.name.Contains("Package"));
        var gachas = items.FindAll(it => it.kind == 2 && !it.t.name.Contains("Package"));
        if(softCircle == null) { softCircle = MakeHalo(128); softLine = MakeSoftLine(); dotSprite = MakeDot(32); smallRound = MakeRounded(32, 9); }
        if(support.Count > 0) {
            y = SpSection(c, y, "장비 지원");
            foreach(var it in support) y = SpSupport(c, it.t, y);
        }
        if(gachas.Count > 0) {
            y = SpSection(c, y, "장비 뽑기") - 14f;   // 줄 카드엔 리본이 없어서 띠 아래 여유를 줄여요
            foreach(var it in gachas) y = SpGachaRow(c, it.t, y);
        }
        return y;
    }

    float SpSupport(Transform c, Transform pk, float y)
    {
        float x = 14f, h = 132f, ix = x + 3f, iy = y + 3f;
        Plate(c, "sh_card_goldbd", x, y, 332f, h, 4f);
        var rib = pk.Find("Title_Ribbon03");
        string title = SpClean(rib != null ? rib.GetComponentInChildren<TMP_Text>(true)?.text : "");
        if(!string.IsNullOrEmpty(title)) {
            float rw = MeasureG(title, 13.5f) + 44f;
            var ri = Plate(c, "sh_ribbon", 180f - rw / 2f, y - 12f, rw, 26f, 3f);
            var rimg = rib.GetComponent<Image>();
            if(rimg != null) { Color rc = Color.Lerp(rimg.color, Color.white, 0.15f); rc.a = 1f; ri.color = rc; }
            PxTextG(c, title, 180f, y + 1f, 13.5f, Color.white, 1.6f);
        }
        // '유니크 이상 확정' (원래 '*유니크 이상 확정' 글)
        string guar = "";
        foreach(var t in pk.GetComponentsInChildren<TMP_Text>(true)) { string s = SpClean(t.text); if(s.Contains("확정") && !s.Contains("<")) { guar = s.Replace("*", "").Trim(); break; } }
        if(!string.IsNullOrEmpty(guar)) {
            float gw = MeasureG(guar, 9.5f) + 16f;
            Plate(c, "sh_badge_red", x + 332f - 3f - 10f - gw, iy + 6f, gw, 18f, 0f);
            SpCenterV(PxTextG(c, guar, x + 332f - 3f - 10f - gw / 2f, iy + 6f + 9f, 9.5f, Color.white, 1.6f));
        }
        // 구성품 칸 52 (원래 칸 색 · 그림 · 수량)
        var chest = pk.Find("InnerBg/Group_Chest");
        var tiles = new List<Transform>();
        if(chest != null) foreach(Transform t in chest) if(t.gameObject.activeSelf && t.Find("Bg") != null) tiles.Add(t);
        float ts = 52f, gap = 8f, tot = tiles.Count * ts + Mathf.Max(0, tiles.Count - 1) * gap, tx0 = 180f - tot / 2f;
        for(int i = 0; i < tiles.Count; i++) {
            SpTile(c, tiles[i], tx0 + i * (ts + gap), iy + 32f, ts);
        }
        // 1회 한정 · 값
        var lim = pk.Find("Label_Ribbon_Hologram");
        string lt = SpClean(lim != null && lim.gameObject.activeSelf ? lim.GetComponentInChildren<TMP_Text>(true)?.text : "").Replace(" 판매", "");
        if(!string.IsNullOrEmpty(lt)) {
            float lw = MeasureG(lt, 9.5f) + 16f;
            Plate(c, "adc_chip", ix + 10f, y + h - 3f - 9f - 17f, lw, 17f, 0f);
            SpCenterV(PxTextG(c, lt, ix + 10f + lw / 2f, y + h - 3f - 9f - 8.5f, 9.5f, Hex("#cfd8ff")));
        }
        string price = SpClean(SpTx(pk.Find("Buy Button"), "Title_03")?.text);
        SpPrice(c, x + 332f - 3f - 10f - 92f, y + h - 3f - 8f - 30f, 92f, 30f, price, false, 13f);
        var b = pk.GetComponent<Button>();
        if(b != null) MdHit(c, x, y, 332f, h, () => SpBuy(b, SpInfoTiles(title, price, chest)));
        return y + h + 16f;
    }

    float SpGachaRow(Transform c, Transform it, float y)
    {
        float x = 14f, h = 70f, ix = x + 3f, iy = y + 3f;
        Plate(c, "sh_card", x, y, 332f, h, 4f);
        // 그림 (구성품 칸의 장비 그림)
        Image icon = null; string qty = "";
        var chest = it.Find("InnerBg/Group_Chest");
        if(chest != null) foreach(Transform t in chest) {
            if(!t.gameObject.activeSelf || t.Find("Bg") == null) continue;
            var ic = t.Find("ItemIcon"); if(ic != null) icon = ic.GetComponent<Image>();
            foreach(Transform ch in t) { var tx = ch.GetComponent<TMP_Text>(); if(tx != null) { qty = SpClean(tx.text).Replace("x", "×"); break; } }
            break;
        }
        Color col = Hex(SpEquipColor(icon != null && icon.sprite != null ? icon.sprite.name : ""));
        // 왼쪽 색 띠
        // 왼쪽 색 막대: 카드 안쪽에 들어간 둥근 막대 (2026-11-29 사용자: 띠가 이상해 — 네모 띠가 둥근 모서리 밖으로 튀어나왔어요)
        var strip = PxBox("Strip", c, ix + 6f, iy + 12f, 5f, h - 6f - 24f).gameObject.AddComponent<Image>();
        strip.sprite = MapSprite("up_strip"); strip.type = Image.Type.Sliced; strip.pixelsPerUnitMultiplier = 1f; strip.color = col; strip.raycastTarget = false;
        // 빛 + 그림
        float gx = ix + 16f + 26f, gy = iy + 6f + 26f;
        var glow = PxAt("Glow", c, gx, gy, 64f, 64f).gameObject.AddComponent<Image>();
        glow.sprite = MapSprite("sh_glow"); glow.raycastTarget = false; var gc = col; gc.a = 0.7f; glow.color = gc;
        if(icon != null) {
            var ii = PxAt("Icon", c, gx, gy, 52f, 52f).gameObject.AddComponent<Image>();
            ii.sprite = icon.sprite; ii.preserveAspect = true; ii.raycastTarget = false; ii.color = Color.white;   // 검은 실루엣 → 본래 색
        }
        // 이름 + 수량
        var rib = it.Find("Title_Ribbon03");
        string name = SpClean(rib != null ? rib.GetComponentInChildren<TMP_Text>(true)?.text : "");
        PxTextG(c, name, ix + 80f, iy + 11f + 8.4f, 14f, Color.white, 1.6f, TextAlignmentOptions.Left);
        if(!string.IsNullOrEmpty(qty)) PxTextG(c, qty, ix + 80f + MeasureG(name, 14f) + 5f, iy + 11f + 9.4f, 12f, Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Left);
        // 등급 칩: 원래 글(Force(Number))에 나오는 등급만
        string gtext = "";
        foreach(var t in it.GetComponentsInChildren<TMP_Text>(true)) if(t.name.StartsWith("Force")) gtext += " " + System.Text.RegularExpressions.Regex.Replace(t.text ?? "", "<[^>]+>", "");
        (string g, string hex)[] grades = { ("에픽", "#c060ff"), ("유니크", "#ffd23f"), ("레전더리", "#ff5a4a") };
        float cx = ix + 80f;
        foreach(var (g, hex) in grades) {
            if(!gtext.Contains(g)) continue;
            float cw = MeasureG(g, 9f) + 14f;
            Plate(c, "sh_gchip", cx, iy + 38f, cw, 16f, 0f).color = Hex(hex);
            SpCenterV(PxTextG(c, g, cx + cw / 2f, iy + 38f + 8f, 9f, Hex(hex)));
            cx += cw + 4f;
        }
        string price = SpClean(SpTx(it.Find("Buy Button"), "Title_03")?.text);
        SpPrice(c, x + 332f - 3f - 10f - 88f, iy + 18f, 88f, 32f, price, false, 13f);
        var b = it.GetComponent<Button>();
        Sprite gsp = icon != null ? icon.sprite : null; Color gbg = col * 0.6f; gbg.a = 1f;
        if(b != null) MdHit(c, x, y, 332f, h, () => SpBuy(b, SpInfoOne(name, price, gsp, gbg, name, SpAmount(qty))));
        return y + h + 8f;
    }

    // 줄 (미리보기 rowA): 그림 · 이름 · 설명 · 금색 값
    float SpRow(Transform c, Transform it, float y)
    {
        float x = 14f, h = 58f, ix = x + 2.5f, iy = y + 2.5f;
        // 이름 = Title_Ribbon03 글 또는 가장 긴 한국어 글 (값 · 한정 · 확정 글 빼고)
        string name = "", sub = "";
        var rib = it.Find("Title_Ribbon03");
        if(rib != null) name = SpClean(rib.GetComponentInChildren<TMP_Text>(true)?.text);
        foreach(var t in it.GetComponentsInChildren<TMP_Text>(true)) {
            string s = SpClean(t.text);
            if(s.Length == 0 || s.Contains("원") || t.name.StartsWith("Title_0")) continue;
            if(s.Contains("확정") || s.Contains("한정")) { if(sub.Length == 0 || s.Contains("확정")) sub = s.Replace("*", "").Replace(" 판매", ""); continue; }
            if(name.Length == 0 && !s.Contains("<")) name = s;
        }
        bool once = false; foreach(var t in it.GetComponentsInChildren<TMP_Text>(true)) if(SpClean(t.text).Contains("한정")) once = true;
        Plate(c, once ? "sh_card_gold" : "sh_cell", x, y, 332f, h, 4f);
        var icon = SpIcon(it);
        Plate(c, "sh_iconbox", ix + 8f, iy + 7f, 40f, 40f, 0f);
        if(icon != null) {
            var ii = PxAt("Icon", c, ix + 8f + 20f, iy + 7f + 20f, 30f, 30f).gameObject.AddComponent<Image>();
            ii.sprite = icon.sprite; ii.preserveAspect = true; ii.raycastTarget = false; ii.color = SpIconColor(icon.color);
        }
        PxTextG(c, name, ix + 58f, iy + 9f + 8.4f, 13.5f, Color.white, 1.6f, TextAlignmentOptions.Left);
        if(!string.IsNullOrEmpty(sub)) PxTextG(c, sub, ix + 58f, iy + 31f + 6.2f, 10f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        string price = SpClean(SpTx(it, "Title_03")?.text);
        SpPrice(c, x + 332f - 2.5f - 8f - 86f, iy + 11f, 86f, 32f, price, false, 13f);
        var b = it.GetComponent<Button>();
        Sprite rsp = icon != null ? icon.sprite : null;
        if(b != null) MdHit(c, x, y, 332f, h, () => SpBuy(b, SpInfoOne(name, price, rsp, Hex("#2c3570"), name, "구매함")));
        return y + h + 10f;
    }
}
