using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 장비 창 빈 칸 B (2026-12-04 사용자 "B 의 빈 장착 칸이랑 가방 빈 칸도 넣어 줘")
// 미리보기 tools/ui_preview/equip_fill_preview.js 의 B (emptySlot B · emptyBag · '가방 1 / 100') · 판은 render_sprites.js 의 eq_slot_empty · eq_bag_empty
// 미리보기 값 (px, 1px = 게임 3단위):
// | 무엇 | 미리보기 | 게임 |
// |---|---|---|
// | 빈 장착 칸 판 | 52 × 52 · 바탕 #1b2250 · 테두리 2 #0b1030 · 둥글기 8.3 · 위 안쪽 광택 흰 .06 | eq_slot_empty (9칸, 테두리 10) · 장착 칸 Bg 자리 (칸 − 3단위) 를 덮어요 |
// | 부위 그림자 | EqIcon_<부위> · 칸 × .56 · 검정 .55 · 가운데 | 같은 그림 · 같은 비율 · Image 색 (0, 0, 0, .55) |
// | + | 15px #9fb0d8 · 외곽선 1 · 오른쪽 3 · 아래 1 (글자 상자) → 가운데 (칸 − 7.5, 칸 − 10) | PxTextG 같은 값 |
// | 가방 빈 칸 판 | 56 × 56 · 검정 .22 · 테두리 2 검정 .18 · 둥글기 9 · 위 광택 흰 .04 | eq_bag_empty · 장비 칸과 같은 격자 칸 · 장비 칸 Bg 자리 (−3) · × .95 (장비 칸과 같게) |
// | 빈 칸 수 | 장비 1 + 빈 칸 19 = 4줄 | 부위 탭마다 4줄 (20칸) 까지 채우고, 넘으면 마지막 줄만 채워요 |
// | 가방 N / 100 | 11px #9fb0d8 · 외곽선 없음 · 가방 칸 아래 가운데 | 격자 아래 여백 (70단위) 가운데 · 가방 전체 개수 / 가방 크기 (EquipBag) |
// - 장비를 끼면 빈 칸 판이 꺼지고 원래 칸이 그대로 보여요. 장착 칸을 눌러도 원래대로 (판은 누름을 막지 않아요)
// - Tuning equip_fill_b 0 = 예전 그대로 · equip_bag_rows 4 = 빈 칸을 채울 최소 줄 수
public partial class RemasterUI
{
    static readonly string[] EfPart = { "Ring", "Necklace", "Relic", "Accessory", "Book" };
    readonly Dictionary<EquipingData, (GameObject root, RectTransform sil, TextMeshProUGUI plus)> efSlots = new Dictionary<EquipingData, (GameObject, RectTransform, TextMeshProUGUI)>();
    readonly Dictionary<Transform, List<GameObject>> efBagCells = new Dictionary<Transform, List<GameObject>>();
    readonly Dictionary<Transform, TextMeshProUGUI> efBagLabel = new Dictionary<Transform, TextMeshProUGUI>();

    void UpdateEquipFill()
    {
        bool on = Tuning.Get("equip_fill_b", 1f) > 0f;
        var eqm = EquipingManager.Instance;
        if(eqm != null) {
            var slots = new[] { eqm.Ring, eqm.Necklace, eqm.Relics, eqm.Accessory, eqm.Book };
            for(int i = 0; i < slots.Length; i++) EfSlot(slots[i], i, on);
        }
        var em = EquipManager.Instance;
        if(em != null) {
            var sorts = new[] { em.Sorting_Ring, em.Sorting_Necklace, em.Sorting_Relics, em.Sorting_Accessory, em.Sorting_Book };
            foreach(var s in sorts) EfBag(s, on);
        }
    }

    // ---- 빈 장착 칸: 칸 위에 어두운 판 + 검은 부위 그림자 + '+'
    void EfSlot(EquipingData d, int part, bool on)
    {
        if(d == null || d.Image_Equip == null) return;
        var slot = d.Image_Equip.transform.parent as RectTransform;
        if(slot == null || !slot.gameObject.activeInHierarchy) return;
        bool show = on && d.equipment == null;
        if(!efSlots.TryGetValue(d, out var e) || e.root == null) {
            if(!show) return;
            var rt = new GameObject("SlotEmpty (remaster)", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(slot, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(1.5f, 1.5f); rt.offsetMax = new Vector2(-1.5f, -1.5f);   // 원래 Bg 자리 (칸 − 3)
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = MapSprite("eq_slot_empty"); img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f;
            img.raycastTarget = false;
            var sil = new GameObject("Shadow", typeof(RectTransform)).GetComponent<RectTransform>();
            sil.SetParent(rt, false);
            sil.anchorMin = sil.anchorMax = sil.pivot = new Vector2(0.5f, 0.5f);
            var si = sil.gameObject.AddComponent<Image>();
            si.sprite = Skin("EqIcon_" + EfPart[part]); si.preserveAspect = true; si.raycastTarget = false;
            si.color = new Color(0f, 0f, 0f, 0.55f);
            var plus = PxTextG(rt, "+", 0f, 0f, 15f, Hex("#9fb0d8"), 1f);
            plus.raycastTarget = false;
            e = (rt.gameObject, sil, plus);
            efSlots[d] = e;
        }
        if(e.root.activeSelf != show) e.root.SetActive(show);
        if(!show) return;
        var r = ((RectTransform)e.root.transform).rect;
        if(r.width < 1f) return;
        // 맨 위 (원래 칸 그림 · 배지 위) · 크기는 칸에 맞춰 매번 (위 판 배율이 바뀌어도 같은 비율)
        if(e.root.transform.GetSiblingIndex() != slot.childCount - 1) e.root.transform.SetAsLastSibling();
        float sz = r.width * 0.56f;
        var sv = new Vector2(sz, sz); if(e.sil.sizeDelta != sv) e.sil.sizeDelta = sv;
        float wpx = r.width / K, hpx = r.height / K;
        var pp = new Vector2((wpx - 7.5f) * K, -(hpx - 10f) * K);
        if(e.plus.rectTransform.anchoredPosition != pp) e.plus.rectTransform.anchoredPosition = pp;
    }

    // ---- 가방 빈 칸: 가진 장비 뒤를 빈 칸으로 채워요 (4줄까지 · 넘으면 마지막 줄만) + 아래 '가방 N / 100'
    void EfBag(EquipSorting s, bool on)
    {
        if(s == null || s.parentObject == null) return;
        var content = s.parentObject;
        if(!content.gameObject.activeInHierarchy) return;
        var grid = content.GetComponent<GridLayoutGroup>();
        int cols = grid != null && grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount ? Mathf.Max(1, grid.constraintCount) : 5;
        int n = 0;
        foreach(var f in s.Have_Items) if(f != null && f.transform.parent == content && f.gameObject.activeSelf) n++;
        int minCells = cols * Mathf.Max(0, Tuning.GetInt("equip_bag_rows", 4));
        int want = !on ? 0 : n < minCells ? minCells - n : (cols - n % cols) % cols;
        if(!efBagCells.TryGetValue(content, out var list)) { list = new List<GameObject>(); efBagCells[content] = list; }
        while(list.Count < want) list.Add(EfBagCell(content));
        for(int i = 0; i < list.Count; i++) {
            var g = list[i]; if(g == null) continue;
            bool a = i < want;
            if(g.activeSelf != a) g.SetActive(a);
            if(a && g.transform.GetSiblingIndex() < n) g.transform.SetAsLastSibling();   // 장비 칸 뒤로 (새 장비는 맨 뒤에 붙어요)
        }
        // 가방 N / 100 + 늘리기 [+] (가방 전체 · 탭마다 같은 값) — 가방 칸 늘리기 A (2026-12-04 사용자 "A로 해 줘", bag_expand_preview.js 의 A)
        //  미리보기: 글 11px #9fb0d8 + 사이 8 + 파란 동그라미 24 (eq_bag_plus, 그림자 여백 3) 안 '+' 15 흰색 외곽선 1.2 · 둘을 한 덩어리로 가운데
        //  격자 아래 여백을 equip_bag_pad_bottom (40px) 로 늘리고 그 가운데에 놓아요. 최대 칸이면 [+] 를 숨기고 글만 가운데
        if(!efBagLabel.TryGetValue(content, out var lb) || lb == null) {
            var holder = new GameObject("BagCount (remaster)", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(content, false);
            holder.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = new Vector2(200f * K, 30f * K);
            lb = PxTextG(holder, "", 0f, 15f, 11f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
            lb.raycastTarget = false;
            var btn = PxBox("Plus", holder, 0f, 3f, 24f, 24f);
            Plate(btn, "eq_bag_plus", 0f, 0f, 24f, 24f, 3f);
            PxTextG(btn, "+", 12f, 11.5f, 15f, Color.white, 1.2f).raycastTarget = false;
            JobHit(btn, "Hit", -6f, -6f, 36f, 36f, () => {   // 누르는 곳은 조금 넓게 (36)
                if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
                BagExpandAsk(false);
            });
            efBagLabel[content] = lb;
        }
        if(grid != null && on) {
            int pbw = Mathf.RoundToInt(Tuning.Get("equip_bag_pad_bottom", 40f) * K);
            if(grid.padding.bottom < pbw) { grid.padding.bottom = pbw; LayoutRebuilder.MarkLayoutForRebuild((RectTransform)content); }
        }
        var hrt = (RectTransform)lb.transform.parent;
        float pb = grid != null ? grid.padding.bottom : 70f;
        var hp = new Vector2(0f, pb / 2f);   // 격자 아래 여백 가운데
        if(hrt.anchoredPosition != hp) hrt.anchoredPosition = hp;
        if(hrt.gameObject.activeSelf != on) hrt.gameObject.SetActive(on);
        if(on) {
            string tx = $"가방 {EquipBag.Count} / {EquipBag.Size}";
            bool plus = EquipBag.CanExpand;
            var pt = hrt.Find("Plus") as RectTransform;
            if(lb.text != tx || (pt != null && pt.gameObject.activeSelf != plus)) {
                lb.text = tx;
                float lw = MeasureN(tx, 11f), total = lw + (plus ? 8f + 24f : 0f), x0 = 100f - total / 2f;
                float rw = lb.rectTransform.sizeDelta.x / K;   // 글 상자 (왼쪽 맞춤 · 가운데 기준점) → 상자 왼쪽 끝 = x0
                lb.rectTransform.anchoredPosition = new Vector2((x0 + rw / 2f) * K, lb.rectTransform.anchoredPosition.y);
                if(pt != null) {
                    pt.gameObject.SetActive(plus);
                    pt.anchoredPosition = new Vector2((x0 + lw + 8f) * K, pt.anchoredPosition.y);
                }
            }
        }
    }

    // ---- 가방 칸 늘리기 창 = 상점 '구매할까요?' B (ShopDoneUI.SpShowConfirm) 그대로 · 줄 하나 (가방 그림 · '가방 칸 +10' · '100 → 110') · [💎값 구매]
    //  full = 뽑기에서 가방이 모자랄 때 (2026-12-04 사용자 "뽑기에서 가방 칸 부족하면 창 또 띄워 줘"): 제목 '가방이 가득 찼어요'
    //  다이아가 모자라면 뽑기와 같은 '다이아가 부족해요' 알림. 늘린 뒤엔 알림 없이 가방 글이 바로 바뀌어요 (알림 최소)
    static RemasterUI efInst;
    // GachaManager 가 불러요. 창을 띄웠으면 true (최대 칸이면 false → 예전 '분해하거나 합성해서' 알림)
    public static bool AskBagExpand()
    {
        if(!EquipBag.CanExpand || Tuning.Get("equip_bag_expand", 1f) <= 0f) return false;
        if(efInst == null) efInst = FindFirstObjectByType<RemasterUI>();
        if(efInst == null || !efInst.isActiveAndEnabled) return false;
        efInst.BagExpandAsk(true);
        return true;
    }
    void BagExpandAsk(bool full)
    {
        if(!EquipBag.CanExpand) return;
        int price = EquipBag.ExpandPrice, add = EquipBag.ExpandAdd, size = EquipBag.Size;
        var d = new SpBuyInfo {
            title = full ? $"가방 {EquipBag.Count} / {size} · 다이아로 칸을 늘릴 수 있어요" : "장비 가방 칸 늘리기",
            price = "다이아 " + price.ToString("N0"),
            time = Time.unscaledTime,
        };
        d.rows.Add((Skin("PictoIcon_Bag"), Hex("#2a6be0"), $"가방 칸 +{add}", $"{size} → {size + add}"));
        SpShowConfirm(null, d, () => {
            if(GameManager.GetDiamond() < price) {
                ShowMessage("다이아가 부족해요", $"다이아 {price:N0}개가 필요해요 (지금 {GameManager.GetDiamond():N0}개)");
                return;
            }
            EquipBag.TryExpand();
        }, !full ? null : EquipBag.Count >= EquipBag.Size ? "가방이 가득 찼어요" : "가방 칸이 모자라요");
    }

    GameObject EfBagCell(Transform content)
    {
        var rt = new GameObject("BagEmpty (remaster)", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(content, false);
        var inner = new GameObject("Plate", typeof(RectTransform)).GetComponent<RectTransform>();
        inner.SetParent(rt, false);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one; inner.pivot = new Vector2(0.5f, 0.5f);
        inner.offsetMin = new Vector2(1.5f, 1.5f); inner.offsetMax = new Vector2(-1.5f, -1.5f);   // 장비 칸 Bg 자리 (칸 − 3)
        inner.localScale = new Vector3(0.95f, 0.95f, 1f);                                         // 장비 칸 × .95 (EquipManager.CreateEquip)
        var img = inner.gameObject.AddComponent<Image>();
        img.sprite = MapSprite("eq_bag_empty"); img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f;
        img.raycastTarget = false;
        rt.gameObject.SetActive(false);
        return rt.gameObject;
    }
}
