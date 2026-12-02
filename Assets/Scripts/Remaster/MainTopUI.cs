using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 메인 화면 C안 2단계 — 위쪽 (2026-11-28 사용자: "2단계 위쪽 해 줘", previews/main_new.png 의 C 왼쪽 그림, main3_preview.js 의 slimTop · expedition)
// - 2026-11-27 사용자 "B 좋다" (previews/new/top_hud5.png 의 B, top_hud5_preview.js 의 B): 위쪽 바 계열로 바꿨어요
//   맨 위 꽉 찬 자원 바(28) + 빛나는 경험치 줄(4) + 바 밑 왼쪽 얇은 줄(24)에 [Lv · % | 스테이지 · 목숨 · 처치]
//   원정·증강·환생·출격 무기는 손잡이 위 오른쪽 [★ 원정 N] 버튼 → 아래에서 올라오는 원정 창 (아래 '원정' 부분)
// - 글자·숫자는 원래 UI 글자를 그대로 따라 써요 (계산 코드는 원래 것). 원래 칸은 CanvasGroup 으로 숨겨요
// - 자원 칩을 누르면 원래 + 버튼 (상점) 그대로. ≡ 메뉴는 서랍 '기지' 다섯째 칸으로 옮겼어요
// - 서랍이 꺼져 있으면(main_drawer 0) 예전 큰 원정 칸 그대로
public partial class RemasterUI
{
    RectTransform mtTop;
    Image mtExpFill;
    RectTransform mtMenuBtn;   // 메뉴 창(Popup_LobbyMenu)을 이 버튼 밑에 붙여요
    TextMeshProUGUI mtLvTx, mtPctTx, mtStageTx, mtHpTx, mtKillTx;
    readonly TextMeshProUGUI[] mtResTx = new TextMeshProUGUI[4];
    static void MtSet(TextMeshProUGUI t, string v) { if(t != null && t.text != v) t.text = v; }
    readonly List<CanvasGroup> mtStageCg = new List<CanvasGroup>();
    bool mtStageHidden;
    string mtKey;
    float mtNext;
    Transform mtTopbar, mtIS;   // Canvas/Lobby/Topbar · Canvas/InfiniteStage

    // 위쪽 바를 노치 아래 안전 영역에서 얼마나 내릴지 (1 = 안전 영역 끝, 0.6 = 40% 위로). 2026-11-27 사용자 "아이폰에서 조금 더 올려도"
    static float MtSafeMul() => Mathf.Clamp01(Tuning.Get("top_safe_mul", 0.6f));
    // 숫자가 바뀌어도 겹치지 않게: 실제 폭과 숫자를 모두 '0' 으로 바꾼 폭 중 큰 것
    float MtW(string t, float size)
    {
        var z = new System.Text.StringBuilder(t.Length);
        foreach(char c in t) z.Append(char.IsDigit(c) ? '0' : c);
        return Mathf.Max(MeasureG(t, size), MeasureG(z.ToString(), size));
    }
    static string MtText(Transform t, string path) { var x = t != null ? t.Find(path) : null; var tm = x != null ? x.GetComponent<TMP_Text>() : null; return tm != null ? tm.text : ""; }
    static Sprite MtSprite(Transform t, string path) { var x = t != null ? t.Find(path) : null; var im = x != null ? x.GetComponent<Image>() : null; return im != null ? im.sprite : null; }

    // MdBuild 끝에서
    void MtBuild()
    {
        mtTopbar = mdLobby.transform.Find("Topbar");
        mtIS = mdLobby.transform.parent.Find("InfiniteStage");
        // 원래 위쪽 칸 숨기기: 레벨 · 자원 두 줄 · ≡ (메뉴 창 Popup_LobbyMenu 는 그대로)
        if(mtTopbar != null) foreach(Transform t in mtTopbar) {
            if(t.name == "Popup_LobbyMenu") continue;
            var cg = Cg(t.gameObject); SetCg(cg, false);
            if(!mdHidden.Contains(cg)) mdHidden.Add(cg);
        }
        mtStageCg.Clear();
        foreach(var n in new[] { "Stage", "Health", "MonsterCount" }) { var t = mtIS != null ? mtIS.Find(n) : null; if(t != null) mtStageCg.Add(Cg(t.gameObject)); }
        mtStageHidden = false;
        mtTop = Rect("Top", mdFrame, new Vector2(1080, 110 * K), Vector2.zero);
        mtTop.anchorMin = mtTop.anchorMax = new Vector2(0.5f, 1f); mtTop.pivot = new Vector2(0.5f, 1f);
        mtTop.SetSiblingIndex(mdDim.GetSiblingIndex());   // 서랍 어두운 막 아래
        mtKey = null;
    }

    void MtTeardown()
    {
        if(mtStageHidden) { foreach(var cg in mtStageCg) SetCg(cg, true); mtStageHidden = false; }
        exEntry = exSheet = null; exStageTx = null; exRebFill = null; mnSheet = null;   // mdLayer 와 같이 지워져요
        mtTop = null;   // mdLayer 와 같이 지워져요
    }

    // UpdateMainDrawer 에서 (visible = 메인 화면이 보일 때)
    void MtUpdate(bool visible)
    {
        if(mtTop == null) return;
        bool stageHide = visible;
        if(stageHide != mtStageHidden) { mtStageHidden = stageHide; foreach(var cg in mtStageCg) SetCg(cg, !stageHide); }
        if(!visible) return;
        GenSafe(mdFrame.sizeDelta.y, out float st, out _);
        st *= MtSafeMul();
        if(Mathf.Abs(mtTop.anchoredPosition.y + st) > 0.5f) mtTop.anchoredPosition = new Vector2(0f, -st);
        MtPlaceMenuPopup();
        if(Time.unscaledTime < mtNext) return;
        mtNext = Time.unscaledTime + 0.2f;
        float ef = MtExp(out string pct);
        MtExpFill(ef);
        bool stageOn = mtIS != null && mtIS.Find("Stage") != null && mtIS.Find("Stage").gameObject.activeInHierarchy;
        string lv = MtText(mtTopbar, "Level/LevelMark/Text_Level");
        string[] res = { MtText(MtRes("Coin"), "Amount"), MtText(MtRes("Gem"), "Amount"), MtText(MtRes("Ore"), "Amount"), MtText(MtRes("Parts"), "Amount") };
        string stage = stageOn ? MtText(mtIS, "Stage/Text (TMP)") : "", hp = stageOn ? MtText(mtIS, "Health/Text (TMP)") : "", kill = stageOn ? MtText(mtIS, "MonsterCount/Text (TMP)") : "";
        // 2026-11-28 점검: 코인 숫자가 바뀔 때마다 위쪽을 통째로 다시 만들어 칩(상점 +) 누른 게 씹혔어요
        //  → 글자 길이(=자리)가 바뀔 때만 다시 만들고, 아니면 글자만 바꿔요
        if(Tuning.Get("top_v2", 1f) > 0f) { MtUpdate2(lv, ef, res, stageOn, stage, kill); return; }
        string layout = stageOn + ":" + lv.Length + ":" + pct.Length + ":" + string.Join(",", System.Array.ConvertAll(res, r => r.Length)) + ":" + stage.Length + "," + hp.Length + "," + kill.Length;
        if(layout != mtKey) { mtKey = layout; MtBuildTop(lv, pct, res, stageOn); MtExpFill(ef); return; }
        MtSet(mtLvTx, "Lv " + lv); MtSet(mtPctTx, pct);
        for(int i = 0; i < 4; i++) MtSet(mtResTx[i], res[i]);
        MtSet(mtStageTx, stage); MtSet(mtHpTx, hp); MtSet(mtKillTx, kill);
    }

    // 자원 두 줄 (같은 이름 Group_ResourceBar 두 개라 Find 로는 둘째를 못 찾아요 → 자식 이름으로 찾아요)
    Transform MtRes(string name)
    {
        if(mtTopbar == null) return null;
        foreach(Transform g in mtTopbar) { var t = g.Find(name); if(t != null) return t; }
        return null;
    }

    // 메뉴 창(원래 Topbar/Popup_LobbyMenu, 기준점 오른쪽 위)은 원래 ≡ 버튼 밑 자리에 고정돼 있어서 엉뚱한 곳에 떴어요 (2026-11-27 스크린샷)
    //  → 열려 있으면 기준점을 우리 [메뉴] 버튼의 오른쪽 아래 + 4px 로 옮겨요
    static readonly Vector3[] mtMenuCorners = new Vector3[4];
    void MtPlaceMenuPopup()
    {
        if(mtMenuBtn == null || mtTopbar == null) return;
        var pop = mtTopbar.Find("Popup_LobbyMenu") as RectTransform;
        if(pop == null || !pop.gameObject.activeInHierarchy) return;
        mtMenuBtn.GetWorldCorners(mtMenuCorners);   // 0 왼아래 · 1 왼위 · 2 오른위 · 3 오른아래
        var parent = pop.parent as RectTransform;
        Vector3 target = mtMenuCorners[3] + (mtMenuCorners[0] - mtMenuCorners[1]) * (4f / 22f);   // 버튼 높이 22 기준 4px 아래
        Vector2 off = new Vector2(pop.pivot.x - 1f, pop.pivot.y - 1f);   // 기준점이 오른쪽 위가 아니어도 맞게
        Vector3 cur = pop.position;
        Vector3 want = target + parent.TransformVector(new Vector3(off.x * pop.rect.width, off.y * pop.rect.height, 0f));
        if((cur - want).sqrMagnitude > 1e-6f) pop.position = new Vector3(want.x, want.y, cur.z);
    }

// ===== 위쪽 바 v2 (2026-11-30 사용자 "그 위에 바 UI 들 적용") — previews/new/top_hud21_ingame_life.png 의 위쪽 (top_hud15/21 의 topNoLife)
    //  미리보기 값 (px, 360 × 780): 육각 레벨 tb2_hex (6, 7, 36 × 40) 'Lv' 7 #9fe6ff (가운데 24, 23) · 숫자 12 흰 (24, 31) · 경험치 (6, 50, 36 × 4) 남색 판 + #4fd2ff
    //   가운데 (2026-11-30 "Stage 50 + 밑에 진행률 바"): 판 없이 'Stage' 12 + 숫자 18 · 아래 진행 막대 72 × 6 (가운데 x 186, 위 29.5) #7dff9a = 잡은 적 ÷ 전체
    //   오른쪽 자원 알약 tb2_res 78 × 22 (276, 8) · (276, 34): 아이콘 26 가운데 (276, +11) · 숫자 12 흰 가운데 x 312 · + 버튼 tb2_plus 16 (336, +3 · 세로 가운데)
    //  목숨(❤)은 위쪽에 없어요 → 맞았을 때만 우주선 위 HP 막대 (HitHpBarUI.cs). 광석 · 부품은 위쪽에서 뺐어요 (사용자 "강화석이랑 노란 강화석 없애고")
    //  top_v2 0 이면 예전 바 (MtBuildTop)
    Image mtXp2Fill, mtProg2Fill;
    readonly List<Image> mtHpSegs = new List<Image>(), mtHpHi = new List<Image>();
    int mtHpShown = -1;
    // 실드 칸 (HP 칸 끝 · 흰 보호막, 2026-12-02 사용자 hp_shield_abc C): 칸마다 [빛 · 바탕 · 위 밝은 줄]
    //  남은 실드만 그려요 — 쓴 실드는 칸째 없어져요 (2026-12-02 사용자 "없어진 실드는 그냥 없애 줘", 예전엔 점선 칸)
    static int MtShieldLeft() { var a = AugmentManager.Instance; return a != null ? Mathf.Clamp(a.ShieldBlocksLeft, 0, 6) : 0; }
    // 레벨 엠블럼 단계 (Tuning lv_tier2~6 = 그 단계가 시작하는 레벨). 기본: 50 은 · 150 금 · 300 에메랄드 · 600 보라 · 1000 프리즘
    static int MtLvTier(string lvText)
    {
        int lv = 0;
        foreach(char c in lvText) if(char.IsDigit(c)) lv = lv * 10 + (c - '0'); else if(lv > 0) break;
        if(lvText.Contains("MAX")) lv = 99999;
        float[] at = { Tuning.Get("lv_tier2", 50f), Tuning.Get("lv_tier3", 150f), Tuning.Get("lv_tier4", 300f), Tuning.Get("lv_tier5", 600f), Tuning.Get("lv_tier6", 1000f) };
        int t = 1;
        for(int i = 0; i < at.Length; i++) if(lv >= at[i]) t = i + 2;
        return t;
    }
    // 목숨 (지금 · 최대). 최대 = 최대 실드 (시작 실드 3 + 증강 보너스, 실드 고정이면 그 칸 — 2026-12-01 증강 v3 2단계) (지금이 더 많으면 지금)
    static void MtLives(out int n, out int max)
    {
        var st = InfiniteStage.Instance;
        n = st != null ? Mathf.Max(0, st.playerHealth) : 0;
        max = Mathf.Clamp(Mathf.Max(st != null ? st.MaxShield : 3, n), 1, 10);
    }
    float mtXp2W = 34f;
    RectTransform mtStagePill;
    float mtPillW;

    // 큰 숫자 줄이기 (213,005 → 213K). 글자(1.11B 처럼 이미 줄인 것)는 그대로
    static string MtShort(string v)
    {
        var digits = new System.Text.StringBuilder();
        foreach(char c in v) { if(char.IsDigit(c)) digits.Append(c); else if(c != ',') return v; }
        if(digits.Length == 0 || !long.TryParse(digits.ToString(), out long n)) return v;
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        if(n >= 1000000000L) return (System.Math.Floor(n / 1e7) / 100.0).ToString("0.##", ci) + "B";
        if(n >= 1000000L) return (System.Math.Floor(n / 1e4) / 100.0).ToString("0.##", ci) + "M";
        if(n >= 10000L) return (n / 1000L) + "K";
        return n.ToString("N0", ci);
    }

    void MtUpdate2(string lv, float ef, string[] res, bool stageOn, string stage, string kill)
    {
        string c0 = MtShort(res[0]), c1 = MtShort(res[1]);
        MtLives(out int hpN, out int hpMax);
        int shN = MtShieldLeft();   // 남은 실드 수 = 칸 수 (바뀌면 HP 줄을 다시 그려요 — 맞을 때 · 스테이지 시작 때만)
        string layout = "v2:" + stageOn + ":" + lv.Length + ":" + MtLvTier(lv) + ":" + c0.Length + "," + c1.Length + ":" + stage.Length + ":" + hpMax + ":" + shN;
        if(layout != mtKey) { mtKey = layout; MtBuildTop2(lv, c0, c1, stageOn, stage, hpMax, shN); mtHpShown = -1; }
        // 작은 HP 칸 색 (목숨이 바뀔 때만)
        if(hpN != mtHpShown && mtHpSegs.Count > 0) {
            mtHpShown = hpN;
            Color on = hpN <= 1 ? Hex("#ff5a6a") : Hex("#4fd2ff"), hi = hpN <= 1 ? Hex("#ffc0c8") : Hex("#c8f5ff"), off = Hex("#000000");   // 깎인 칸 = 검정 (2026-11-30 사용자 "최대를 항상 표시하고 깎인 건 검정") — 예전 #3c425a 는 남색 바탕과 비슷해 안 보였어요
            for(int k = 0; k < mtHpSegs.Count; k++) { mtHpSegs[k].color = k < hpN ? on : off; mtHpHi[k].color = k < hpN ? hi : Color.clear; }
        }
        MtSet(mtLvTx, lv); MtSet(mtResTx[0], c0); MtSet(mtResTx[1], c1); MtSet(mtStageTx, stage);
        // 채움 폭 (둥근 끝 그림이라 4px 보다 짧으면 숨겨요)
        if(mtXp2Fill != null) { var rt = mtXp2Fill.rectTransform; float w = mtXp2W * Mathf.Clamp01(ef); mtXp2Fill.enabled = w >= 4f; if(Mathf.Abs(rt.sizeDelta.x - w * K) > 0.5f) rt.sizeDelta = new Vector2(w * K, rt.sizeDelta.y); }
        if(mtProg2Fill != null && stageOn) {
            float prog = 0f;
            var st = InfiniteStage.Instance;
            if(st != null && int.TryParse(kill, out int left)) { int total = Mathf.Max(1, st.setEnemyNumber()); prog = Mathf.Clamp01(1f - (float)left / total); }
            var rt = mtProg2Fill.rectTransform; float w = mtPillW * prog * K;   // mtPillW = 진행 막대 안쪽 폭 72
            mtProg2Fill.enabled = w >= 4f * K;
            if(Mathf.Abs(rt.sizeDelta.x - w) > 0.5f) rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
        }
    }

    void MtBuildTop2(string lv, string c0, string c1, bool stageOn, string stage, int hpMax = 5, int shMax = 0)
    {
        mtHpSegs.Clear(); mtHpHi.Clear();
        foreach(Transform ch in mtTop) Destroy(ch.gameObject);
        var s = mtTop;
        mtResTx[2] = mtResTx[3] = null; mtPctTx = null; mtHpTx = null; mtKillTx = null; mtExpFill = null;
        // ---- 레벨 (2026-11-30 사용자 "그냥 너 스타일대로 꾸며 봐"): 오른쪽 자원 알약과 같은 짜임
        //  남색 알약 tb2_res (14, 8, 66 × 22) + 왼쪽에 겹친 파란 육각 엠블럼 tb2_lvicon 26 × 28 (가운데 15, 19) + 'Lv' 9 #9fe6ff · 숫자 13 흰 (가운데 x 54)
        //  아래 경험치 B1 막대: 판 tb2_bar_bg (6, 34, 74 × 7) · 채움 tb2_bar_xp 안 70 × 3
        //  2026-11-30 사용자 "레벨에 따라 배지 다르게": 엠블럼 tb2_lv_t1~6 (동 · 은 · 금 · 에메랄드 · 보라 · 프리즘+왕관)
        //   그림 폭 34 (육각 4~30) · 날개 단계 42 (육각 8~34). 날개가 화면 왼쪽에 잘리지 않게 레벨 묶음을 4 오른쪽으로 (알약 18 · 엠블럼 가운데 19)
        //  2026-11-30 사용자 "날개들을 다 없애고 그냥 색깔만 바꿔 줘" (날개가 어색하고 화면 왼쪽에 잘림) → 6 단계 모두 34 × 28 육각 (색만 다름 · 6 단계는 왕관)
        int tier = MtLvTier(lv);
        float ew = 34f;
        Plate(s, "tb2_res", 18f, 8f, 66f, 22f, 0f);
        Plate(s, "tb2_lv_t" + tier, 19f - ew / 2f, 19f - 14f, ew, 28f, 2f);
        float wl = MeasureG("Lv", 9f), wn = MtW(lv, 13f), lx = 58f - (wl + 3f + wn) / 2f;
        PxText(s, "Lv", lx, 19.5f, 9f, Hex("#9fe6ff"), 1.2f, Navy, TextAlignmentOptions.Left);
        mtLvTx = PxText(s, lv, lx + wl + 3f, 19f, 13f, Color.white, 1.8f, Navy, TextAlignmentOptions.Left);
        Plate(s, "tb2_bar_bg", 10f, 34f, 74f, 7f, 2f);
        mtXp2Fill = Plate(s, "tb2_bar_xp", 12f, 36f, 70f, 3f, 0f);
        mtXp2W = 70f;
        // ---- 가운데 stage 알약 (+ 진행 줄)
        mtStageTx = null; mtProg2Fill = null; mtStagePill = null;
        if(stageOn) {
            // 2026-11-30 사용자 "그냥 Stage 50 적고 밑에 진행률 바": 판 없이 외곽선 글자 'Stage' 12 #cfd8ff + 숫자 18 흰 (가운데 x 186, 줄 가운데 y 18)
            //  아래 진행 막대 72 × 6 (남색 테두리 · 안 70 × 4 흐린 바탕 · #7dff9a 채움), 위 29.5
            float swl = MeasureG("Stage", 12f), swn = MtW(stage, 18f);
            float x0 = 186f - (swl + 5f + swn) / 2f;
            PxText(s, "Stage", x0, 18.5f, 12f, Hex("#cfd8ff"), 1.6f, Navy, TextAlignmentOptions.Left);
            mtStageTx = PxText(s, stage, x0 + swl + 5f, 18f, 18f, Color.white, 2f, Navy, TextAlignmentOptions.Left);
            // 진행 막대 B1: 판 tb2_bar_bg 76 × 8 (가운데 186, 위 30) · 안 72 × 4 채움 tb2_bar_st
            mtPillW = 72f;
            Plate(s, "tb2_bar_bg", 186f - 38f, 30f, 76f, 8f, 2f);
            mtProg2Fill = Plate(s, "tb2_bar_st", 186f - 36f, 32f, 0f, 4f, 0f);
            // 항상 보이는 작은 HP (2026-11-30 사용자 "HP 얼마나 남았는지 작게라도" → B "Stage 밑", previews/new/hp_mini_abc.png)
            //  가운데 186 · 위 44: 'HP' 7 #9fd8ff + 3 + 남색 판 (칸 6 × 5 · 사이 1 · 테두리 1.5) · 남은 칸 #4fd2ff (위 1.5 밝게 #c8f5ff) · 잃은 칸 #3c425a · 1 개면 빨강
            // 실드 칸 (2026-12-02 사용자 C = previews/new/hp_shield_abc.png · tools/ui_preview/hp_shield_preview.js C) — 같은 판에 이어서:
            //  HP 마지막 칸 뒤 사이 1 + 여백 1 + 경계선 2 × 7 (#9fd2ff, 위 44.5) + 여백 1 + 사이 1 → 실드 칸 6 × 5 (사이 1)
            //  남은 실드 = 흰 칸 (#ffffff → #cfe9ff, 하늘 빛 rgba(159,210,255,.95) 3px) · 쓴 실드는 칸째 없어져요 (shMax = 남은 수, 사용자 12-02)
            float shW = shMax > 0 ? 6f + shMax * 6f + (shMax - 1) * 1f : 0f;
            float hl = MeasureG("HP", 7f), bw = 3f + hpMax * 6f + (hpMax - 1) * 1f + shW, hx = 186f - (hl + 3f + bw) / 2f;
            PxText(s, "HP", hx, 48f, 7f, Hex("#9fd8ff"), 1f, Navy, TextAlignmentOptions.Left);
            MtSolid(s, hx + hl + 3f, 44f, bw, 8f, Navy);
            for(int k = 0; k < hpMax; k++) {
                float x = hx + hl + 3f + 1.5f + k * 7f;
                mtHpSegs.Add(MtSolid(s, x, 45.5f, 6f, 5f, Hex("#4fd2ff")));
                mtHpHi.Add(MtSolid(s, x, 45.5f, 6f, 1.5f, Hex("#c8f5ff")));
            }
            if(shMax > 0) {
                float dx = hx + hl + 3f + 1.5f + hpMax * 7f - 1f + 1f + 1f;   // 마지막 HP 칸 끝 + 사이 1 + 여백 1
                MtSolid(s, dx, 44.5f, 2f, 7f, Hex("#9fd2ff"));
                for(int k = 0; k < shMax; k++) {
                    float x = dx + 2f + 1f + 1f + k * 7f;
                    MtSolid(s, x - 1f, 44.5f, 8f, 7f, new Color(159f / 255f, 210f / 255f, 1f, 0.45f));   // 하늘 빛
                    MtSolid(s, x, 45.5f, 6f, 5f, Hex("#cfe9ff"));
                    MtSolid(s, x, 45.5f, 6f, 2.5f, Color.white);
                }
            }
        }
        // ---- 오른쪽 자원 알약 (코인 · 보석)
        var src = new (Transform t, string icon, string val)[] { (MtRes("Coin"), "Icon_Coin", c0), (MtRes("Gem"), "Icon_Gem", c1) };
        for(int i = 0; i < 2; i++) {
            float y = 8f + i * 26f;
            Plate(s, "tb2_res", 276f, y, 78f, 22f, 0f);
            MtIcon(s, MtSprite(src[i].t, src[i].icon), 276f, y + 11f, 26f);
            mtResTx[i] = PxText(s, src[i].val, 312f, y + 11f, 12f, Color.white, 1.8f, Navy);
            Plate(s, "tb2_plus", 336f, y + 3f, 16f, 16f, 2f);   // 2026-11-30 사용자 "+ 들 좀 내려서 가운데로": 위 +1 → +3 (알약 22 의 가운데 = +11)
            var b = src[i].t != null ? src[i].t.Find("Button") : null; var bb = b != null ? b.GetComponent<Button>() : null;
            int ri = i;
            if(bb != null) MdHit(s, 262f, y - 2f, 94f, 26f, () => { ShopJumpTo(ri); bb.onClick.Invoke(); });   // 2026-11-30 그 재화 칸으로 스크롤 (ShopSheetUI.ShopJumpTo)
        }
        // 메뉴 창 기준 칸 (보이지 않음) — 예전과 같은 자리
        mtMenuBtn = PxBox("MenuAnchor", s, 354f - 60f, 36f, 60f, 22f);
        FullText(s);
    }

    // 경험치 비율과 글자 (만렙이면 MAX — 원래 Player 와 같아요)
    static float MtExp(out string pct)
    {
        var p = Player.instance;
        if(p == null || p.expbar == null) { pct = ""; return 0f; }
        if(p.Lvl > 1500) { pct = "MAX"; return 1f; }
        float f = p.expbar.maxValue > 0 ? Mathf.Clamp01(p.expbar.value / p.expbar.maxValue) : 0f;
        pct = (Mathf.Floor(f * 1000f) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%";
        return f;
    }
    // 경험치 줄 채움 (빛 여백 6 포함, 폭 360 × 비율)
    void MtExpFill(float f)
    {
        if(mtExpFill == null) return;
        float w = 360f * f;
        mtExpFill.enabled = w > 0.5f;
        var rt = mtExpFill.rectTransform;
        float sw = (w + 12f) * K;
        if(Mathf.Abs(rt.sizeDelta.x - sw) > 0.5f) rt.sizeDelta = new Vector2(sw, rt.sizeDelta.y);
    }
    Image MtSolid(Transform s, float x, float y, float w, float h, Color c)
    {
        var im = Plate(s, "tb_white", x, y, w, h, 0f); im.color = c; return im;
    }

    void MtBuildTop(string lv, string pct, string[] resIn, bool stageOn)
    {
        foreach(Transform ch in mtTop) Destroy(ch.gameObject);
        var s = mtTop;
        // ---- 맨 위 자원 바 (0, 0, 360 × 28). 노치 위쪽까지 같은 색으로 덮어요
        MtSolid(s, 0f, -120f, 360f, 120f, Hex("#232c66"));
        Plate(s, "tb_bar", 0f, 0f, 360f, 28f, 0f);
        var res = new (Transform t, string icon, string btn, string val)[] {
            (MtRes("Coin"), "Icon_Coin", "Button", resIn[0]), (MtRes("Gem"), "Icon_Gem", "Button", resIn[1]),
            (MtRes("Ore"), "Icon", null, resIn[2]), (MtRes("Parts"), "Icon", "Button", resIn[3]),
        };
        for(int i = 0; i < 4; i++) {
            float cx0 = i * 90f;
            if(i > 0) MtSolid(s, cx0, 0f, 1f, 28f, new Color(1f, 1f, 1f, 0.12f));
            float cw = 17f + 3f + MeasureG(res[i].val, 12f), rx = cx0 + 45f - cw / 2f;
            MtIcon(s, MtSprite(res[i].t, res[i].icon), rx + 8.5f, 14f, 17f);
            mtResTx[i] = PxText(s, res[i].val, rx + 20f, 14f, 12f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left);
            if(res[i].btn != null && res[i].t != null) {
                var b = res[i].t.Find(res[i].btn); var bb = b != null ? b.GetComponent<Button>() : null;
                if(bb != null) MdHit(s, cx0, 0f, 90f, 28f, () => bb.onClick.Invoke());
            }
        }
        // ---- 경험치 줄 (0, 28, 360 × 4) + 빛나는 채움
        MtSolid(s, 0f, 28f, 360f, 4f, Hex("#070a20"));
        mtExpFill = Plate(s, "tb_exp", 0f, 28f, 360f, 4f, 6f);
        // ---- 메뉴 창 자리 (보이지 않는 기준 칸: 오른쪽 6, 바 밑 36). ≡ 메뉴 버튼은 서랍 '기지' 다섯째 칸으로 되돌렸어요 (2026-11-27 사용자 "어색해")
        //  메뉴 창(Popup_LobbyMenu)은 이 칸 오른쪽 아래에 붙여요 (MtPlaceMenuPopup)
        mtMenuBtn = PxBox("MenuAnchor", s, 354f - 60f, 36f, 60f, 22f);
        // ---- 바 밑 왼쪽 얇은 줄 (0, 32, 높이 24, 오른쪽 아래만 둥글게): Lv · % | 스테이지 · 목숨 · 처치
        string lvT = "Lv " + lv;
        float[] parts = { MtW(lvT, 12f), MtW(pct, 10f), 1f };
        float sw = 8f + parts[0] + 8f + parts[1] + 8f + parts[2];
        string stage = "", hp = "", kill = "";
        if(stageOn) {
            stage = MtText(mtIS, "Stage/Text (TMP)"); hp = MtText(mtIS, "Health/Text (TMP)"); kill = MtText(mtIS, "MonsterCount/Text (TMP)");
            // 목숨(❤)은 맞았을 때만 우주선 위 HP 막대로 (HitHpBarUI.cs, 2026-11-30 사용자 "항상 표시 말고") — top_show_hp 1 이면 예전처럼
            bool showHp = Tuning.Get("top_show_hp", 0f) > 0f;
            sw += 8f + MeasureG("스테이지", 10f) + 8f + MtW(stage, 14f) + 8f + (showHp ? 12f + 2f + MtW(hp, 11f) + 5f : 0f) + 12f + 2f + MtW(kill, 11f);
        } else sw -= 8f + 1f;   // 스테이지가 없으면 나눔 선도 빼요
        sw += 14f;
        Plate(s, "tb_strip", 0f, 32f, sw, 24f, 0f);
        const float cy = 44f;
        float x = 8f;
        mtLvTx = PxText(s, lvT, x, cy, 12f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left); x += parts[0] + 8f;
        mtPctTx = PxText(s, pct, x, cy, 10f, Hex("#9fe6ff"), 1.2f, Navy, TextAlignmentOptions.Left); x += parts[1] + 8f;
        mtStageTx = mtHpTx = mtKillTx = null;
        if(stageOn) {
            MtSolid(s, x, cy - 6f, 1f, 12f, new Color(1f, 1f, 1f, 0.2f)); x += 1f + 8f;
            PxText(s, "스테이지", x, cy, 10f, Hex("#ffd23f"), 1.2f, Navy, TextAlignmentOptions.Left); x += MeasureG("스테이지", 10f) + 8f;
            mtStageTx = PxText(s, stage, x, cy, 14f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left); x += MtW(stage, 14f) + 8f;
            if(Tuning.Get("top_show_hp", 0f) > 0f) {
                MtIcon(s, MtSprite(mtIS, "Health/Icon_Skull"), x + 6f, cy, 12f); x += 14f;
                mtHpTx = PxText(s, hp, x, cy, 11f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left); x += MtW(hp, 11f) + 5f;
            }
            MtIcon(s, MtSprite(mtIS, "MonsterCount/Icon_Skull"), x + 6f, cy, 12f); x += 14f;
            mtKillTx = PxText(s, kill, x, cy, 11f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left);
        }
        FullText(s);
    }

    Image MtIcon(Transform parent, Sprite sp, float cx, float cy, float size)
    {
        var img = PxAt("Icon", parent, cx, cy, size, size).gameObject.AddComponent<Image>();
        img.sprite = sp; img.preserveAspect = true; img.raycastTarget = false;
        if(sp == null) img.color = Color.clear;
        return img;
    }

    // ---- 원정 (2026-11-27 사용자: 위쪽 원정·증강·환생 버튼과 출격 무기 칸을 '원정 창' 하나로. 들어가는 버튼은 exped_entry3 의 1번, 창은 exped_window2 의 A + 증강 b)
    // 들어가는 버튼: 손잡이 위 오른쪽, 왼쪽 [자동][x1] 과 짝 (오른쪽 10, 위 616, 높이 30) — 서랍 판(mdBase) 안
    // 창: 아래에서 올라오는 판 (높이 460, 아래 바 위 710 까지). 서랍과 같은 어두운 막(mdDim)을 써요
    RectTransform exEntry, exSheet;
    string exEntryKey, exSheetKey;
    TextMeshProUGUI exStageTx;
    Image exRebFill;
    Coroutine exSlide;
    TextMeshProUGUI exRebTx;
    const float ExH = 564f;   // 정리안 A: 내 계열 타일 2 × 2 (2026-11-28) — 예전 460

    bool MtMiniOn() => mdLayer != null && mdLayer.gameObject.activeInHierarchy;
    int ExAugCount() => mgr != null && mgr.OwnedOrder != null ? mgr.OwnedOrder.Count : 0;
    static int ExStage() => InfiniteStage.Instance != null ? InfiniteStage.Instance.CurrentStage : 1;

    void MtMini(bool show)
    {
        if(mdBase == null) return;
        if(exEntry == null) {
            exEntry = PxBox("Exped", mdBase, 0, 0, 360, 780); exEntryKey = null;
            if(mdSheet != null) exEntry.SetSiblingIndex(mdSheet.GetSiblingIndex());   // 서랍 판 아래 (서랍이 열리면 가려져요)
        }
        if(exEntry.gameObject.activeSelf != show) exEntry.gameObject.SetActive(show);
        if(!show) { ExClose(); return; }
        string label = $"원정 {ExAugCount()}";
        // 빨간 점 = 환생할 수 있게 된 뒤 아직 원정 창을 안 열어 봤을 때만 (2026-11-30 사용자 "원정도 계속 켜져 있는데 확인할 게 없던데")
        //  예전엔 환생 문턱만 넘으면 환생할 때까지 계속 켜져 있었어요. 환생 횟수마다 한 번 열어 보면 꺼지고, 다음 환생 뒤 다시 문턱을 넘으면 또 떠요
        bool can = (mgr.CanRebirth && PlayerPrefs.GetInt(ExDotSeenKey, -1) != mgr.RebirthCount) || mgr.HasUnseenUnlock;   // + 증강 v3 새로 열린 증강 (6단계)
        string key = label + can;
        if(key != exEntryKey) {
            exEntryKey = key;
            foreach(Transform ch in exEntry) Destroy(ch.gameObject);
            // [btn gold 높이 30 · 안쪽 여백 12 · 별 18 · 사이 3 · 글 12]
            float tw = MeasureG(label, 12f), w = 12f + 18f + 3f + tw + 12f, x = 350f - w, y = 616f;
            Plate(exEntry, "ex_entry_gold", x, y, w, 30f, 4f);
            var star = PxAt("Icon", exEntry, x + 12f + 9f, y + 15f, 18f, 18f).gameObject.AddComponent<Image>();
            star.sprite = MapSprite("ex_star"); star.preserveAspect = true; star.raycastTarget = false;
            PxText(exEntry, label, x + 12f + 18f + 3f, y + 15f, 12f, Color.white, 2f, Navy, TextAlignmentOptions.Left);
            if(can) Plate(exEntry, "ex_dot", x + w - 7f, y - 3f, 10f, 10f, 0f);
            MdHit(exEntry, x, y, w, 30f, ExOpen);
            FullText(exEntry);
        }
        if(exSheet != null && exSheet.gameObject.activeSelf) ExBuildSheet(false);
    }

    const string ExDotSeenKey = "ex_dot_seen_rebirth";
    void ExOpen()
    {
        if(mdBase == null) return;
        if(mgr != null && mgr.CanRebirth && PlayerPrefs.GetInt(ExDotSeenKey, -1) != mgr.RebirthCount) { PlayerPrefs.SetInt(ExDotSeenKey, mgr.RebirthCount); exEntryKey = null; }
        MdClose(); MnClose();
        if(exSheet == null) { exSheet = PxBox("ExpedSheet", mdBase, 0, 0, 360, 780); }
        exSheet.SetAsLastSibling();
        mdDim.gameObject.SetActive(true);
        exSheet.gameObject.SetActive(true);
        ExBuildSheet(true);
        if(exSlide != null) StopCoroutine(exSlide);
        exSheet.anchoredPosition = Vector2.zero;
        exSlide = StartCoroutine(SlideIn(exSheet));
    }

    void ExClose()
    {
        if(exSheet == null || !exSheet.gameObject.activeSelf) return;
        if(exSlide != null) { StopCoroutine(exSlide); exSlide = null; }
        exSheet.anchoredPosition = Vector2.zero;
        exSheet.gameObject.SetActive(false);
        bool other = (mdSheet != null && mdSheet.gameObject.activeSelf) || (mnSheet != null && mnSheet.gameObject.activeSelf);
        if(!other) mdDim.gameObject.SetActive(false);
    }

    // 출격 무기 (기본총 + 왼쪽 · 오른쪽 + 추가). 색은 예전 출격 무기 칸과 같아요
    List<(string name, string lv, Color c, bool extra)> ExWeapons()
    {
        // 기본총 레벨 = 정보 창과 같은 값 (MainWeapon.UpgradeLevel). 2026-11-27 사용자: "Lv.— 수정"
        int mainLv = 0;
        var wm = WeaponManager.instance;
        if(wm != null && wm.Weapons != null) foreach(var mw in wm.Weapons) if(mw is MainWeapon m) { mainLv = m.UpgradeLevel; break; }
        var list = new List<(string, string, Color, bool)> { ("기본총", $"Lv.{mainLv}", Hex("#8c99bf"), false) };
        void Add(SideWeapon w, bool extra)
        {
            w = mgr.ShownWeapon(w);
            if(w == SideWeapon.None || !mgr.Owned(w)) return;
            var tag = AugmentDefs.WeaponTag(w);
            Color c = (tag.HasValue ? AugmentDefs.TagColor(tag.Value) : AugmentDefs.TagColor(AugTag.Split)) * new Color(0.85f, 0.85f, 0.85f, 1f);
            int f = mgr.FusionOf(w);
            list.Add((f >= 0 ? AugmentDefs.Fusions[f].name : AugmentDefs.WeaponName(w), $"Lv.{mgr.WeaponLevel(w)}", c, extra));
        }
        Add(mgr.LoadoutLeft, false); Add(mgr.LoadoutRight, false); Add(mgr.ExtraWeapon, true);
        return list;
    }

    void ExBuildSheet(bool force)
    {
        int stage = ExStage(), need = mgr.RebirthThreshold;
        bool can = mgr.CanRebirth;
        var weapons = ExWeapons();
        var tags = new List<AugTag>();
        foreach(var t in AugmentDefs.MainTags) if(mgr.TagCount(t) > 0) tags.Add(t);
        tags.Sort((a, b) => mgr.TagCount(b).CompareTo(mgr.TagCount(a)));
        var sb = new System.Text.StringBuilder();
        sb.Append(mgr.Stardust).Append('|').Append(mgr.Blessing).Append('|').Append(need).Append('|').Append(can).Append('|').Append(can ? mgr.RebirthGain : 0).Append('|').Append(ExAugCount());
        foreach(var w in weapons) sb.Append('|').Append(w.name).Append(w.lv);
        foreach(var t in tags) sb.Append('|').Append((int)t).Append(':').Append(mgr.TagCount(t));
        sb.Append('|').Append(mgr.TagCount(AugTag.Treasure)).Append(',').Append(mgr.TagCount(AugTag.Weapon));   // 아래 계열 그림 줄 (보물·무기 개수가 바뀌어도 다시 그려요, 2026-11-28 점검)
        string key = sb.ToString();
        // 스테이지만 바뀌면 글자·막대만 (다시 만들면 누른 게 씹혀요)
        if(!force && key == exSheetKey) { ExSetStage(stage, need); return; }
        exSheetKey = key;
        foreach(Transform ch in exSheet) Destroy(ch.gameObject);
        var s = exSheet;
        float y0 = MdNavY - ExH;   // 250
        var bg = Plate(s, "ex_sheet", 0f, y0, 360f, ExH, 0f);
        bg.raycastTarget = true;
        bg.gameObject.AddComponent<MdSwipe>().onSwipe = up => { if(!up) ExClose(); };
        // 제목 위 손잡이 막대는 뺐어요 (2026-11-28 사용자). 아래로 밀면 닫히는 건 그대로
        PxText(s, "원정", 180f, y0 + 28.5f, 20f, Color.white, 2f, Navy);
        Plate(s, "ex_close", 318f, y0 + 12f, 30f, 30f, 4f);
        MdHit(s, 314f, y0 + 8f, 38f, 38f, ExClose);

        // 별의 먼지 · 축복
        string bless = mgr.Blessing >= 0 ? AugmentDefs.GodName((AugTag)mgr.Blessing) : "없음";
        PxText(s, $"★ 별의 먼지 {mgr.Stardust:N0}", 16f, y0 + 58.5f, 13f, Hex("#ffd23f"), 1.4f, Navy, TextAlignmentOptions.Left);
        if(AugmentManager.BlessingsOn) PxText(s, $"축복: {bless}", 344f, y0 + 58.5f, 12f, Hex("#cfd8ff"), 1.2f, Navy, TextAlignmentOptions.Right);   // 축복 없앰 (12-02)

        // 출격 무기 (77 × 56, 사이 6)
        PxText(s, "출격 무기", 16f, y0 + 84.5f, 13f, Color.white, 1.4f, Navy, TextAlignmentOptions.Left);
        for(int i = 0; i < weapons.Count && i < 4; i++) {
            var w = weapons[i];
            float x = 16f + i * 83f, y = y0 + 96f;
            Plate(s, "ex_wfill", x, y, 77f, 56f, 0f).color = w.c;
            Plate(s, "ex_wframe", x, y, 77f, 56f, 4f);
            if(w.extra) { Plate(s, "ex_tag", x + 4f, y + 3f, MeasureG("추가", 9f) + 8f, 11f, 0f); PxText(s, "추가", x + 8f, y + 8.5f, 9f, Color.white, 0f, null, TextAlignmentOptions.Left); }
            float ns = Mathf.Min(14f, 14f * 68f / Mathf.Max(1f, MeasureG(w.name, 14f)));   // 긴 합체 이름은 줄여요
            PxText(s, w.name, x + 38.5f, y + 21.3f, ns, Color.white, 1.6f, Navy);
            PxText(s, w.lv, x + 38.5f, y + 37.2f, 10f, Color.white, 1.2f, Navy);
        }

        // 증강 = 정리안 A '내 계열' (2026-11-28 사용자 "A 좋아" = previews/used/aug_ux_abc_A선택.png · tools/ui_preview/aug_ux_preview.js A1)
        //  카드 (16, +166, 328 × 250) ux_card · 머리 "내 계열" 14 + "눌러서 자세히" 10 #9fb0d8 (12, 8)
        //  타일 2 × 2 (150 × 96, 사이 8, 위 34): 계열 색 바탕·테두리 · [그림 26][이름 14][N개 12 #ffd23f] · 2/4/6/8 점 12 · "켜짐: …" / "2개면: …" 9.5
        //  타일을 누르면 그 계열 화면 (세트 효과 · 가진/남은 증강 · 조합, AugWindowUI.ShowTagSheet). [자세히] 3탭 창 대신
        //  아래 줄 (16, +424, 328 × 30): 보물 · 무기 개수 (세트 없음) · 계열이 5개 이상이면 "그 밖 N계열"
        float ay = y0 + 166f;
        Plate(s, "ux_card", 16f, ay, 328f, 280f, 0f);   // 250 → 280: 아래 계열 그림 줄까지 한 카드로 (2026-11-28 사용자 "내 계열 UI 배경이랑 연결되게")
        PxTextG(s, "내 계열", 28f, ay + 18f, 14f, Color.white, 1.6f, TextAlignmentOptions.Left);
        PxTextG(s, "눌러서 자세히", 28f + MeasureG("내 계열", 14f) + 6f, ay + 19f, 10f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        // 증강 자세히 (가진 증강 목록 · 정렬 · 계열 세트 · 조합) 버튼 = 내 계열 카드 머리 오른쪽 (2026-11-28 사용자 "증강 자세히 보는 걸 내 계열 UI 에 넣자")
        MtSmallBtn(s, "tb_pill_blue", "자세히", 270f, ay + 17f, 64f, 22f, ShowAugmentList);
        if(mgr.HasUnseenUnlock) Plate(s, "mn_dot", 270f + 64f - 9f, ay + 17f - 11f - 4f, 12f, 12f, 0f);   // 증강 v3 6단계: 새로 열린 증강 (증강 창을 열면 꺼져요)
        int n = Mathf.Min(4, tags.Count);
        if(n == 0) PxTextG(s, "아직 증강이 없어요\n스테이지를 넘으면 하나씩 골라요", 180f, ay + 130f, 12f, Hex("#9fb0d8"), 0f);
        int[] tiers = { 2, 4, 6, 8 };
        for(int i = 0; i < n; i++) {
            var t = tags[i]; int c = mgr.TagCount(t);
            Color col = AugmentDefs.TagColor(t);
            float x = 26f + (i % 2) * 158f, y = ay + 34f + (i / 2) * 104f;
            Plate(s, "ux_tile_bg", x, y, 150f, 96f, 0f).color = col;
            Plate(s, "ux_tile_ring", x, y, 150f, 96f, 0f).color = col;
            float ix = x + 10.5f, iy = y + 10.5f;
            Plate(s, "ux_ic_bg", ix, iy, 26f, 26f, 0f).color = col;
            var ic = PxAt("TagIcon", s, ix + 13f, iy + 13f, 18.7f, 18.7f).gameObject.AddComponent<Image>();
            ic.sprite = Skin(AugmentDefs.TagPic(t)); ic.preserveAspect = true; ic.raycastTarget = false;
            Plate(s, "ux_ic_ring", ix, iy, 26f, 26f, 0f);
            string tn = AugmentDefs.TagName(t);
            PxTextG(s, tn, ix + 32f, iy + 13f, 14f, Color.white, 1.6f, TextAlignmentOptions.Left);
            PxTextG(s, c + "개", ix + 32f + MeasureG(tn, 14f) + 6f, iy + 13.5f, 12f, Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Left);
            for(int k = 0; k < 4; k++) {
                bool on = c >= tiers[k];
                float dx = ix + k * 15f, dy = iy + 31f;
                var dimg = Plate(s, on ? "ux_dot_on" : "ux_dot_off", dx, dy, 12f, 12f, 0f);
                if(on) dimg.color = col;
                bool bright = on && col.r * 0.3f + col.g * 0.59f + col.b * 0.11f > 0.7f;   // 밝은 계열 색(번개·냉기) 위 흰 숫자가 안 보였어요 → 남색 (shot_req_47)
                PxTextG(s, tiers[k].ToString(), dx + 6f, dy + 6f, 6.6f, !on ? Hex("#6b7194") : bright ? Navy : Color.white, on && !bright ? 0.8f : 0f);
            }
            string fx = AugmentDefs.SynergyText(t, 2);
            string line = c >= 2 ? "켜짐: " + fx : "2개면: " + fx;
            PxTextG(s, line, ix, iy + 55f, AwFit(line, 9.5f, 129f), c >= 2 ? Color.white : Hex("#9fb0d8"), c >= 2 ? 1f : 0f, TextAlignmentOptions.Left);
            var tt = t;
            MdHit(s, x, y, 150f, 96f, () => ShowTagSheet(tt));
        }
        // 타일 아래 줄 = 계열 그림만 가로로 (2026-11-28 사용자 "보물·무기 글을 없애고 2×2 타일 밑에 아이콘만 나오는 계열 그림으로 쭉 가로로")
        //  타일에 안 들어간 계열(5번째부터, 많은 순) + 보물 · 무기(가진 것만). 그림 22 (계열 색 칸) · 사이 6 · 오른쪽 아래 작은 개수
        //  계열 그림을 누르면 그 계열 화면, 보물·무기는 증강 자세히. 줄에 넣을 게 없으면 "다른 계열 없음"
        float ey = ay + 240f;   // 타일(위 34, 2줄 104) 아래 6 · 카드 안
        var extra = new List<AugTag>();
        for(int i = 4; i < tags.Count; i++) extra.Add(tags[i]);
        if(mgr.TagCount(AugTag.Treasure) > 0) extra.Add(AugTag.Treasure);
        if(mgr.TagCount(AugTag.Weapon) > 0) extra.Add(AugTag.Weapon);
        if(extra.Count == 0) PxTextG(s, "다른 계열 없음", 180f, ey + 15f, 10f, Hex("#7d8bb5"), 0f);
        // 그림 30 (22 → 30, 사용자 "아이콘 좀 더 크게") · 사이 6 · 개수 9
        for(int i = 0; i < extra.Count && i < 8; i++) {
            var t = extra[i]; Color col = AugmentDefs.TagColor(t);
            float x = 26f + i * 36f, y = ey;
            Plate(s, "ux_ic_bg", x, y, 30f, 30f, 0f).color = col;
            var ic = PxAt("TagIcon", s, x + 15f, y + 15f, 21.6f, 21.6f).gameObject.AddComponent<Image>();
            ic.sprite = Skin(AugmentDefs.TagPic(t)); ic.preserveAspect = true; ic.raycastTarget = false;
            Plate(s, "ux_ic_ring", x, y, 30f, 30f, 0f);
            PxTextG(s, mgr.TagCount(t).ToString(), x + 31f, y + 26f, 9f, Color.white, 1.2f, TextAlignmentOptions.Right);
            var tt = t;
            if(AugmentDefs.IsMain(t)) MdHit(s, x, y, 30f, 30f, () => ShowTagSheet(tt));
            else MdHit(s, x, y, 30f, 30f, ShowAugmentList);
        }

        // 환생 (정리안 A: 낮은 카드 70 · 버튼 오른쪽)
        float ry = ay + 280f + 8f;
        Plate(s, "ex_card_reb", 16f, ry, 328f, 70f, 4f);
        PxTextG(s, "환생", 28f, ry + 17f, 13f, Color.white, 1.6f, TextAlignmentOptions.Left);
        exStageTx = PxTextG(s, $"{stage} / {need}", 28f + MeasureG("환생", 13f) + 8f, ry + 17.5f, 10f, Hex("#ffe07a"), 1f, TextAlignmentOptions.Left);
        exRebFill = null;
        string rt = can ? $"★ 별의 먼지 +{mgr.RebirthGain:N0}" : $"스테이지 {need}부터 환생할 수 있어요";
        PxTextG(s, rt, 28f, ry + 39f, 11f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Left);
        Plate(s, can ? "ux_btn_gold" : "ux_btn_gray", 236f, ry + 22f, 96f, 30f, 4f);
        exRebTx = PxTextG(s, "환생하기", 284f, ry + 37f, 13f, can ? Color.white : Hex("#c8d0e6"), 1.6f);
        MdHit(s, 236f, ry + 22f, 96f, 30f, ShowRebirth);
        ExSetStage(stage, need);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 개발용: 증강 테스트 창 (출시 빌드에는 없어요)
        MtSmallBtn(s, "tb_pill_purple", "테스트", 298f, ry + 70f + 18f, 46f, 20f, ShowDebugAugments);
#endif
        GameFontAll(s);   // 미리보기 크기·미원 글꼴 그대로 (예전 CrispTexts 는 0.82 배로 줄이고 숫자는 다른 글꼴이었어요 — 2026-11-28 화면 비교 shot_req_39)
        RlBold(exRebTx);   // 버튼 글 = 남색 외곽선 (GameFontAll 뒤에, 2026-11-28 사용자 "환생하기 문구 테두리 없다")
    }

    void ExSetStage(int stage, int need)
    {
        MtSet(exStageTx, $"{stage} / {need}");
        if(exRebFill == null) return;
        float w = 293f * Mathf.Clamp01(need > 0 ? (float)stage / need : 1f);
        exRebFill.enabled = w > 0.5f;
        var rt = exRebFill.rectTransform;
        if(Mathf.Abs(rt.sizeDelta.x - w * K) > 0.5f) rt.sizeDelta = new Vector2(w * K, rt.sizeDelta.y);
    }

    // ---- 메뉴 판 C (2026-11-28 사용자 "메뉴는 C안으로", previews/used/menu_abc.png 의 C · menu_preview.js)
    // 서랍 '메뉴' → 아래에서 올라오는 판 (높이 372, 아래 바 위 710 까지). 위: 오늘 받을 것 큰 카드 2 (출석 보상 · 일일 뽑기) / 아래: 작은 칸 3 (설정 · 업적 · 이벤트 출석)
    // 아이콘·빨간 점은 원래 메뉴 목록(Topbar/Popup_LobbyMenu)의 것을 그대로 읽고, 누르면 원래 버튼을 눌러요 (판은 열어 둬요)
    RectTransform mnSheet;
    string mnKey;
    Coroutine mnSlide;
    const float MnH = 298f;   // 2026-11-28 사용자 "밑에 여백 줄이고 창 높이 낮춰 줘": 372 → 298 (큰 카드 132 → 120, 작은 칸 88 → 80, 아래 여백 16)
    static readonly (string btn, string name)[] MnItems = {
        ("Daily Gift", "출석 보상"), ("Daily Gacha", "일일 뽑기"), ("Button_Settings", "설정"), ("Button_Achievement", "업적"), ("Event DailyGift", "이벤트 출석"),
    };
    Transform MnBtn(string n) => mtTopbar != null ? mtTopbar.Find("Popup_LobbyMenu/Popup_List_VerticalLayout/" + n) : null;
    Sprite MnIcon(string n) { var t = MnBtn(n); t = t != null ? t.Find("Icon") : null; var im = t != null ? t.GetComponent<Image>() : null; return im != null ? im.sprite : null; }
    bool MnAlert(string n) { var t = MnBtn(n); t = t != null ? t.Find("Alert_Circle_s_Red") : null; return t != null && t.gameObject.activeSelf; }
    // 업적은 메뉴에서 뺐어요 (2026-11-28 사용자 "메뉴 안에 업적은 빼 줘" — 퀘스트는 서랍 기지 줄에). menu_quest 1 이면 다시
    bool MnShow(string btn) => btn != "Button_Achievement" || Tuning.Get("menu_quest", 0f) > 0f;
    public bool MnAnyAlert() { foreach(var it in MnItems) if(MnShow(it.btn) && MnAlert(it.btn)) return true; return false; }

    void MnOpen()
    {
        if(mdBase == null) return;
        MdClose();
        if(mnSheet == null) mnSheet = PxBox("MenuSheet", mdBase, 0, 0, 360, 780);
        mnSheet.SetAsLastSibling();
        mdDim.gameObject.SetActive(true);
        mnSheet.gameObject.SetActive(true);
        MnBuild(true);
        if(mnSlide != null) StopCoroutine(mnSlide);
        mnSheet.anchoredPosition = Vector2.zero;
        mnSlide = StartCoroutine(SlideIn(mnSheet));
    }
    void MnClose()
    {
        if(mnSheet == null || !mnSheet.gameObject.activeSelf) return;
        if(mnSlide != null) { StopCoroutine(mnSlide); mnSlide = null; }
        mnSheet.anchoredPosition = Vector2.zero;
        mnSheet.gameObject.SetActive(false);
        bool other = (mdSheet != null && mdSheet.gameObject.activeSelf) || (exSheet != null && exSheet.gameObject.activeSelf);
        if(!other) mdDim.gameObject.SetActive(false);
    }
    // 누르면 판은 열어 둔 채 원래 버튼을 눌러요 (2026-11-28 사용자 "얘네도 서랍 안 내려가게").
    //  설정·업적·출석 창은 Canvas/Tabs Above Buttons 에 있어서 Lobby 안의 이 판보다 위에 떠요
    void MnPress(string n)
    {
        var t = MnBtn(n); if(t == null) return;
        var b = t.GetComponent<Button>();
        if(b == null) b = t.GetComponentInChildren<Button>(true);
        if(b != null) b.onClick.Invoke();
    }

    void MnBuild(bool force)
    {
        var sb = new System.Text.StringBuilder();
        foreach(var it in MnItems) sb.Append(MnAlert(it.btn) ? '1' : '0').Append(MnBtn(it.btn) != null && MnBtn(it.btn).gameObject.activeSelf ? 'a' : 'x');
        string key = sb.ToString();
        if(!force && key == mnKey) return;
        mnKey = key;
        foreach(Transform ch in mnSheet) Destroy(ch.gameObject);
        var s = mnSheet;
        float y0 = MdNavY - MnH;   // 338
        var bg = Plate(s, "mn_sheet", 0f, y0, 360f, MnH, 0f);
        bg.raycastTarget = true;
        bg.gameObject.AddComponent<MdSwipe>().onSwipe = up => { if(!up) MnClose(); };
        // 제목 위 손잡이 막대는 뺐어요 (2026-11-28 사용자). 아래로 밀면 닫히는 건 그대로
        PxText(s, "메뉴", 180f, y0 + 28f, 19f, Color.white, 2f, Navy);
        Plate(s, "ex_close", 318f, y0 + 12f, 30f, 30f, 4f);
        MdHit(s, 314f, y0 + 8f, 38f, 38f, MnClose);
        PxText(s, "오늘 받을 것", 16f, y0 + 58.5f, 13f, Hex("#ffd23f"), 1.4f, Navy, TextAlignmentOptions.Left);

        // 큰 카드 2 (159 × 120, 사이 10): 아이콘 40 · 이름 15 · 상태 10 · [받기]/[보기] 90 × 24
        for(int k = 0; k < 2; k++) {
            var it = MnItems[k];
            bool a = MnAlert(it.btn);
            float x = 16f + k * 169f, y = y0 + 72f, cx = x + 79.5f;
            Plate(s, "mn_big", x, y, 159f, 120f, 4f);
            MnIconAt(s, it.btn, cx, y + 28f, 40f);
            PxText(s, it.name, cx, y + 60f, 15f, Color.white, 1.6f, Navy);
            string st = k == 0 ? (a ? "오늘 받을 수 있어요" : "내일 또 받아요") : (a ? "오늘 무료 1번" : "내일 또 뽑아요");
            PxText(s, st, cx, y + 78f, 10f, Hex("#cfd8ff"), 1f, Navy);
            Plate(s, a ? "mn_pill_gold" : "mn_pill_gray", cx - 45f, y + 88f, 90f, 24f, 4f);
            PxText(s, a ? "받기" : "보기", cx, y + 100f, 13f, Color.white, 2f, Navy);
            if(a) Plate(s, "mn_dot", x + 138.5f, y + 8.5f, 12f, 12f, 0f);
            string b = it.btn;
            MdHit(s, x, y, 159f, 120f, () => MnPress(b));
        }
        // 작은 칸 (사이 10): 아이콘 32 · 이름 13 · 상태 9. 3칸 = 102.67 × 80 · 업적을 빼면 2칸 = 159 × 80 (mn_small_w)
        var small = new List<(string btn, string name)>();
        for(int i = 2; i < MnItems.Length; i++) if(MnShow(MnItems[i].btn)) small.Add(MnItems[i]);
        int sc = Mathf.Max(1, small.Count);
        float sw = (328f - 10f * (sc - 1)) / sc;
        for(int k = 0; k < small.Count; k++) {
            var it = small[k];
            bool a = MnAlert(it.btn);
            var bt = MnBtn(it.btn);
            bool live = bt != null && bt.gameObject.activeSelf;   // 이벤트가 없는 기간엔 원래 버튼이 꺼져 있어요
            float x = 16f + k * (sw + 10f), y = y0 + 202f, cx = x + sw / 2f;
            Plate(s, sc == 2 ? "mn_small_w" : "mn_small", x, y, sw, 80f, 4f);
            MnIconAt(s, it.btn, cx, y + 24f, 32f);
            PxText(s, it.name, cx, y + 50f, 13f, live ? Color.white : Hex("#7a80a0"), live ? 1.6f : 0f, Navy);
            string st = !live ? "기간 아님" : it.btn == "Button_Settings" ? "소리 · 계정" : it.btn == "Button_Achievement" ? (a ? "받을 보상 있어요" : "진행 보기") : (a ? "받을 수 있어요" : "이벤트 보기");
            PxText(s, st, cx, y + 65f, 9f, Hex("#9fb0d8"));
            if(a) Plate(s, "mn_dot", x + sw - 2.5f - 6f - 12f, y + 8.5f, 12f, 12f, 0f);
            string b = it.btn;
            if(live) MdHit(s, x, y, sw, 80f, () => MnPress(b));
        }
        FullText(s);
    }
    void MnIconAt(Transform s, string btn, float cx, float cy, float size)
    {
        var img = PxAt("Icon", s, cx, cy, size, size).gameObject.AddComponent<Image>();
        img.sprite = MnIcon(btn); img.preserveAspect = true; img.raycastTarget = false;
        if(img.sprite == null) img.color = Color.clear;
    }

    void MtSmallBtn(Transform s, string sprite, string text, float x, float cy, float w, float h, UnityEngine.Events.UnityAction act)
    {
        Plate(s, sprite, x, cy - h / 2f, w, h, 4f);
        PxText(s, text, x + w / 2f, cy, 11f, Color.white, 2f, Navy);
        MdHit(s, x, cy - h / 2f, w, h, act);
    }
}
