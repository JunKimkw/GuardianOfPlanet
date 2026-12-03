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
// - 사기 전 확인 B (2026-11-29): 상품을 누르면 같은 모양 판에 '구매할까요?' · 받을 것 줄 · [취소] [값 구매] (shop_confirm_b 0 이면 바로 사기)
// - 결제 중엔 화면 전체 막기 + 끝나면 결과 알림 (IAPManager.PurchaseStarted / PurchaseEnded)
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
    RectTransform spDoneLayer, spAskLayer, spBusyLayer;

    // 상품 칸을 누를 때: 사기 전 확인 B → [구매] 를 누르면 SpBuyNow (shop_confirm_b 0 이면 확인 없이 바로)
    void SpBuy(Button b, SpBuyInfo info)
    {
        if(b == null || IAPManager.Busy) return;   // 결제 중 · 끝난 직후 잠깐은 안 받아요
        if(info == null || Tuning.Get("shop_confirm_b", 1f) <= 0f) { SpBuyNow(b, info); return; }
        SpShowConfirm(b, info);
    }
    // 구성품을 기억하고 원래 상품 버튼을 눌러요
    void SpBuyNow(Button b, SpBuyInfo info)
    {
        if(b == null) return;
        SpHook();
        if(info != null) { info.time = Time.unscaledTime; spPending = info; }
        b.onClick.Invoke();
        // 다이아 상품: 원래 버튼이 '정말 구매하시겠습니까?'(Popup_Buy)를 열어요 → 확인 창에서 이미 물었으니 바로 사요
        //  (다이아가 모자라면 원래 버튼이 '부족' 창을 열고, 그 창은 경고 알림으로 바뀌어요)
        var sm = ShopManager.Instance;
        if(sm != null && sm.BuyTab != null && sm.BuyTab.activeSelf) {
            sm.BuyTab.SetActive(false);
            sm.buyProductWithDiamond();
        }
    }
    // 결제 이벤트 구독 (원래 상점 버튼으로 사도 결제 중 막기 · 결과 알림이 되게 매 프레임 확인)
    void SpHook()
    {
        if(spHooked) return;
        spHooked = true;
        IAPManager.Granted += SpOnGranted;
        IAPManager.PurchaseStarted += SpOnPurchaseStarted;
        IAPManager.PurchaseEnded += SpOnPurchaseEnded;
        ShopManager.BoughtWithDiamond += SpOnBought;
    }
    void SpOnGranted(string id) => SpOnBought();
    void SpOnBought()
    {
        if(this == null || spPending == null || Time.unscaledTime - spPending.time > 900f) return;
        spDone = spPending; spPending = null;
        spDoneAt = Time.unscaledTime + 0.35f;   // 뽑기 화면이 먼저 뜰 틈
    }

    // ---- 결제 중: 화면 전체를 막아요 (2026-11-29 사용자: Fake Store 의 Buy 를 누르면 아래 칸까지 눌려 두 번 사졌어요)
    //  새 상점에서 사면 사기 전 확인 판이 '결제하는 중…' 으로 바뀌어 막아요 (SpConfirmBusy).
    //  아래 막은 확인 판 없이 사는 곳(원래 상점 · 행성 클리어 패키지 알림 · 광산 자동 교환)만 — 에디터 Fake Store 창(IMGUI)은 이 막 위에 그려져요
    void SpOnPurchaseStarted(string id)
    {
        if(this == null || modalRoot == null) return;
        SpCloseBusy();
        if(spAskBusy && spAskLayer != null) return;
        MapFont();
        spBusyLayer = Stretch("PurchaseBusy", modalRoot);
        var cv = spBusyLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f)) + 5;
        spBusyLayer.gameObject.AddComponent<GraphicRaycaster>();
        var img = spBusyLayer.gameObject.AddComponent<Image>(); img.color = new Color(0f, 0f, 0f, Tuning.Get("iap_busy_dim", 0.45f)); img.raycastTarget = true;
        var fit = spBusyLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", spBusyLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        PxTextG(frame, "결제하는 중…", 180f, 390f, 15f, Color.white, 1.6f);
    }
    void SpCloseBusy()
    {
        if(spBusyLayer != null) { Destroy(spBusyLayer.gameObject); spBusyLayer = null; }
    }
    void SpOnPurchaseEnded(string id, string result)
    {
        if(this == null) return;
        SpCloseBusy();
        if(spAskBusy) SpKillConfirm();   // 결제하는 중 판 → 닫고, 성공이면 구매 완료 판이 올라와요
        if(result == "ok") return;
        spPending = null;   // 안 산 상품의 '구매 완료' 창이 나중에 뜨지 않게
        // 결과 알림 (한 줄). 취소는 알림 없음
        string msg = result == "fail" ? "결제가 안 됐어요"
                   : result == "timeout" ? "결제 응답이 없어요"
                   : result == "notready" ? "상점에 연결하는 중이에요"
                   : result == "unavailable" ? "지금은 살 수 없는 상품이에요"
                   : result == "deferred" ? "결제 승인을 기다리고 있어요" : null;
        if(msg != null) Toast(msg, new Color(1f, 0.85f, 0.5f), false, result == "deferred" ? 2 : 0);
    }

    void UpdateShopDone()
    {
        SpHook();
        if(spAskSpin != null) spAskSpin.localEulerAngles = new Vector3(0f, 0f, -Time.unscaledTime * 360f);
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
        if(sp.StartsWith("shield")) return "별의 핵 뽑기";
        if(sp.StartsWith("book")) return "고서 뽑기";
        if(n.Contains("Diamond")) return "다이아";
        if(n.Contains("AutoAttack")) return "2.5배 가속";   // 2026-11-30 현금 상품 자동 사냥 → 2.5배 가속 (IAPManager)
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
            Sprite isp = t.name.Contains("AutoAttack") ? Skin("Icon_Timer") : icon != null ? icon.sprite : null;   // 가속 = 스톱워치
            info.rows.Add((isp, bg, SpTileName(t, tag), SpAmount(amt)));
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
        ck.sprite = SkinRaw("PictoIcon_Check_1"); ck.preserveAspect = true; ck.raycastTarget = false; if(ck.sprite == null) ck.color = Color.clear;   // 동그라미 위 흰 체크 그대로
        PxTextG(s, "구매 완료", x0 + 38f, 31f, 19f, Color.white, 2f, TextAlignmentOptions.Left);
        string sub = d.title + (string.IsNullOrEmpty(d.price) ? "" : " · " + d.price);
        PxTextG(s, sub, 180f, 61.5f, 11.5f, Hex("#cfd8ff")).characterSpacing = Tuning.Get("shop_price_cspace", 4f) * 0.5f;
        SpRows(s, d);   // 받은 것 줄
        // [확인]
        float by = 82f + n * 54f + 12f;
        Plate(s, "ad_btn_gold", 80f, by, 200f, 44f, 4f);
        PxTextG(s, "확인", 180f, by + 22f, 16f, Color.white, 2f);
        MdHit(s, 80f, by, 200f, 44f, () => { if(spDoneLayer != null) { Destroy(spDoneLayer.gameObject); spDoneLayer = null; } });
        StartCoroutine(SlideIn(holder, holder.localScale.x));
    }

    // 받은 것 / 받을 것 줄 (구매 완료 B · 사기 전 확인 B 같이)
    void SpRows(Transform s, SpBuyInfo d)
    {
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
    }

    // ---- 사기 전 확인 B (2026-11-29 사용자: "구매하시겠습니까에 어떤 상품 구매하는지 보여주는 창, 구매 완료랑 똑같이 B 안 밑에서 올라오는 창")
    //  미리보기: shop_done_preview.js 의 BUY → previews/used/shop_done_BUY_single.png
    //  미리보기 값 (px): 판·줄 = 구매 완료 B 와 같아요 (높이 164 + 줄 수 × 54, 줄 328 × 46 (16, +82 + k × 54))
    //   제목 '구매할까요?' 19 흰색 (+31) · 상품 이름 11.5 #cfd8ff (+61.5)
    //   [취소] 회색 120 × 44 (26, +82 + n × 54 + 12) 16 · [값 구매] 금색 180 × 44 (154) 16 — 다이아 값이면 상점 칸과 같은 파란 버튼 + 다이아 그림
    //  바깥(어두운 곳) · [취소] = 아무것도 안 해요. [구매] = SpBuyNow (원래 상품 버튼)
    //  buy · head (2026-12-04 가방 칸 늘리기): 상점 상품 말고 다른 것을 살 때 — [구매] 를 누르면 SpBuyNow 대신 buy, 제목 '구매할까요?' 대신 head
    void SpShowConfirm(Button b, SpBuyInfo d, System.Action buy = null, string head = null)
    {
        if(modalRoot == null || d == null) { if(buy != null) buy(); else SpBuyNow(b, d); return; }
        SpCloseConfirm();
        MapFont();
        spAskLayer = Stretch("ShopConfirm", modalRoot);
        var layer = spAskLayer;
        var cv = layer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f));
        layer.gameObject.AddComponent<GraphicRaycaster>();
        var dim = Stretch("Dim", layer);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(SpCloseConfirm);   // 바깥 = 취소
        var fit = layer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", layer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        GenSafe(frame.sizeDelta.y, out _, out float safeB);
        int n = Mathf.Max(1, d.rows.Count);
        float H = 164f + n * 54f;
        var holder = Rect("Sheet", frame, new Vector2(1080, H * K + safeB), Vector2.zero);
        holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0f); holder.anchoredPosition = Vector2.zero;
        var s = PxBox("Body", holder, 0f, 0f, 360f, H + safeB / K);
        Plate(s, "q_sheet", 0f, 0f, 360f, H + safeB / K, 0f).raycastTarget = true;   // 판을 눌러도 안 닫혀요
        PxTextG(s, head ?? "구매할까요?", 180f, 31f, 19f, Color.white, 2f);
        PxTextG(s, d.title, 180f, 61.5f, 11.5f, Hex("#cfd8ff"));
        SpRows(s, d);
        float by = 82f + n * 54f + 12f;
        spAskBody = s; spAskBtnY = by; spAskBusy = false; spAskSpin = null;
        var bt = spAskBtns = PxBox("Btns", s, 0f, 0f, 360f, H);   // 버튼 줄 (결제하는 중엔 이것만 바꿔요)
        // [취소]
        Plate(bt, "ad_btn_gray", 26f, by, 120f, 44f, 4f);
        PxTextG(bt, "취소", 86f, by + 22f, 16f, Color.white, 2f);
        MdHit(bt, 26f, by, 120f, 44f, SpCloseConfirm);
        // [값 구매]
        bool dia = d.price != null && d.price.StartsWith("다이아 ");
        string pr = dia ? d.price.Substring(4) : d.price;
        string label = (string.IsNullOrEmpty(pr) ? "" : pr + " ") + "구매";
        float cspace = Tuning.Get("shop_price_cspace", 4f);
        Plate(bt, dia ? "sh_btn_blue" : "ad_btn_gold", 154f, by, 180f, 44f, 4f);
        if(dia) {
            float tw = MeasureG(label, 16f), x0 = 244f - (18f + 4f + tw) / 2f;
            var gi = PxAt("Gem", bt, x0 + 9f, by + 22f, 18f, 18f).gameObject.AddComponent<Image>();
            gi.sprite = Skin("ItemIcon_Gem_Diamond_Purple"); gi.preserveAspect = true; gi.raycastTarget = false;
            PxTextG(bt, label, x0 + 22f, by + 22f, 16f, Color.white, 2f, TextAlignmentOptions.Left).characterSpacing = cspace;
        } else PxTextG(bt, label, 244f, by + 22f, 16f, Color.white, 2f).characterSpacing = cspace;
        bool go = false;
        MdHit(bt, 154f, by, 180f, 44f, () => {
            if(go || IAPManager.Busy) return;   // 두 번 눌러도 한 번만 · 다른 결제 중
            go = true;
            if(dia) { SpKillConfirm(); if(buy != null) buy(); else SpBuyNow(b, d); return; }   // 다이아는 바로 끝나요
            // 원화: 판은 그대로 두고 버튼 줄만 '결제하는 중…' (2026-11-29 사용자) → 끝나면(PurchaseEnded) 닫혀요
            SpConfirmBusy();
            SpBuyNow(b, d);
            if(spAskBusy && !IAPManager.Busy) SpKillConfirm();   // 결제가 시작되지 않았으면 (연결 전 등은 알림이 떠요)
        });
        StartCoroutine(SlideIn(holder, holder.localScale.x));
    }

    // 결제하는 중 (미리보기 BUYING → previews/used/shop_done_BUYING_single.png)
    //  버튼 줄 자리에 광고 카드 '불러오는 중' 과 같은 보라 진행 버튼 308 × 44 (26, 같은 y) · 도는 원 16 + '결제하는 중…' 16 (가운데)
    //  바깥을 눌러도 안 닫히고, 판이 화면 전체를 덮어 다른 곳이 안 눌려요 (Fake Store 의 Buy 클릭이 아래 칸까지 가던 것도 여기서 막혀요)
    RectTransform spAskBody, spAskBtns, spAskSpin;
    float spAskBtnY;
    bool spAskBusy;
    void SpConfirmBusy()
    {
        if(spAskBody == null) return;
        spAskBusy = true;
        if(spAskBtns != null) Destroy(spAskBtns.gameObject);
        var bt = spAskBtns = PxBox("Busy", spAskBody, 0f, 0f, 360f, spAskBtnY + 60f);
        float by = spAskBtnY;
        Plate(bt, "ad_btn_loading", 26f, by, 308f, 44f, 4f);
        float tw = MeasureG("결제하는 중…", 16f), x0 = 180f - (16f + 8f + tw) / 2f;
        spAskSpin = PxAt("Spin", bt, x0 + 8f, by + 22f, 16f, 16f);
        var si = spAskSpin.gameObject.AddComponent<Image>(); si.sprite = MapSprite("adc_spin"); si.raycastTarget = false;
        PxTextG(bt, "결제하는 중…", x0 + 24f, by + 22f, 16f, Color.white, 2f, TextAlignmentOptions.Left);
    }
    // 바깥 · [취소]: 결제하는 중엔 안 닫혀요
    void SpCloseConfirm()
    {
        if(spAskBusy) return;
        SpKillConfirm();
    }
    // 결제가 끝나면 (PurchaseEnded) 이걸로 닫아요
    void SpKillConfirm()
    {
        if(spAskLayer != null) { Destroy(spAskLayer.gameObject); spAskLayer = null; }
        spAskBody = spAskBtns = spAskSpin = null; spAskBusy = false;
    }
}
