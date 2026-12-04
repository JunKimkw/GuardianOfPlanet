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
            if(coLayer != null) { Destroy(coLayer.gameObject); coLayer = null; coRoot = null; coKey = null; dxSel = null; coJobs.Clear(); coBars.Clear(); }
            if(!on) foreach(var cg in coHidden) if(cg != null) { cg.alpha = 1f; cg.blocksRaycasts = true; }
            return;
        }
        var cm = CollectionManager.Instance;
        if(cm == null || cm.CollectionDatas == null || cm.CollectionDatas.Count == 0) return;
        if(coLayer == null) CoMakeLayer();
        DxCloseOnTap();   // 증강 말풍선 (AugDexSheetUI)
        CoRunJobs(Tuning.Get("dex_build_ms", 4f));   // 칸 나눠 만들기 (렉 줄이기)
        if(Time.unscaledTime < coNext) return;
        coNext = Time.unscaledTime + 0.5f;
        // 2026-11-28 점검: 처치 수가 바뀔 때마다(뒤에서 계속 싸우니 0.5초마다) 판을 통째로 다시 만들어 스크롤이 끊겼어요
        //  → 등급·보상이 바뀌면 바로, 처치 수만 바뀌면 3초에 한 번 + 손가락을 떼고 스크롤이 멈췄을 때만
        string core = coMode + "_" + coTab + "_" + (coMode == 1 ? DxKey() : string.Join(",", cm.CollectionDatas.Select(c => c == null ? "-" : (int)c.grade + ":" + string.Join("", c.EarnDiamond))));
        string key = core + "|" + (coMode == 1 ? "" : string.Join(",", cm.CollectionDatas.Select(c => c == null ? "-" : c.Killed_Num.ToString())));
        if(key == coKey) return;
        bool coreChanged = coKey == null || !coKey.StartsWith(core + "|");
        if(!coreChanged && coMode == 0) { coKey = key; CoRefreshBars(); return; }   // 처치 수만 바뀜 → 판을 다시 안 만들고 막대 · 숫자만 (2026-12-04 렉 줄이기)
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
            //  위는 노치 + 자원 바 아래까지 (collection_top_gap px, 기본 30 — 2026-12-04 사용자 "도감 창 높이를 더 올려도") — 다른 창처럼 위에 자원 바가 보여요
            GenSafe(hc, out float safeTop, out _);
            float sw = wc / 1080f;
            coT = CoH - (hc - safeTop) / sw + Tuning.Get("collection_top_gap", 30f) * 3f;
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

    // ==== 도감 '나' (2026-12-04 사용자 "나로 하자" · 머리 "1-1 로" · 칸 A-3 · 행성별 · "몬스터들이 네모 박스 안 나가게")
    //  미리보기 = tools/ui_preview/dex_planet_preview.js 의 B (SINGLE=B → previews/used/dex_planet_B_single.png) · 판 그림 = dex_plates.js 를 render_sprites.js 로 찍은 PlanetMap/co2_*
    //  값 (px, 판 위 왼쪽 기준):
    //   전환 co2_mode_bg (70, 10) 220 × 34 · 고른 쪽 co2_mode_on (72 | 181, 12) 108 × 30 · '몬스터 도감' (126, 27) · '증강 도감' (235, 27) 13 (고름 흰 1.4 / 아님 #cfd8ff 0) · 닫기 ex_close (318, 12) 30 (여백 4)
    //   머리 md_glass (13.33, 52) 333.33 × 54 · 아이콘 칸 co2_icon_box (21, 59) 40 · 도감 그림 ItemIcon_Book_1_Wine (메뉴 서랍 '도감' 칸 그림) (25, 63) 32
    //     '72 / 84' 왼쪽 69 (y 71) 17 흰 1.6 · 막대 co2_bar10 (69, 82) 116 × 10 (채움 +2 · 112 × 비율 × 6) · '86%' 왼쪽 191 = 막대 끝 + 6 (y 87) 11 #ffd23f 1.2 (2026-12-04 사용자 "숫자를 막대에 붙이고 100% 는 띄워")
    //     받기 ad_btn_gold (234, 63) 102 × 32 (여백 4) · 다이아 (244, 70) 18 · '받기 +75' 왼쪽 266 (y 78.5) 12.5 흰 1.4 (66 넘으면 줄여요) — 받을 게 없으면 ad_btn_gray '다 받음' 12 #cfd8ff 1.4
    //   탭 aw_tabs (13.33, 114) 333.33 × 32 · 고름 aw_tab_on (16.33 + i × 109.4, 117) 106.4 × 26 · 글 (69.53 + i × 109.4, 130) 12 (#3a2400 / #cfd8ff)
    //   목록 (0, 152) ~ 판 아래 − 8 · 위아래 10 흐림. 목록 안 y 6 부터 행성마다:
    //     행성 줄: PlanetArt/planet_N (14, y − 2) 40 · 이름 왼쪽 60 (y + 13) 15 (다 찾음 #ffd23f / 흰) 1.4 · 'a / b' 오른쪽 끝 334 (y + 13) 12 (#ffd23f 1.2 / #cfd8ff 0)
    //       선 co2_sec_bg (60, y + 26) 274 × 5 · 채움 co2_sec_fill 274 × 비율 (이름 색) → y + 44 → 칸 4열 (18 + i % 4 × 82.67, y + i / 4 × 112) → 줄 수 × 112 + 6
    //     안 간 행성 (찾은 몬스터 0): co2_lock_row (13.33, y) 333.33 × 40 · 행성 그림 (22, y + 5) 30 (색 × 0.5 · 반투명 0.5) · 이름 (60, y + 20) 13 #6f7fae
    //       '가면 열려요' 오른쪽 끝 334 (y + 20) 10.5 #6f7fae · 자물쇠 IconV3_Lock 13 (글 왼쪽 4) → y + 48
    //   칸 (x, y) 76 × 76: co2_t_{S~E} (S 여백 10 · 나머지 3) / 못 찾음 co2_t_unk · 보스 = IconV3_Boss 배지 (−6, −7) 24 · 그림자 (0, 2) 남색 (보스 표시 A, previews/used/dex_boss_abcd_A선택.png)
    //     몬스터 = 0번 방향(아래를 봄) 첫 장에서 그림이 있는 범위만 (CoMobBox = tools/ui_preview/mob_bbox.js) · 크기는 CoMobSprite (덩치 38 · 긴 쪽 54 / 보스 44 · 58) · 가운데 (38, 36) · 그림자 (0, 2) 검정 30% · 못 찾음 = 검정 50%
    //       픽셀 그림이 없는 행성은 원래 도감 그림 (54 · 보스 58 안에 비율 그대로) · 한 자리에 두 종류(가이아 자리 1 · 3)는 종류마다 칸 (CollectionManager.Start 가 '@종류' 칸을 더 만들어요)
    //     등급 글자 (66, 64) 14 흰 1.4 · 못 찾음 '?' (38, 37) 22 #9fb0d8 1.2 · S 반짝이 co2_spark (10, 64) 9 · (66, 10) 11 · (58, 30) 6 (70%)
    //     이름 (38, 89) 10 (74 넘으면 줄여요) 흰 1 / '???' #9fb0d8 0 · S '완성' (38, 101) 9 #ffd23f 1 · 아니면 막대 C-2a (아래 CoCard)
    int coMode;   // 0 몬스터 도감 · 1 증강 도감 (AugDexSheetUI.cs)
    void CoSetMode(int m)
    {
        if(coMode == m) return;
        coMode = m; coKey = null; coNext = 0f; coContent = null; dxSel = null;   // 목록 맨 위부터
    }

    void CoBuild()
    {
        var cm = CollectionManager.Instance;
        float scrollY = coContent != null ? coContent.anchoredPosition.y : 0f;
        for(int i = coRoot.childCount - 1; i >= 0; i--) Destroy(coRoot.GetChild(i).gameObject);
        coContent = null; coJobs.Clear(); coBars.Clear();
        var root = coRoot;
        float sheetH = (CoH - CoBot - 24f - coT) / K;   // 판 높이 (px)
        var sheet = CoImg(root, MapSprite("aw_sheet"), 0f, 0f, 1080f, sheetH * K, Color.white);
        sheet.raycastTarget = true;
        CoTop(root, sheetH);
        if(coMode == 1) { DxBuild(root, sheetH, scrollY); return; }   // 글자는 모두 PxTextG (미리보기 글꼴 · 크기 그대로) — CrispTexts 는 외곽선 글을 0.82 배로 줄여서 안 불러요

        var all = cm.CollectionDatas.Where(c => c != null).ToList();
        int found = all.Count(c => c.grade != CollectionData.Grade.Unknown), total = all.Count;
        int pending = 0;
        foreach(var c in all) if(c.EarnDiamond != null) for(int j = 0; j < c.EarnDiamond.Length && j < CoReward.Length; j++) if(c.EarnDiamond[j] == 1) pending += CoReward[j];
        CoHead(root, "ItemIcon_Book_1_Wine", found, total, pending, CoClaimAll);
        // 탭
        int nAll = all.Count, nNormal = all.Count(c => c._typeofEnemy == CollectionData.typeofEnemy.normal), nBoss = nAll - nNormal;
        CoTabs(root, new[] { $"전체 {nAll}", $"일반 {nNormal}", $"보스 {nBoss}" }, coTab, i => { coTab = i; });

        // 목록: 행성마다
        var content = CoList(root, sheetH);
        float y = 6f;
        var dungeons = DungeonManager.instance != null && DungeonManager.instance.DungeonDatas != null ? DungeonManager.instance.DungeonDatas.Where(d => d != null).OrderBy(d => d.RequiredDPS).ToList() : new List<DungeonData>();
        int DunOf(CollectionData c) { for(int i = 0; i < dungeons.Count; i++) if(dungeons[i].DungeonEnimes != null && dungeons[i].DungeonEnimes.Any(e => e != null && e.id == c.id)) return i; return -1; }
        var groups = all.GroupBy(c => c.dungeon ? 500 + Mathf.Max(0, DunOf(c)) : CoWhere(cm, c).planet).OrderBy(g => g.Key < 0 ? 999 : g.Key);   // 행성 → 던전 (500 +) → 기타
        foreach(var grp in groups) {
            int pi = grp.Key;
            var list = grp.OrderBy(c => CoOrder(cm, c)).ToList();   // 일반 (자리 · 종류 순) → 보스
            var dun = pi >= 500 && pi - 500 < dungeons.Count ? dungeons[pi - 500] : null;
            string pname = dun != null ? DungeonNames.Show(dun.DungeonName) : pi >= 0 && pi < PlanetNames.Names.Length ? PlanetNames.Names[pi] : pi >= 0 && pi < 500 ? StageManager.instance.planets[pi].PlanetName : "기타";
            var psp = dun != null ? DnBossSprite(dun) : pi >= 0 && pi < 500 ? Resources.Load<Sprite>("PlanetArt/planet_" + pi) : null;   // 던전 = 던전 창의 보스 그림
            if(list.All(c => c.grade == CollectionData.Grade.Unknown)) {   // 안 간 행성 = 잠긴 줄 하나
                Plate(content, "co2_lock_row", 13.33f, y, 333.33f, 40f, 0f);
                if(psp != null) { var pim = PxBox("Planet", content, 22f, y + 5f, 30f, 30f).gameObject.AddComponent<Image>(); pim.sprite = psp; pim.preserveAspect = true; pim.raycastTarget = false; pim.color = new Color(0.5f, 0.5f, 0.5f, 0.5f); }
                PxTextG(content, pname, 60f, y + 20f, 13f, Hex("#6f7fae"), 0f, TextAlignmentOptions.Left);
                const string lockTx = "가면 열려요";
                PxTextG(content, lockTx, 334f, y + 20f, 10.5f, Hex("#6f7fae"), 0f, TextAlignmentOptions.Right);
                PxIcon(content, "IconV3_Lock", 334f - MeasureG(lockTx, 10.5f) - 4f - 6.5f, y + 20f, 13f);
                y += 48f;
                continue;
            }
            var shown = list.Where(c => coTab == 0 || (coTab == 1 ? c._typeofEnemy == CollectionData.typeofEnemy.normal : c._typeofEnemy == CollectionData.typeofEnemy.boss)).ToList();
            if(shown.Count == 0) continue;
            int got = shown.Count(c => c.grade != CollectionData.Grade.Unknown);
            bool done = got == shown.Count;
            Color nc = done ? Hex("#ffd23f") : Color.white;
            if(psp != null) { var pim = PxBox("Planet", content, 14f, y - 2f, 40f, 40f).gameObject.AddComponent<Image>(); pim.sprite = psp; pim.preserveAspect = true; pim.raycastTarget = false; }
            PxTextG(content, pname, 60f, y + 13f, 15f, nc, 1.4f, TextAlignmentOptions.Left);
            PxTextG(content, $"{got} / {shown.Count}", 334f, y + 13f, 12f, done ? Hex("#ffd23f") : Hex("#cfd8ff"), done ? 1.2f : 0f, TextAlignmentOptions.Right);
            Plate(content, "co2_sec_bg", 60f, y + 26f, 274f, 5f, 0f);
            if(got > 0) Plate(content, "co2_sec_fill", 60f, y + 26f, Mathf.Max(5f, 274f * got / shown.Count), 5f, 0f).color = done ? Hex("#ffd23f") : Hex("#cfd8ff");
            y += 44f;
            for(int i = 0; i < shown.Count; i++) { var cc = shown[i]; int ppi = pi; float cx = 18f + (i % 4) * 82.67f, cy = y + (i / 4) * CoRowH; coJobs.Enqueue(() => CoCard(content, cm, cc, ppi, cx, cy)); }
            y += Mathf.Ceil(shown.Count / 4f) * CoRowH + 6f;
        }
        CoListEnd(content, y, scrollY);
        CoDevButtons(root, sheetH);
        CoRunJobs(Tuning.Get("dex_build_first_ms", 8f));   // 첫 화면 칸은 바로
    }

    // 맨 위: 전환 (몬스터 도감 | 증강 도감) · 닫기 · [개발] 버튼 (에디터 · 개발 빌드, 판 오른쪽 아래)
    void CoTop(RectTransform root, float sheetH)
    {
        Plate(root, "co2_mode_bg", 70f, 10f, 220f, 34f, 0f);
        Plate(root, "co2_mode_on", coMode == 0 ? 72f : 181f, 12f, 108f, 30f, 0f);
        PxTextG(root, "몬스터 도감", 126f, 27f, 13f, coMode == 0 ? Color.white : Hex("#cfd8ff"), coMode == 0 ? 1.4f : 0f);
        PxTextG(root, "증강 도감", 235f, 27f, 13f, coMode == 1 ? Color.white : Hex("#cfd8ff"), coMode == 1 ? 1.4f : 0f);
        CoHit(root, 72f * K, 8f * K, 108f * K, 38f * K, () => CoSetMode(0));
        CoHit(root, 181f * K, 8f * K, 108f * K, 38f * K, () => CoSetMode(1));
        Plate(root, "ex_close", 318f, 12f, 30f, 30f, 4f);
        CoHit(root, 310f * K, 4f * K, 46f * K, 46f * K, CoClose);
    }
    // [개발] 버튼 — 목록 판 위에 그려야 눌려요 (2026-12-04 사용자 "버튼이 안 눌려": 목록이 나중에 그려져서 덮었어요)
    void CoDevButtons(RectTransform root, float sheetH)
    {
        if(Application.isEditor || Debug.isDebugBuild) {
            float dy = sheetH - 36f;
            Plate(root, "tb_pill_purple", 196f, dy, 74f, 24f, 4f); PxTextG(root, "[개발] 무작위", 233f, dy + 12f, 8.5f, Color.white, 1f);
            CoHit(root, 196f * K, dy * K, 74f * K, 24f * K, DebugFillCollection);
            Plate(root, "tb_pill_purple", 276f, dy, 70f, 24f, 4f); PxTextG(root, "+1 등급", 311f, dy + 12f, 8.5f, Color.white, 1f);
            CoHit(root, 276f * K, dy * K, 70f * K, 24f * K, DebugCollectionStep);
        }
    }

    // 머리 1-1: 아이콘 칸 + 'a / b' + 막대 + 'n%' + 받기 (몬스터 · 증강 도감 같이 써요)
    void CoHead(RectTransform root, string icon, int found, int total, int pending, UnityEngine.Events.UnityAction claim)
    {
        Plate(root, "md_glass", 13.33f, 52f, 333.33f, 54f, 0f);
        Plate(root, "co2_icon_box", 21f, 59f, 40f, 40f, 0f);
        var bi = PxBox("Icon", root, 25f, 63f, 32f, 32f).gameObject.AddComponent<Image>();
        bi.sprite = CoS(icon); bi.preserveAspect = true; bi.raycastTarget = false;
        if(bi.sprite == null) bi.color = Color.clear;
        PxTextG(root, $"{found} / {total}", 69f, 71f, 17f, Color.white, 1.6f, TextAlignmentOptions.Left);
        float ratio = total > 0 ? found / (float)total : 0f;
        Plate(root, "co2_bar10_bg", 69f, 82f, 116f, 10f, 0f);
        if(ratio > 0f) Plate(root, "co2_bar10_fill", 71f, 84f, Mathf.Max(6f, 112f * ratio), 6f, 0f);
        int pct = Mathf.RoundToInt(ratio * 100f);
        if(found < total) pct = Mathf.Min(pct, 99);   // 다 모으기 전엔 100% 로 안 보여요
        PxTextG(root, pct + "%", 191f, 87f, 11f, Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Left);
        if(pending > 0) {
            Plate(root, "ad_btn_gold", 234f, 63f, 102f, 32f, 4f);
            // '다이아 76,035 받기' 가운데 맞춤 (2026-12-04 사용자 "받기 +76,035 문구가 이상해" → 예전 수집 판 B 처럼): 다이아 16 · 사이 3 · 수 11.5 (1.4) · 사이 5 · '받기' 12 (1.6) · 폭 92 넘으면 수 글자를 줄여요
            string amt = pending.ToString("N0");
            float wb = MeasureG("받기", 12f), asz = 11.5f, wa = MeasureG(amt, asz);
            if(16f + 3f + wa + 5f + wb > 92f) { asz *= (92f - 16f - 3f - 5f - wb) / wa; wa = MeasureG(amt, asz); }
            float gx = 285f - (16f + 3f + wa + 5f + wb) / 2f;
            var gi = PxAt("Gem", root, gx + 8f, 79f, 16f, 16f).gameObject.AddComponent<Image>();
            gi.sprite = CoS("ItemIcon_Gem_Diamond_Purple"); gi.preserveAspect = true; gi.raycastTarget = false;
            PxTextG(root, amt, gx + 19f, 79f, asz, Color.white, 1.4f, TextAlignmentOptions.Left);
            PxTextG(root, "받기", gx + 19f + wa + 5f, 79f, 12f, Color.white, 1.6f, TextAlignmentOptions.Left);
            CoHit(root, 234f * K, 63f * K, 102f * K, 32f * K, claim);
        } else {
            Plate(root, "ad_btn_gray", 234f, 63f, 102f, 32f, 4f);
            PxTextG(root, "다 받음", 285f, 79f, 12f, Hex("#cfd8ff"), 1.4f);
        }
    }

    // 탭 3개 (aw_tabs · aw_tab_on) — 누르면 set(i) 후 목록 맨 위부터 다시
    void CoTabs(RectTransform root, string[] tabs, int sel, System.Action<int> set)
    {
        Plate(root, "aw_tabs", 13.33f, 114f, 333.33f, 32f, 0f);
        for(int i = 0; i < 3 && i < tabs.Length; i++) {
            int ii = i; float tx = 16.33f + i * 109.4f;
            if(i == sel) Plate(root, "aw_tab_on", tx, 117f, 106.4f, 26f, 0f);
            PxTextG(root, tabs[i], tx + 53.2f, 130f, 12f, i == sel ? Hex("#3a2400") : Hex("#cfd8ff"), 0f);
            CoHit(root, tx * K, 114f * K, 106.4f * K, 32f * K, () => { if(ii == sel) return; set(ii); coKey = null; coNext = 0f; coContent = null; dxSel = null; });
        }
    }

    // 목록 (0, 152) ~ 판 아래 − 8, 위아래 10 흐림 · 스크롤. 다 그린 뒤 CoListEnd 로 높이를 맞춰요
    RectTransform CoList(RectTransform root, float sheetH)
    {
        float vTop = 152f, vBot = sheetH - 8f;
        var view = PxBox("List", root, 0f, vTop, 360f, vBot - vTop);
        view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, Mathf.RoundToInt(10f * K));
        view.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
        var content = PxBox("Content", view, 0f, 0f, 360f, vBot - vTop);
        coScroll = view.gameObject.AddComponent<ScrollRect>();
        coScroll.content = content; coScroll.viewport = view; coScroll.horizontal = false; coScroll.vertical = true;
        coScroll.movementType = ScrollRect.MovementType.Clamped; coScroll.scrollSensitivity = 40f;
        coContent = content;
        return content;
    }
    void CoListEnd(RectTransform content, float bottom, float scrollY)
    {
        var view = (RectTransform)content.parent;
        content.sizeDelta = new Vector2(360f * K, Mathf.Max(view.sizeDelta.y, (bottom + 14f) * K));
        content.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrollY, 0f, Mathf.Max(0f, content.sizeDelta.y - view.sizeDelta.y)));
    }

    // 몬스터 그림: 0번 방향 첫 장에서 그림이 있는 범위 (칸 · x · y · 폭 · 높이, 원본 px · 위에서부터) — tools/ui_preview/mob_bbox.js 로 잰 값 (그림을 바꾸면 다시 재요)
    static readonly Dictionary<string, int[]> CoMobBox = new Dictionary<string, int[]> {
        { "behemoth", new[] { 128, 37, 40, 54, 58 } }, { "hedgehog", new[] { 128, 40, 34, 48, 59 } }, { "lizard", new[] { 128, 49, 26, 30, 63 } },
        { "golem", new[] { 128, 30, 35, 68, 58 } }, { "armadillo", new[] { 128, 45, 40, 38, 42 } }, { "boar", new[] { 128, 47, 41, 34, 54 } },
        { "alpha", new[] { 192, 59, 48, 74, 95 } }, { "titan", new[] { 192, 47, 61, 98, 85 } },
        { "wolf", new[] { 128, 45, 25, 38, 71 } }, { "mushroom", new[] { 128, 47, 46, 34, 38 } }, { "stagbeetle", new[] { 128, 44, 42, 40, 63 } }, { "owl", new[] { 128, 36, 46, 56, 34 } },
        { "stagking", new[] { 192, 52, 55, 88, 89 } }, { "mothqueen", new[] { 192, 39, 53, 114, 97 } },
    };
    static readonly Dictionary<string, string> CoMobName = new Dictionary<string, string> {
        { "behemoth", "베헤모스 새끼 짐승" }, { "hedgehog", "가시 고슴도치" }, { "lizard", "흙 도마뱀" }, { "golem", "바위 골렘" }, { "armadillo", "돌 아르마딜로" }, { "boar", "바위 멧돼지" },
        { "alpha", "베헤모스 우두머리" }, { "titan", "대지의 거인" },
        { "wolf", "달빛 늑대" }, { "mushroom", "달빛 버섯 정령" }, { "stagbeetle", "큰 집게 사슴벌레" }, { "owl", "사냥 올빼미" }, { "stagking", "은빛 사슴왕" }, { "mothqueen", "달 나방 여왕" },
    };
    readonly Dictionary<string, Sprite> coMob = new Dictionary<string, Sprite>();
    // 크기 (2026-12-04 사용자 "너무 커, 도마뱀은 괜찮은데 나머지가 커 보여"): 긴 쪽만 맞추면 둥근 몬스터가 꽉 차 보여서
    //  그림 넓이의 제곱근이 area 가 되게 (= 가늘고 긴 도마뱀과 같은 덩치) · 긴 쪽은 max 를 안 넘게. 일반 dex_mob_area 38 · dex_mob_max 54 / 보스 dex_boss_area 44 · dex_boss_max 58
    Sprite CoMobSprite(string key, bool boss, out Vector2 size)
    {
        size = Vector2.zero;
        if(key == null || !CoMobBox.TryGetValue(key, out var b)) return null;
        if(!coMob.TryGetValue(key, out var s) || s == null) {
            var tex = Resources.Load<Texture2D>("PixelMob/mob_" + key);
            if(tex == null) return null;
            tex.filterMode = FilterMode.Point;
            float sc = tex.width / (b[0] * 8f);   // 큰 그림(보스 1536 × 3072)은 2048 로 줄어 들어와요
            s = Sprite.Create(tex, new Rect(b[1] * sc, tex.height - (b[2] + b[4]) * sc, b[3] * sc, b[4] * sc), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            coMob[key] = s;
        }
        float area = boss ? Tuning.Get("dex_boss_area", 44f) : Tuning.Get("dex_mob_area", 38f), max = boss ? Tuning.Get("dex_boss_max", 58f) : Tuning.Get("dex_mob_max", 54f);
        float k = Mathf.Min(area / Mathf.Sqrt(b[3] * b[4]), max / Mathf.Max(b[3], b[4]));
        size = new Vector2(b[3] * k, b[4] * k);
        return s;
    }
    // 그 칸의 픽셀 몬스터 (PixelMob 과 같은 규칙: 이름 'Normal - N' 의 자리 · 보스 'Boss - N'). 칸 id 에 '@종류' 가 붙으면 그 종류 (CollectionManager.Start)
    static string CoMobKey(Enemy prefab, int planet, bool boss, string kind)
    {
        if(kind != null) return kind;
        if(prefab == null || planet < 0 || !PixelMob.HasArt(planet) || Tuning.Get("pixel_mob", 1f) <= 0f) return null;
        if(boss) return PixelMob.BossKeyFor(planet, prefab.name);
        var pool = PixelMob.PoolFor(planet, PixelMob.SlotOfName(prefab.name));
        return pool != null && pool.Length > 0 ? pool[0] : null;   // 원래 칸 = 첫 종류
    }
    // 도감 칸 → (행성 번호, 적 프리팹, 종류 · 없으면 null)
    readonly Dictionary<string, (int planet, Enemy prefab, string kind)> coWhere = new Dictionary<string, (int, Enemy, string)>();
    (int planet, Enemy prefab, string kind) CoWhere(CollectionManager cm, CollectionData c)
    {
        if(c.id != null && coWhere.TryGetValue(c.id, out var w)) return w;
        string pid = c.id, kind = null;
        int at = pid != null ? pid.IndexOf('@') : -1;
        if(at >= 0) { kind = pid.Substring(at + 1); pid = pid.Substring(0, at); }
        Enemy pf = null;
        if(cm.Enemies_Prefab != null) foreach(var e in cm.Enemies_Prefab) if(e != null && e.id == pid) { pf = e; break; }
        w = (PixelMob.PlanetOfPrefab(pf), pf, kind);
        if(c.id != null && pf != null) coWhere[c.id] = w;
        return w;
    }
    // 행성 안 순서: 일반 (자리 → 그 자리 종류 순) 다음 보스
    int CoOrder(CollectionManager cm, CollectionData c)
    {
        var w = CoWhere(cm, c);
        if(c._typeofEnemy == CollectionData.typeofEnemy.boss) return 1000 + cm.CollectionDatas.IndexOf(c);
        int slot = w.prefab != null ? PixelMob.SlotOfName(w.prefab.name) : -1;
        var pool = slot >= 0 ? PixelMob.PoolFor(w.planet, slot) : null;
        int ki = w.kind != null && pool != null ? System.Array.IndexOf(pool, w.kind) : 0;
        return slot >= 0 ? slot * 10 + Mathf.Max(0, ki) : 100 + cm.CollectionDatas.IndexOf(c);
    }

    // 칸 A-3 하나 (x, y = 목록 안 px)
    void CoCard(RectTransform p, CollectionManager cm, CollectionData c, int planet, float x, float y)
    {
        int g = Mathf.Clamp((int)c.grade, 0, 6);
        bool unk = g == 0, boss = c._typeofEnemy == CollectionData.typeofEnemy.boss, master = g == 6;
        string gl = "?EDCBAS"[g].ToString();
        Plate(p, unk ? "co2_t_unk" : "co2_t_" + gl, x, y, 76f, 76f, unk ? 0f : master ? 10f : 3f);
        // 몬스터 그림
        var w = CoWhere(cm, c);
        string key = CoMobKey(w.prefab, planet, boss, w.kind);
        var sp = CoMobSprite(key, boss, out var sz);
        Image mi;
        if(sp != null) {
            mi = PxAt("Mob", p, x + 38f, y + 36f, sz.x, sz.y).gameObject.AddComponent<Image>();
            mi.sprite = sp;
        } else {   // 픽셀 그림이 없는 행성 = 원래 도감 그림
            float f = boss ? 58f : 54f;
            mi = PxAt("Mob", p, x + 38f, y + 36f, f, f).gameObject.AddComponent<Image>();
            mi.sprite = c.Collection_MonsterImage != null ? c.Collection_MonsterImage.sprite : null; mi.preserveAspect = true;
        }
        mi.raycastTarget = false;
        mi.color = unk ? new Color(0f, 0f, 0f, 0.5f) : Color.white;
        if(!unk) { var sh = mi.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.3f); sh.effectDistance = new Vector2(0f, -2f * K); sh.useGraphicAlpha = true; }
        if(unk) PxTextG(p, "?", x + 38f, y + 37f, 22f, Hex("#9fb0d8"), 1.2f);
        else PxTextG(p, gl, x + 66f, y + 64f, 14f, Color.white, 1.4f);
        if(master) { CoSpark(p, x + 10f, y + 64f, 9f, 1f); CoSpark(p, x + 66f, y + 10f, 11f, 1f); CoSpark(p, x + 58f, y + 30f, 6f, 0.7f); }
        // 이름 · 막대
        string label = unk ? "???" : key != null && CoMobName.TryGetValue(key, out var nm) ? nm : (c.Collection_Stage != null ? c.Collection_Stage.text : "");
        PxTextG(p, label, x + 38f, y + 89f, CoLabelSize(label), unk ? Hex("#9fb0d8") : Color.white, unk ? 0f : 1f);
        if(!unk) {
            if(master) PxTextG(p, "완성", x + 38f, y + 104f, 9f, Hex("#ffd23f"), 1f);
            else {
                // 다음 등급까지 C-2a (2026-12-04 사용자 "C-2a 로" · previews/used/dex_bar_c2_abc_C-2a선택.png): 칸 폭 막대 co2_bar10 (0, 94) 76 × 14 · 채움 (+2, +2) 72 × 비율 × 10
                //  안에 '지금 등급에서 잡은 수/다음 등급까지 수' (쉼표 · 띄어쓰기 없음) (38, 101) 8 흰 1.1 — 68 넘으면 줄여요
                var sl = c.slider_Killed;
                int cur = sl != null ? Mathf.RoundToInt(sl.value) : 0, need = sl != null ? Mathf.RoundToInt(sl.maxValue) : 0;
                float r = need > 0 ? Mathf.Clamp01(cur / (float)need) : 0f;
                Plate(p, "co2_bar10_bg", x, y + 98f, 76f, 14f, 0f);   // 이름과 4 띄움 (2026-12-04 사용자 "이름이 막대와 너무 가까워")
                var bf = Plate(p, "co2_bar10_fill", x + 2f, y + 100f, Mathf.Max(6f, 72f * r), 10f, 0f);
                bf.gameObject.SetActive(r > 0f);
                string ks = $"{cur:N0}/{need:N0}";
                float kw = MeasureG(ks, 8f);
                var bt = PxTextG(p, ks, x + 38f, y + 105f, kw > 68f ? 8f * 68f / kw : 8f, Color.white, 1.1f);
                coBars[c] = (bf, bt, ks);
            }
        }
        // 보스 = 게임 보스 아이콘 배지 (2026-12-04 사용자 "A 로" · 행성 지도 보스 스테이지 표시와 같은 그림) — 못 만난 보스도 같아요 · 맨 위에 그려요
        if(boss) PxIcon(p, "IconV3_Boss", x + 6f, y + 5f, 24f, 2f);
    }
    // 줄 높이 112 → 126 (2026-12-04 사용자 "보스 아이콘이 윗줄 막대를 살짝 가려": 막대 아래 112 와 배지 위 −7 사이 7 띄움)
    const float CoRowH = 126f;
    // ---- 렉 줄이기 (2026-12-04 사용자 "도감 열 때 살짝 렉"): 칸을 한 번에 다 만들지 않고 줄에 넣어 프레임마다 4ms 만큼 (위 칸부터)
    readonly Queue<System.Action> coJobs = new Queue<System.Action>();
    readonly System.Diagnostics.Stopwatch coSw = new System.Diagnostics.Stopwatch();
    void CoRunJobs(float ms)
    {
        if(coJobs.Count == 0) return;
        coSw.Restart();
        while(coJobs.Count > 0 && coSw.Elapsed.TotalMilliseconds < ms) {
            var j = coJobs.Dequeue();
            try { j(); } catch(System.Exception e) { Debug.LogException(e); }
        }
    }
    // 처치 수만 바뀌었을 때 막대 · 숫자 고치기
    readonly Dictionary<CollectionData, (Image fill, TextMeshProUGUI text, string last)> coBars = new Dictionary<CollectionData, (Image, TextMeshProUGUI, string)>();
    void CoRefreshBars()
    {
        var keys = new List<CollectionData>(coBars.Keys);
        foreach(var c in keys) {
            var b = coBars[c];
            if(c == null || b.fill == null || b.text == null) continue;
            var sl = c.slider_Killed;
            int cur = sl != null ? Mathf.RoundToInt(sl.value) : 0, need = sl != null ? Mathf.RoundToInt(sl.maxValue) : 0;
            string ks = $"{cur:N0}/{need:N0}";
            if(ks == b.last) continue;
            float r = need > 0 ? Mathf.Clamp01(cur / (float)need) : 0f;
            b.fill.gameObject.SetActive(r > 0f);
            b.fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(6f, 72f * r) * K, b.fill.rectTransform.sizeDelta.y);
            float kw = MeasureG(ks, 8f);
            b.text.text = ks; b.text.fontSize = (kw > 68f ? 8f * 68f / kw : 8f) * K;
            coBars[c] = (b.fill, b.text, ks);
        }
    }
    float CoLabelSize(string s) { float w = MeasureG(s, 10f); return w > 74f ? 10f * 74f / w : 10f; }
    void CoSpark(Transform p, float cx, float cy, float s, float a)
    {
        float k = s / 11f;
        Plate(p, "co2_spark", cx - 8f * k, cy - 8f * k, 16f * k, 16f * k, 4f * k).color = new Color(1f, 1f, 1f, a);
    }
}
