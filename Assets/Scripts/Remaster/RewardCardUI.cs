using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 보상 카드 — 옛 파란 '보 상' 창 5곳을 광고 카드 A 의 '받았어요' 모양으로 (2026-11-29 사용자: "보상받는 창이 옛날 거야, 다른 곳도 확인해 줘"
//  → 구매 완료 B 는 상점에만, 나머지는 광고 카드 모양 (2026-11-29 사용자 결정))
//  모양 = AdCardUI.AdBuild 의 adState 3 (화면 비교함 shot_req_100): 판 adc_panel 300 × 262 (30, 259) · 제목 18 (+25.5)
//   받은 것 칸 adc_box 76 (+109, +50) 그림 50 · 배지 adc_badge 12 #3a2400 (칸 안 +52.5, +60.5) — 여러 개면 칸 60 · 사이 8 한 줄 (최대 4)
//   초록 글 13 #7dff9a '보상을 받았어요' (+149.5) · 작은 글 10.5 #9fb0d8 (+172.6) · [확인] ad_btn_gold 258 × 44 (+18, +198)
// - 원래 창은 CanvasGroup 으로 숨기고(그 안 글·그림은 읽기만), [확인] = 원래 Button_Ok (보상 처리·닫기는 원래 코드)
// - reward_card 0 이면 원래 창 그대로
public partial class RemasterUI
{
    class RcCtx
    {
        public string path, title, sub;
        public GameObject popup;
        public float nextFind;
        public RcCtx(string path, string title, string sub) { this.path = path; this.title = title; this.sub = sub; }
    }
    List<RcCtx> rcCtxs;
    RcCtx rcCur;
    RectTransform rcLayer;

    void RcInit()
    {
        rcCtxs = new List<RcCtx> {
            new RcCtx("Canvas/Tabs Above Buttons/Collection/Reward Tab", "몬스터 도감", "도감 보상이 바로 들어갔어요"),
            new RcCtx("Canvas/Tabs Above Buttons/Daily Gacha/Reward Tab", "일일 뽑기", "뽑기 보상이 바로 들어갔어요"),
            new RcCtx("Canvas/Tabs Above Buttons/Equip Tabs - Upgrade, Merge/Merge - Tab/Merge Panel/Reward Tab", "장비 합성", null),
            new RcCtx("Canvas/Tabs Above Buttons/Notification/New User Present/Reward Tab", "환영 선물", "선물이 바로 들어갔어요"),
            new RcCtx("Canvas2/Tutorial/Tutorial_02/Reward Tab", "보상", "보상이 바로 들어갔어요"),
        };
    }

    static GameObject RcFind(string path)
    {
        int i = path.IndexOf('/');
        var root = GameObject.Find(path.Substring(0, i));
        var t = root != null ? root.transform.Find(path.Substring(i + 1)) : null;
        return t != null ? t.gameObject : null;
    }

    void UpdateRewardCard()
    {
        if(Tuning.Get("reward_card", 1f) <= 0f) { if(rcLayer != null) RcClose(); return; }
        if(rcCtxs == null) RcInit();
        // 떠 있는 카드: 원래 창이 닫히면 같이 닫아요
        if(rcCur != null) {
            if(rcCur.popup == null || !rcCur.popup.activeInHierarchy) RcClose();
            return;
        }
        foreach(var c in rcCtxs) {
            if(c.popup == null) {
                if(Time.unscaledTime < c.nextFind) continue;
                c.nextFind = Time.unscaledTime + 1f;
                c.popup = RcFind(c.path);
                if(c.popup == null) continue;
            }
            if(!c.popup.activeInHierarchy) continue;
            RcOpen(c);
            break;
        }
    }

    // 원래 창 안의 받은 것: 그림(Icon · Stone Image · EquipImage · Equip Image)과 같은 칸의 수 글자
    static List<(Sprite icon, string amount)> RcItems(GameObject popup)
    {
        var list = new List<(Sprite, string)>();
        var top = popup.transform.Find("Popup02_Basic_Divided/Top");
        if(top == null) return list;
        foreach(var im in top.GetComponentsInChildren<Image>(false)) {
            string n = im.name;
            if(im.sprite == null || !(n == "Icon" || n == "Stone Image" || n == "EquipImage" || n == "Equip Image")) continue;
            string amt = "";
            foreach(Transform ch in im.transform.parent) {
                var tx = ch.GetComponent<TMP_Text>();
                if(tx != null && ch.gameObject.activeSelf && !string.IsNullOrEmpty(tx.text)) { amt = tx.text.Trim(); break; }
            }
            if(amt.StartsWith("Lv.0")) continue;   // 합성 창의 빈 칸 (Lv.0)
            // 숫자에 쉼표 (shot_req_103: '+17680개' → '+17,680개')
            amt = System.Text.RegularExpressions.Regex.Replace(amt, @"\d{4,}", m => long.TryParse(m.Value, out long v) ? v.ToString("N0") : m.Value);
            list.Add((im.sprite, amt));
            if(list.Count >= 4) break;
        }
        return list;
    }

    void RcOpen(RcCtx c)
    {
        if(modalRoot == null) return;
        rcCur = c;
        // 원래 창은 안 보이게 (닫기는 원래 버튼으로)
        var cg = c.popup.GetComponent<CanvasGroup>(); if(cg == null) cg = c.popup.AddComponent<CanvasGroup>();
        cg.alpha = 0f; cg.blocksRaycasts = false;
        MapFont();
        if(rcLayer != null) Destroy(rcLayer.gameObject);
        rcLayer = Stretch("RewardCard", modalRoot);
        var cv = rcLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f));
        rcLayer.gameObject.AddComponent<GraphicRaycaster>();
        Stretch("Dim", rcLayer).gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);   // 눌러도 안 닫혀요 ([확인]으로)
        var fit = rcLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", rcLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var s = PxBox("Card", frame, 0f, 0f, 360f, 780f);
        s.anchorMin = s.anchorMax = new Vector2(0.5f, 0.5f); s.pivot = new Vector2(0.5f, 0.5f); s.anchoredPosition = Vector2.zero;
        const float X = 33f, Y = 262f;   // 광고 카드와 같은 안쪽 왼쪽 위
        var block = PxBox("Block", s, 0, 0, 360, 780);
        block.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        Plate(s, "adc_panel", 30f, 259f, 300f, 262f, 6f);
        PxTextG(s, c.title, 180f, Y + 25.5f, 18f, Color.white, 2f);
        // 받은 것 칸
        var items = RcItems(c.popup);
        if(items.Count == 0) items.Add((null, ""));
        bool one = items.Count == 1;
        float box = one ? 76f : 60f, gap = 8f, total = items.Count * box + (items.Count - 1) * gap, x0 = 180f - total / 2f, by = Y + 50f + (one ? 0f : 8f);
        for(int k = 0; k < items.Count; k++) {
            float bx = x0 + k * (box + gap);
            Plate(s, "adc_box", bx, by, box, box, 4f);
            var im = PxAt("Icon", s, bx + box / 2f, by + box / 2f, box * 0.66f, box * 0.66f).gameObject.AddComponent<Image>();
            im.sprite = items[k].icon; im.preserveAspect = true; im.raycastTarget = false;
            if(im.sprite == null) im.color = Color.clear;
            string badge = string.IsNullOrEmpty(items[k].amount) ? "" : "+" + items[k].amount;
            if(badge.Length > 0) {
                float fs = one ? 12f : 10.5f, bw = MeasureG(badge, fs) + (one ? 18f : 12f), bh = one ? 21f : 18f;
                float bxr = one ? bx + 2.5f + 50f : Mathf.Min(bx + box - bw + 6f, bx + box * 0.4f), byb = by + box - bh + (one ? 2.5f : 6f);
                Plate(s, "adc_badge", bxr, byb, bw, bh, 0f);
                PxTextG(s, badge, bxr + bw / 2f, byb + bh / 2f, fs, Hex("#3a2400"));
            }
        }
        // 글
        string sub = c.sub;
        if(sub == null) {   // 합성: 원래 창의 안내 글 (보유 중인 장비 …)
            var t1 = c.popup.transform.Find("Popup02_Basic_Divided/Top/Text_Title_01");
            var tx = t1 != null && t1.gameObject.activeInHierarchy ? t1.GetComponent<TMP_Text>() : null;
            sub = tx != null && !string.IsNullOrEmpty(tx.text) ? tx.text.Split('\n')[0].Trim() : "합성 보상이 바로 들어갔어요";
        }
        PxTextG(s, "보상을 받았어요", 180f, Y + 149.5f, 13f, Hex("#7dff9a"), 1.4f);
        PxTextG(s, sub, 180f, Y + 172.6f, 10.5f, Hex("#9fb0d8"));
        // [확인] = 원래 확인 버튼
        float y = Y + 198f;
        Plate(s, "ad_btn_gold", X + 18f, y, 258f, 44f, 4f);
        PxTextG(s, "확인", 180f, y + 22f, 15f, Color.white, 2f);
        MdHit(s, X + 18f, y, 258f, 44f, RcOk);
        StartCoroutine(PopIn(s, 1f));
    }

    void RcOk()
    {
        var c = rcCur;
        RcClose();
        if(c == null || c.popup == null) return;
        var ok = c.popup.transform.Find("Popup02_Basic_Divided/BottomArea/Button_Ok");
        var b = ok != null ? ok.GetComponent<Button>() : null;
        if(b != null) b.onClick.Invoke(); else c.popup.SetActive(false);
    }

    void RcClose()
    {
        if(rcCur != null && rcCur.popup != null) {
            var cg = rcCur.popup.GetComponent<CanvasGroup>();
            if(cg != null) { cg.alpha = 1f; cg.blocksRaycasts = true; }   // 다음에 원래 창을 쓸 때를 위해 되돌려요 (보통은 이미 닫혀 있어요)
        }
        if(rcLayer != null) Destroy(rcLayer.gameObject);
        rcLayer = null; rcCur = null;
    }
}
