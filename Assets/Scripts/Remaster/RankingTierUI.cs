using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;

// 랭킹 B + 등급 (2026-11-29 사용자: "B 좋은데 D 처럼 등급으로 나눠 줘" → "랭킹 B + 등급 저걸로 해 줘, 좋다")
//  미리보기: tools/ui_preview/ranking2_preview.js 의 BT0 (처음 = 은하) · BT2 (항성을 누름) → previews/used/ranking_B_tier_선택.png
//  그림: render_sprites.js 의 rk_* (+ aw_sheet · aw_tabs · aw_tab_on · ex_close · co_bar_bg)
// - 탭: 최고 스테이지 (LeaderBoard_InfiniteStage — 2026-11-29 부터 최고 스테이지를 올려요) · 전투력 (LeaderBoard_TotalDamage)
// - 등급 = 상위 % (은하 1% · 성운 5% · 항성 20% · 행성 50% · 위성 나머지), 전체 인원(Total)으로 계산 — 서버 설정 없음
// - 등급 칸을 누르면 그 등급 맨 위부터 (은하 = 1~3위 카드 + 4위부터 줄). 내 칸은 맨 아래 고정 (순위 · 등급 · 상위 % · 다음 등급까지)
//
// 미리보기 값 (px, 360 × 780): 판 aw_sheet (0, 34) · 제목 19 (가운데 y 60) · ✕ ex_close 30 (318, 46)
//  탭 aw_tabs (16, 84) 328 × 32 · 고른 탭 aw_tab_on (19 + k × 162.5, 87) 159.5 × 26 · 글 12.5 (#3a2400 / #cfd8ff)
//  등급 칸 rk_tier (16 + k × 66.4, 126) 62.4 × 54 (고른 칸 rk_tier_on{k}) · 별 22 (가운데 y 145) · 이름 11 (y 164, 고른 칸 = 등급 색) · 내 등급 'ㄴ' 점 rk_medot (오른쪽 −3, 위 −6) 9
//  은하: 1~3위 카드 rk_top{k} (x 8 · 122 · 236, y 190 (+26: 2·3위)) 116 × (150 − 26) · 왕관 26 / 메달 24 · 배 50 / 42 · 이름 12.5 · 점수 10.5 #ffe14a
//  다른 등급: 머리 판 rk_head (16, 190) 328 × 74 · 별 54 (28, 199) · '항성 등급' 17 #ffd23f (92, 211) · 범위 10.5 #cfd8ff (92, 236)
//  줄 rk_row (16, 시작 + k × 46) 328 × 40: 순위 (가운데 44) 15/13 · 메달 28 · 배 26 (가운데 85) · 이름 13.5 (106) · 점수 12.5 #ffe14a (오른쪽 332)
//  내 칸 rk_me (12, 654) 336 × 96: '1,284위' 20 #ffd23f (24, 677) · 별 24 · '나' 14 · 칩 rk_chip 10.5 #7dff9a · 점수 13 오른쪽 (336, 677)
//   막대 co_bar_bg (24, 704) 310 × 12 · 채움 rk_bar_blue (26, 706) · 다음 등급 별 14 + 글 10.5 #cfd8ff (y 729)
public partial class RemasterUI
{
    static readonly string[] RtBoards = { "LeaderBoard_InfiniteStage", "LeaderBoard_TotalDamage" };
    static readonly string[] RtTierName = { "은하", "성운", "항성", "행성", "위성" };
    static readonly string[] RtTierIcon = { "ItemIcon_Star_Purple", "ItemIcon_Star_Blue", "ItemIcon_Star_Gold", "ItemIcon_Star_Silver", "ItemIcon_Star_Bronze" };
    static readonly string[] RtTierCol = { "#c08bff", "#6fb6ff", "#ffd23f", "#e6ecff", "#ffb36b" };
    static readonly float[] RtTierPct = { 0.01f, 0.05f, 0.20f, 0.50f, 1f };
    static readonly string[] RtMedal = { "ItemIcon_Medal_Gold_1", "ItemIcon_Medal_Silver_1", "ItemIcon_Medal_Bronze_1" };
    const string RtShip = "ship_icon_1";   // 새 픽셀 우주선 (2026-11-30)

    RectTransform rtLayer, rtCard, rtList, rtRwLayer;
    int rtStageTier = -1;   // 최고 스테이지 판에서 내 등급 (등급 보상용)
    static readonly string[] RtHonor = { "#ffd23f", "#e6ecff", "#ffb36b" };
    int rtTab, rtTier = 0, rtSeq;
    // 불러온 것 (탭마다)
    int rtTotal = -1, rtMyRank = -1; double rtMyScore; string rtMyName = "나";
    List<(int rank, string name, double score)> rtRows = new List<(int, string, double)>();
    string rtMsg;

    void UpdateRankingTier()
    {
        if(!rkPage.activeInHierarchy) { if(rtLayer != null) RtClose(); return; }
        if(rtLayer == null) RtOpen();
    }

    void RtOpen()
    {
        MapFont();
        rtLayer = Stretch("RankingB", rkPage.transform);
        rtLayer.SetAsLastSibling();
        rtLayer.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);   // 뒤 원래 페이지를 가려요
        var fit = rtLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", rtLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        rtCard = PxBox("Card", frame, 0f, 0f, 360f, 780f);
        rtTab = 0; rtTier = 0;
        RtLoad();
    }

    void RtClose()
    {
        if(rtLayer != null) Destroy(rtLayer.gameObject);
        rtLayer = null; rtCard = null; rtList = null; rtSeq++;
    }

    static int RtTierEnd(int k, int total) => k >= 4 ? total : Mathf.Max(k + 1, Mathf.CeilToInt(total * RtTierPct[k]));   // 그 등급 마지막 순위 (1부터)
    static int RtTierStart(int k, int total) => k == 0 ? 1 : RtTierEnd(k - 1, total) + 1;
    static int RtTierOf(int rank, int total) { for(int k = 0; k < 5; k++) if(rank <= RtTierEnd(k, total)) return k; return 4; }
    string RtScore(double v) => rtTab == 0 ? "Stage " + ((long)v).ToString("N0") : KNum(v);

    // 불러오기: 전체 인원 · 고른 등급 목록 · 내 순위
    async void RtLoad()
    {
        int seq = ++rtSeq;
        rtRows.Clear(); rtMsg = "불러오는 중이에요";
        RtBuild();
        try {
            if(!AuthenticationService.Instance.IsSignedIn) { rtMsg = "로그인이 필요해요"; RtBuild(); return; }
            string board = RtBoards[rtTab];
            var first = await ServiceHub.Leaderboards.GetScoresAsync(board, new GetScoresOptions() { Limit = 1 });
            if(seq != rtSeq) return;
            rtTotal = first != null ? first.Total : 0;
            if(rtTotal <= 0) { rtMsg = "아직 순위가 없어요"; RtBuild(); return; }
            // 내 순위 먼저 (내 등급을 누르면 내 앞뒤를 보여 주려고 — 2026-11-29 사용자: 415위인데 위성에서 안 보여요, 목록이 등급 맨 위 50명뿐이었어요)
            try {
                var me = await ServiceHub.Leaderboards.GetPlayerScoreAsync(board);
                if(seq != rtSeq) return;
                if(me != null) { rtMyRank = me.Rank + 1; rtMyScore = me.Score; rtMyName = UserNameManager.Display(me.PlayerName); }
                if(rtTab == 0) rtStageTier = rtMyRank > 0 && rtTotal > 0 ? RtTierOf(rtMyRank, rtTotal) : -1;   // 등급 보상은 최고 스테이지 기준
            } catch(System.Exception) { rtMyRank = -1; }   // 내 기록이 없으면 실패해요
            if(seq != rtSeq) return;
            int start = RtTierStart(rtTier, rtTotal), end = RtTierEnd(rtTier, rtTotal);
            if(rtMyRank > 0 && RtTierOf(rtMyRank, rtTotal) == rtTier && rtTier != 0) start = Mathf.Max(start, rtMyRank - Mathf.RoundToInt(Tuning.Get("rank_me_before", 20f)));
            if(rtTier == 0) end = Mathf.Max(end, Mathf.Min(rtTotal, 10));   // 은하가 몇 명뿐이어도 1~10위는 보여요
            if(start > rtTotal) { rtMsg = "이 등급엔 아직 아무도 없어요"; }
            else {
                int limit = Mathf.Clamp(end - start + 1, 1, Mathf.RoundToInt(Tuning.Get("rank_list_max", 50f)));
                var res = await ServiceHub.Leaderboards.GetScoresAsync(board, new GetScoresOptions() { Offset = start - 1, Limit = limit });
                if(seq != rtSeq) return;
                if(res != null && res.Results != null)
                    foreach(var e in res.Results) rtRows.Add((e.Rank + 1, UserNameManager.Display(e.PlayerName), e.Score));
                rtMsg = null;
            }
            RtBuild();
        } catch(System.Exception e) {
            Debug.LogWarning("[랭킹] 불러오기 실패: " + e.Message);
            if(seq == rtSeq) { rtMsg = "불러오지 못했어요"; RtBuild(); }
        }
    }

    void RtBuild()
    {
        if(rtCard == null) return;
        foreach(Transform ch in rtCard) Destroy(ch.gameObject);
        var s = rtCard;
        // 전체 화면 (2026-12-02 사용자 "랭킹 위에 뒷배경이 좀 이상하다, 그냥 전체 화면으로") — 예전 판 위 34 (그 위로 뒤 페이지가 어둡게 비쳤어요)
        //  판을 화면 위아래 밖 40 까지 늘려 둥근 모서리는 화면 밖으로 · 내용 자리는 그대로 (제목 60 = 노치 아래)
        var blk = PxBox("Block", s, 0f, -40f, 360f, 860f);
        blk.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        Plate(s, "aw_sheet", 0f, -40f, 360f, 860f, 0f).raycastTarget = true;
        PxTextG(s, "랭킹", 180f, 60f, 19f, Color.white, 2f);
        Plate(s, "ex_close", 318f, 46f, 30f, 30f, 4f);
        MdHit(s, 314f, 42f, 38f, 38f, () => GenPageBack(rkPage));
        // [🎁 보상] (등급 보상 A, 2026-11-29 사용자 "A 로, 보상은 그대로") — 받을 게 있으면 빨간 점
        Plate(s, "ad_btn_gold", 12f, 45f, 66f, 30f, 4f);
        RtIcon(s, "ItemIcon_Gift_Red", 12f + 17f, 60f, 22f);
        PxTextG(s, "보상", 12f + 31f, 60f, 12.5f, Color.white, 1.6f, TextAlignmentOptions.Left);
        bool rtDot = RtAnyClaim();
        if(rtDot) Plate(s, "mn_dot", 12f + 66f - 9f, 45f - 4f, 12f, 12f, 0f);   // 2026-11-30 빨간 점 통일 (예전 sh_badge_red 알약 그림)
        // 서랍 '랭킹' 칸 점이 읽어요 (등급은 서버 순위를 받아야 알 수 있어서, 랭킹 창에서 마지막으로 본 결과를 기억해요)
        if(PlayerPrefs.GetInt(RankDotKey, 0) != (rtDot ? 1 : 0)) PlayerPrefs.SetInt(RankDotKey, rtDot ? 1 : 0);
        MdHit(s, 10f, 42f, 70f, 36f, RtRewardOpen);
        // 탭 아래 묶음(탭·등급 칸·카드·목록)을 D 만큼 내려요 (2026-11-29 사용자: 살짝 내려 봐)
        float D = Tuning.Get("rank_body_dy", 8f);
        Plate(s, "aw_tabs", 16f, 84f + D, 328f, 32f, 0f);
        string[] tabs = { "최고 스테이지", "전투력" };
        for(int k = 0; k < 2; k++) {
            int kk = k; float tx = 19f + k * 162.5f;
            if(k == rtTab) Plate(s, "aw_tab_on", tx, 87f + D, 159.5f, 26f, 0f);
            PxTextG(s, tabs[k], tx + 79.75f, 100f + D, 12.5f, k == rtTab ? Hex("#3a2400") : Hex("#cfd8ff"));
            MdHit(s, tx, 84f + D, 159.5f, 32f, () => { if(rtTab == kk) return; rtTab = kk; rtTier = 0; rtTotal = -1; rtMyRank = -1; RtLoad(); });
        }
        // 등급 칸 5개 (높이 54 → 40, 2026-11-29 사용자: 등급 버튼을 줄이고 목록을 더 크게)
        int myTier = rtMyRank > 0 && rtTotal > 0 ? RtTierOf(rtMyRank, rtTotal) : -1;
        for(int k = 0; k < 5; k++) {
            int kk = k; float x = 16f + k * 66.4f;
            Plate(s, k == rtTier ? "rk_tier_on" + k : "rk_tier", x, 126f + D, 62.4f, 40f, 0f);
            RtIcon(s, RtTierIcon[k], x + 31.2f, 139f + D, 18f);
            PxTextG(s, RtTierName[k], x + 31.2f, 156f + D, 10f, k == rtTier ? Hex(RtTierCol[k]) : Hex("#cfd8ff"), 1.2f);
            if(k == myTier) {
                Plate(s, "rk_medot" + k, x + 62.4f + 3f - 20f, 120f + D, 20f, 14f, 0f);
                PxTextG(s, "나", x + 62.4f + 3f - 10f, 127f + D, 9f, Hex("#3a2400"));
            }
            MdHit(s, x, 126f + D, 62.4f, 40f, () => { if(rtTier == kk) return; rtTier = kk; RtLoad(); });
        }
        // 목록
        float listTop;
        if(rtTier == 0) {
            for(int k = 0; k < 3; k++) RtTopCard(s, k, k < rtRows.Count ? rtRows[k] : ((int, string, double)?)null, D);
            listTop = 316f + D;   // 카드 아래 10 (shot_req_105 사용자: 여백이 이상해요)
        } else {
            Plate(s, "rk_head", 16f, 176f + D, 328f, 56f, 0f);   // 74 → 56 (목록을 넓히려고)
            RtIcon(s, RtTierIcon[rtTier], 26f + 20f, 176f + D + 28f, 40f);
            PxTextG(s, RtTierName[rtTier] + " 등급", 76f, 193f + D, 16f, Hex(RtTierCol[rtTier]), 1.6f, TextAlignmentOptions.Left);
            string range = rtTier == 4 ? "나머지" : $"상위 {Mathf.RoundToInt(RtTierPct[rtTier - 1] * 100f)}% ~ {Mathf.RoundToInt(RtTierPct[rtTier] * 100f)}%";
            if(rtTotal > 0) { int a = RtTierStart(rtTier, rtTotal), b = RtTierEnd(rtTier, rtTotal); range += a <= b ? $" · {a:N0}위 ~ {b:N0}위 · {b - a + 1:N0}명" : " · 0명"; }
            PxTextG(s, range, 76f, 215f + D, 10.5f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Left);
            listTop = 242f + D;   // 머리 판 아래 10
        }
        // 줄 (스크롤) — 2026-12-02 사용자 "1 2 3 등한테 가려지는 느낌 말고 애초에 흐려져서 안 보이게, 윗부분을"
        //  보는 칸 = 위 판(1~3위 카드 + 그림자 3 · 등급 머리 판) 바로 밑부터 (겹치지 않게), 끝은 그대로 자르고 위 · 아래에 판 색 덮개(rk_fade · rk_fade_up, 높이 rank_fade 24)
        //  위 덮개는 스크롤한 만큼 진해져요 (처음 열면 첫 줄이 또렷, 올라가는 줄은 카드에 닿기 전에 흐려져 사라져요) · 아래 덮개는 끝까지 내리면 옅어져요 (마지막 줄이 또렷)
        //  (예전: 보는 칸을 흐림 폭만큼 위로 늘려 카드 아래를 덮었어요 → 줄이 카드 위로 그려지거나, 줄이면 카드 뒤로 들어가는 것처럼 잘렸어요)
        const float listBottom = 646f;
        float above = rtTier == 0 ? 306f + D + 3f : 232f + D;
        float fade = Mathf.Max(1f, Tuning.Get("rank_fade", 24f)), gap = listTop - above, viewH = listBottom - above;
        var view = PxBox("List", s, 0f, above, 360f, viewH);
        view.gameObject.AddComponent<RectMask2D>();
        view.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        int from = rtTier == 0 ? 3 : 0, n = Mathf.Max(0, rtRows.Count - from);
        float contentH = Mathf.Max(viewH, gap + n * 46f + 30f), maxY = contentH - viewH;
        var content = PxBox("Content", view, 0f, 0f, 360f, contentH);
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.content = content; sr.viewport = view; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40f;
        for(int i = 0; i < n; i++) { var r = rtRows[from + i]; RtRow(content, 16f, gap + i * 46f, r.rank, r.name, r.score, r.rank == rtMyRank); }
        int meIdx = rtRows.FindIndex(r => r.rank == rtMyRank) - from;
        if(meIdx >= 0)   // 내 줄이 목록 가운데쯤 오게
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(gap + meIdx * 46f + 20f - viewH / 2f, 0f, maxY) * K);
        var fTop = Plate(s, "rk_fade", 0f, above, 360f, fade, 0f); fTop.color = RtSheetCol(above);
        var fBot = Plate(s, "rk_fade_up", 0f, listBottom - fade, 360f, fade, 0f); fBot.color = RtSheetCol(listBottom);
        System.Action upd = () => {
            if(content == null || fTop == null || fBot == null) return;
            float y = content.anchoredPosition.y / K;
            var c1 = fTop.color; c1.a = Mathf.Clamp01(y / fade); fTop.color = c1;
            var c2 = fBot.color; c2.a = Mathf.Clamp01((maxY - y) / fade); fBot.color = c2;
        };
        sr.onValueChanged.AddListener(_ => upd());
        upd();
        if(!string.IsNullOrEmpty(rtMsg)) PxTextG(s, rtMsg, 180f, listTop + 30f, 13f, Hex("#cfd8ff"), 1.2f);
        // 내 칸
        RtMeCard(s, myTier);
        CrispTexts(rtLayer, true);
    }

    // 판(aw_sheet: 위 −40 ~ 아래 820 = 860, 9-slice 위 24 만 고정) 그 높이의 색 — CSS 그라데이션 #2c3570 → #1a1f44 (테두리 3 아래 597 에 걸쳐)
    //  목록 위아래 덮개를 판과 같은 색으로 물들이려고 (2026-12-02)
    Color RtSheetCol(float y)
    {
        float yy = y + 40f, py = yy < 24f ? yy : 24f + (yy - 24f) * (576f / 836f);
        return Color.Lerp(Hex("#2c3570"), Hex("#1a1f44"), Mathf.Clamp01((py - 3f) / 597f));
    }

    void RtIcon(Transform s, string icon, float cx, float cy, float size)
    {
        var im = PxAt("Icon", s, cx, cy, size, size).gameObject.AddComponent<Image>();
        im.sprite = Skin(icon); im.preserveAspect = true; im.raycastTarget = false;
        if(im.sprite == null) im.color = Color.clear;
    }

    void RtTopCard(Transform s, int k, (int rank, string name, double score)? e, float D = 0f)
    {
        float[] xs = { 122f, 8f, 236f };   // 1위 가운데 · 2위 왼쪽 · 3위 오른쪽
        float x = xs[k], dy = k == 0 ? 0f : 20f, y = 176f + D + dy, cx = x + 58f;   // 카드 150 → 130 (목록을 넓히려고)
        Plate(s, "rk_top" + k, x, y, 116f, 130f - dy, 4f);
        float iy = y + 8f;
        if(k == 0) { RtIcon(s, "ItemIcon_Badge_Crown", cx, iy + 11f, 22f); iy += 22f; }
        else { RtIcon(s, RtMedal[k], cx, iy + 10f, 20f); iy += 20f; }
        float ship = k == 0 ? 40f : 34f;
        RtIcon(s, RtShip, cx, iy + 4f + ship / 2f, ship); iy += 4f + ship;
        string nm = RtFit(e.HasValue ? e.Value.name : "-", 12.5f, 104f, out float fs);   // 긴 이름이 카드 밖으로 (shot_req_105)
        PxTextG(s, nm, cx, iy + 12f, fs, Hex(RtHonor[k]), 1.6f);   // 명예: 1~3위 이름 금 · 은 · 동
        if(e.HasValue) PxTextG(s, RtScore(e.Value.score), cx, iy + 29f, 10.5f, Hex("#ffe14a"), 1.2f);
    }

    // 폭에 맞게: 글자를 0.7 배까지 줄이고, 그래도 길면 뒤를 '…' 로
    string RtFit(string t, float size, float maxW, out float fs)
    {
        fs = size;
        if(string.IsNullOrEmpty(t)) return t;
        float w = MeasureG(t, size);
        if(w <= maxW) return t;
        fs = Mathf.Max(size * 0.7f, size * maxW / w);
        if(MeasureG(t, fs) <= maxW) return t;
        string body = t;
        while(body.Length > 1 && MeasureG(body + "…", fs) > maxW) body = body.Substring(0, body.Length - 1);
        return body.TrimEnd() + "…";
    }

    void RtRow(Transform p, float x, float y, int rank, string name, double score, bool me)
    {
        Plate(p, me ? "rk_row_me" : "rk_row", x, y, 328f, 40f, me ? 3f : 0f);
        float cy = y + 20f;
        if(rank >= 1 && rank <= 3) RtIcon(p, RtMedal[rank - 1], x + 26f, cy, 28f);
        else { string rs = rank.ToString("N0"); PxTextG(p, rs, x + 26f, cy, rs.Length > 3 ? 13f : 15f, me ? Hex("#3a2000") : Color.white, me ? 0f : 1.4f); }
        RtIcon(p, RtShip, x + 58f, cy, 26f);
        float nameW = 316f - 78f - MeasureG(RtScore(score), 12.5f) - 10f;   // 이름은 점수 앞까지 (길면 줄이고 자르기)
        name = RtFit(name, 13.5f, nameW, out float nfs);
        PxTextG(p, name, x + 78f, cy, nfs, me ? Hex("#3a2000") : rank >= 1 && rank <= 3 ? Hex(RtHonor[rank - 1]) : Color.white, me ? 0f : 1.4f, TextAlignmentOptions.Left);
        PxTextG(p, RtScore(score), x + 316f, cy, 12.5f, me ? Hex("#3a2000") : Hex("#ffe14a"), me ? 0f : 1.2f, TextAlignmentOptions.Right);
    }

    void RtMeCard(Transform s, int myTier)
    {
        Plate(s, "rk_me", 12f, 654f, 336f, 96f, 4f);
        if(rtMyRank <= 0 || rtTotal <= 0) {
            PxTextG(s, rtMsg == null ? "아직 내 순위가 없어요" : "-", 180f, 702f, 13f, Hex("#cfd8ff"), 1.2f);
            return;
        }
        float y = 677f, x = 24f;
        string rk = rtMyRank.ToString("N0") + "위";
        PxTextG(s, rk, x, y, 20f, Hex("#ffd23f"), 1.6f, TextAlignmentOptions.Left);
        x += MeasureG(rk, 20f) + 6f;
        RtIcon(s, RtTierIcon[myTier], x + 12f, y, 24f); x += 24f + 6f;
        PxTextG(s, "나", x, y, 14f, Color.white, 1.6f, TextAlignmentOptions.Left); x += MeasureG("나", 14f) + 8f;
        int pct = Mathf.Max(1, Mathf.CeilToInt(rtMyRank * 100f / rtTotal));
        string chip = $"{RtTierName[myTier]} · 상위 {pct}%";
        float cw = MeasureG(chip, 10.5f) + 16f;
        Plate(s, "rk_chip", x, y - 9f, cw, 18f, 0f);
        PxTextG(s, chip, x + cw / 2f, y, 10.5f, Hex("#7dff9a"), 1f);
        PxTextG(s, RtScore(rtMyScore), 336f, y, 13f, Hex("#ffe14a"), 1.2f, TextAlignmentOptions.Right);
        // 다음 등급까지
        Plate(s, "co_bar_bg", 24f, 704f, 310f, 12f, 0f);
        int a = RtTierStart(myTier, rtTotal), b = RtTierEnd(myTier, rtTotal);
        float ratio = myTier == 0 ? 1f : Mathf.Clamp01((b - rtMyRank + 1f) / Mathf.Max(1f, b - a + 1f));
        if(ratio > 0f) Plate(s, "rk_bar_blue", 26f, 706f, Mathf.Max(8f, 306f * ratio), 8f, 0f);
        string next = myTier == 0 ? "가장 높은 은하 등급이에요" : $"{RtTierName[myTier - 1]}까지 약 {rtMyRank - (a - 1):N0}위 더";
        RtIcon(s, RtTierIcon[Mathf.Max(0, myTier - 1)], 31f, 729f, 14f);
        PxTextG(s, next, 42f, 729f, 10.5f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Left);
    }

    // ---- 등급 보상 A (미리보기 ranking2_preview.js RW 의 A → previews/used/ranking_reward_abc_A선택.png)
    //  최고 스테이지 등급에 처음 오르면 한 번: 행성 💎100 · 항성 💎300 + 스페셜 뽑기권 1 · 성운 💎1,000 + 레전더리 확정 1 · 은하 💎3,000 + 레전더리 확정 3
    //  (레전더리 확정 = 상점 초보자 패키지와 같은 gachaOneMust 바로 뽑기). 더 높은 등급에 바로 오르면 아래 등급도 받을 수 있어요
    //  판 (px): q_sheet (0, 392) 360 × 388 · 제목 선물 26 + '등급 보상' 19 (+29) · 설명 11 (+57)
    //   줄 (16, +76 + k × 52) 328 × 46 (받을 수 있으면 rk_tier_on{k}) · 별 26 · 이름 13 등급 색 · % 9.5 · 보상 그림 18 + 수 11 · 오른쪽 받기/받음/잠김 54 × 26
    //   명예 줄 (16, +288) 328 × 36 왕관 22 + 10.5 · [닫기] ad_btn_gray (80, +334) 200 × 40
    static readonly int[] RtRwDia = { 3000, 1000, 300, 100 };
    bool RtCanClaim(int k) => k >= 0 && k <= 3 && rtStageTier >= 0 && rtStageTier <= k && AugmentManager.Instance != null && !AugmentManager.Instance.RankRewardClaimed.Contains(k);
    internal const string RankDotKey = "rank_reward_dot";
    bool RtAnyClaim() { for(int k = 0; k < 4; k++) if(RtCanClaim(k)) return true; return false; }

    void RtRewardOpen()
    {
        if(rtCard == null) return;
        if(rtRwLayer != null) Destroy(rtRwLayer.gameObject);
        rtRwLayer = PxBox("Reward", rtCard, 0f, 0f, 360f, 780f);
        rtRwLayer.SetAsLastSibling();
        var dim = PxBox("Dim", rtRwLayer, -200f, -400f, 760f, 1600f);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(RtRewardClose);
        var s = PxBox("Sheet", rtRwLayer, 0f, 0f, 360f, 780f);
        const float Y = 392f;
        Plate(s, "q_sheet", 0f, Y, 360f, 400f, 0f).raycastTarget = true;
        float tw = MeasureG("등급 보상", 19f), x0 = 180f - (26f + 6f + tw) / 2f;
        RtIcon(s, "ItemIcon_Gift_Red", x0 + 13f, Y + 29f, 26f);
        PxTextG(s, "등급 보상", x0 + 32f, Y + 29f, 19f, Color.white, 2f, TextAlignmentOptions.Left);
        PxTextG(s, "최고 스테이지 등급에 처음 오르면 한 번 받아요", 180f, Y + 57f, 11f, Hex("#cfd8ff"));
        string[] pct = { "상위 1%", "상위 5%", "상위 20%", "상위 50%" };
        for(int k = 0; k < 4; k++) {
            int kk = k; float ry = Y + 76f + k * 52f;
            bool can = RtCanClaim(k), done = AugmentManager.Instance != null && AugmentManager.Instance.RankRewardClaimed.Contains(k);
            Plate(s, can ? "rk_tier_on" + k : "rk_row", 16f, ry, 328f, 46f, 0f);
            RtIcon(s, RtTierIcon[k], 16f + 21f, ry + 23f, 26f);
            PxTextG(s, RtTierName[k], 56f, ry + 16f, 13f, Hex(RtTierCol[k]), 1.4f, TextAlignmentOptions.Left);
            PxTextG(s, pct[k], 56f, ry + 32f, 9.5f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
            // 보상
            var items = new List<(string ic, string n)> { ("ItemIcon_Gem_Diamond_Purple", RtRwDia[k].ToString("N0")) };
            if(k == 0) items.Add(("ItemIcon_Chest_Skull", "×3")); else if(k == 1) items.Add(("ItemIcon_Chest_Skull", "×1")); else if(k == 2) items.Add(("ItemIcon_Ticket_Gold", "×1"));
            float ix = 116f;
            foreach(var (ic, n) in items) {
                RtIcon(s, ic, ix + 9f, ry + 23f, 18f);
                PxTextG(s, n, ix + 20f, ry + 23f, 11f, Color.white, 1.2f, TextAlignmentOptions.Left);
                ix += 20f + MeasureG(n, 11f) + 8f;
            }
            // 받기 · 받음 · 잠김
            float bx = 16f + 328f - 8f - 54f, by = ry + 10f;
            if(can) {
                Plate(s, "ad_btn_gold", bx, by, 54f, 26f, 4f);
                PxTextG(s, "받기", bx + 27f, by + 13f, 12f, Color.white, 1.6f);
                MdHit(s, bx - 4f, ry, 62f, 46f, () => RtClaim(kk));
            } else {
                Plate(s, "rk_chip", bx, by + 4f, 54f, 18f, 0f);
                if(done) PxTextG(s, "받음", bx + 27f, by + 13f, 11f, Hex("#7dff9a"), 1f);
                else RtIcon(s, "Icon_Lock03", bx + 27f, by + 13f, 14f);
            }
        }
        Plate(s, "co_gr_bg", 16f, Y + 288f, 328f, 36f, 0f);
        RtIcon(s, "ItemIcon_Badge_Crown", 16f + 21f, Y + 306f, 22f);
        PxTextG(s, "1~3위는 랭킹에서 이름이 금 · 은 · 동으로 빛나요", 16f + 38f, Y + 306f, 10.5f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Left);
        Plate(s, "ad_btn_gray", 80f, Y + 334f, 200f, 40f, 4f);
        PxTextG(s, "닫기", 180f, Y + 354f, 15f, Color.white, 2f);
        MdHit(s, 80f, Y + 334f, 200f, 40f, RtRewardClose);
        CrispTexts(rtRwLayer, true);
        StartCoroutine(SlideIn(s, 1f));
    }

    void RtRewardClose()
    {
        if(rtRwLayer != null) Destroy(rtRwLayer.gameObject);
        rtRwLayer = null;
    }

    void RtClaim(int k)
    {
        if(!RtCanClaim(k)) return;
        AugmentManager.Instance.RankRewardClaimed.Add(k);
        GameManager.SetDiamond(RtRwDia[k]);
        if(k == 2) GachaManager.Instance.addTicket(GachaData.GachaType.Special, 1);
        if(k <= 1) GachaManager.Instance.gachaOneMust(k == 0 ? 3 : 1, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, Equips.MaterialClass.Legendary, false, 3);   // 레전더리 확정 (초보자 패키지와 같아요)
        if(DataPersistenceManager.instance != null) DataPersistenceManager.instance.SaveGameNow();
        Toast(RtTierName[k] + " 등급 보상을 받았어요", Color.white, false, 1);
        RtRewardClose();
        RtBuild();
        RtRewardOpen();
    }
}
