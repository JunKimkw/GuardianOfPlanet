using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 증강 도감 B (2026-12-04 사용자 "B 좋다" · 머리는 몬스터 도감과 같은 1-1) — 도감 판 맨 위 '몬스터 도감 | 증강 도감' 전환의 오른쪽
//  한 번이라도 얻은 증강 (원정 · 행성 모두) 을 기록해요. 환생해도 남아요 (GameData.augDex · augDexClaimed)
//  처음 얻은 증강마다 다이아 (실버 aug_dex_s 5 · 골드 aug_dex_g 10 · 프리즘 aug_dex_p 20 · 규칙 aug_dex_rule 20) + 한 줄(키워드 · 무기 · 합체)을 다 모으면 aug_dex_set 50 → 위 '받기' 로 한 번에
//  탭 = 일반 (키워드 8 + 풍요) · 규칙 · 무기 (무기마다 · 합체마다 · 행성 카드). 행성 '추가 무기' 카드(pw_)는 증강이 아니라서 빼요
//  미리보기 = tools/ui_preview/dex_planet_preview.js 의 AUG (SINGLE=AUG → previews/used/dex_planet_AUG_single.png) · 값 (px, 판 위 왼쪽 기준 · 맨 위 · 머리 · 탭은 몬스터 도감과 같아요):
//   줄 co2_lock_row (13.33, y) 333.33 × 50 · 줄 사이 6 (y += 56) · 9칸이 넘으면 다음 줄 (이름 칸은 첫 줄만)
//   이름 (38.33, y + 18) 13 흰 1 (44 넘으면 줄여요) · 'a/b' (38.33, y + 36) 11 #cfd8ff 0 · 다 모음 = '완성 +50' 9 #7dff9a 1 (받으면 '완성' 10)
//   칸 (63.33 + k × 30.2, y + 11) 28 × 28: 얻음 co2_at_on / 아님 co2_at_off · 고리 co2_at_ring (실버 #cfd8ff · 골드 #ffd23f · 프리즘 #ff8af0 · 규칙 #ff7a7a / 아님 #9fb0d8 25%)
//     그림 AugIconV3/<id> 24 (+2, +2) · 아님 = 검정 55% + '?' (14, 14) 12 #9fb0d8 0 · 받을 다이아 남음 = 다이아 13 (+20, −6)
public partial class RemasterUI
{
    int dxTab;   // 0 일반 · 1 규칙 · 2 무기
    readonly Dictionary<string, Sprite> dxIcon = new Dictionary<string, Sprite>();

    class DxGroup { public string key, name; public List<AugmentDef> defs = new List<AugmentDef>(); }

    // 탭마다 줄 묶음
    // 묶음은 한 번만 계산해 두고 다시 써요 (렉 줄이기 — 예전엔 판을 그릴 때마다 7번씩 새로 셌어요)
    static readonly Dictionary<int, List<DxGroup>> dxGroupCache = new Dictionary<int, List<DxGroup>>();
    static int dxGroupN = -1;
    static List<DxGroup> DxGroups(int tab)
    {
        int n = AugmentDefs.All.Count;
        if(n != dxGroupN) { dxGroupCache.Clear(); dxGroupN = n; }
        if(dxGroupCache.TryGetValue(tab, out var cached)) return cached;
        var built = DxGroupsBuild(tab);
        dxGroupCache[tab] = built;
        return built;
    }
    static List<DxGroup> DxGroupsBuild(int tab)
    {
        var all = AugmentDefs.All.Where(d => d != null && d.grantWeapon == SideWeapon.None).ToList();
        var res = new List<DxGroup>();
        DxGroup G(string key, string name, IEnumerable<AugmentDef> defs) { var g = new DxGroup { key = key, name = name }; g.defs.AddRange(defs); if(g.defs.Count > 0) res.Add(g); return g; }
        if(tab == 0) {
            var kws = AugmentDefs.MainTags.ToList();
            foreach(var t in kws) G("kw_" + t, AugmentDefs.TagName(t), all.Where(d => d.tag == t && !d.planetOnly));
            foreach(var t in all.Where(d => d.tag != AugTag.Weapon && d.tag != AugTag.Rule && !kws.Contains(d.tag) && !d.planetOnly).Select(d => d.tag).Distinct())
                G("kw_" + t, AugmentDefs.TagName(t), all.Where(d => d.tag == t && !d.planetOnly));
        } else if(tab == 1) {
            G("rule", "규칙", all.Where(d => d.tag == AugTag.Rule));
        } else {
            var wd = all.Where(d => d.tag == AugTag.Weapon && d.fusion < 0 && !d.fusionCard && !d.ultimate && !d.planetOnly && d.requiredWeapon != SideWeapon.None).ToList();
            foreach(var w in wd.Select(d => d.requiredWeapon).Distinct()) G("w_" + w, AugmentDefs.WeaponName(w), wd.Where(d => d.requiredWeapon == w));
            for(int i = 0; i < AugmentDefs.Fusions.Length; i++) { int ii = i; G("f_" + i, AugmentDefs.Fusions[i].name, all.Where(d => d.fusion == ii)); }
            G("planet", "행성", all.Where(d => d.planetOnly));
        }
        return res;
    }
    static int DxTabTotal(int tab, AugmentManager am, out int seen)
    {
        seen = 0; int n = 0;
        foreach(var g in DxGroups(tab)) foreach(var d in g.defs) { n++; if(am != null && am.DexSeen(d.id)) seen++; }
        return n;
    }
    static int DxReward(AugmentDef d) => Mathf.RoundToInt(d.tag == AugTag.Rule ? Tuning.Get("aug_dex_rule", 20f) : d.grade == AugGrade.Prism ? Tuning.Get("aug_dex_p", 20f) : d.grade == AugGrade.Gold ? Tuning.Get("aug_dex_g", 10f) : Tuning.Get("aug_dex_s", 5f));
    static int DxSetReward => Mathf.RoundToInt(Tuning.Get("aug_dex_set", 50f));
    static Color DxRing(AugmentDef d) => d.tag == AugTag.Rule ? Hex("#ff7a7a") : d.grade == AugGrade.Prism ? Hex("#ff8af0") : d.grade == AugGrade.Gold ? Hex("#ffd23f") : Hex("#cfd8ff");

    // 받을 다이아 (모든 탭) — keys = 받으면 기록할 것 (증강 id · '#줄')
    static int DxPending(AugmentManager am, List<string> keys)
    {
        int sum = 0;
        if(am == null) return 0;
        for(int t = 0; t < 3; t++)
            foreach(var g in DxGroups(t)) {
                bool full = true;
                foreach(var d in g.defs) {
                    if(!am.DexSeen(d.id)) { full = false; continue; }
                    if(!am.DexClaimed(d.id)) { sum += DxReward(d); keys?.Add(d.id); }
                }
                if(full && !am.DexClaimed("#" + g.key)) { sum += DxSetReward; keys?.Add("#" + g.key); }
            }
        return sum;
    }
    void DxClaimAll()
    {
        var am = AugmentManager.Instance; if(am == null) return;
        var keys = new List<string>();
        int sum = DxPending(am, keys);
        if(sum <= 0) return;
        am.DexClaim(keys);
        var cm = CollectionManager.Instance;
        if(cm != null) cm.EarnDiamond(sum); else GameManager.SetDiamond(sum);   // 몬스터 도감과 같은 보상 창
        coKey = null; coNext = 0f;
    }
    string DxKey() { var am = AugmentManager.Instance; return dxTab + ":" + (am != null ? am.DexVersion : -1); }   // 말풍선(dxSel)은 열 때 coKey = null 로 다시 그려요 · 닫을 땐 말풍선만 지워요
    string dxSel;          // 누른 증강 (말풍선) — 다른 곳을 누르면 닫혀요
    AugmentDef dxSelDef; float dxSelX, dxSelY;
    // 말풍선은 화면 어디를 눌러도 닫혀요 (2026-12-04 사용자: 탭을 바꿨다 와도 열려 있었어요) — 누르는 순간 닫고, 같은 칸에서 손을 떼면 다시 안 열어요
    string dxClosed; float dxClosedAt;
    void DxCloseOnTap()
    {
        if(dxSel == null) return;
        if(!(Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))) return;
        // 판을 다시 그리면 누르던 버튼(탭 등)이 사라져 그 누르기가 안 먹혀요 (2026-12-04 사용자 "자세히 보기가 열려 있으면 규칙 탭을 눌러도 안 가") → 말풍선 · 고른 테만 지워요
        foreach(var go in dxBubbleGo) if(go != null) Destroy(go);
        dxBubbleGo.Clear();
        dxClosed = dxSel; dxClosedAt = Time.unscaledTime; dxSel = null;
    }
    readonly List<GameObject> dxBubbleGo = new List<GameObject>();
    void DxPick(string id)
    {
        if(id == dxClosed && Time.unscaledTime - dxClosedAt < 0.6f) { dxClosed = null; return; }
        dxSel = dxSel == id ? null : id; coKey = null; coNext = 0f;
    }
    // 새로 얻은 증강 (빛나는 칸) 누르기 = 그 증강 다이아 받기 + 빛 꺼짐 + 말풍선 (2026-12-04 사용자) · 칸 위로 '+10' 이 떠올라요 (보상 창은 안 띄워요)
    string dxFloatId; int dxFloatAmt; float dxFloatAt;
    void DxTapNew(AugmentDef d)
    {
        var am = AugmentManager.Instance; if(am == null) return;
        int amt = DxReward(d);
        am.DexClaim(new[] { d.id });
        GameManager.SetDiamond(amt);
        dxFloatId = d.id; dxFloatAmt = amt; dxFloatAt = Time.unscaledTime;
        dxSel = d.id; coKey = null; coNext = 0f;
    }

    Sprite DxIcon(string id)
    {
        if(dxIcon.TryGetValue(id, out var s)) return s;
        s = Resources.Load<Sprite>("AugIconV3/" + id);
        dxIcon[id] = s;
        return s;
    }

    // 증강 도감 판 (맨 위 전환 · 닫기는 CoTop)
    void DxBuild(RectTransform root, float sheetH, float scrollY)
    {
        var am = AugmentManager.Instance;
        int seenAll = 0, totalAll = 0;
        var tabs = new string[3];
        for(int t = 0; t < 3; t++) { int n = DxTabTotal(t, am, out int s); seenAll += s; totalAll += n; tabs[t] = $"{(t == 0 ? "일반" : t == 1 ? "규칙" : "무기")} {s}/{n}"; }
        CoHead(root, "ItemIcon_Book_1_Purple", seenAll, totalAll, DxPending(am, null), DxClaimAll);
        CoTabs(root, tabs, dxTab, i => { dxTab = i; });
        var content = CoList(root, sheetH);
        // 빈 곳을 누르면 말풍선 닫기 (칸 · 스크롤은 그대로 돼요)
        dxSelDef = null; dxBubbleGo.Clear();
        float y = 6f;
        foreach(var g in DxGroups(dxTab)) {
            int n = g.defs.Count, have = am != null ? g.defs.Count(d => am.DexSeen(d.id)) : 0;
            bool full = have == n, setDone = am != null && am.DexClaimed("#" + g.key);
            // 묶음 B (2026-12-04 사용자 "한 계열을 한 줄에 다 안 넣어도 돼 · 아이콘 키워" → "B", previews/used/aug_dex_big_ab_B선택.png):
            //  판 co2_lock_row (13.33, y) 333.33 × (26 + 8 + 줄 × 45 − 5 + 8) · 이름 (25, y + 15) 13 흰 1 · 'a/b' 오른쪽 334 (y + 15) 11 #cfd8ff (다 모음 = '완성 +50' #7dff9a 1)
            //  칸 40 · 사이 5 · 한 줄 7칸 · 첫 칸 x 25 (가운데) · 첫 줄 y + 34
            int nr = (n + 6) / 7;
            float bh = 26f + 8f + nr * 45f - 5f + 8f;
            Plate(content, "co2_lock_row", 13.33f, y, 333.33f, bh, 0f);
            PxTextG(content, g.name, 25f, y + 15f, 13f, Color.white, 1f, TextAlignmentOptions.Left);
            if(full) PxTextG(content, setDone ? "완성" : $"완성 +{DxSetReward}", 334f, y + 15f, 11f, Hex("#7dff9a"), 1f, TextAlignmentOptions.Right);
            else PxTextG(content, $"{have}/{n}", 334f, y + 15f, 11f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Right);
            for(int k = 0; k < n; k++) {
                var dd = g.defs[k]; float tx = 25f + (k % 7) * 45f, ty = y + 34f + (k / 7) * 45f;
                if(dd.id == dxSel && am != null && am.DexSeen(dd.id)) { dxSelDef = dd; dxSelX = tx; dxSelY = ty; }
                coJobs.Enqueue(() => DxTile(content, am, dd, tx, ty));   // 칸은 나눠 만들어요 (CoRunJobs)
            }
            y += bh + 6f;
        }
        if(dxSelDef != null) { var sd = dxSelDef; float sx = dxSelX, sy = dxSelY, bottom = y;
            coJobs.Enqueue(() => { if(dxSel != sd.id) return; var layer = PxBox("BubbleLayer", content, 0f, 0f, 360f, 10f); dxBubbleGo.Add(layer.gameObject); DxBubble(layer, am, sd, sx, sy, bottom); }); }
        CoListEnd(content, y, scrollY);
        CoRunJobs(Tuning.Get("dex_build_first_ms", 8f));   // 첫 화면 칸은 바로 (나머지는 프레임마다)
    }

    void DxTile(RectTransform p, AugmentManager am, AugmentDef d, float x, float y)
    {
        bool have = am != null && am.DexSeen(d.id);
        if(have && d.id == dxSel) dxBubbleGo.Add(Plate(p, "co2_at40_sel", x - 2f, y - 2f, 44f, 44f, 6f).gameObject);
        bool fresh = have && !am.DexClaimed(d.id);   // 새로 얻음 (다이아 안 받음)
        if(have) CoHit(p, x * K, y * K, 40f * K, 40f * K, () => { if(fresh) DxTapNew(d); else DxPick(d.id); });   // 못 얻은 증강은 말풍선 없어요 (2026-12-04 사용자)
        Plate(p, have ? "co2_at40_on" : "co2_at40_off", x, y, 40f, 40f, 0f);
        Plate(p, "co2_at40_ring", x, y, 40f, 40f, 0f).color = have ? DxRing(d) : new Color(159f / 255f, 176f / 255f, 216f / 255f, 0.25f);
        if(fresh) Plate(p, "co2_at40_glow", x, y, 40f, 40f, 10f).gameObject.AddComponent<DxGlow>();   // 고리 위 · 그림 아래
        var ic = PxBox("Icon", p, x + 3f, y + 3f, 34f, 34f).gameObject.AddComponent<Image>();   // 칸 40 안 34 (2026-12-04 사용자 "아이콘이 너무 꽉 차")
        ic.sprite = DxIcon(d.id); ic.preserveAspect = true; ic.raycastTarget = false;
        ic.color = ic.sprite == null ? Color.clear : have ? Color.white : new Color(0f, 0f, 0f, 0.55f);
        if(!have) PxTextG(p, "?", x + 20f, y + 20f, 15f, Hex("#9fb0d8"), 0f);
        if(have && d.id == dxFloatId && Time.unscaledTime - dxFloatAt < 1.2f) {   // 방금 받은 다이아 '+10' 떠오르기
            var ft = PxTextG(p, $"+{dxFloatAmt}", x + 20f, y + 4f, 12f, Hex("#ffd23f"), 1.3f);
            var fl = ft.gameObject.AddComponent<DxFloat>(); fl.t0 = dxFloatAt;
        }
    }
}

// 증강 말풍선 C (2026-12-04 사용자 "증강 자세히 보기도 C 로", previews/used/aug_detail_abc_C선택.png):
//  폭 290 (x 40) · 누른 칸 아래 (칸 위 + 36) · 아래 자리가 모자라면 칸 위 · 꼭지 co2_bub_up / dn (칸 가운데)
//  그림 40 (+12, +10) · 이름 (+60, +20) 14 흰 1.3 · '치명 · 골드 · 최대 ★2' (+60, +38) 10 #cfd8ff · 얻음 #7dff9a / 아직 못 얻음 #9fb0d8 (오른쪽 끝 −12, +20) 10.5 · 설명 ★1 (+12, +56) 폭 266 10.5 #e6efff (줄바꿈)
public partial class RemasterUI
{
    // 말풍선 + 레벨별 수치 (2026-12-04 사용자 "롤 스킬 설명처럼 선으로 경계 · 밑에 레벨별 증강률", previews/used/aug_detail_lv.png)
    //  설명 = ★1 글 (레벨마다 바뀌는 숫자는 금색) · 선 (+12, 설명 아래 +10) 폭 266 흰 18% · 줄마다 (17) '이름' 10 #cfd8ff 왼쪽 · '[ a / b / c ]' 10 오른쪽 (★1 금색 · 나머지 흰 · 괄호 · 빗금 #6f7fae)
    //  이름은 설명 글에서 그 숫자 앞 말을 따와요 (DxLevelRows). 레벨마다 숫자 개수가 다르면 줄은 빼요
    static readonly System.Text.RegularExpressions.Regex DxNum = new System.Text.RegularExpressions.Regex(@"\d+(?:[.,]\d+)?(?:%p|%|초|번|배|발|칸|개|마리|단계|명)?");
    static List<(string label, string[] vals, int index)> DxLevelRows(AugmentDef d, out string desc1)
    {
        var rows = new List<(string, string[], int)>();
        desc1 = d.describe != null ? d.describe(1) : "";
        int max = Mathf.Max(1, d.maxLevel);
        if(d.describe == null || max < 2) return rows;
        var lv = new List<System.Text.RegularExpressions.MatchCollection>();
        for(int L = 1; L <= max; L++) lv.Add(DxNum.Matches(d.describe(L) ?? ""));
        if(lv.Any(m => m.Count != lv[0].Count)) return rows;
        for(int i = 0; i < lv[0].Count; i++) {
            var vals = lv.Select(m => m[i].Value).ToArray();
            if(vals.All(v => v == vals[0])) continue;
            // 이름: 같은 줄에서 앞 숫자 뒤 ~ 이 숫자 앞 (붙은 조각 · 기호 빼고)
            var m0 = lv[0][i];
            int ls = desc1.LastIndexOf('\n', Mathf.Max(0, m0.Index - 1)) + 1, from = ls;
            if(i > 0 && lv[0][i - 1].Index >= ls) from = lv[0][i - 1].Index + lv[0][i - 1].Length;
            string seg = desc1.Substring(from, m0.Index - from);
            if(from > ls && seg.Length > 0 && seg[0] != ' ') { int sp = seg.IndexOf(' '); seg = sp >= 0 ? seg.Substring(sp) : ""; }
            seg = System.Text.RegularExpressions.Regex.Replace(seg, @"[+\-×x()\[\]:,·]", " ").Trim();
            var words = seg.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string label = words.Length == 0 ? "수치 " + (rows.Count + 1) : string.Join(" ", words.Skip(Mathf.Max(0, words.Length - 3)));
            rows.Add((label, vals, i));
        }
        return rows;
    }

    void DxBubble(RectTransform p, AugmentManager am, AugmentDef d, float tx, float ty, float listBottom)
    {
        bool have = am != null && am.DexSeen(d.id);
        const float bx = 40f, bw = 290f, rowH = 17f;
        string kw = d.requiredWeapon != SideWeapon.None ? AugmentDefs.WeaponName(d.requiredWeapon) : d.planetOnly ? "행성" : AugmentDefs.TagName(d.tag);
        string gn = d.tag == AugTag.Rule ? "규칙" : d.grade == AugGrade.Prism ? "프리즘" : d.grade == AugGrade.Gold ? "골드" : "실버";
        var rows = DxLevelRows(d, out string desc1);
        // 설명: 레벨마다 바뀌는 숫자 금색 (뒤에서부터 바꿔 자리가 안 밀려요)
        string desc = desc1;
        var ms = DxNum.Matches(desc1);
        foreach(var r in rows.OrderByDescending(r => r.index)) { var m = ms[r.index]; desc = desc.Substring(0, m.Index) + "<color=#ffd23f>" + m.Value + "</color>" + desc.Substring(m.Index + m.Length); }
        var dt = PxTextG(p, desc, 0f, 0f, 10.5f, Hex("#e6efff"), 0f, TextAlignmentOptions.Left);
        dt.richText = true; dt.textWrappingMode = TextWrappingModes.Normal; dt.alignment = TextAlignmentOptions.TopLeft;
        float dh = dt.GetPreferredValues(desc, 266f * K, 0f).y / K;
        float h = rows.Count > 0 ? 56f + dh + 10f + 1f + 10f + rows.Count * rowH + 10f : Mathf.Max(104f, 56f + dh + 12f);
        bool below = ty + 48f + h <= listBottom + 6f || ty - 8f - h < 0f;
        float top = below ? ty + 48f : ty - 8f - h, cx = tx + 20f;
        Plate(p, "co2_bub", bx, top, bw, h, 14f);
        if(below) Plate(p, "co2_bub_up", cx - 10f, top - 10f, 20f, 12f, 0f); else Plate(p, "co2_bub_dn", cx - 10f, top + h - 2f, 20f, 12f, 0f);
        var ic = PxBox("Icon", p, bx + 12f, top + 10f, 40f, 40f).gameObject.AddComponent<Image>();
        ic.sprite = DxIcon(d.id); ic.preserveAspect = true; ic.raycastTarget = false; if(ic.sprite == null) ic.color = Color.clear;
        PxTextG(p, d.name, bx + 60f, top + 20f, 14f, Color.white, 1.3f, TextAlignmentOptions.Left);
        PxTextG(p, $"{kw} · {gn} · 최대 ★{d.maxLevel}", bx + 60f, top + 38f, 10f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        PxTextG(p, have ? "얻음" : "아직 못 얻음", bx + bw - 12f, top + 20f, 10.5f, have ? Hex("#7dff9a") : Hex("#9fb0d8"), have ? 1f : 0f, TextAlignmentOptions.Right);
        var rt = dt.rectTransform;   // 설명을 맨 위로 옮겨 자리 잡기 (왼쪽 위 기준)
        rt.SetAsLastSibling(); rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(266f * K, dh * K + 4f); rt.anchoredPosition = new Vector2((bx + 12f) * K, -(top + 56f) * K);
        if(rows.Count == 0) return;
        float ly = top + 56f + dh + 10f;
        var line = PxBox("Line", p, bx + 12f, ly, bw - 24f, 1f).gameObject.AddComponent<Image>(); line.color = new Color(1f, 1f, 1f, 0.18f); line.raycastTarget = false;
        for(int i = 0; i < rows.Count; i++) {
            float y = ly + 10f + i * rowH + 8f;
            PxTextG(p, rows[i].label, bx + 12f, y, 10f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
            string v = "[ " + string.Join(" / ", rows[i].vals.Select((x, k) => (k == 0 ? "<color=#ffd23f>" : "<color=#ffffff>") + x + "</color>")) + " ]";
            var vt = PxTextG(p, v, bx + bw - 12f, y, 10f, Hex("#6f7fae"), 0f, TextAlignmentOptions.Right); vt.richText = true;
        }
    }
}

// ---- 도감 기록 (저장)
public partial class AugmentManager
{
    readonly HashSet<string> dexSeen = new HashSet<string>(), dexClaimed = new HashSet<string>();
    public int DexVersion { get; private set; }   // 바뀔 때마다 +1 (도감 판 다시 그리기)
    public bool DexSeen(string id) => id != null && dexSeen.Contains(id);
    public bool DexClaimed(string key) => key != null && dexClaimed.Contains(key);
    // 처음 얻을 때 (Apply 의 before == 0)
    void DexMark(AugmentDef d)
    {
        if(d == null || d.grantWeapon != SideWeapon.None) return;
        if(dexSeen.Add(d.id)) DexVersion++;
    }
    public void DexClaim(IEnumerable<string> keys) { foreach(var k in keys) dexClaimed.Add(k); DexVersion++; }
    void DexLoad(GameData data)
    {
        dexSeen.Clear(); dexClaimed.Clear();
        if(data.augDex != null) foreach(var id in data.augDex) dexSeen.Add(id);
        if(data.augDexClaimed != null) foreach(var k in data.augDexClaimed) dexClaimed.Add(k);
        // 도감이 생기기 전부터 가진 증강 (지금 원정 · 행성 판) 도 넣어요
        foreach(var kv in levels) if(kv.Value > 0) DexMark(AugmentDefs.Get(kv.Key));
        DexVersion++;
    }
    void DexSave(GameData data)
    {
        data.augDex = new List<string>(dexSeen);
        data.augDexClaimed = new List<string>(dexClaimed);
    }
}

// 새로 얻은 증강 칸 빛 깜빡임 (투명도 0.45 ~ 1, 1.6초)
public class DxGlow : MonoBehaviour
{
    Image img;
    void Awake() { img = GetComponent<Image>(); }
    void Update() { if(img != null) { var c = img.color; c.a = 0.725f + 0.275f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f); img.color = c; } }
}
// 받은 다이아 '+n' 이 1.2초 동안 30px 떠오르며 사라져요
public class DxFloat : MonoBehaviour
{
    public float t0;
    RectTransform rt; TMPro.TextMeshProUGUI tx; Vector2 p0;
    void Start() { rt = (RectTransform)transform; tx = GetComponent<TMPro.TextMeshProUGUI>(); p0 = rt.anchoredPosition; }
    void Update()
    {
        float k = (Time.unscaledTime - t0) / 1.2f;
        if(k >= 1f) { Destroy(gameObject); return; }
        rt.anchoredPosition = p0 + new Vector2(0f, 90f * k);
        if(tx != null) { var c = tx.color; c.a = 1f - k * k; tx.color = c; }
    }
}
