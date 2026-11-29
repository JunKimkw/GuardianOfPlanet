using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 도감 A안 (2026-11-28 사용자 "A 좋은데 검은 막대가 대각선인 게 싫어" = previews/coll2.png, tools/ui_preview/coll_preview.js 의 A)
// - 원래 도감 창(Canvas/Tabs Above Buttons/Collection)은 켜 둔 채 배경·목록·지붕·뒤로 버튼만 숨기고, 밑에서 올라오는 판(정보·뽑기 창과 같은 판)을 얹어요
//   다이아 보상 창(Reward Tab)은 그대로 위에 떠요
// - 위: 수집(찾은 수) 막대 · 등급 수 · 받을 다이아 · 탭(전체/일반/보스), 아래: 원래 도감 칸 4열 (스크롤)
//   칸 = 원래 칸(CollectionData)의 그림·색·별·배지·처치 막대를 그대로 읽어서 줄여 그려요. 아래 띠는 없어요 (대각선 띠 · 곧은 띠 모두 뺐어요)
// - 좌표 = 미리보기 게임 단위 (1080 × 2048, 아래 메뉴 180 위에서 끝). collection_sheet 0 이면 원래 창
public partial class RemasterUI
{
    const float CoH = 2048f, CoBot = 180f;
    // 판 윗선 (미리보기 기준 200). 2026-11-28 사용자 "도감을 전체 화면으로": collection_full 1 이면 화면 맨 위(노치 아래)까지 → 칸 목록이 길어져요
    float coT = 200f;
    GameObject coPage;
    RectTransform coLayer, coRoot, coContent;
    ScrollRect coScroll;
    float coBuiltAt;
    string coKey;
    float coNext;
    int coTab;
    readonly List<CanvasGroup> coHidden = new List<CanvasGroup>();
    readonly Dictionary<string, Sprite> coSpr = new Dictionary<string, Sprite>();
    static readonly int[] CoReward = { 20, 40, 75, 100, 150, 300 };

    void UpdateCollectionSheet()
    {
        bool on = Tuning.Get("collection_sheet", 1f) > 0f;
        if(coPage == null) { coPage = GenFindPage("Collection", "Tabs Above Buttons"); if(coPage == null) return; }
        if(!on || !coPage.activeInHierarchy) {
            if(coLayer != null) { Destroy(coLayer.gameObject); coLayer = null; coRoot = null; coKey = null; }
            if(!on) foreach(var cg in coHidden) if(cg != null) { cg.alpha = 1f; cg.blocksRaycasts = true; }
            return;
        }
        var cm = CollectionManager.Instance;
        if(cm == null || cm.CollectionDatas == null || cm.CollectionDatas.Count == 0) return;
        if(coLayer == null) CoMakeLayer();
        if(Time.unscaledTime < coNext) return;
        coNext = Time.unscaledTime + 0.5f;
        // 2026-11-28 점검: 처치 수가 바뀔 때마다(뒤에서 계속 싸우니 0.5초마다) 판을 통째로 다시 만들어 스크롤이 끊겼어요
        //  → 등급·보상이 바뀌면 바로, 처치 수만 바뀌면 3초에 한 번 + 손가락을 떼고 스크롤이 멈췄을 때만
        string core = coTab + "_" + string.Join(",", cm.CollectionDatas.Select(c => c == null ? "-" : (int)c.grade + ":" + string.Join("", c.EarnDiamond)));
        string key = core + "|" + string.Join(",", cm.CollectionDatas.Select(c => c == null ? "-" : c.Killed_Num.ToString()));
        if(key == coKey) return;
        bool coreChanged = coKey == null || !coKey.StartsWith(core + "|");
        bool still = Input.touchCount == 0 && !Input.GetMouseButton(0) && (coScroll == null || coScroll.velocity.sqrMagnitude < 1f);
        if(coreChanged || (still && Time.unscaledTime - coBuiltAt >= 3f)) { coKey = key; coBuiltAt = Time.unscaledTime; CoBuild(); }
    }

    // 원래 판 그림 (장면에서 쓰는 그림을 이름으로)
    Sprite CoS(string name)
    {
        if(coSpr.TryGetValue(name, out var s)) return s;
        s = Skin(name);
        if(s == null) foreach(var im in FindObjectsByType<Image>(FindObjectsInactive.Include)) if(im != null && im.sprite != null && im.sprite.name == name) { s = im.sprite; break; }
        coSpr[name] = s;
        return s;
    }

    void CoMakeLayer()
    {
        var host = (RectTransform)coPage.transform;
        foreach(var n in new[] { "Background", "Scroll View", "Top", "Button_Back" }) {
            var t = host.Find(n); if(t == null) continue;
            var cg = t.GetComponent<CanvasGroup>(); if(cg == null) cg = t.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.blocksRaycasts = false;
            if(!coHidden.Contains(cg)) coHidden.Add(cg);
        }
        coLayer = Stretch("CollectionSheet", host);
        var reward = host.Find("Reward Tab");
        coLayer.SetSiblingIndex(reward != null ? reward.GetSiblingIndex() : host.childCount - 1);   // 다이아 보상 창보다 아래
        var dim = Stretch("Dim", coLayer);
        dim.offsetMin = new Vector2(0f, CoBot);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(CoClose);
        float hc = host.rect.height > 0f ? host.rect.height : CoH, wc = host.rect.width > 0f ? host.rect.width : 1080f;
        if(Tuning.Get("collection_full", 1f) > 0f) {
            // 2026-11-28 사용자 "좌우·아래 여백이 있어, 높이를 살짝 낮추든 완전 전체 화면이든": 가로는 꽉 (배율 = 화면 폭 ÷ 1080, 1 보다 커도 돼요)
            //  위는 노치 + 자원 바 아래까지 (collection_top_gap px, 기본 60) — 다른 창처럼 위에 자원 바가 보여요
            GenSafe(hc, out float safeTop, out _);
            float sw = wc / 1080f;
            coT = CoH - (hc - safeTop) / sw + Tuning.Get("collection_top_gap", 60f) * 3f;
        } else coT = 200f;
        coRoot = Rect("Sheet", coLayer, new Vector2(1080f, CoH - coT), Vector2.zero);
        coRoot.anchorMin = coRoot.anchorMax = new Vector2(0.5f, 0f);
        coRoot.pivot = new Vector2(0.5f, 0f);
        float s = Mathf.Min(1f, (hc - 20f) / (CoH - coT), wc / 1080f);
        if(Tuning.Get("collection_full", 1f) > 0f) s = wc / 1080f;   // 가로 꽉
        coKey = null; coContent = null;
        StartCoroutine(SlideIn(coRoot, s));   // 아래에서 올라와요 (모든 창)
    }

    // [개발] 도감 채우기 (2026-11-28 사용자: 도감 테스트하게 채우는 버튼): 누를 때마다 모든 몬스터를 무작위 등급(? ~ S) + 다음 등급까지 무작위 진행으로
    //  그 등급까지 보상은 '받을 보상'으로 쌓여요 → 위 '받기'로 한 번에 받아요 (되돌릴 수 없어요 — 개발용)
    public void DebugFillCollection()
    {
        var cm = CollectionManager.Instance;
        if(cm == null || cm.CollectionDatas == null) return;
        foreach(var c in cm.CollectionDatas) {
            if(c == null || c.RequiredNumberForGrade == null || c.RequiredNumberForGrade.Count < 6) continue;
            int g = Random.Range(0, 7);
            int kills = 0;
            for(int i = 0; i < g; i++) kills += c.RequiredNumberForGrade[i];
            if(g < 6) kills += Random.Range(0, c.RequiredNumberForGrade[g]);
            c.Killed_Num = kills;
            if(c.EarnDiamond != null) for(int j = 0; j < c.EarnDiamond.Length; j++) c.EarnDiamond[j] = 0;   // 다시 받을 수 있게 (받기 버튼 시험용)
            c.checkEarnDiamond();
            c.ChangeGrade();
        }
        cm.checkCollectionGUI();
        coKey = null; coNext = 0f;
        Toast("[개발] 도감을 무작위로 채웠어요", Color.white);
    }

    // 쌓인 도감 보상을 한 번에 (등급마다 20·40·75·100·150·300 다이아). 원래 보상 창(보 상 · N개)을 한 번 띄워요
    void CoClaimAll()
    {
        var cm = CollectionManager.Instance;
        if(cm == null) return;
        int sum = 0;
        foreach(var c in cm.CollectionDatas) {
            if(c == null || c.EarnDiamond == null) continue;
            for(int j = 0; j < c.EarnDiamond.Length && j < CoReward.Length; j++) if(c.EarnDiamond[j] == 1) { sum += CoReward[j]; c.EarnDiamond[j] = 2; }
        }
        if(sum <= 0) return;
        cm.EarnDiamond(sum);   // 다이아 지급 + 원래 보상 창 (도감 판 위에 떠요)
        cm.checkCollectionGUI();   // 빨간 점 바로 끄기
        coKey = null; coNext = 0f;
    }

    // [개발] 한 등급씩 (L 키와 같아요, 2026-11-28 사용자: 도감 다이아가 점점 느는 걸 시험해 보고 싶어요)
    //  누를 때마다 모든 몬스터가 다음 등급까지 처치 수를 채워요 → 받을 다이아가 등급마다 20·40·75·100·150·300 씩 쌓여요
    public void DebugCollectionStep()
    {
        var cm = CollectionManager.Instance;
        if(cm == null || cm.CollectionDatas == null) return;
        int up = 0;
        foreach(var c in cm.CollectionDatas) {
            if(c == null || c.RequiredNumberForGrade == null || c.RequiredNumberForGrade.Count < 6 || c.grade == CollectionData.Grade.Master) continue;
            int g = (int)c.grade, need = 0;
            for(int i = 0; i <= g; i++) need += c.RequiredNumberForGrade[i];
            c.Killed_Num = Mathf.Max(c.Killed_Num, need);
            c.checkEarnDiamond();
            c.ChangeGrade();
            up++;
        }
        cm.checkCollectionGUI();
        coKey = null; coNext = 0f;
        Toast(up > 0 ? $"[개발] 도감 {up}마리 +1 등급" : "[개발] 모두 S 등급이에요", Color.white);
    }

    void CoClose()
    {
        if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
        var back = coPage != null ? coPage.transform.Find("Button_Back") : null;   // 원래 뒤로 버튼 그대로
        var b = back != null ? back.GetComponent<Button>() : null;
        if(b != null) b.onClick.Invoke(); else if(coPage != null) coPage.SetActive(false);
    }

    // ---- 게임 단위 그리기 (parent 왼쪽 위 기준, y 는 아래로 +)
    static RectTransform CoRect(RectTransform parent, float x, float y, float w, float h)
    {
        var rt = new GameObject("E", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(x, -y);
        return rt;
    }
    static Image CoImg(RectTransform parent, Sprite s, float x, float y, float w, float h, Color c, bool aspect = false)
    {
        var im = CoRect(parent, x, y, w, h).gameObject.AddComponent<Image>();
        im.sprite = s; im.color = s != null ? c : Color.clear; im.raycastTarget = false; im.preserveAspect = aspect;
        if(aspect) { var rt = im.rectTransform; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition += new Vector2(w / 2f, -h / 2f); }   // 비율 맞춘 그림은 칸 가운데 (기준점이 왼쪽 위면 왼쪽 위에 붙어요)
        if(s != null && !aspect && s.border.sqrMagnitude > 0f) { im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; }
        return im;
    }
    TextMeshProUGUI CoTx(RectTransform parent, string s, float x, float y, float size, Color c, int align = 0, bool outline = true)
    {
        float w = 1000f, h = size * 1.4f;
        var rt = CoRect(parent, align == 0 ? x - w / 2f : align == 1 ? x : x - w, y - h / 2f, w, h);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = MapFont(); t.text = s; t.fontSize = size; t.richText = true;
        t.alignment = align == 0 ? TextAlignmentOptions.Midline : align == 1 ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
        GameFont(t, outline);
        t.color = c;
        return t;
    }
    void CoHit(RectTransform parent, float x, float y, float w, float h, UnityEngine.Events.UnityAction act)
    {
        var rt = CoRect(parent, x, y, w, h);
        rt.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
        rt.gameObject.AddComponent<Button>().onClick.AddListener(() => { if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX(); act(); });
    }
    static Sprite CoChildSprite(Component c, string path, out Color col)
    {
        var t = c.transform.Find(path); var im = t != null ? t.GetComponent<Image>() : null;
        col = im != null ? im.color : Color.white;
        return im != null ? im.sprite : null;
    }

    void CoBuild()
    {
        var cm = CollectionManager.Instance;
        float scrollY = coContent != null ? coContent.anchoredPosition.y : 0f;
        for(int i = coRoot.childCount - 1; i >= 0; i--) Destroy(coRoot.GetChild(i).gameObject);
        coContent = null;
        var root = coRoot;
        float T = coT;
        // 판 · 손잡이 · 제목 · 닫기 — 증강·원정 창과 같은 모양 (2026-11-28 사용자 "도감도 색깔 맞춰 주고, UI 가 다른 애들이랑 달라")
        //  (단위 = 미리보기 px × 3. 예전: 밝은 파랑 판 #0796f8 · 빨간 동그라미 닫기)
        var sheet = CoImg(root, MapSprite("aw_sheet"), 0f, 0f, 1080f, CoH - CoBot - 24f - T, Color.white);
        sheet.raycastTarget = true;
        CoTx(root, "몬스터 도감", 540f, 84f, 57f, Color.white);
        CoImg(root, MapSprite("ex_close"), 942f, 24f, 114f, 114f, Color.white);
        CoHit(root, 940f, 20f, 120f, 120f, CoClose);
        // [개발] 도감 채우기 (에디터·개발 빌드만, K 키와 같아요) — 제목 왼쪽
        if(Application.isEditor || Debug.isDebugBuild) {
            CoImg(root, MapSprite("tb_pill_purple"), 8f, 34f, 194f, 84f, Color.white);
            CoTx(root, "[개발] 무작위", 105f, 74f, 24f, Color.white);
            CoHit(root, 20f, 34f, 170f, 70f, DebugFillCollection);
            CoImg(root, MapSprite("tb_pill_purple"), 196f, 34f, 150f, 84f, Color.white);
            CoTx(root, "+1 등급", 271f, 74f, 24f, Color.white);
            CoHit(root, 196f, 34f, 150f, 70f, DebugCollectionStep);
        }

        // 머리: 수집 판 B (2026-11-29 사용자 "도감은 B" — 예전: 등급 글이 막대 밖까지 길고 다이아 수와 [받기]가 따로 놀았어요)
        //  미리보기: tools/ui_preview/collection_bar_preview.js 의 B → previews/used/collection_bar_B_single.png
        //  미리보기 값 (px, 도감 판 왼쪽 위 기준 · 판 안쪽 = 테두리 2 안 (L 15.3, Tp 55.3)):
        //   판 md_glass (13.3, 53.3) 333.3 × 84
        //   위 줄 (+7): '수집' 11 #cfd8ff 외곽선 1 · '75 / 84' 16 흰 1.6 · '89%' 11 #ffd23f 1.2 (사이 6, 글자 아래선 맞춤)
        //   받기 알약 ad_btn_gold (+208, +5) 116 × 26: 다이아 16 · 사이 3 · '21,810' 11.5 · 사이 6 · '받기' 12 (가운데) — 받을 게 없으면 회색 판 '다 받음'
        //   막대 co_bar_bg (+10, +35) 310 × 12 · 채움 co_bar_fill (+12, +37) 306 × 비율 × 8
        //   등급 칸 co_gr_S~E (+10 + k × 52.3, +53) 48.3 × 24: 글자 12 등급 색 1.2 · 사이 4 · 수 12 흰 1.2 (아래 테두리 2.5 빼고 가운데)
        //  탭은 판 아래 7 (y 144 = 432 단위), 칸 목록은 그 아래 (예전보다 132 단위 아래)
        var all = cm.CollectionDatas.Where(c => c != null).ToList();
        int found = all.Count(c => c.grade != CollectionData.Grade.Unknown);
        const float L = 15.33f, Tp = 55.33f;
        Plate(root, "md_glass", 13.33f, 53.33f, 333.33f, 84f, 0f);   // 어두운 판 (원정 창 칸과 같은 색)
        {
            float ratio = all.Count > 0 ? found / (float)all.Count : 0f;
            string cnt = $"{found} / {all.Count}", pct = Mathf.FloorToInt(ratio * 100f) + "%";
            float x = L + 12f, yBig = Tp + 7f + Tuning.Get("co_b_row_dy", 10.5f), ySmall = yBig + Tuning.Get("co_b_small_dy", 1.6f);
            PxTextG(root, "수집", x, ySmall, 11f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Left);
            x += MeasureG("수집", 11f) + 6f;
            PxTextG(root, cnt, x, yBig, 16f, Color.white, 1.6f, TextAlignmentOptions.Left);
            x += MeasureG(cnt, 16f) + 6f;
            PxTextG(root, pct, x, ySmall, 11f, Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Left);
            // 막대
            Plate(root, "co_bar_bg", L + 10f, Tp + 35f, 310f, 12f, 0f);
            if(ratio > 0f) Plate(root, "co_bar_fill", L + 12f, Tp + 37f, Mathf.Max(8f, 306f * ratio), 8f, 0f);
        }
        // 등급 칸 6개 (S → E) — 등급 칸 A (2026-11-29 사용자 "도감은 A 로, 이쁘다", 미리보기 collection_grade_preview.js 의 A)
        //  칸 co_gr_bg 48.3 × 24 · 왼쪽 +3 에 보석 co_gem_* 19 × 19 (세로 가운데) 안 흰 글자 11 (외곽선 1.2) · 사이 5 · 수 12 흰 (1.2)
        var gradeNames = new[] { "S", "A", "B", "C", "D", "E" };
        for(int k = 0; k < 6; k++) {
            int g = 6 - k, n = all.Count(c => (int)c.grade == g);
            float grX = L + 10f + k * (48.33f + 4f), gy = Tp + 53f, cy = gy + 12f;
            Plate(root, "co_gr_bg", grX, gy, 48.33f, 24f, 0f);
            Plate(root, "co_gem_" + gradeNames[k], grX + 3f, gy + 2.5f, 19f, 19f, 0f);
            PxTextG(root, gradeNames[k], grX + 3f + 9.5f, cy, 11f, Color.white, 1.2f);
            PxTextG(root, n.ToString(), grX + 3f + 19f + 5f, cy, 12f, Color.white, 1.2f, TextAlignmentOptions.Left);
        }
        // 받기 알약 (2026-11-28 사용자: 도감 다이아 보상이 안 받아져요 → 쌓인 보상을 한 번에)
        int pending = 0;
        foreach(var c in all) if(c.EarnDiamond != null) for(int j = 0; j < c.EarnDiamond.Length && j < CoReward.Length; j++) if(c.EarnDiamond[j] == 1) pending += CoReward[j];
        {
            float px = L + 208f, py = Tp + 5f, cx = px + 58f, cy = py + 13f;
            Plate(root, pending > 0 ? "ad_btn_gold" : "ad_btn_gray", px, py, 116f, 26f, 4f);
            if(pending > 0) {
                string amt = pending.ToString("N0");
                float wa = MeasureG(amt, 11.5f), wb = MeasureG("받기", 12f), tot = 16f + 3f + wa + 6f + wb, hx0 = cx - tot / 2f;
                var gi = PxAt("Gem", root, hx0 + 8f, cy, 16f, 16f).gameObject.AddComponent<Image>();
                gi.sprite = CoS("ItemIcon_Gem_Diamond_Purple"); gi.preserveAspect = true; gi.raycastTarget = false;
                PxTextG(root, amt, hx0 + 19f, cy, 11.5f, Color.white, 1.4f, TextAlignmentOptions.Left);
                PxTextG(root, "받기", hx0 + 19f + wa + 6f, cy, 12f, Color.white, 1.6f, TextAlignmentOptions.Left);
                CoHit(root, px * K, py * K, 116f * K, 26f * K, CoClaimAll);
            } else PxTextG(root, "다 받음", cx, cy, 12f, Hex("#cfd8ff"), 1.4f);
        }

        // 탭 (판 아래로 132 단위 내려왔어요)
        int nAll = all.Count, nNormal = all.Count(c => c._typeofEnemy == CollectionData.typeofEnemy.normal), nBoss = nAll - nNormal;
        string[] tabs = { $"전체 {nAll}", $"일반 {nNormal}", $"보스 {nBoss}" };
        const float TabY = 432f;
        for(int i = 0; i < 3; i++) {
            int ii = i; bool sel = i == coTab;
            // 증강 창과 같은 탭 바: 어두운 바 + 고른 칸만 노란 알약 (2026-11-28)
            if(i == 0) CoImg(root, MapSprite("aw_tabs"), 40f, TabY, 1000f, 96f, Color.white);
            float tw = (1000f - 18f - 18f) / 3f, tx = 40f + 9f + i * (tw + 9f);
            if(sel) CoImg(root, MapSprite("aw_tab_on"), tx, TabY + 9f, tw, 78f, Color.white);
            CoTx(root, tabs[i], tx + tw / 2f, TabY + 48f, 36f, sel ? Hex("#3a2400") : Hex("#cfd8ff"), 0, false);
            CoHit(root, tx, TabY + 9f, tw, 78f, () => { coTab = ii; coKey = null; coNext = 0f; });
        }

        // 칸 목록 (스크롤): 4열, 칸 폭 228 (원래 316 × 0.72), 줄 높이 360
        var list = all.Where(c => coTab == 0 || (coTab == 1 ? c._typeofEnemy == CollectionData.typeofEnemy.normal : c._typeofEnemy == CollectionData.typeofEnemy.boss)).ToList();
        // 끝이 딱 잘려 보여서 (2026-11-28 사용자) 위아래 30 을 부드럽게 흐려요.
        //  보는 칸은 탭 바(432~528) 바로 아래부터 (위로 넓혔더니 스크롤할 때 카드가 탭 바를 덮었어요) → 첫 줄은 흐림 폭만큼 내려 놓아요
        const float fade = 30f;
        float viewTop = 552f, viewBottom = CoH - CoBot - 24f - T - 20f;   // 탭 아래 +24 (2026-11-28 사용자: 탭 버튼에 닿을락말락 → 조금 더 내려요) · 수집 판 B 로 132 내려옴 (2026-11-29)
        var view = CoRect(root, 0f, viewTop, 1080f, viewBottom - viewTop);
        view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, Mathf.RoundToInt(fade));
        view.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
        const float cw = 228f, gx = 20f, rowH = 360f;
        float x0 = (1080f - 4f * cw - 3f * gx) / 2f;
        int rows = Mathf.CeilToInt(list.Count / 4f);
        var content = CoRect(view, 0f, 0f, 1080f, Mathf.Max(viewBottom - viewTop, fade + 4f + rows * rowH + fade));
        coScroll = view.gameObject.AddComponent<ScrollRect>();
        coScroll.content = content; coScroll.viewport = view; coScroll.horizontal = false; coScroll.vertical = true;
        coScroll.movementType = ScrollRect.MovementType.Clamped; coScroll.scrollSensitivity = 40f;
        coContent = content;
        for(int i = 0; i < list.Count; i++) CoCard(content, list[i], x0 + (i % 4) * (cw + gx), fade + 4f + (i / 4) * rowH, cw);
        content.anchoredPosition = new Vector2(0f, scrollY);
        CrispTexts(coLayer, true);
    }

    // 원래 도감 칸 하나: 원래 칸(316 × 492) 좌표로 그리고 통째로 줄여요
    void CoCard(RectTransform parent, CollectionData c, float x, float y, float w)
    {
        float k = w / 316f;
        var h = CoRect(parent, x, y, 316f, 492f);
        h.localScale = new Vector3(k, k, 1f);
        bool unknown = c.grade == CollectionData.Grade.Unknown, master = c.grade == CollectionData.Grade.Master;
        // 칸 모양으로 잘라요 (2026-11-28 사용자: S 칸 왼쪽·오른쪽 위가 튀어나와요 — S 는 바탕이 금색 마스터 그림으로 바뀌는데 모서리 모양이 테두리와 달라요)
        var cut = CoRect(h, 0f, 0f, 316f, 427f);
        var cutImg = cut.gameObject.AddComponent<Image>();
        cutImg.sprite = CoS("CardFrame01_Bg_n"); cutImg.type = Image.Type.Sliced; cutImg.pixelsPerUnitMultiplier = 1f; cutImg.raycastTarget = false;
        cut.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        CoImg(cut, c.BG.sprite, 0f, 0f, 316f, 427f, c.BG.color);
        CoImg(cut, c.Gradient.sprite, 0f, 0f, 316f, 382f, c.Gradient.color);
        CoImg(cut, c.Glow.sprite, 45f, 100f, 226f, 226f, c.Glow.color, true);
        CoImg(cut, c.Collection_MonsterImage.sprite, 18f, 70f, 280f, 275f, unknown ? Color.black : Color.white, true);
        // 띠 없음 (2026-11-28 사용자: 곧은 띠와 배지 뒤 채움이 문제였어요 → 둘 다 뺐어요. 원래 대각선 띠도 안 써요)
        var border = CoChildSprite(c, "Border", out var bc);
        CoImg(h, border, -2f, -2f, 320f, 431f, bc);
        if(c._typeofEnemy == CollectionData.typeofEnemy.boss) {
            var bi = c.Boss_Obj != null ? c.Boss_Obj.GetComponent<Image>() : null;
            CoImg(h, bi != null ? bi.sprite : CoS("ActionText_Boss"), 196f, 318f, 110f, 39f, bi != null ? bi.color : Hex("#ff6161"), true);   // (2026-11-28 사용자: BOSS 와 지역 이름이 겹쳐요) 위 → 띠 바로 위 오른쪽
        }
        var star = c.stars != null && c.stars.Length > 0 && c.stars[0] != null ? c.stars[0].GetComponent<Image>() : null;
        for(int i = 0; i < (int)c.grade && i < 6; i++) CoImg(h, star != null ? star.sprite : CoS("GradeIcon_Star_s_Yellow"), 101f + i * 32f, 364f, 42f, 45f, Color.white, true);   // 원래 칸 자리 (2026-11-28 사용자: 배지 원래대로, 직접 고쳐 볼게)
        var badge = CoChildSprite(c, "Badge_Yellow", out var bdc);
        // 배지 = 띠 안에 다 들어가게 (2026-11-28 사용자: 배지가 튀어나와 보여요 → 원래는 칸 모서리 밖으로 걸쳐 있었어요) 띠 361~424 안, 52 × 56
        CoImg(h, badge, -5f, 352f, 74f, 79f, bdc, true);   // 원래 배지 · 원래 자리 (2026-11-28 사용자: 원래대로 돌려 줘, 직접 고쳐 볼게)
        CoTx(h, c.gradeText != null ? c.gradeText.text : "?", 32f, 392f, 40f, Color.white);
        string stage = unknown ? "???" : (c.Collection_Stage != null ? c.Collection_Stage.text : "");
        CoTx(h, stage, 158f, 40f, 30f, (int)c.grade >= 5 ? Hex("#10142a") : Color.white, 0, (int)c.grade < 5);
        // 처치 막대 (원래 칸 막대 그림)
        var sl = c.slider_Killed;
        var sbg = sl != null ? CoChildSprite(sl, "Bg", out _) : null;
        var sfill = sl != null ? CoChildSprite(sl, "Bg/FillArea", out _) : null;
        CoImg(h, sbg ?? CoS("Slider_Level02_Bg_Single"), 8f, 442f, 299f, 50f, Color.white);
        float r = master ? 1f : sl != null && sl.maxValue > 0f ? Mathf.Clamp01(sl.value / sl.maxValue) : 0f;   // 완성(S) = 막대 가득 (2026-11-28 사용자)
        if(r > 0f) CoImg(h, sfill ?? CoS("Slider_Level02_Fill02_Yellow"), 14f, 447f, Mathf.Max(30f, 288f * r), 40f, Color.white);
        CoTx(h, master ? "완성" : (c.Collection_Killed != null ? c.Collection_Killed.text : ""), 158f, 467f, 26f, master ? Hex("#ffe14a") : Color.white);   // 완성 글씨는 노랑
    }
}
