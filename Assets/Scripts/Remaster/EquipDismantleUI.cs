using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 장비 일괄 분해 창 (2026-11-26 사용자 "분해는 추천대로" → 2026-11-28 "직접 고르기만" = UIGen/dispick 하나)
// - 화면은 UIGen/dispick.json (미리보기 previews/dis_list.png 그대로). 여기서는 숫자·체크·버튼·목록만 연결해요
// - 등급 버튼 · 전체 선택 · 빼기 2개(강화된 장비 · 세트 장비, 저장) · 장비 목록에서 고르기 + 아래 상세 카드 · 받는 강화석(등급별 큐브) · '분해하기' → 묻는 창
// - 강화석은 장비마다 EquipDismantle.StonesFor (등급에 맞는 강화석)
public partial class RemasterUI
{
    static readonly Equips.MaterialClass[] DsGrades = { Equips.MaterialClass.Normal, Equips.MaterialClass.Rare, Equips.MaterialClass.Epic, Equips.MaterialClass.Unique, Equips.MaterialClass.Legendary, Equips.MaterialClass.Ancient };
    static readonly string[] DsNames = { "일반", "레어", "에픽", "유니크", "전설", "고대" };

    static bool DsEx(int j) => PlayerPrefs.GetInt("dis_ex_" + j, 1) == 1;   // 0 강화된 장비 · 1 세트 1개씩(조각마다 가장 좋은 하나, 자동 분해만) · 2 장착 중 · 4 세트 장비 (빼기)
    // 분해 창 빼기 줄 2칸 (ex0·ex1) → 설정 번호. 장착 중인 장비는 늘 목록에 안 나와요 (2026-11-28 사용자: "장착 중인 건 애초에 안 뜨게, 필터에서 빼 줘"). 가운데 칸 = 세트 장비 모두 (2026-11-28 사용자: "세트 1개씩 말고 다른 필터로" → 유니크 이상은 위 등급 버튼과 겹쳐서 → 세트 장비)
    static readonly int[] DpExKey = { 0, 4 };

    public static void OpenDismantle()
    {
        var ui = FindAnyObjectByType<RemasterUI>();
        if(ui != null) ui.ShowDismantle(true);
    }

    // '세트 1개씩' 빼기 (2026-11-27 점검): 세트 장비가 일반의 절반·레어의 3/4 이라, 세트 장비를 모두 빼면 일괄·자동 분해가 거의 안 됐어요
    //  → 세트·부위마다 가장 좋은 하나(낀 것 > 강화 높은 것 > 등급 > 잠재력)만 지키고, 같은 조각이 또 있으면 그건 분해해요
    //  (아직 없던 세트 조각은 하나뿐이라 늘 지켜져요)
    static HashSet<EquipFrame> DsKeepSet()
    {
        var keep = new HashSet<EquipFrame>();
        var em = EquipManager.Instance;
        if(em == null || em.All_Equips == null) return keep;
        var best = new Dictionary<(Equips.SetType, Equips.Type), EquipFrame>();
        foreach(var f in em.All_Equips) {
            if(f == null || f.equipData == null || f.equipData.setType == Equips.SetType.None) continue;
            var k = (f.equipData.setType, f.equipData.TypeOfEquip);
            if(!best.TryGetValue(k, out var b) || DsBetter(f, b)) best[k] = f;
        }
        foreach(var f in best.Values) keep.Add(f);
        return keep;
    }
    static bool DsBetter(EquipFrame a, EquipFrame b)
    {
        bool ea = EquipBag.IsEquipped(a), eb = EquipBag.IsEquipped(b);
        if(ea != eb) return ea;
        if(a.equipData.Level != b.equipData.Level) return a.equipData.Level > b.equipData.Level;
        if(a.equipData.Grade != b.equipData.Grade) return a.equipData.Grade > b.equipData.Grade;
        return a.equipData.Quality01 > b.equipData.Quality01;
    }

    // 분해 창 = 직접 고르기 하나 (2026-11-28 사용자: "등급으로는 없애 줘, 직접 고르기만 있으면 돼, 위 버튼 두 개도 없애 줘")
    void ShowDismantle(bool pop) => ShowDismantlePick(pop);

    // ---- 직접 고르기 (2026-11-28 사용자 "B" → 탭 없이 이 화면 하나) — UIGen/dispick (ui_proposals disPick, 미리보기 previews/used/dis_detail_C_single.png)
    //  가방 장비(빼기 설정에 걸린 것 빼고)를 5칸씩 보여 주고, 칸을 누르면 고르기/풀기. 고른 칸 = 빨간 테두리 + 체크, 안 고른 칸 = 흐리게(0.45)
    //  위 버튼 = 목록 거르기 [전체][일반]…[고대] (2026-12-04 사용자: "일반 눌러 뒀으면 전체 선택이 일반만 · 레어랑 에픽 둘 다면 둘 다")
    //   여러 등급을 같이 켤 수 있어요. [전체] = 거르지 않음 (등급을 모두 켜면 [전체] 로). 거르면 안 보이는 장비는 고른 것에서 빠져요 (안 보이는 걸 분해하지 않게)
    //  렉 (2026-12-04 사용자 "분해 창 들어가면 렉이 엄청"): 예전엔 칸을 누를 때마다 목록 칸 수백 개를 다시 만들었어요
    //   → 보이는 줄(+ 위아래 1줄)만 만들고 스크롤하면 바꿔 끼워요. 누르면 그 칸 하나만 다시 그려요
    GenView dpView;
    readonly HashSet<EquipFrame> dpSel = new HashSet<EquipFrame>();
    float dpScroll;

    static int DpMask { get => PlayerPrefs.GetInt("dis_filter", 0); set => PlayerPrefs.SetInt("dis_filter", value); }   // 0 = 전체 · 비트 = 등급
    static List<EquipFrame> DpPool(bool filtered = true)
    {
        var em = EquipManager.Instance;
        if(em == null || em.All_Equips == null) return new List<EquipFrame>();
        int m = filtered ? DpMask : 0;
        // 빼기는 [등급으로] 탭과 같은 설정 (2026-11-28 사용자: "A 의 빼기 기능도 B 에 넣어 줘") — 켠 것은 목록에 안 나와요
        return em.All_Equips.Where(f => f != null && f.equipData != null
                && !(DsEx(0) && f.equipData.Level > 0) && !(DsEx(4) && f.equipData.setType != Equips.SetType.None) && !EquipBag.IsProtected(f)
                && (m == 0 || (m & (1 << Mathf.Clamp((int)f.equipData.Grade, 0, 5))) != 0))
            .OrderBy(f => (int)f.equipData.Grade).ThenBy(f => f.equipData.Level).ThenBy(f => f.equipData.Quality01).ToList();
    }

    void ShowDismantlePick(bool pop)
    {
        var v = GenBuild("dispick", "Dismantle", pop);   // 올라오기 없이 바로 (UIGen 에서 dispick 은 예외)
        if(v == null) return;
        dpView = v;
        dpScroll = 0f;
        GenUseOrigClose(v);
        GenHit(v, "close", () => { GenClose(v); dpView = null; dpContent = null; dpSel.Clear(); ddCur = null; if(EquipManager.Instance != null) EquipManager.Instance.ChangeEquipsUI(); });
        GenHit(v, "auto", () => ShowAutoDismantle(true));
        GenHit(v, "qa", () => { DpMask = 0; dpScroll = 0f; RefreshDismantlePick(true); });
        for(int g = 0; g < 6; g++) {
            int bit = 1 << g;
            GenHit(v, "q" + g, () => {
                int m = DpMask ^ bit;
                if(m == 63) m = 0;   // 모두 켜면 = 전체
                DpMask = m; dpScroll = 0f;
                RefreshDismantlePick(true);
            });
        }
        for(int j = 0; j < DpExKey.Length; j++) { int jj = DpExKey[j]; GenHit(v, "ex" + j, () => { PlayerPrefs.SetInt("dis_ex_" + jj, DsEx(jj) ? 0 : 1); RefreshDismantlePick(true); }, 2f); }
        GenHit(v, "clear", () => { dpSel.Clear(); RefreshDismantlePick(true); });
        // 전체 선택 (2026-12-04 사용자): 지금 목록(거른 등급)을 모두 고르기 · 이미 모두 골랐으면 모두 풀기
        GenHit(v, "all", () => {
            if(dpList.Count == 0) return;
            if(dpList.All(f => dpSel.Contains(f))) foreach(var f in dpList) dpSel.Remove(f); else foreach(var f in dpList) dpSel.Add(f);
            RefreshDismantlePick(true);
        });
        GenHit(v, "go", DismantlePickGo);
        RefreshDismantlePick(true);
    }

    RectTransform dpContent;
    List<EquipFrame> dpList = new List<EquipFrame>();
    readonly Dictionary<int, RectTransform> dpCells = new Dictionary<int, RectTransform>();
    float dpViewH;
    void RefreshDismantlePick(bool rebuild)
    {
        var v = dpView;
        if(v == null || v.layer == null) return;
        if(rebuild || dpList == null) dpList = DpPool();
        var inList = new HashSet<EquipFrame>(dpList);
        dpSel.RemoveWhere(f => f == null || !inList.Contains(f));
        if(ddCur != null && !inList.Contains(ddCur)) ddCur = null;   // 분해했거나 거르기 · 빼기 설정으로 목록에서 빠진 장비
        // 위 버튼: 켠 거르기 = 노랑. 그 등급 장비가 없으면 흐리게
        int m = DpMask;
        GenShow(v, "qa.on", m == 0); GenShow(v, "qa.off", m != 0);
        if(rebuild) {
            var all = DpPool(false);
            for(int g = 0; g < 6; g++) {
                bool on = (m & (1 << g)) != 0;
                GenShow(v, "q" + g + ".on", on); GenShow(v, "q" + g + ".off", !on);
                GenAlpha(v, "q" + g, all.Any(f => (int)f.equipData.Grade == g) ? 1f : 0.45f);
            }
        }
        for(int j = 0; j < DpExKey.Length; j++) GenShow(v, "ex" + j + ".check", DsEx(DpExKey[j]));
        string cnt = $"총 {dpSel.Count:N0}개";   // 2026-12-04 사용자 "고른 896개를 총 896개로"
        GenText(v, "count", cnt);
        GenAlpha(v, "all", dpList.Count > 0 ? 1f : 0.45f);
        // 전체 선택: 지금 목록을 모두 골랐으면 금색 · 아니면 파랑 (2026-12-04 사용자 "전체 선택 된 거랑 안 된 거 구분해 줘")
        bool allOn = dpList.Count > 0 && dpList.All(f => dpSel.Contains(f));
        GenShow(v, "all.on", allOn); GenShow(v, "all.off", !allOn);
        GenText(v, "go", dpSel.Count == 0 ? "장비를 골라요" : "분해하기");
        DpStones(v, cnt);
        DdBuild(v);
        if(!rebuild || !v.rects.TryGetValue("list", out var r)) return;
        // 목록 (스크롤): 칸 52 · 사이 8 · 5칸 가운데 (왼쪽 12) · 위아래 여백 10
        if(dpContent != null) { dpScroll = dpContent.anchoredPosition.y; Destroy(dpContent.parent.gameObject); }
        dpCells.Clear();
        var view = PxBox("PickView", v.box, r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f);
        view.gameObject.AddComponent<RectMask2D>();
        view.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        int rows = Mathf.Max(1, Mathf.CeilToInt(dpList.Count / 5f));
        dpViewH = r.height - 4f;
        float ch = Mathf.Max(dpViewH, 10f + rows * 60f - 8f + 10f);
        var content = PxBox("Content", view, 0f, 0f, r.width - 4f, ch);
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.content = content; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 30f; sr.viewport = view;
        dpContent = content;
        if(dpList.Count == 0) GameFont(PxText(view, "분해할 장비가 없어요", (r.width - 4f) / 2f, (r.height - 4f) / 2f, 12f, Hex("#cfe2ff")), false);
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(dpScroll, 0f, (ch - dpViewH) * K));
        sr.onValueChanged.AddListener(_ => DpCellsUpdate());
        DpCellsUpdate();
    }

    // 보이는 줄만 칸을 만들어요 (위아래 1줄 여유). 벗어난 칸은 지워요
    void DpCellsUpdate()
    {
        if(dpContent == null) return;
        float sy = dpContent.anchoredPosition.y / K;
        int r0 = Mathf.Max(0, Mathf.FloorToInt((sy - 10f) / 60f) - 1), r1 = Mathf.FloorToInt((sy + dpViewH) / 60f) + 1;
        int i0 = r0 * 5, i1 = Mathf.Min(dpList.Count, (r1 + 1) * 5);
        List<int> drop = null;
        foreach(var k in dpCells.Keys) if(k < i0 || k >= i1) (drop ??= new List<int>()).Add(k);
        if(drop != null) foreach(var k in drop) { if(dpCells[k] != null) Destroy(dpCells[k].gameObject); dpCells.Remove(k); }
        for(int i = i0; i < i1; i++) if(!dpCells.ContainsKey(i)) dpCells[i] = DpCell(i);
    }

    RectTransform DpCell(int i)
    {
        var f = dpList[i];
        float x = 12f + 60f * (i % 5), y = 10f + 60f * (i / 5);   // 5칸 폭 292 를 판 안쪽 316 가운데에 (왼쪽 12 · 오른쪽 12, 2026-12-04 사용자 "가운데가 아니야") · 위 10
        bool sel = dpSel.Contains(f);
        var holder = PxBox("Item" + i, dpContent, x, y, 52f, 52f);
        if(!sel) holder.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
        if(sel) Plate(holder, "ds_sel", 0f, 0f, 52f, 52f, 4f);
        MgCell(holder, f, 0f, 0f, 52f, false);
        if(sel) PxIcon(holder, "Icon_Check03_l", 47f, 4f, 20f);
        JobHit(holder, "Hit", 0f, 0f, 52f, 52f, () => {
            if(!dpSel.Remove(f)) dpSel.Add(f);
            ddCur = f;   // 아래 카드에 이 장비 (C안)
            if(dpCells.TryGetValue(i, out var old) && old != null) Destroy(old.gameObject);   // 이 칸만 다시
            dpCells[i] = DpCell(i);
            RefreshDismantlePick(false);
        });
        return holder;
    }

    // ---- 장비 상세 카드 C (2026-12-04 사용자: "같은 장비는 구분이 안 돼 · 누르면 상세 정보" → "C로 해 줘")
    //  목록(20, 186, 320 × 196 = 3줄, UIGen/dispick) 아래 카드에 마지막에 누른 장비를 늘 보여 줘요 (누르면 고르기/풀기 + 카드)
    //  미리보기 previews/used/dis_detail_C_single.png · tools/ui_preview/dis_detail_c.js (L · PLATES 와 같은 값) · 판 = render_sprites.js dd_*
    //  | 물건 | 자리 (카드 왼쪽 위 px) | 크기 | 글 · 색 |
    //  | 카드 dd_card | 창 (20, 392) | 320 × 182 · 그림자 여백 4 | — |
    //  | 머리 띠 dd_head_<등급> · dd_head_empty | (3, 3) | 314 × 34 | 등급 11px 흰색 외곽선 1 (왼쪽 15) · 이름 17px 흰색 외곽선 1.4 (가운데 160, 폭 240) · 세로 가운데 20 |
    //  | 장비 칸 (MgCell) | (15, 47) | 56 | Lv.N |
    //  | 부위 | 가운데 (43, 114) | — | 11px #9fb0d8 |
    //  ('고름' 알약은 뺐어요 — 2026-12-04 사용자 "고름 아이콘은 없애 줘")
    //  | 별 10칸 | 왼쪽 83 · 가운데 55 | 14 · 사이 1 | 장비 창 별 (빈 칸 검정 .6 · 11 ~ 20성 프리즘) |
    //  | 잠재력 | 오른쪽 끝 305 · 가운데 55 | — | '잠재력' 10px #9fb0d8 + 'N%' 13px 외곽선 1 (100 이상 #7dff9a · 아래 #ff8a8a) |
    //  | 능력치 칸 dd_stat | (83, 69) | 222 × 100 | — |
    //  | 능력치 줄 | 2열 (왼쪽 91 · 198, 열 폭 99) · 줄 간격 30 (4줄이면 22.5) · 첫 줄 가운데 74 + 간격/2 | 아이콘 20 · 글 왼쪽 +24 | 이름 10px #cfd8ff (가운데 −6.8) · 값 13px 흰색 외곽선 1.1 (+5.25) · 4줄이면 9 / 11 (−5.8 / +4.7) |
    //  | 빈 상태 | — | — | '장비 정보' 15px #cfd8ff 외곽선 1.4 (가운데 20) · '칸을 누르면 능력치가 여기에 나와요' 12px #9fb0d8 (가운데 108) |
    //  잠재력 % = 능력치마다 잠재력(Quality01)의 평균 → equip_pot_min ~ max (×0.5 ~ ×1.5)
    EquipFrame ddCur;
    RectTransform ddRoot;
    void DdBuild(GenView v)
    {
        if(ddRoot != null) Destroy(ddRoot.gameObject);
        var c = ddRoot = PxBox("DisDetail", v.box, 20f, 392f, 320f, 182f);
        Plate(c, "dd_card", 0f, 0f, 320f, 182f, 4f);
        var f = ddCur;
        if(f == null || f.equipData == null) {
            Plate(c, "dd_head_empty", 3f, 3f, 314f, 34f, 0f);
            PxTextG(c, "장비 정보", 160f, 20f, 15f, Hex("#cfd8ff"), 1.4f);
            PxTextG(c, "칸을 누르면 능력치가 여기에 나와요", 160f, 108f, 12f, Hex("#9fb0d8"));
            return;
        }
        var e = f.equipData;
        int g = Mathf.Clamp((int)e.Grade, 0, 5);
        Plate(c, "dd_head_" + g, 3f, 3f, 314f, 34f, 0f);
        PxTextG(c, DsNames[g], 15f, 20f, 11f, Color.white, 1f, TextAlignmentOptions.Left);
        var nm = PxTextG(c, e.EquipName, 160f, 20f, 17f, Color.white, 1.4f, TextAlignmentOptions.Center, 240f);
        nm.enableAutoSizing = true; nm.fontSizeMax = 17f * K; nm.fontSizeMin = 11f * K;
        MgCell(c, f, 15f, 47f, 56f, false);
        PxTextG(c, EquipRecommend.PartName(e.TypeOfEquip), 43f, 114f, 11f, Hex("#9fb0d8"));
        // 별 10칸 (장비 창과 같은 그림 · 11 ~ 20성은 왼쪽부터 프리즘)
        for(int j = 0; j < 10; j++) {
            bool on = j < Mathf.Min(e.Level, 10), pr = j < e.Level - 10;
            var im = Plate(c, "es_gold", 83f + j * 15f, 48f, 14f, 14f, 0f, "DdStar" + j);
            var sp = pr ? EuPrismSprite() : EuStarSprite(); if(sp != null) im.sprite = sp;
            im.type = Image.Type.Simple; im.preserveAspect = true;
            im.color = on || pr ? Color.white : new Color(0f, 0f, 0f, 0.6f);
        }
        // 잠재력 (오른쪽 끝 305)
        int pot = Mathf.RoundToInt(Mathf.Lerp(Tuning.Get("equip_pot_min", 0.5f), Tuning.Get("equip_pot_max", 1.5f), e.Quality01) * 100f);
        string ps = pot + "%";
        PxTextG(c, ps, 305f, 55f, 13f, Hex(pot >= 100 ? "#7dff9a" : "#ff8a8a"), 1f, TextAlignmentOptions.Right);
        PxTextG(c, "잠재력", 305f - MeasureN(ps, 13f) - 4f, 55f, 10f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Right);
        // 능력치 줄
        Plate(c, "dd_stat", 83f, 69f, 222f, 100f, 0f);
        var lines = DdLines(e.FinalOption.option);
        int rows = (lines.Count + 1) / 2;
        bool small = rows > 3;
        float pitch = small ? 22.5f : 30f, colW = (222f - 16f - 8f) / 2f;
        for(int j = 0; j < lines.Count; j++) {
            float x = 83f + 8f + (j % 2) * (colW + 8f), cy = 69f + 5f + pitch * (j / 2) + pitch / 2f;
            PxIcon(c, EuStatIcon(lines[j].t), x + 10f, cy, 20f);
            PxTextG(c, EuStatName(lines[j].t), x + 24f, cy + (small ? -5.8f : -6.8f), small ? 9f : 10f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
            PxTextG(c, lines[j].v, x + 24f, cy + (small ? 4.7f : 5.25f), small ? 11f : 13f, Color.white, 1.1f, TextAlignmentOptions.Left);
        }
    }
    // 장비 창 능력치 줄과 같은 순서 · 같은 값 (EquipManager.setEquipStatsUI)
    static List<(Upgrade_StatsPrefab.StatsType t, string v)> DdLines(options o)
    {
        var l = new List<(Upgrade_StatsPrefab.StatsType, string)>();
        string P(float x) => "+" + x.ToString("0.##") + "%";
        if(o.damage != 0) l.Add((Upgrade_StatsPrefab.StatsType.Damage, "+" + o.damage));
        if(o.damagePercent != 0) l.Add((Upgrade_StatsPrefab.StatsType.DamagePercent, P(o.damagePercent * 100f)));
        if(o.CritChance != 0) l.Add((Upgrade_StatsPrefab.StatsType.CritChance, P(o.CritChance)));
        if(o.CritDamage != 0) l.Add((Upgrade_StatsPrefab.StatsType.CritDamage, P(o.CritDamage * 100f)));
        if(o.AttackSpeed != 0) l.Add((Upgrade_StatsPrefab.StatsType.AttackSpeed, P(o.AttackSpeed * 100f)));
        if(o.BulletSpeed != 0) l.Add((Upgrade_StatsPrefab.StatsType.BulletSpeed, P(o.BulletSpeed * 100f)));
        if(o.StunPercent != 0) l.Add((Upgrade_StatsPrefab.StatsType.StunPercent, P(o.StunPercent)));
        if(o.ExtraMoney != 0) l.Add((Upgrade_StatsPrefab.StatsType.ExtraMoney, P(o.ExtraMoney * 100f)));
        if(o.ExtraEXP != 0) l.Add((Upgrade_StatsPrefab.StatsType.ExtraEXP, P(o.ExtraEXP * 100f)));
        if(l.Count > 8) l.RemoveRange(8, l.Count - 8);   // 칸은 4줄 × 2열까지
        return l;
    }

    // 받는 강화석 (아래 줄 '고른 N개' 오른쪽): 유리 코어 큐브 stone_core{등급} 24 + 글 18px #ffe14a 외곽선 1.4 · 글 다음 6 · 아이콘 다음 6 · 세로 가운데 614
    RectTransform dpStones;
    void DpStones(GenView v, string cnt)
    {
        if(dpStones != null) Destroy(dpStones.gameObject);
        dpStones = PxBox("DpStones", v.box, 0f, 0f, 1f, 1f);
        var per = DpStoneCounts();
        if(per.Count == 0) return;
        // 2026-12-04 사용자: 왼쪽 글 = '총 N개'(고른 장비 수) · 강화석은 '가장 좋은 강화석 + 외 N종' ("제일 좋은 강화석으로")
        //  = 가장 높은 등급 큐브 + '×그 등급 개수' + 다른 강화석이 있으면 '외 N종' 11px #cfd8ff (등급별 개수는 묻는 창에)
        //  자리 = '총 N개' 다음 6 ~ '선택 해제' 버튼(242) 앞 8. 길면 아이콘·글을 같이 줄여요
        var top = per.Last();   // SortedDictionary = 등급 순 → 마지막이 가장 좋은 강화석
        string s = $"×{top.Value:N0}", more = per.Count > 1 ? $"외 {per.Count - 1}종" : "";
        float x = 34f + MeasureN(cnt, 14f) + 6f, right = 234f;
        float mw = more.Length > 0 ? 5f + MeasureN(more, 11f) : 0f;
        float sc = Mathf.Clamp((right - x - mw) / (30f + MeasureN(s, 18f)), 0.5f, 1f);
        PxIcon(dpStones, "stone_core" + top.Key, x + 12f * sc, 614f, 24f * sc);
        PxTextG(dpStones, s, x + 30f * sc, 614f, 18f * sc, Hex("#ffe14a"), 1.4f * Mathf.Max(0.8f, sc), TextAlignmentOptions.Left);
        if(more.Length > 0) PxTextG(dpStones, more, x + 30f * sc + MeasureN(s, 18f * sc) + 5f, 615f, 11f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Left);
    }
    // 등급(0 일반 ~ 5 고대) → 받는 강화석 수
    SortedDictionary<int, int> DpStoneCounts()
    {
        var per = new SortedDictionary<int, int>();
        foreach(var f in dpSel) {
            if(f == null || f.equipData == null) continue;
            int g = Mathf.Clamp((int)f.equipData.Grade, 0, 5);
            per[g] = (per.TryGetValue(g, out int n) ? n : 0) + EquipDismantle.StonesFor(f);
        }
        return per;
    }

    // 분해하기 → 묻는 창 (2026-12-04 사용자 "분해하면 분해하겠습니까 창 띄워 줘" — 예전엔 두 번 눌러야 했어요)
    void DismantlePickGo()
    {
        if(dpSel.Count == 0) return;
        var per = DpStoneCounts();
        string got = string.Join(" · ", per.Select(kv => $"{DsNames[kv.Key]} ×{kv.Value:N0}"));
        ShowMessage("장비 분해", $"고른 장비 {dpSel.Count}개를 분해할까요?\n받는 강화석: {got}\n되돌릴 수 없어요", "분해하기", DismantlePickDo, cancel: "취소");
    }
    void DismantlePickDo()
    {
        if(dpSel.Count == 0) return;
        var stones = new Dictionary<UpgradeStone.TypeOfStone, int>();
        int count = 0;
        foreach(var f in dpSel.ToList()) {
            if(f == null || f.equipData == null || EquipBag.IsProtected(f)) continue;   // 장착 중 · 프리셋에 넣은 장비는 분해 안 해요
            var st = EquipDismantle.StoneOf(f.equipData.Grade);
            stones[st] = (stones.TryGetValue(st, out int n) ? n : 0) + EquipDismantle.StonesFor(f);
            EquipBag.Remove(f);
            count++;
        }
        dpSel.Clear();
        if(UpgradeStoneManager.instance != null) foreach(var kv in stones) if(kv.Value > 0) UpgradeStoneManager.instance.addStone(kv.Key, kv.Value);
        var em = EquipManager.Instance;
        if(em != null) { em.unSelectAfterMerge(); em.ChangeEquipsUI(); }
        Debug.Log($"[분해 직접] {count}개 → 강화석 {stones.Values.Sum()}개");
        dpScroll = 0f;
        RefreshDismantlePick(true);
    }

    // ---- 자동 분해 (C 화면 = UIGen/autodis): 등급마다 켜면, 뽑기로 들어온 그 등급 장비를 뽑기 화면이 닫힌 뒤 분해해요
    //      가방이 꽉 차서 뽑기가 막히면, 켠 등급부터(잠재력 낮은 것부터) 분해해서 자리를 만들어요. 기본은 모두 꺼짐
    GenView adView;
    static bool AdOn(int g) => PlayerPrefs.GetInt("auto_dis_" + g, 0) == 1;
    static readonly List<EquipFrame> AdPending = new List<EquipFrame>();

    // 뽑기에서 불러요 (GachaManager.NormalGacha / SpecialGacha)
    public static void QueueAutoDismantle(IEnumerable<EquipFrame> got)
    {
        foreach(var f in got) if(f != null && f.equipData != null && (int)f.equipData.Grade < 5 && AdOn((int)f.equipData.Grade)) AdPending.Add(f);
    }
    // 가방이 꽉 찼을 때 자리 만들기 (need 칸). 만들었으면 true
    public static bool AutoMakeRoom(int need)
    {
        if(EquipBag.HasRoom(need)) return true;
        var em = EquipManager.Instance;
        if(em == null || em.All_Equips == null) return false;
        var keep = DsKeepSet();
        var cand = em.All_Equips.Where(f => f != null && f.equipData != null && (int)f.equipData.Grade < 5 && AdOn((int)f.equipData.Grade) && AdOk(f, keep))
            .OrderBy(f => (int)f.equipData.Grade).ThenBy(f => f.equipData.Quality01).ToList();
        int i = 0;
        while(!EquipBag.HasRoom(need) && i < cand.Count) AdBreak(cand[i++]);
        if(i > 0) { em.unSelectAfterMerge(); em.ChangeEquipsUI(); }
        return EquipBag.HasRoom(need);
    }
    // 자동으로 분해해도 되는 장비 (일괄 분해의 '세트 1개씩' 설정을 같이 따라요. 강화된 것·낀 것은 늘 빼요)
    static bool AdOk(EquipFrame f, HashSet<EquipFrame> keep) => f.equipData.Level == 0 && !EquipBag.IsProtected(f) && !(DsEx(1) && keep.Contains(f));
    static void AdBreak(EquipFrame f)
    {
        int st = EquipDismantle.StonesFor(f);
        var type = EquipDismantle.StoneOf(f.equipData.Grade);
        EquipBag.Remove(f);
        if(st > 0 && UpgradeStoneManager.instance != null) UpgradeStoneManager.instance.addStone(type, st);
        string day = System.DateTime.Now.ToString("yyyyMMdd");
        if(PlayerPrefs.GetString("auto_dis_day", "") != day) { PlayerPrefs.SetString("auto_dis_day", day); PlayerPrefs.SetInt("auto_dis_cnt", 0); PlayerPrefs.SetInt("auto_dis_st", 0); }
        PlayerPrefs.SetInt("auto_dis_cnt", PlayerPrefs.GetInt("auto_dis_cnt", 0) + 1);
        PlayerPrefs.SetInt("auto_dis_st", PlayerPrefs.GetInt("auto_dis_st", 0) + st);
    }
    // 매 프레임: 뽑기 화면이 닫혀 있으면 쌓인 장비를 분해
    void UpdateAutoDismantle()
    {
        if(AdPending.Count == 0) return;
        var gm = GachaManager.Instance;
        if(GachaFxBusy || (gm != null && gm.GachaScreen != null && gm.GachaScreen.activeInHierarchy)) return;   // 뽑기 연출이 끝난 뒤
        int n = 0;
        var keep = DsKeepSet();
        foreach(var f in AdPending.ToList()) if(f != null && f.equipData != null && AdOk(f, keep)) { AdBreak(f); n++; }
        AdPending.Clear();
        if(n > 0) { var em = EquipManager.Instance; if(em != null) { em.unSelectAfterMerge(); em.ChangeEquipsUI(); } Debug.Log($"[자동 분해] {n}개"); }
        if(adView != null) RefreshAutoDismantle();
    }

    void ShowAutoDismantle(bool pop)
    {
        // 작은 창 (2026-11-28 사용자: "이렇게 크게 말고 그냥 작은 창 띄워서") — 분해 창 위에 반투명 바탕 + 가운데 작은 판 (UIGen/autodis = ui_proposals autodisPop)
        adView = GenBuild("autodis", "AutoDismantle", pop, null, new Color(0f, 0f, 0f, 0.6f));
        if(adView == null) return;
        var v = adView;
        GenUseOrigClose(v);
        GenHit(v, "close", () => { GenClose(v); adView = null; });
        var adDim = v.layer.Find("Dim");   // 바깥(어두운 곳)을 눌러도 닫혀요
        if(adDim != null) adDim.gameObject.AddComponent<Button>().onClick.AddListener(() => { GenClose(v); adView = null; });
        for(int g = 0; g < 5; g++) { int gg = g; GenHit(v, "a" + g + ".off", () => { PlayerPrefs.SetInt("auto_dis_" + gg, AdOn(gg) ? 0 : 1); RefreshAutoDismantle(); }, 4f); }
        RefreshAutoDismantle();
    }

    void RefreshAutoDismantle()
    {
        var v = adView;
        if(v == null || v.layer == null) return;
        GenText(v, "bag", $"가방 {EquipBag.Count} / {EquipBag.Size}");
        GenFill(v, "bag.fill", EquipBag.Size > 0 ? EquipBag.Count / (float)EquipBag.Size : 0f, true);
        for(int g = 0; g < 5; g++) { bool on = AdOn(g); GenShow(v, "a" + g + ".on", on); GenShow(v, "a" + g + ".off", !on); }
        bool today = PlayerPrefs.GetString("auto_dis_day", "") == System.DateTime.Now.ToString("yyyyMMdd");
        GenText(v, "today.cnt", (today ? PlayerPrefs.GetInt("auto_dis_cnt", 0) : 0) + "개");
        GenText(v, "today.st", "×" + (today ? PlayerPrefs.GetInt("auto_dis_st", 0) : 0));
    }
}

// [개발] 가방 비우기 (B 키, 에디터·개발 빌드): 낀 장비 말고 모두 지워요. 묻는 창에서 '비우기'를 눌러야 해요 (되돌릴 수 없어요)
public partial class RemasterUI
{
    public void DebugEmptyBag()
    {
        var em = EquipManager.Instance;
        if(em == null || em.All_Equips == null) return;
        var list = em.All_Equips.Where(f => f != null && f.equipData != null && !EquipBag.IsProtected(f)).ToList();
        if(list.Count == 0) { Toast("[개발] 가방에 지울 장비가 없어요", Color.white); return; }
        ShowMessage("[개발] 가방 비우기", $"낀 장비 말고 {list.Count}개를 모두 지워요\n되돌릴 수 없어요", "비우기", () => {
            foreach(var f in list) EquipBag.Remove(f);
            em.unSelectAfterMerge(); em.ChangeEquipsUI();
            Toast($"[개발] 장비 {list.Count}개를 지웠어요", Color.white);
        }, cancel: "취소");
    }
}
