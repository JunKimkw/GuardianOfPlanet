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
        return Mathf.Max(MeasureText(t, size), MeasureText(z.ToString(), size));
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
            float cw = 17f + 3f + MeasureText(res[i].val, 12f), rx = cx0 + 45f - cw / 2f;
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
            sw += 8f + MeasureText("스테이지", 10f) + 8f + MtW(stage, 14f) + 8f + 12f + 2f + MtW(hp, 11f) + 5f + 12f + 2f + MtW(kill, 11f);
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
            PxText(s, "스테이지", x, cy, 10f, Hex("#ffd23f"), 1.2f, Navy, TextAlignmentOptions.Left); x += MeasureText("스테이지", 10f) + 8f;
            mtStageTx = PxText(s, stage, x, cy, 14f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left); x += MtW(stage, 14f) + 8f;
            MtIcon(s, MtSprite(mtIS, "Health/Icon_Skull"), x + 6f, cy, 12f); x += 14f;
            mtHpTx = PxText(s, hp, x, cy, 11f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left); x += MtW(hp, 11f) + 5f;
            MtIcon(s, MtSprite(mtIS, "MonsterCount/Icon_Skull"), x + 6f, cy, 12f); x += 14f;
            mtKillTx = PxText(s, kill, x, cy, 11f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left);
        }
        CrispTexts(s, true);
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
    const float ExH = 460f;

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
        bool can = mgr.CanRebirth;
        string key = label + can;
        if(key != exEntryKey) {
            exEntryKey = key;
            foreach(Transform ch in exEntry) Destroy(ch.gameObject);
            // [btn gold 높이 30 · 안쪽 여백 12 · 별 18 · 사이 3 · 글 12]
            float tw = MeasureText(label, 12f), w = 12f + 18f + 3f + tw + 12f, x = 350f - w, y = 616f;
            Plate(exEntry, "ex_entry_gold", x, y, w, 30f, 4f);
            var star = PxAt("Icon", exEntry, x + 12f + 9f, y + 15f, 18f, 18f).gameObject.AddComponent<Image>();
            star.sprite = MapSprite("ex_star"); star.preserveAspect = true; star.raycastTarget = false;
            PxText(exEntry, label, x + 12f + 18f + 3f, y + 15f, 12f, Color.white, 2f, Navy, TextAlignmentOptions.Left);
            if(can) Plate(exEntry, "ex_dot", x + w - 7f, y - 3f, 10f, 10f, 0f);
            MdHit(exEntry, x, y, w, 30f, ExOpen);
            CrispTexts(exEntry, true);
        }
        if(exSheet != null && exSheet.gameObject.activeSelf) ExBuildSheet(false);
    }

    void ExOpen()
    {
        if(mdBase == null) return;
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
        PxText(s, $"축복: {bless}", 344f, y0 + 58.5f, 12f, Hex("#cfd8ff"), 1.2f, Navy, TextAlignmentOptions.Right);

        // 출격 무기 (77 × 56, 사이 6)
        PxText(s, "출격 무기", 16f, y0 + 84.5f, 13f, Color.white, 1.4f, Navy, TextAlignmentOptions.Left);
        for(int i = 0; i < weapons.Count && i < 4; i++) {
            var w = weapons[i];
            float x = 16f + i * 83f, y = y0 + 96f;
            Plate(s, "ex_wfill", x, y, 77f, 56f, 0f).color = w.c;
            Plate(s, "ex_wframe", x, y, 77f, 56f, 4f);
            if(w.extra) { Plate(s, "ex_tag", x + 4f, y + 3f, MeasureText("추가", 9f) + 8f, 11f, 0f); PxText(s, "추가", x + 8f, y + 8.5f, 9f, Color.white, 0f, null, TextAlignmentOptions.Left); }
            float ns = Mathf.Min(14f, 14f * 68f / Mathf.Max(1f, MeasureText(w.name, 14f)));   // 긴 합체 이름은 줄여요
            PxText(s, w.name, x + 38.5f, y + 21.3f, ns, Color.white, 1.6f, Navy);
            PxText(s, w.lv, x + 38.5f, y + 37.2f, 10f, Color.white, 1.2f, Navy);
        }

        // 증강 (계열 타일, 많은 순 4개). [자세히]·[환생하기]·[테스트] 는 원정 창을 닫지 않고 그 위에 열어요 (2026-11-27 사용자)
        float ay = y0 + 166f;
        Plate(s, "ex_card_aug", 16f, ay, 328f, 126f, 4f);
        int sets = 0; foreach(var t in tags) if(mgr.TagCount(t) >= 2) sets++;
        string ah = $"증강 {ExAugCount()}개";
        PxText(s, ah, 28f, ay + 16.75f, 14f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left);
        PxText(s, $"세트 {sets}", 28f + MeasureText(ah, 14f) + 6f, ay + 17.5f, 11f, Hex("#9fe6ff"), 1.2f, Navy, TextAlignmentOptions.Left);
        MtSmallBtn(s, "tb_pill_blue", "자세히", 270f, ay + 17f, 64f, 22f, ShowAugmentList);
        int n = Mathf.Min(4, tags.Count);
        if(n == 0) PxText(s, "아직 증강이 없어요", 180f, ay + 75f, 12f, Hex("#9fb0d8"));
        float tw = n > 0 ? (308f - 6f * (n - 1)) / n : 0f;
        for(int i = 0; i < n; i++) {
            var t = tags[i]; int c = mgr.TagCount(t);
            Color col = AugmentDefs.TagColor(t);
            float x = 26f + i * (tw + 6f), y = ay + 36f, cx = x + tw / 2f;
            Plate(s, "ex_tile", x, y, tw, 78f, 0f).color = col;
            PxText(s, AugmentDefs.TagName(t), cx, y + 14.8f, 11f, Color.white, 1.4f, Navy);
            PxText(s, c.ToString(), cx, y + 37.4f, 22f, Color.white, 2f, Navy);
            int nx = c < 2 ? 2 : c < 4 ? 4 : c < 6 ? 6 : 8;
            Plate(s, "ex_tbar_bg", cx - 27f, y + 53.15f, 54f, 5f, 0f);
            float fw = 54f * Mathf.Clamp01((float)c / nx);
            if(fw > 0.5f) MtSolid(s, cx - 27f, y + 53.15f, fw, 5f, col);
            PxText(s, c >= 8 ? "최대 세트" : $"{nx}세트까지 {nx - c}", cx, y + 65.15f, 8f, Hex("#e6efff"), 1f, Navy);
        }

        // 환생
        float ry = ay + 126f + 12f;   // 304
        Plate(s, "ex_card_reb", 16f, ry, 328f, 110f, 4f);
        PxText(s, "환생", 28f, ry + 16.75f, 14f, Color.white, 1.6f, Navy, TextAlignmentOptions.Left);
        exStageTx = PxText(s, $"{stage} / {need}", 332f, ry + 16f, 11f, Hex("#ffe07a"), 1.2f, Navy, TextAlignmentOptions.Right);
        Plate(s, "ex_rbar_bg", 28f, ry + 32f, 296f, 10f, 0f);
        exRebFill = Plate(s, "ex_rbar_fill", 29.5f, ry + 33.5f, 293f, 7f, 0f);
        string rt = can ? $"지금 환생하면 ★ 별의 먼지 +{mgr.RebirthGain:N0}" : $"스테이지 {need}부터 환생할 수 있어요";
        PxText(s, rt, 28f, ry + 57.5f, 12f, Hex("#cfd8ff"), 1.2f, Navy, TextAlignmentOptions.Left);
        Plate(s, can ? "ex_btn_gold" : "ex_btn_gray", 110f, ry + 72f, 140f, 30f, 4f);
        PxText(s, "환생하기", 180f, ry + 87f, 14f, Color.white, 2f, Navy);
        MdHit(s, 110f, ry + 72f, 140f, 30f, ShowRebirth);
        ExSetStage(stage, need);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 개발용: 증강 테스트 창 (출시 빌드에는 없어요)
        MtSmallBtn(s, "tb_pill_purple", "테스트", 298f, ry + 130f, 46f, 20f, ShowDebugAugments);
#endif
        GameFontAll(s);   // 미리보기 크기·미원 글꼴 그대로 (예전 CrispTexts 는 0.82 배로 줄이고 숫자는 다른 글꼴이었어요 — 2026-11-28 화면 비교 shot_req_39)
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
    public bool MnAnyAlert() { foreach(var it in MnItems) if(MnAlert(it.btn)) return true; return false; }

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
        // 작은 칸 3 (102.67 × 80, 사이 10): 아이콘 32 · 이름 13 · 상태 9
        float sw = (328f - 20f) / 3f;
        for(int k = 0; k < 3; k++) {
            var it = MnItems[2 + k];
            bool a = MnAlert(it.btn);
            var bt = MnBtn(it.btn);
            bool live = bt != null && bt.gameObject.activeSelf;   // 이벤트가 없는 기간엔 원래 버튼이 꺼져 있어요
            float x = 16f + k * (sw + 10f), y = y0 + 202f, cx = x + sw / 2f;
            Plate(s, "mn_small", x, y, sw, 80f, 4f);
            MnIconAt(s, it.btn, cx, y + 24f, 32f);
            PxText(s, it.name, cx, y + 50f, 13f, live ? Color.white : Hex("#7a80a0"), live ? 1.6f : 0f, Navy);
            string st = !live ? "기간 아님" : k == 0 ? "소리 · 계정" : k == 1 ? (a ? "받을 보상 있어요" : "진행 보기") : (a ? "받을 수 있어요" : "이벤트 보기");
            PxText(s, st, cx, y + 65f, 9f, Hex("#9fb0d8"));
            if(a) Plate(s, "mn_dot", x + sw - 2.5f - 6f - 12f, y + 8.5f, 12f, 12f, 0f);
            string b = it.btn;
            if(live) MdHit(s, x, y, sw, 80f, () => MnPress(b));
        }
        CrispTexts(s, true);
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
