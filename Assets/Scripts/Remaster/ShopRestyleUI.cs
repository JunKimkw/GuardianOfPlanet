using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 상점 A — 지금 상점을 조금만 바꾸기 (2026-11-28 사용자 "상점은 전체 화면으로", "지금 있는 UI 에서 약간 변형", "A 좋은데 레전더리 확정 띠 위를 줄여 줘")
//  미리보기: tools/ui_preview/shop2_preview.js 의 A → previews/used/shop2_A_single.png (지금 모양 = shot_req_83)
// - 새로 그리지 않고 원래 상점(Tabs Above Buttons/Shop)의 그림 조각 색만 바꿔 입혀요 → 상품·가격·구매는 원래 그대로
//   하늘색 판(BannerFrame · CardFrame03) → 남색 판, 무늬·빛은 거의 안 보이게. 리본 제목·구성품 칸·세일 별은 그대로
//   값(Buy Button 의 Title_03/04) 뒤에 금색 버튼판, 줄 그은 원래 값(Title_01/02)은 연한 빨강
//   '레전더리 확정' 띠(BorderFrame_Oval58)는 칸 위로 덜 튀어나오게 내려요
//   위 지붕(shop_roof_bg) 남색 · 아래 탭: 고른 탭 금색 · 나머지 남색 (원래 코드가 누를 때마다 다시 칠해서 매 프레임 맞춰요)
//   글꼴 = 게임 글꼴(미원)
// - shop_restyle 0 이면 원래 색 (다시 보려면 플레이 다시 시작)
public partial class RemasterUI
{
    GameObject shPage;
    bool shDone;
    float shDiagAt;
    // [진단] 색이 안 바뀌어 보여서 (shot_req_85) — 광고 차단 카드 판 조각의 실제 색을 한 번 남겨요
    void ShDiag()
    {
        foreach(var tr in shPage.GetComponentsInChildren<Transform>(true)) {
            if(tr.name != "No Ads Package") continue;
            foreach(var img in tr.GetComponentsInChildren<Image>(true))
                Debug.Log($"[상점 진단] {img.name} 그림={(img.sprite != null ? img.sprite.name : "-")} 색={ColorUtility.ToHtmlStringRGBA(img.color)} 렌더러={ColorUtility.ToHtmlStringRGBA(img.canvasRenderer.GetColor())} 재질={(img.material != null ? img.material.name : "-")} 켜짐={img.isActiveAndEnabled}");
            break;
        }
    }
    readonly List<(Image bg, GameObject content)> shTabs = new List<(Image, GameObject)>();

    void UpdateShopRestyle()
    {
        if(Tuning.Get("shop_restyle", 1f) <= 0f || Tuning.Get("shop_sheet_a", 1f) > 0f) return;   // 새로 그린 상점(ShopSheetUI)이 켜져 있으면 색 바꾸기는 안 해요
        if(shPage == null) { shPage = GenFindPage("Shop", "Tabs Above Buttons"); if(shPage == null) return; }
        if(!shPage.activeInHierarchy) return;
        if(!shDone) { shDone = true; ShRestyle(); shDiagAt = Time.unscaledTime + 1f; }
        if(shDiagAt > 0f && Time.unscaledTime > shDiagAt) { shDiagAt = 0f; ShDiag(); }
        // 아래 탭: 보이는 내용 탭 = 금색
        foreach(var (bg, content) in shTabs) {
            if(bg == null) continue;
            Color want = content != null && content.activeSelf ? Hex("#ffc21a") : Hex("#2c3570");
            if(bg.color != want) bg.color = want;
        }
    }

    void ShRestyle()
    {
        var root = shPage.transform;
        // 그림 이름으로 찾아요. 묶음 그림이면 이름 뒤에 꼬리가 붙을 수 있어서 '포함'으로 (2026-11-28 shot_req_84: 정확히 같은 이름으로는 하나도 안 맞았어요)
        var seen = new HashSet<string>();
        int hit = 0;
        foreach(var img in root.GetComponentsInChildren<Image>(true)) {
            if(img == null) continue;
            // 무늬(Pattern) 그림(.psd)이 게임에서 안 불려 와 그림 없이 파란 사각형(#198DFF)으로 카드 전체를 덮고 있었어요 → 안 보이게
            //  (2026-11-28 [상점 진단]: Bg·InnerBg 는 남색이 들어갔는데 화면은 파랬어요 — 이 조각 때문)
            if(img.sprite == null) { if(img.name == "Pattern") { img.color = new Color(1f, 1f, 1f, 0f); hit++; } continue; }
            string n = img.sprite.name;
            seen.Add(n);
            bool banner = n.Contains("BannerFrame"), cardf = n.Contains("CardFrame03");
            if(banner || cardf) {
                if(n.Contains("InnerBg")) img.color = Hex(banner ? "#2a3368" : "#2c3570");      // 판 안 = 남색
                else if(n.Contains("InnerLine") || n.Contains("InnerLIne")) img.color = Hex("#3a4a9a", 0.7f);
                else if(n.Contains("Pattern")) img.color = new Color(1f, 1f, 1f, 0.05f);
                else if(n.Contains("Light")) img.color = new Color(1f, 1f, 1f, 0.18f);
                else if(n.Contains("_Bg")) img.color = Hex("#0b1030");                          // 판 바깥 = 남색 테두리
                else continue;
                hit++; continue;
            }
            if(n.Contains("Effect_Light01_Sky")) { img.color = new Color(1f, 1f, 1f, 0.06f); hit++; continue; }
            if(n.Contains("shop_roof")) { img.color = Hex("#3a4a9a"); hit++; continue; }             // 위 지붕
            if(n.Contains("BorderFrame_Oval58")) {   // '레전더리 확정' 띠: 칸 위로 덜 튀어나오게 (미리보기 -11 → -6 px = 15 단위 아래로)
                img.rectTransform.anchoredPosition += new Vector2(0f, -Tuning.Get("shop_legend_down", 15f));
                hit++;
            }
        }
        Debug.Log($"[상점] 색 바꾼 조각 {hit}개 · 그림 이름 예: " + string.Join(", ", System.Linq.Enumerable.Take(System.Linq.Enumerable.Where(seen, x => x.Contains("Frame") || x.Contains("roof")), 12)));
        // 값: Buy Button 의 Title_03 (보이는 값) 뒤에 금색 버튼판 · 줄 그은 값(Title_01/02) 연한 빨강
        foreach(var t in root.GetComponentsInChildren<TMP_Text>(true)) {
            if(t == null || t.transform.parent == null || t.transform.parent.name != "Buy Button") continue;
            if(t.name == "Title_01" || t.name == "Title_02") { t.color = Hex("#ff8a8a"); continue; }
            if(t.name != "Title_03") continue;
            var parent = t.transform.parent;
            if(parent.Find("PriceBtn (remaster)") != null) continue;
            // 값 줄(줄 그은 값 · 화살표 · 값)을 버튼판 여백만큼 왼쪽으로 — 원래 값이 카드 오른쪽 끝에 붙어 있어 판이 밖으로 나갔어요 (shot_req_84)
            float shift = t.fontSize * Tuning.Get("shop_price_shift", 0.8f);
            foreach(Transform ch in parent) { var crt = ch as RectTransform; if(crt != null) crt.anchoredPosition += new Vector2(-shift, 0f); }
            var trt = t.rectTransform;
            var plate = new GameObject("PriceBtn (remaster)", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            plate.SetParent(parent, false);
            plate.SetSiblingIndex(trt.GetSiblingIndex());   // 값 글씨 바로 뒤
            plate.anchorMin = trt.anchorMin; plate.anchorMax = trt.anchorMax; plate.pivot = new Vector2(0.5f, 0.5f);
            t.ForceMeshUpdate();
            float w = t.preferredWidth + t.fontSize * 1.4f, h = t.fontSize * 1.7f;
            // 글자의 가운데 = 글 칸의 가운데 + (정렬에 따른 치우침). 오른쪽 정렬이면 글은 칸 오른쪽에 붙어요
            Vector2 c = trt.anchoredPosition + new Vector2((0.5f - trt.pivot.x) * trt.rect.width, (0.5f - trt.pivot.y) * trt.rect.height);
            float slack = Mathf.Max(0f, trt.rect.width - t.preferredWidth);
            var ha = t.horizontalAlignment;
            if(ha == HorizontalAlignmentOptions.Right) c.x += slack / 2f; else if(ha == HorizontalAlignmentOptions.Left) c.x -= slack / 2f;
            plate.anchoredPosition = c;
            plate.sizeDelta = new Vector2(w, h);
            var pi = plate.GetComponent<Image>();
            pi.sprite = MapSprite("ad_btn_gold"); pi.type = Image.Type.Sliced; pi.pixelsPerUnitMultiplier = 54f / Mathf.Max(1f, h * 0.33f); pi.raycastTarget = false;   // 둥근 끝(54px) = 높이의 1/3
        }
        // 광고 차단 카드 문구 (2026-11-28 사용자: 문구를 좀 왼쪽으로) — 미리보기처럼 아이콘 바로 오른쪽에서 왼쪽 정렬, 두 줄
        //  미리보기 카드 332 × 92 (안쪽 326 × 86): 글 왼쪽 = 안쪽 90/326, 두 줄 가운데 = 안쪽 가운데보다 0.14 위, 글 12 px
        foreach(var tr in root.GetComponentsInChildren<Transform>(true)) {
            if(tr.name != "No Ads Package") continue;
            var inner = tr.Find("InnerBg") as RectTransform;
            var desc = inner != null ? inner.Find("Title_04") : null;
            var dt = desc != null ? desc.GetComponent<TMP_Text>() : null;
            if(dt == null) break;
            float W = inner.rect.width, Hh = inner.rect.height;
            var drt = dt.rectTransform;
            drt.anchorMin = drt.anchorMax = new Vector2(0f, 0.5f); drt.pivot = new Vector2(0f, 0.5f);
            drt.sizeDelta = new Vector2(W * 0.55f, Hh * 0.5f);
            drt.anchoredPosition = new Vector2(W * Tuning.Get("shop_ad_text_x", 90f / 326f), Hh * Tuning.Get("shop_ad_text_y", 0.14f));
            dt.text = "광고 시청 없이 광고 보상을\n바로 받아요";
            dt.alignment = TextAlignmentOptions.Left;
            dt.enableAutoSizing = false;
            dt.fontSize = Hh * 12f / 86f;
            dt.lineSpacing = 8f;
            break;
        }
        // 아래 탭 ↔ 내용 탭
        shTabs.Clear();
        var bottom = root.Find("Bottom"); var tabs = root.Find("Tabs");
        if(bottom != null && tabs != null) {
            (string btn, string content)[] map = { ("Package", "Packages"), ("Equips", "Equips"), ("Auto attack", "Auto Farm"), ("Diamond", "Resource") };
            foreach(var (b, c) in map) {
                var bt = bottom.Find(b); var ct = tabs.Find(c);
                var bi = bt != null ? bt.GetComponent<Image>() : null;
                if(bi != null) shTabs.Add((bi, ct != null ? ct.gameObject : null));
            }
        }
        GameFontAll(root);   // 글꼴 = 미원
    }
}
