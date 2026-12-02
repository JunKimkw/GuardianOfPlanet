using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 행성 버프 트리 (2026-11-30 사용자 "버프 목록을 많이 만들어서 가운데부터 뻗어 나가게" → "30칸 트리" → 가운데 행성 빼고 단순하게 → "일단 게임에 적용시켜 줘 UI")
//  미리보기: tools/ui_preview/buff_tree30_preview.js (buff_tree30b.png) · 게임 값 한 장 = tools/ui_preview/bt_preview.js → previews/used/buff_tree_single.png
//  그림: render_sprites.js 의 bt_* (같은 CSS) · 뿌리 = 코드로 그린 곡선 (BtCurve) · 글자 = PxTextG (게임 글꼴)
//  원래 버프 창(Tabs Above Buttons/Buffs)이 열리면 판·배경을 숨기고 그 위에 이 판 (퀘스트 · 출석과 같은 아래에서 올라오는 판)
//
//  6 갈래 × (안 1 · 가운데 2 · 바깥 2) = 30칸. 지금 버프 7개(★)는 그 버프(PlanetBuff)를 그대로 올려요. 나머지 23칸은 아직 효과가 없어서 '준비 중' (못 올려요)
//  탐험 시간 단축(BulletSpeedIncrease)은 탐험이 숨겨진 기능이라 트리에서 뺐어요 (저장 레벨은 그대로)
//  열림: 안 = 늘 · 가운데 = 안쪽 칸 Lv.5 (이미 올린 칸은 그대로 열림) · 바깥 = 안쪽 칸 Lv.5 + 진행 조건 (지금은 모두 준비 중)
//
//  미리보기 값 (px, 360 × 780 · 판 위 T = 58 · 아래 바 윗선 710)
//   | 물건 | 자리 · 크기 | 그림 · 색 · 글 |
//   | 판 | (0, 58) 360 × 652 | q_sheet |
//   | 제목 · 닫기 | 가운데 180, T+23 · (318, T+9) 30 | 18 흰 외곽선 2 · ex_close |
//   | 우주석 칩 | (14, T+12) 높이 22 · 그림 16 · 글 12 | st_chip · GradeIcon_Gem_On |
//   | 트리 가운데 | (180, 323) · 반지름 62 / 110 / 150 · 세로 × 1.3 | 갈래 각도 -90 + 60 × b · 가운데 칸 ± 0.30 rad · 바깥 ± 0.40 rad |
//   | 뿌리 | 굵기 6 / 4 / 3 (+ 남색 외곽 4) · 휨 0 / ±0.12 / ±0.10 | 열림 = 갈래 색 · 닫힘 #3e4b63 |
//   | 칸 | 지름 40 / 36 / 32 · 둘레 고리 3 = 레벨 / 10 (위에서 시계 방향) · 안쪽 지름 -6 · 아이콘 × 0.52 | bt_track · bt_disk(고리) · bt_in_on/off · 고른 칸 bt_track_sel + bt_glow (갈래 색) |
//   | 가운데 | 54 · 연 칸 수 18 노랑 외곽선 1.8 (가운데) | bt_core |
//   | 아래 판 | (15, 578) 330 × 126 | bt_panel |   ← 아래 줄 자리는 판 위(Y) 기준 그대로 (+12 · +19.75 · +39 · +62 · +92.5 · +76)
//   |  그림 칸 · 이름 · 별 · 설명 | (27, 603) 42 · 이름 13.5 (77, 610.75) · 별 11 · 설명 10 #cfd8ff (77, 630) | bt_tile |
//   |  레벨 칸 10 | (27, 653) 폭 306 · 높이 7 · 사이 2 | bt_seg_on / off |
//   |  지금 → 다음 | (29, 683.5) 13 흰 · → 11 #9fb0d8 · 13 #7dff9a · 사이 6 | |
//   |  올리기 | (201, 667) 132 × 32 · 우주석 17 + 값 14 + ' 올리기' 13 | bt_btn_gold / gray |
//  Tuning buff_tree 0 = 예전 버프 창
public partial class RemasterUI
{
    const float BtT = 58f, BtCX = 180f, BtCY = 323f, BtSY = 1.3f;
    static readonly float[] BtR = { 62f, 110f, 150f };
    static readonly float[] BtSize = { 40f, 36f, 32f };
    static readonly float[] BtRootW = { 6f, 4f, 3f };
    static readonly string[] BtCol = { "#ffd23f", "#6fb6ff", "#cfd8ff", "#c08bff", "#ff8a8a", "#7dff9a" };
    static readonly string[] BtBranch = { "골드", "경험치", "재료", "쉬는 동안", "별의 먼지", "던전·편의" };

    // 칸: 갈래 b · 고리 r (0 안 · 1 가운데 · 2 바깥) · 자리 i (가운데 · 바깥 고리에서 0 / 1) · 이름 · 아이콘 · 설명 · 지금 버프 종류 (없으면 준비 중) · 조건 글
    class BtNode { public int b, r, i; public string name, icon, desc, cond, key; public PlanetBuff.BuffType? type; public string lv10; public float max; public bool pct = true; }
    static BtNode Bn(int b, int r, int i, string name, string icon, string desc, string lv10, PlanetBuff.BuffType? type = null, string cond = null)
        => new BtNode { b = b, r = r, i = i, name = name, icon = icon, desc = desc, lv10 = lv10, type = type, cond = cond };
    // 효과를 넣은 새 칸 (레벨 = PlanetBuffManager.TreeLv[key] · 값 = 최대 × 레벨 / 10 %)
    static BtNode Bk(BtNode n, string key, float max, bool pct = true) { n.key = key; n.max = max; n.pct = pct; return n; }
    static readonly BtNode[] BtNodes = {
        Bn(0, 0, 0, "골드 획득", "IconV3_Stat_Gold", "몬스터를 잡을 때 얻는 골드가 늘어요", "+100%", PlanetBuff.BuffType.GoldIncrease),   // 아이콘 = 게임 전체 골드 획득 아이콘 (2026-12-03 사용자 "게임 모든 곳에서 다 바꿔야 해")
        Bk(Bn(0, 1, 0, "보스 골드", "PictoIcon_Boss", "보스를 잡을 때 얻는 골드가 늘어요", "+30%"), "bossgold", 0.3f),
        Bk(Bn(0, 1, 1, "관문 골드", "ItemIcon_Trophy_Gold", "관문 보스를 잡을 때 얻는 골드가 늘어요", "+30%"), "gategold", 0.3f),
        Bk(Bn(0, 2, 0, "행운의 골드", "ItemIcon_Badge_Crown", "처치 골드가 두 배가 될 확률", "5%", null, "관문 4"), "gold2x", 0.05f),
        Bk(Bn(0, 2, 1, "스테이지 보너스", "ItemIcon_Chest_Gold", "스테이지를 깨면 그 스테이지에서 번 골드를 더 받아요", "+10%", null, "환생 2"), "stagebonus", 0.1f),
        Bn(1, 0, 0, "경험치 획득", "IconV3_Stat_Exp", "몬스터를 잡을 때 얻는 경험치가 늘어요", "+100%", PlanetBuff.BuffType.EXPIncrease),   // 아이콘 = 게임 전체 경험치 획득 아이콘 (2026-12-03)
        Bk(Bn(1, 1, 0, "보스 경험치", "ItemIcon_Skull", "보스를 잡을 때 얻는 경험치가 늘어요", "+30%"), "bossexp", 0.3f),
        Bk(Bn(1, 1, 1, "레벨 업 노랑 우주석", "GradeIcon_Gem_On", "레벨이 오를 때마다 노랑 우주석을 받아요 (평균)", "+2"), "lvparts", 2f, false),
        Bk(Bn(1, 2, 0, "행운의 경험치", "ItemIcon_Book_1_Purple", "처치 경험치가 두 배가 될 확률", "5%", null, "관문 5"), "exp2x", 0.05f),
        Bk(Bn(1, 2, 1, "쉬는 동안 경험치", "ItemIcon_Battle", "자리를 비운 동안 경험치가 늘어요", "+20%", null, "행성 3"), "offexp", 0.2f),
        Bn(2, 0, 0, "우주석 획득", "GradeIcon_Gem_Off", "우주석을 더 많이 얻어요", "+100%", PlanetBuff.BuffType.StunIncrease),
        Bn(2, 1, 0, "강화석 획득", "stone_core1", "강화석을 더 많이 얻어요", "+50%", PlanetBuff.BuffType.CritChanceIncrease),
        Bk(Bn(2, 1, 1, "노랑 우주석 획득", "GradeIcon_Gem_On", "노랑 우주석을 더 많이 얻어요 (상점 구매 제외)", "+10%"), "parts", 0.1f),
        Bk(Bn(2, 2, 0, "보스 강화석", "ItemIcon_Damage", "보스를 잡을 때 강화석을 받아요 (평균)", "+1", null, "관문 6"), "bossmat", 1f, false),   // 원정 보스는 재료를 안 줘서 +30% 대신 (2026-11-30)
        Bk(Bn(2, 2, 1, "행운의 우주석·강화석", "ItemIcon_Gem_Diamond_Purple", "우주석 · 강화석이 두 배가 될 확률 (상점 구매 제외)", "5%", null, "환생 3"), "matx2", 0.05f),
        Bn(3, 0, 0, "오프라인 최대 시간", "ItemIcon_Calendar", "자리를 비운 동안 쌓이는 시간이 늘어요", "+6시간", PlanetBuff.BuffType.AttackSpeedIncrease),
        Bn(3, 1, 0, "오프라인 보상", "ItemIcon_Chest_Gold", "자리를 비운 동안 받는 보상이 늘어요", "+100%", PlanetBuff.BuffType.DamageIncrease),
        Bn(3, 1, 1, "쉬는 동안 우주석", "GradeIcon_Gem_Off", "자리를 비운 동안 우주석도 받아요", "+20%"),
        Bk(Bn(3, 2, 0, "쉬는 동안 강화석", "stone_core1", "자리를 비운 1시간마다 강화석 (평균)", "+1", null, "관문 3"), "offstone", 1f, false),
        Bk(Bn(3, 2, 1, "돌아오면 선물", "ItemIcon_Gift_Red", "8시간 넘게 쉬고 오면 일반 뽑기권 (Lv × 10% 확률)", "+1", null, "환생 1"), "retgift", 1f, false),
        Bn(4, 0, 0, "별의 먼지", "ItemIcon_Star_Purple", "환생할 때 받는 별의 먼지가 늘어요", "+50%", PlanetBuff.BuffType.CritDamageIncrease),
        Bk(Bn(4, 1, 0, "관문 먼지", "ItemIcon_Earth", "관문을 돌파할 때 별의 먼지를 받아요 (평균)", "+1"), "gatedust", 1f, false),
        Bk(Bn(4, 1, 1, "보스 먼지", "PictoIcon_Fire", "보스를 잡을 때 별의 먼지를 받아요 (평균)", "+1"), "bossdust", 1f, false),
        Bk(Bn(4, 2, 0, "행운의 먼지", "ItemIcon_Star_Purple", "환생할 때 별의 먼지가 두 배가 될 확률", "5%", null, "환생 5"), "dust2x", 0.05f),
        Bk(Bn(4, 2, 1, "기록 보너스", "ItemIcon_Trophy_Gold", "최고 기록을 넘기고 환생하면 별의 먼지 (평균)", "+3", null, "관문 8"), "record", 3f, false),
        Bk(Bn(5, 0, 0, "던전 보상", "ItemIcon_Map", "던전 보상이 늘어요 (골드 · 경험치 · 강화석)", "+20%"), "dungeon", 0.2f),   // 2026-11-30 효과 넣음 (PlanetBuffManager.DungeonRewardMul)
        Bk(Bn(5, 1, 0, "던전 입장권", "ItemIcon_Badge_Crown", "하루 던전 입장권이 늘어요 (Lv × 10% 확률)", "+1"), "dgticket", 1f, false),
        Bk(Bn(5, 1, 1, "던전 목숨", "ItemIcon_Heart_Red", "던전을 시작할 때 목숨이 늘어요 (Lv × 10% 확률)", "+1"), "dglife", 1f, false),   // 2026-11-30 사용자 "던전 시간 제한 없네, 던전 목숨 +1 로"
        Bk(Bn(5, 2, 0, "행운의 던전", "ItemIcon_Gift_Red", "던전 보상이 두 배가 될 확률", "5%", null, "관문 5"), "dg2x", 0.05f),
        Bk(Bn(5, 2, 1, "가속 시간", "ItemIcon_Energy_Blue", "보상으로 받는 2배 가속 시간이 늘어요 (상점 구매 제외)", "+20%", null, "환생 2"), "speedtime", 0.2f),   // 2026-11-30 자동 사냥 → 가속
    };

    readonly SheetHost btHost = new SheetHost { keep = new string[0] };
    int btSel = -1;

    void UpdateBuffTree()
    {
        AgUpdate(btHost, "Buffs", Tuning.Get("buff_tree", 1f) > 0f, BtBuild, BtKey);
        // 원래 버프 창은 화면 전체를 덮는 파란 바탕(창 자체의 Image)이 있어서 판 위쪽 · 아래 메뉴가 파랗게 덮였어요 (2026-11-30 화면 비교 shot_req_136)
        //  → 이 판이 떠 있는 동안 그 바탕만 꺼요. 닫히면(판이 없어지면) 다시 켜요
        if(btHost.page != null) {
            if(btPageBg == null) btPageBg = btHost.page.GetComponent<Image>();
            bool hide = btHost.layer != null;
            if(btPageBg != null && btPageBg.enabled == hide) btPageBg.enabled = !hide;
        }
    }
    Image btPageBg;

    PlanetBuff BtBuff(BtNode n)
    {
        if(n.type == null || PlanetBuffManager.instance == null || PlanetBuffManager.instance.Buffs == null) return null;
        foreach(var b in PlanetBuffManager.instance.Buffs) if(b != null && b.buffType == n.type.Value) return b;
        return null;
    }
    int BtLevel(BtNode n) { if(n.key != null) return PlanetBuffManager.TreeLevel(n.key); var b = BtBuff(n); return b != null ? b.Level : 0; }
    BtNode BtParent(BtNode n) { if(n.r == 0) return null; foreach(var p in BtNodes) if(p.b == n.b && p.r == n.r - 1 && (n.r == 1 || p.i == n.i)) return p; return null; }
    // 0 = 열림 · 1 = 앞 칸 Lv.5 필요 · 2 = 준비 중
    int BtState(BtNode n)
    {
        if(BtBuff(n) == null && n.key == null) return 2;
        if(BtLevel(n) > 0) return 0;
        var p = BtParent(n);
        return (p == null || BtLevel(p) >= 5) && BtCondMet(n) ? 0 : 1;
    }
    string BtKey()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(GameManager.GetParts()).Append('|').Append(btSel).Append('|');
        foreach(var n in BtNodes) sb.Append(BtLevel(n)).Append(',');
        return sb.ToString();
    }

    void BtBuild()
    {
        var h = btHost;
        if(h.body != null) Destroy(h.body.gameObject);
        h.body = PxBox("Body", h.baseRt, 0, 0, 360, 780);
        var s = h.body;
        // 어두운 막을 누르면 원래 창 뒤로 (원래 닫기 버튼 이름을 몰라서 GenPageBack)
        var dimBtn = h.dim != null ? h.dim.GetComponent<Button>() : null;
        if(dimBtn != null) { dimBtn.onClick.RemoveAllListeners(); dimBtn.onClick.AddListener(() => GenPageBack(h.page)); }
        // 판 · 제목 · 닫기 · 우주석
        Plate(s, "q_sheet", 0f, BtT, 360f, MdNavY - BtT, 0f).raycastTarget = true;
        PxTextG(s, "행성 버프", 180f, BtT + 23f, 18f, Color.white, 2f);
        Plate(s, "ex_close", 318f, BtT + 9f, 30f, 30f, 4f);
        MdHit(s, 314f, BtT + 5f, 38f, 38f, () => GenPageBack(h.page));
        string have = GameManager.GetParts().ToString("N0");
        float cw = 4f + 16f + 3f + MeasureG(have, 12f) + 8f;
        Plate(s, "st_chip", 14f, BtT + 12f, cw, 22f, 0f);
        BtIcon(s, "GradeIcon_Gem_On", 14f + 4f + 8f, BtT + 23f, 16f, false);
        PxTextG(s, have, 14f + 4f + 16f + 3f, BtT + 23f, 12f, Color.white, 1.6f, TextAlignmentOptions.Left);

        // 기본 고른 칸 = 올릴 수 있는 첫 칸
        if(btSel < 0 || btSel >= BtNodes.Length) { btSel = 0; for(int k = 0; k < BtNodes.Length; k++) if(BtState(BtNodes[k]) == 0 && BtLevel(BtNodes[k]) < 10) { btSel = k; break; } }

        // 뿌리 (가운데 → 안 → 가운데 → 바깥)
        var pos = new Vector2[BtNodes.Length];
        for(int k = 0; k < BtNodes.Length; k++) pos[k] = BtPos(BtNodes[k]);
        var roots = PxBox("Roots", s, 0, 0, 360, 780);
        for(int k = 0; k < BtNodes.Length; k++) {
            var n = BtNodes[k];
            Vector2 from = new Vector2(BtCX, BtCY);
            var p = BtParent(n);
            if(p != null) from = pos[System.Array.IndexOf(BtNodes, p)];
            float bend = n.r == 0 ? 0f : n.r == 1 ? (n.i == 1 ? -0.12f : 0.12f) : (n.i == 1 ? -0.10f : 0.10f);
            bool on = BtState(n) == 0;
            BtRoot(roots, from, pos[k], bend, BtRootW[n.r], on ? Hex(BtCol[n.b]) : Hex("#3e4b63"));
        }
        // 가운데: 연 칸 수
        int open = 0; foreach(var n in BtNodes) if(BtLevel(n) > 0) open++;
        Plate(s, "bt_core", BtCX - 27f, BtCY - 27f, 54f, 54f, 2f);
        PxTextG(s, open.ToString(), BtCX, BtCY, 18f, Hex("#ffd23f"), 1.8f);   // 2026-11-30 사용자 "14/30 이 아니라 14" — 연 칸 수만
        // 칸
        for(int k = 0; k < BtNodes.Length; k++) {
            var n = BtNodes[k]; int kk = k;
            float sz = BtSize[n.r]; int st = BtState(n); bool sel = k == btSel;
            Vector2 c = pos[k];
            string tag = ((int)sz).ToString();
            if(sel) { var g = Plate(s, "bt_glow_" + tag, c.x - sz / 2f - 2f, c.y - sz / 2f - 2f, sz + 4f, sz + 4f, 12f); g.color = Hex(BtCol[n.b]); }
            Plate(s, (sel ? "bt_track_sel_" : "bt_track_") + tag, c.x - sz / 2f, c.y - sz / 2f, sz, sz, 2f);
            if(st == 0) {
                var ring = Plate(s, "bt_disk_" + tag, c.x - sz / 2f, c.y - sz / 2f, sz, sz, 0f);
                ring.color = Hex(BtCol[n.b]);
                ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true;
                ring.fillAmount = Mathf.Clamp01(BtLevel(n) / 10f);
            }
            Plate(s, (st == 0 ? "bt_in_on_" : "bt_in_off_") + tag, c.x - sz / 2f + 3f, c.y - sz / 2f + 3f, sz - 6f, sz - 6f, 0f);
            BtIcon(s, n.icon, c.x, c.y, sz * 0.52f, st != 0);
            MdHit(s, c.x - sz / 2f - 3f, c.y - sz / 2f - 3f, sz + 6f, sz + 6f, () => { btSel = kk; btHost.key = null; });
        }
        BtDetail(s, BtNodes[btSel]);
        // (FullText = GameFontAll 은 부르지 않아요 — PxTextG 가 이미 게임 글꼴 + 테두리인데 다시 부르면 테두리가 지워져요. 2026-11-30 화면 비교 shot_req_138)
    }

    Vector2 BtPos(BtNode n)
    {
        float th = (-90f + 60f * n.b) * Mathf.Deg2Rad;
        float a = n.r == 0 ? th : th + (n.i == 1 ? 1f : -1f) * (n.r == 1 ? 0.30f : 0.40f);
        float r = BtR[n.r];
        return new Vector2(BtCX + r * Mathf.Cos(a), BtCY + r * BtSY * Mathf.Sin(a));
    }

    void BtIcon(Transform s, string icon, float cx, float cy, float size, bool dim)
    {
        var im = PxAt("Icon", s, cx, cy, size, size).gameObject.AddComponent<Image>();
        im.sprite = Skin(icon); im.preserveAspect = true; im.raycastTarget = false;
        if(im.sprite == null) im.color = Color.clear;
        else if(dim) im.color = new Color(0.42f, 0.42f, 0.48f, 1f);   // 미리보기: grayscale + brightness .45 (색만 비슷하게)
    }

    void BtRoot(Transform s, Vector2 a, Vector2 b, float bend, float w, Color col)
    {
        Vector2 m = (a + b) / 2f + new Vector2((b.y - a.y) * bend, -(b.x - a.x) * bend);
        // CanvasRenderer 를 먼저 붙여요 (2026-11-30 사용자 "버프 창 안 열려": 없으면 MissingComponentException 으로 판을 만들다 멈췄어요)
        var og = Stretch("RootOut", s).gameObject; og.AddComponent<CanvasRenderer>();
        var o = og.AddComponent<BtCurve>(); o.Set(a, m, b, w + 4f, Hex("#0b1030"), K);
        var ig = Stretch("Root", s).gameObject; ig.AddComponent<CanvasRenderer>();
        var i = ig.AddComponent<BtCurve>(); i.Set(a, m, b, w, col, K);
    }

    void BtDetail(Transform s, BtNode n)
    {
        // 2026-11-30 사용자 "올리기가 배경 판이랑 너무 붙어 있어 — 판을 키워서 띄워": 높이 112 → 126 · 위 591 → 578 (버튼 아래 여유 18)
        const float X = 15f, Y = 578f;
        Plate(s, "bt_panel", X, Y, 330f, 126f, 0f).raycastTarget = true;
        int st = BtState(n), lv = BtLevel(n);
        Plate(s, "bt_tile", X + 12f, Y + 12f, 42f, 42f, 0f);
        BtIcon(s, n.icon, X + 12f + 21f, Y + 12f + 21f, 42f * 0.7f, false);
        float nx = X + 62f;
        PxTextG(s, n.name, nx, Y + 19.75f, 13.5f, Color.white, 1.8f, TextAlignmentOptions.Left);
        float sx = nx + MeasureG(n.name, 13.5f) + 5f;
        for(int k = 0; k < 5; k++) {
            bool full = lv >= (k + 1) * 2, half = !full && lv == k * 2 + 1;
            // 2026-11-30 사용자 "별이 너무 어두워" → "별이 서로 색이 다르고 미리보기랑 달라": 글자 ★ 대신 그림 (bt_star_full / half / empty · 11px · 사이 1)
            Plate(s, full ? "bt_star_full" : half ? "bt_star_half" : "bt_star_empty", sx + k * 14f, Y + 19.75f - 6.5f, 13f, 13f, 0f);   // 사용자 "크기가 작아졌어": 11 → 13 · 사이 1
        }
        PxTextG(s, n.desc, nx, Y + 39f, 10f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        // 레벨 칸 10
        float bw = 306f, segW = (bw - 9f * 2f) / 10f;
        for(int k = 0; k < 10; k++) Plate(s, k < lv ? "bt_seg_on" : "bt_seg_off", X + 12f + k * (segW + 2f), Y + 62f, segW, 7f, 0f);
        // 지금 → 다음 · 올리기
        var buff = BtBuff(n);
        float vy = Y + 96.5f;   // 2026-11-30 사용자 "좀 내리고 문구에 테두리": +92.5 → +96.5 · 버튼 +76 → +80 · 글 테두리 굵게
        if(st == 2) {
            PxTextG(s, "해금: " + BtCondFull(n), X + 14f, vy, 11.5f, Hex("#cfd8ff"), 2.2f, TextAlignmentOptions.Left);   // 2026-11-30 사용자 "??? 대신 해금 조건을 적자"
            PxTextG(s, "최대 " + n.lv10, X + 14f, vy - 13f, 9.5f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        } else {
            string now = BtVal(n, buff, lv), next = lv < 10 ? BtVal(n, buff, lv + 1) : null;
            float x = X + 14f;
            PxTextG(s, now, x, vy, 13f, Color.white, 2.4f, TextAlignmentOptions.Left); x += MeasureG(now, 13f) + 6f;
            if(next != null) {
                PxTextG(s, "→", x, vy, 11f, Hex("#9fb0d8"), 1.6f, TextAlignmentOptions.Left); x += MeasureG("→", 11f) + 6f;
                PxTextG(s, next, x, vy, 13f, Hex("#7dff9a"), 2.4f, TextAlignmentOptions.Left);
            }
        }
        // 버튼
        float bx = X + 330f - 12f - 132f, by = Y + 80f;
        bool max = st == 0 && lv >= 10;
        long price = !max ? BtPrice(n, buff, lv) : 0;
        bool can = st == 0 && !max && GameManager.GetParts() >= price;
        Plate(s, can ? "bt_btn_gold" : "bt_btn_gray", bx, by, 132f, 32f, 4f);
        if(st != 0 || max) {
            string t = max ? "최대" : st == 1 ? "앞 칸 Lv.5" : BtCondShort(n);
            PxTextG(s, t, bx + 66f, by + 16f, 13f, Hex("#c8d0e6"), 2.4f);
        } else {
            string ps = price.ToString(), lbl = " 올리기";
            float w = 17f + 4f + MeasureG(ps, 14f) + MeasureG(lbl, 13f), x0 = bx + 66f - w / 2f;
            BtIcon(s, "GradeIcon_Gem_On", x0 + 8.5f, by + 16f, 17f, false);
            PxTextG(s, ps, x0 + 21f, by + 16f, 14f, Color.white, 2.6f, TextAlignmentOptions.Left);
            PxTextG(s, lbl, x0 + 21f + MeasureG(ps, 14f), by + 16f, 13f, Color.white, 2.6f, TextAlignmentOptions.Left);
            MdHit(s, bx, by, 132f, 32f, () => BtBuy(n));
        }
    }

    // 해금 조건 글 ('관문 4' → '관문 4 돌파' · '환생 2' → '환생 2번' · '행성 3' → '행성 3개 클리어')
    static string BtCondWord(string c)
    {
        if(string.IsNullOrEmpty(c)) return null;
        if(c.StartsWith("관문")) return c + " 돌파";
        if(c.StartsWith("환생")) return c + "번";
        if(c.StartsWith("행성")) return c + "개 클리어";
        return c;
    }
    string BtCondFull(BtNode n) { string w = BtCondWord(n.cond); return n.r == 0 ? (w ?? "") : "앞 칸 Lv.5" + (w != null ? " · " + w : ""); }
    // 진행 조건: 관문 N = 원정 최고 기록으로 넘은 관문 수 · 환생 N 번 · 행성 N 개 클리어 (보통 차원)
    bool BtCondMet(BtNode n)
    {
        if(string.IsNullOrEmpty(n.cond)) return true;
        var parts = n.cond.Split(' ');
        if(parts.Length < 2 || !int.TryParse(parts[1], out int need)) return true;
        var am = AugmentManager.Instance;
        if(parts[0] == "관문") return am != null && Mathf.Max(am.BestStage, InfiniteStage.Instance != null ? InfiniteStage.Instance.CurrentStage - 1 : 0) / ExpeditionZones.ZoneLength >= need;
        if(parts[0] == "환생") return am != null && am.RebirthCount >= need;
        if(parts[0] == "행성") { int done = 0, cnt = DimCount(PlanetDimension.Normal); for(int k = 0; k < cnt; k++) if(PlanetDone(PlanetDimension.Normal, PlanetOf(PlanetDimension.Normal, k))) done++; return done >= need; }
        return true;
    }
    string BtCondShort(BtNode n) => BtCondWord(n.cond) ?? (n.r == 0 ? "잠김" : "앞 칸 Lv.5");

    static string BtVal(BtNode n, PlanetBuff buff, int lv) => n.key == null ? BfVal(buff, lv) : n.pct ? "+" + (n.max * lv / 10f * 100f).ToString("0.#") + "%" : "+" + (n.max * lv / 10f).ToString("0.#");
    // 새 칸 값 (우주석): 안 고리 = 지금 버프와 같은 표 · 가운데 × 4 · 바깥 × 15 (초안 · 우주석 수입이 정해지면 다시)
    static readonly long[] BtPriceTable = { 1, 3, 5, 10, 20, 50, 75, 100, 300, 500 };
    static long BtPrice(BtNode n, PlanetBuff buff, int lv)
    {
        if(n.key == null) return buff != null ? buff.getBuffPriceParts() : 0;
        long p = BtPriceTable[Mathf.Clamp(lv, 0, 9)];
        return n.r == 0 ? p : n.r == 1 ? p * 4 : p * 15;
    }

    void BtBuy(BtNode n)
    {
        if(BtState(n) != 0 || BtLevel(n) >= 10) return;
        var b = BtBuff(n);
        long price = BtPrice(n, b, BtLevel(n));
        if(GameManager.GetParts() < price) { ShowMessage("노랑 우주석이 부족해요", $"노랑 우주석 {price}개가 필요해요"); return; }
        if(n.key != null) {
            GameManager.SetParts(-price);
            PlanetBuffManager.TreeLv[n.key] = BtLevel(n) + 1;
        } else if(b != null) b.Upgrade();
        else return;
        if(SoundManager.Instance != null) SoundManager.Instance.Invoke("playBuffSFX", 0.05f);
        btHost.key = null;
    }
}

// 뿌리 곡선 (2차 베지어 · 둥근 끝) — 미리보기 SVG path 와 같은 모양. 좌표는 미리보기 px (부모 왼쪽 위 0,0 · 아래로 +), k = px → 단위
public class BtCurve : MaskableGraphic
{
    Vector2 a, m, b; float w, k = 3f;
    public void Set(Vector2 a, Vector2 m, Vector2 b, float w, Color c, float k)
    {
        this.a = a; this.m = m; this.b = b; this.w = w; this.k = k; color = c; raycastTarget = false;
        SetVerticesDirty();
    }
    Vector2 P(float t) { float u = 1f - t; var p = u * u * a + 2f * u * t * m + t * t * b; return P2(p); }
    Vector2 P2(Vector2 p)
    {
        var r = rectTransform.rect;
        return new Vector2(r.xMin + p.x * k, r.yMax - p.y * k);
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        const int N = 24;
        float hw = w * k / 2f;
        var pts = new Vector2[N + 1];
        for(int i = 0; i <= N; i++) pts[i] = P(i / (float)N);
        for(int i = 0; i <= N; i++) {
            Vector2 d = pts[Mathf.Min(N, i + 1)] - pts[Mathf.Max(0, i - 1)];
            Vector2 nrm = new Vector2(-d.y, d.x).normalized * hw;
            vh.AddVert(pts[i] + nrm, color, Vector2.zero);
            vh.AddVert(pts[i] - nrm, color, Vector2.zero);
            if(i > 0) { int q = i * 2; vh.AddTriangle(q - 2, q - 1, q); vh.AddTriangle(q - 1, q + 1, q); }
        }
        // 둥근 끝 (양 끝에 원)
        foreach(var c in new[] { pts[0], pts[N] }) {
            int start = vh.currentVertCount;
            vh.AddVert(c, color, Vector2.zero);
            for(int j = 0; j <= 16; j++) { float t = j / 16f * Mathf.PI * 2f; vh.AddVert(c + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * hw, color, Vector2.zero); }
            for(int j = 1; j <= 16; j++) vh.AddTriangle(start, start + j, start + j + 1);
        }
    }
}
