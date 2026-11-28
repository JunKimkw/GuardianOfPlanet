using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 상점 구매 완료 B (2026-11-29 사용자 "구매 완료 UI 창이 없어" → "B 로 한번 해 봐")
//  미리보기: tools/ui_preview/shop_done_preview.js 의 B → previews/used/shop_done_B_single.png
// - 새 상점(ShopSheetUI)에서 상품을 누르면 그 상품의 구성품을 기억해 둬요 (SpBuy)
// - 원화 결제가 끝나면 IAPManager.Granted, 다이아로 사면 ShopManager.BoughtWithDiamond → 아래에서 올라오는 판
//   (뽑기 화면이 뜨는 상품(장비 뽑기 등)은 그 화면이 끝난 뒤)
// - 판: 초록 체크 '구매 완료' · '상품 이름 · 값' · 받은 것 줄 (그림 칸 · 이름 · +수량 초록) · [확인]
// - shop_done_b 0 이면 안 띄워요
//
// 미리보기 값 (px): 판 높이 = 164 + 줄 수 × 54 (+ 아래 안전 영역) · 제목 19 (+31) 체크 30 · 부제 11.5 #cfd8ff (+61.5)
//  줄 328 × 46 (16, +82 + k × 54): 그림 칸 34 (+10) 그림 26 · 이름 13 (+54) · 수량 14 #7dff9a 오른쪽 −10 · [확인] 200 × 44 (+82 + n × 54 + 12)
public partial class RemasterUI
{
    class SpBuyInfo
    {
        public string title, price;
        public readonly List<(Sprite icon, Color bg, string name, string amount)> rows = new List<(Sprite, Color, string, string)>();
        public float time;
    }
    SpBuyInfo spPending, spDone;
    float spDoneAt;
    bool spHooked;
    RectTransform spDoneLayer;

    // 상품 버튼을 누를 때: 구성품을 기억하고 원래 버튼을 눌러요
    void SpBuy(Button b, SpBuyInfo info)
    {
        if(b == null) return;
        if(!spHooked) {
            spHooked = true;
            IAPManager.Granted += SpOnGranted;
            ShopManager.BoughtWithDiamond += SpOnBought;
        }
        if(info != null) { info.time = Time.unscaledTime; spPending = info; }
        b.onClick.Invoke();
    }
    void SpOnGranted(string id) => SpOnBought();
    void SpOnBought()
    {
        if(this == null || spPending == null || Time.unscaledTime - spPending.time > 900f) return;
        spDone = spPending; spPending = null;
        spDoneAt = Time.unscaledTime + 0.35f;   // 뽑기 화면이 먼저 뜰 틈
    }

    void UpdateShopDone()
    {
        if(spDone == null || Time.unscaledTime < spDoneAt || Tuning.Get("shop_done_b", 1f) <= 0f) return;
        var gm = GachaManager.Instance;
        bool busy = GachaFxBusy || (gm != null && gm.GachaScreen != null && gm.GachaScreen.activeInHierarchy);
        if(busy) return;
        var d = spDone; spDone = null;
        SpShowDone(d);
    }

    // ---- 받은 것 이름 (구성품 칸 이름 · 그림 · 띠 글로)
    static string SpTileName(Transform tile, string tag)
    {
        string n = tile != null ? tile.name : "";
        var ic = tile != null ? tile.Find("ItemIcon") : null;
        string sp = ic != null && ic.GetComponent<Image>()?.sprite != null ? ic.GetComponent<Image>().sprite.name.ToLowerInvariant() : "";
        if(sp.StartsWith("ring")) return "반지 뽑기";
        if(sp.StartsWith("necklace")) return "목걸이 뽑기";
        if(sp.StartsWith("material")) return "유물 뽑기";
        if(sp.StartsWith("shield")) return "장신구 뽑기";
        if(sp.StartsWith("book")) return "고서 뽑기";
        if(n.Contains("Diamond")) return "다이아";
        if(n.Contains("AutoAttack")) return "자동 사냥";
        if(n.Contains("Stone") && !n.Contains("Gacha")) return "강화석";
        if(n.Contains("Gold")) return "골드";
        if(n.Contains("Gacha")) {
            if(!string.IsNullOrEmpty(tag)) return tag + " 뽑기권";
            if(n.Contains("Legendary")) return "레전더리 뽑기권";
            if(n.Contains("Special")) return "스페셜 뽑기권";
            if(n.Contains("Stone")) return "강화석 뽑기권";
            return "뽑기권";
        }
        return n;
    }
    static string SpAmount(string s)
    {
        s = SpClean(s).Replace("×", "").Replace("x", "").Trim();
        return string.IsNullOrEmpty(s) ? "" : "+" + s;
    }

    // 패키지 (구성품 칸들)
    SpBuyInfo SpInfoTiles(string title, string price, Transform chest)
    {
        var info = new SpBuyInfo { title = title, price = price };
        if(chest != null) foreach(Transform t in chest) {
            if(!t.gameObject.activeSelf || t.Find("Bg") == null) continue;
            var bgi = t.Find("Bg").GetComponent<Image>();
            Image icon = null;
            foreach(var im in t.GetComponentsInChildren<Image>(true)) {
                if(im.sprite == null) continue;
                string nm = im.name;
                if(nm == "ItemIcon" || nm == "Stone Image" || nm == "EquipImage" || nm.StartsWith("Icon")) { icon = im; break; }
            }
            string amt = "";
            foreach(Transform ch in t) { var tx = ch.GetComponent<TMP_Text>(); if(tx != null && ch.gameObject.activeSelf) { amt = tx.text; break; } }
            var tagT = t.Find("Image");
            string tag = tagT != null && tagT.gameObject.activeSelf ? SpClean(tagT.GetComponentInChildren<TMP_Text>(true)?.text) : "";
            Color bg = bgi != null ? bgi.color : Hex("#2c3570"); bg.a = 1f;
            info.rows.Add((icon != null ? icon.sprite : null, bg, SpTileName(t, tag), SpAmount(amt)));
        }
        return info;
    }
    // 하나짜리 (다이아 칸 · 자동 사냥 · 광고 차단 · 장비 뽑기 줄)
    static SpBuyInfo SpInfoOne(string title, string price, Sprite icon, Color bg, string name, string amount)
    {
        var info = new SpBuyInfo { title = title, price = price };
        info.rows.Add((icon, bg, name, amount));
        return info;
    }

    // ---- 판
    void SpShowDone(SpBuyInfo d)
    {
        if(modalRoot == null || d == null) return;
        if(spDoneLayer != null) Destroy(spDoneLayer.gameObject);
        MapFont();
        spDoneLayer = Stretch("ShopDone", modalRoot);
        var cv = spDoneLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f));
        spDoneLayer.gameObject.AddComponent<GraphicRaycaster>();
        Stretch("Dim", spDoneLayer).gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);   // 눌러도 안 닫혀요 ([확인]으로)
        var fit = spDoneLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", spDoneLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        GenSafe(frame.sizeDelta.y, out _, out float safeB);
        int n = Mathf.Max(1, d.rows.Count);
        float H = 164f + n * 54f;
        var holder = Rect("Sheet", frame, new Vector2(1080, H * K + safeB), Vector2.zero);
        holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0f); holder.anchoredPosition = Vector2.zero;
        var s = PxBox("Body", holder, 0f, 0f, 360f, H + safeB / K);
        var bg = Plate(s, "q_sheet", 0f, 0f, 360f, H + safeB / K, 0f); bg.raycastTarget = true;
        // 제목: 체크 + 구매 완료
        float tw = MeasureG("구매 완료", 19f), x0 = 180f - (30f + 8f + tw) / 2f;
        Plate(s, "sh_check", x0, 16f, 30f, 30f, 0f);
        var ck = PxAt("Check", s, x0 + 15f, 31f, 18f, 18f).gameObject.AddComponent<Image>();   // 글꼴에 ✓ 가 없을 수 있어서 게임 체크 그림
        ck.sprite = Skin("PictoIcon_Check_1"); ck.preserveAspect = true; ck.raycastTarget = false; if(ck.sprite == null) ck.color = Color.clear;
        PxTextG(s, "구매 완료", x0 + 38f, 31f, 19f, Color.white, 2f, TextAlignmentOptions.Left);
        string sub = d.title + (string.IsNullOrEmpty(d.price) ? "" : " · " + d.price);
        PxTextG(s, sub, 180f, 61.5f, 11.5f, Hex("#cfd8ff")).characterSpacing = Tuning.Get("shop_price_cspace", 4f) * 0.5f;
        // 받은 것 줄
        for(int k = 0; k < d.rows.Count; k++) {
            var r = d.rows[k];
            float y = 82f + k * 54f;
            Plate(s, "sh_cell", 16f, y, 328f, 46f, 4f);
            Plate(s, "sh_tile", 16f + 10f, y + 6f, 34f, 34f, 0f).color = r.bg;
            var ii = PxAt("Icon", s, 16f + 10f + 17f, y + 23f, 26f, 26f).gameObject.AddComponent<Image>();
            ii.sprite = r.icon; ii.preserveAspect = true; ii.raycastTarget = false; ii.color = r.icon != null ? SpIconColor(Color.black) : Color.clear;
            PxTextG(s, r.name, 16f + 54f, y + 23f, 13f, Color.white, 1.6f, TextAlignmentOptions.Left);
            if(!string.IsNullOrEmpty(r.amount))
                PxTextG(s, r.amount, 16f + 328f - 10f, y + 23f, 14f, Hex("#7dff9a"), 1.4f, TextAlignmentOptions.Right).characterSpacing = Tuning.Get("shop_price_cspace", 4f);
        }
        // [확인]
        float by = 82f + n * 54f + 12f;
        Plate(s, "ad_btn_gold", 80f, by, 200f, 44f, 4f);
        PxTextG(s, "확인", 180f, by + 22f, 16f, Color.white, 2f);
        MdHit(s, 80f, by, 200f, 44f, () => { if(spDoneLayer != null) { Destroy(spDoneLayer.gameObject); spDoneLayer = null; } });
        StartCoroutine(SlideIn(holder, holder.localScale.x));
    }
}
