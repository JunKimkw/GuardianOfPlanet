using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 광고 카드 A — 게임 안 모든 광고 보기를 한 모양으로 (2026-11-28 사용자 "게임 안에 있는 모든 광고 보기에 통일한 광고 UI" → "A", 불러오는 중·실패도 A)
//  미리보기: tools/ui_preview/ad_ui_preview.js → previews/used/ad_ui_A_single.png · ad_ui_A_load_single.png · ad_ui_A_fail_single.png
//  그림: render_sprites.js 의 adc_* · ad_btn_* · ex_close
// - 원래 광고 확인 창(일일 뽑기 Ads Tab · 출석 2배 · 던전 입장권 · 행성 승리 2배 · 업적 · 타워 2개)이 켜지면 숨기고 이 카드를 띄워요.
// - 고르기 창(던전 입장권 추가 = 광고/다이아 · 출석 보상 받기 = 받기/광고 2배)도 같은 카드: 왼쪽 금색 = 다른 방법, 광고는 확인 창 없이 바로 불러오는 중
//   [광고 보고 ~] = 원래 확인 버튼 그대로 (보상 처리는 원래 코드) · [다음에] · ✕ = 원래 닫기 버튼
// - 누른 뒤엔 같은 카드가 '불러오는 중…' (✕·[다음에] 없음, 화면 전체를 덮어 다른 창으로 못 가요 — 2026-11-28 사용자)
//   → 광고가 끝나면 닫혀요 · 실패(또는 광고가 안 뜬 채 15초)면 빨간 한 줄 + [다음에] [다시 해 보기]
// - 카드 없이 바로 나오는 광고(증강 다시 뽑기): 불러오는 동안 화면을 덮고 작은 알림, 실패면 경고 알림
// - 광고 제거 구매자: 원래 안내 창 대신 '광고 제거 · 바로 받았어요' 알림
// - ad_card_a 0 이면 원래 창들 그대로
//
// 미리보기 값 (px, 360 × 780): 카드 300 × 262 (왼 30, 위 259, 테두리 3 → 안쪽 33, 262)
//  제목 18 (가운데, +14) · ✕ 30 (287, 272) · 받을 것 칸 76 (142, 312) 아이콘 50 · 배지 12 금색 (칸 안 +50, +58)
//  설명 12 (+140) · 남은 횟수 칩 10.5 (+164, 높이 17) · 버튼 44 (+198): [다음에] 92 (51) [▶ 광고 보고 ~] 168 (153) · 불러오는 중 258 (51)
public partial class RemasterUI
{
    class AdCtx
    {
        public string path, title, icon, badge, desc, btn;
        public System.Func<string> count;
        public GameObject popup;
        public Button confirm, close, alt;
        public float nextFind;
        // 고르기 창 (던전 입장권 추가 · 출석 보상 받기): 왼쪽 금색 버튼 = 다른 방법(다이아 · 그냥 받기), 광고는 확인 창 없이 바로
        public string confirmPath, closePath, altPath, altText, altIcon;
        public System.Func<Sprite> iconFunc;
        public System.Func<string> badgeFunc;
        // 광고를 끝까지 보면 카드 안에서 '○○을 받았어요' + [확인] (2026-11-29 사용자: 보상을 뭐 얻었는지 안 떠요 — 상점만 B 창, 광고는 이 카드에서)
        public System.Func<string> doneText;
        public bool doubleOnDone;   // 받은 뒤 배지 숫자를 2배로 (출석 2배)
        public AdCtx Done(System.Func<string> f, bool dbl = false) { doneText = f; doubleOnDone = dbl; return this; }
        public AdCtx Choice(string confirmPath, string closePath, string altPath, string altText, string altIcon)
        { this.confirmPath = confirmPath; this.closePath = closePath; this.altPath = altPath; this.altText = altText; this.altIcon = altIcon; return this; }
        public AdCtx(string path, string title, string icon, string badge, string desc, string btn, System.Func<string> count)
        { this.path = path; this.title = title; this.icon = icon; this.badge = badge; this.desc = desc; this.btn = btn; this.count = count; }
    }
    List<AdCtx> adCtxs;
    AdCtx adCur;
    int adState;            // 0 확인 · 1 불러오는 중 · 2 실패 · 3 받았어요
    bool adRewarded, adHooked;
    int adPressFrame;
    float adLoadStart;
    RectTransform adLayer, adCard, adSpin, adBlock;
    bool adToastLoading;
    bool adFake;   // [개발] N 키로 화면만 바꿔 보는 중
    const float AdX = 33f, AdY = 262f;   // 카드 안쪽 왼쪽 위 (테두리 3 안)

    void AdInit()
    {
        adCtxs = new List<AdCtx> {
            // 고르기 창 2개 (2026-11-28 사용자: "이런 창들도 다 광고 카드 A 모양으로") — 미리보기 ad_ui_A_dungeon_single.png · ad_ui_A_attend_single.png
            new AdCtx("Canvas2/Dungeon/DungeonTab/AddDungeonTicket", "던전 입장권", "ItemIcon_Ticket_Gold", "+1", "광고를 보거나 다이아로 입장권 1장을 받아요", "광고 보고 받기",
                () => { var d = DungeonManager.instance; return d != null ? $"오늘 {Mathf.Max(0, 3 - d.ExtraTicketsToday)} / 3" : null; })
                .Choice("Popup04_TopBar/Popup_Ads/Popup04_TopBar/Button_Confirm", "Popup04_TopBar/Button_Close", "Popup04_TopBar/Popup_Diamond/Popup04_TopBar/Button_Confirm", "100", "ItemIcon_Gem_Diamond_Purple")
                .Done(() => "던전 입장권 1장을 받았어요"),
            new AdCtx("Canvas/Tabs Above Buttons/Attendance Tab/Reward Tab", "오늘 출석 보상", null, null, "광고를 보면 2배로 받아요", "광고 보고 2배", () => "오늘 1 / 1")   // 출석 2배 광고는 하루 한 번 (2026-11-29 사용자: 다른 광고처럼 1/1 넣어 줘)
                .Choice("Popup02_Basic_Divided/Popup_Ads/Popup04_TopBar/Button_Confirm", null, "Popup02_Basic_Divided/BottomArea/Button_Ok", "받기", null)
                .Done(() => "오늘 출석 보상을 2배로 받았어요", true),
            new AdCtx("Canvas/Tabs Above Buttons/Daily Gacha/Ads Tab", "한 번 더 돌리기", "ItemIcon_Ticket_Gold", "+1", "광고를 보면 일일 뽑기를 한 번 더 돌려요", "광고 보고 돌리기",
                () => { var d = DailyRewardManager.instance; return d != null ? $"오늘 {Mathf.Max(0, 1 - d.AdsUsedToday)} / 1" : null; }),
            new AdCtx("Canvas/Tabs Above Buttons/Attendance Tab/Reward Tab/Popup02_Basic_Divided/Popup_Ads", "출석 보상 2배", "ItemIcon_Calendar_Check", "×2", "광고를 보면 오늘 출석 보상을 2배로 받아요", "광고 보고 2배", () => "오늘 1 / 1").Done(() => "오늘 출석 보상을 2배로 받았어요"),
            new AdCtx("Canvas2/Dungeon/DungeonTab/AddDungeonTicket/Popup04_TopBar/Popup_Ads", "던전 입장권", "ItemIcon_Dungeon", "+1", "광고를 보면 던전 입장권을 1장 받아요", "광고 보고 받기",
                () => { var d = DungeonManager.instance; return d != null ? $"오늘 {Mathf.Max(0, 3 - d.ExtraTicketsToday)} / 3" : null; }),
            new AdCtx("Canvas2/Adventure/PopupDim_Play_Result_Victory/Popup_Ads", "승리 보상 2배", "ItemIcon_Chest_Gold", "×2", "광고를 보면 이번 승리 보상을 2배로 받아요", "광고 보고 2배", null),
            new AdCtx("Canvas/Tabs Above Buttons/Achievement/Reward Tab/Popup02_Basic_Divided/Popup_Ads", "업적 보상 2배", "ItemIcon_Chest_Gold", "×2", "광고를 보면 이 업적 보상을 2배로 받아요", "광고 보고 2배", null).Done(() => "업적 보상을 2배로 받았어요"),
            new AdCtx("Canvas/Tabs Above Buttons/Tower/Tower/Reward/Frame/Popup_Ads", "탐험 보상 2배", "ItemIcon_Chest_Gold", "×2", "광고를 보면 탐험 보상을 2배로 받아요", "광고 보고 2배", null),
            new AdCtx("Canvas/Tabs Above Buttons/Tower/Tower/Adventuring/DiamondTab/AddDungeonTicket/Popup_Ads", "탐험 시간 줄이기", "ItemIcon_Video", "", "광고를 보면 탐험 시간이 줄어요", "광고 보고 줄이기", null),
        };
        adCtxs[1].iconFunc = () => { var a = AttendanceCheck.Instance; return a != null && a.RewardTab_Image != null ? a.RewardTab_Image.sprite : null; };
        adCtxs[1].badgeFunc = () => { var a = AttendanceCheck.Instance; return a != null && a.RewardTab_Text != null ? a.RewardTab_Text.text : null; };
    }

    static Transform AdDeep(Transform t, string name)
    {
        if(t == null) return null;
        foreach(Transform c in t) { if(c.name == name) return c; var r = AdDeep(c, name); if(r != null) return r; }
        return null;
    }

    bool AdResolve(AdCtx c)
    {
        if(c.popup != null) return true;
        if(Time.unscaledTime < c.nextFind) return false;
        c.nextFind = Time.unscaledTime + 1f;
        int s = c.path.IndexOf('/');
        var root = GameObject.Find("/" + c.path.Substring(0, s));
        var t = root != null ? root.transform.Find(c.path.Substring(s + 1)) : null;
        if(t == null) return false;
        c.popup = t.gameObject;
        var cf = c.confirmPath != null ? t.Find(c.confirmPath) : AdDeep(t, "Button_Confirm") ?? AdDeep(t, "Button_ADFree");
        var cl = c.confirmPath != null ? (c.closePath != null ? t.Find(c.closePath) : null) : AdDeep(t, "Button_Close");
        var al = c.altPath != null ? t.Find(c.altPath) : null;
        c.alt = al != null ? al.GetComponent<Button>() : null;
        c.confirm = cf != null ? cf.GetComponent<Button>() : null;
        c.close = cl != null ? cl.GetComponent<Button>() : null;
        return true;
    }

    static void AdHideGo(GameObject go)
    {
        if(go == null) return;
        var cg = go.GetComponent<CanvasGroup>(); if(cg == null) cg = go.AddComponent<CanvasGroup>();
        if(cg.alpha != 0f) { cg.alpha = 0f; cg.blocksRaycasts = false; }
    }

    void UpdateAdCard()
    {
        if(Tuning.Get("ad_card_a", 1f) <= 0f || modalRoot == null) return;   // UI 가 만들어지기 전엔 기다려요
        var am = AdmobManager.Instance;
        if(adCtxs == null) AdInit();
        // 원래 '불러오는 중' 창은 안 보이게 (이 카드·알림이 대신)
        if(am != null && am.LoadingAdsScreen != null) AdHideGo(am.LoadingAdsScreen);
        // 광고 제거 구매자: 원래 안내 창 대신 알림
        if(am != null && am.NoAdsTab != null && am.NoAdsTab.activeSelf) {
            am.NoAdsTab.SetActive(false);
            Toast("광고 제거 · 바로 받았어요", Color.white, false, 2);
        }
        bool loading = am != null && am.LoadingAdsScreen != null && am.LoadingAdsScreen.activeSelf;
        bool error = am != null && am.LoadingAdsError != null && am.LoadingAdsError.activeSelf;

        if(adCur == null) {
            // 원래 광고 확인 창이 켜졌나
            foreach(var c in adCtxs) {
                if(!AdResolve(c) || !c.popup.activeInHierarchy) continue;
                AdHideGo(c.popup);
                adCur = c; adState = 0;
                AdOpen();
                break;
            }
        }
        if(adCur == null) {
            // 카드 없이 바로 나오는 광고 (증강 다시 뽑기 등)
            AdBlock(loading);
            if(loading && !adToastLoading) { adToastLoading = true; Toast("광고를 불러오는 중이에요", Color.white, false, 2); }
            if(!loading) adToastLoading = false;
            if(error) { am.LoadingAdsError.SetActive(false); Toast("광고를 불러오지 못했어요", Color.white, false, 0); }
            return;
        }
        AdBlock(false);
        if(adCur.popup != null && adCur.popup.activeInHierarchy) AdHideGo(adCur.popup);
        if(adSpin != null) adSpin.localEulerAngles = new Vector3(0f, 0f, -Time.unscaledTime * 360f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // [개발] 카드가 떠 있을 때 N = 확인 → 불러오는 중 → 실패 → 확인 (화면만, 광고는 안 불러요. 에디터는 테스트 광고가 바로 떠서 못 봐요 — 2026-11-28 사용자)
        if(Input.GetKeyDown(KeyCode.N)) { adFake = true; adState = (adState + 1) % (adCur != null && adCur.doneText != null ? 4 : 3); AdBuild(); return; }
        if(adFake) return;
#endif
        switch(adState) {
            case 0:
                // 원래 창이 다른 길로 닫혔으면 카드도 닫아요
                if(adCur.popup == null || !adCur.popup.activeInHierarchy) AdClose();
                break;
            case 1:
                if(error) { am.LoadingAdsError.SetActive(false); AdFail(); break; }
                if(Time.frameCount <= adPressFrame + 1) break;
                if(!loading) { AdDone(); break; }
                if(am != null && !am.AdShowing && Time.unscaledTime - adLoadStart > Tuning.Get("ad_load_timeout", 15f)) { am.CancelPendingShow(); AdFail(); }
                break;
        }
    }

    // 카드 없는 광고를 불러오는 동안 화면 전체를 덮어요 (다른 창으로 못 가게)
    void AdBlock(bool on)
    {
        if(on && adBlock == null) {
            adBlock = Stretch("AdBlock", modalRoot);
            var cv = adBlock.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f));
            adBlock.gameObject.AddComponent<GraphicRaycaster>();
            adBlock.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);   // 안 보이게 막기만 (알림 캔버스가 이보다 아래라 어둡게 하면 알림도 어두워져요)
        } else if(!on && adBlock != null) { Destroy(adBlock.gameObject); adBlock = null; }
    }

    void AdOpen()
    {
        MapFont();
        if(adLayer == null) {
            adLayer = Stretch("AdCard", modalRoot);
            var cv = adLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f));
            adLayer.gameObject.AddComponent<GraphicRaycaster>();
            // 화면 전체 어둡게 (아래 메뉴까지) — 눌러도 아무 일 없어요
            Stretch("Dim", adLayer).gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            var fit = adLayer.gameObject.AddComponent<RemasterWidthFit>();
            var frame = Rect("Frame", adLayer, new Vector2(1080, 2340), Vector2.zero);
            fit.target = frame; fit.Apply();
            adCard = PxBox("Card", frame, 0f, 0f, 360f, 780f);
            // 가운데에 오게: 판 높이가 2340 보다 길거나 짧아도 카드가 화면 가운데
            adCard.anchorMin = adCard.anchorMax = new Vector2(0.5f, 0.5f); adCard.pivot = new Vector2(0.5f, 0.5f); adCard.anchoredPosition = Vector2.zero;
        }
        AdBuild();
    }

    void AdClose()
    {
        if(adLayer != null) Destroy(adLayer.gameObject);
        adLayer = null; adCard = null; adSpin = null; adCur = null; adState = 0; adFake = false;
    }

    // 원래 닫기 버튼 (원래 창도 닫혀요)
    void AdCancel()
    {
        var c = adCur;
        AdClose();
        if(c != null && c.popup != null && c.popup.activeInHierarchy) {
            if(c.close != null) c.close.onClick.Invoke(); else c.popup.SetActive(false);
        }
    }

    void AdPress()
    {
        if(adCur == null || adCur.confirm == null) { AdCancel(); return; }
        adState = 1; adPressFrame = Time.frameCount; adLoadStart = Time.unscaledTime; adFake = false;
        adRewarded = false;
        if(!adHooked) { adHooked = true; AdmobManager.Rewarded += () => adRewarded = true; }
        AdBuild();
        adCur.confirm.onClick.Invoke();   // 원래 확인 버튼 (원래 창을 닫고 광고를 불러와요)
    }

    void AdDone()
    {
        var c = adCur;
        if(adRewarded && c != null && c.doneText != null) {
            if(c.popup != null && c.popup.activeInHierarchy) c.popup.SetActive(false);
            adState = 3; AdBuild();   // '○○을 받았어요' + [확인]
            return;
        }
        AdClose();
        // 일일 뽑기처럼 원래 창이 스스로 안 닫히는 곳
        if(c != null && c.popup != null && c.popup.activeInHierarchy) c.popup.SetActive(false);
    }

    void AdFail() { adState = 2; AdBuild(); }

    // 고르기 창의 왼쪽 버튼 = 원래 버튼 그대로 (다이아 확인 창의 확인 · 출석 '받기')
    void AdAlt()
    {
        var a = adCur != null ? adCur.alt : null;
        AdClose();
        if(a != null) a.onClick.Invoke();
    }

    void AdBuild()
    {
        if(adCard == null || adCur == null) return;
        foreach(Transform ch in adCard) Destroy(ch.gameObject);
        adSpin = null;
        var s = adCard;
        var c = adCur;
        var hit = PxBox("Block", s, 0, 0, 360, 780);   // 카드 밖을 눌러도 닫히지 않아요
        hit.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        Plate(s, "adc_panel", 30f, 259f, 300f, 262f, 6f);
        PxTextG(s, c.title, 180f, AdY + 25.5f, 18f, Color.white, 2f);
        if(adState == 0 || adState == 2) {   // 불러오는 중 · 받았어요 엔 ✕ 없음
            Plate(s, "ex_close", AdX + 254f, AdY + 10f, 30f, 30f, 4f);
            MdHit(s, AdX + 250f, AdY + 6f, 38f, 38f, AdCancel);
        }
        // 받을 것 칸 + 배지
        float bx = AdX + 109f, by = AdY + 50f;
        Plate(s, "adc_box", bx, by, 76f, 76f, 4f);
        var im = PxAt("Icon", s, bx + 38f, by + 38f, 50f, 50f).gameObject.AddComponent<Image>();
        im.sprite = c.iconFunc != null ? c.iconFunc() : Skin(c.icon); im.preserveAspect = true; im.raycastTarget = false;
        if(im.sprite == null) im.color = Color.clear;
        string badge = c.badgeFunc != null ? c.badgeFunc() : c.badge;
        if(adState == 3 && c.doubleOnDone && !string.IsNullOrEmpty(badge)) {
            var m = System.Text.RegularExpressions.Regex.Match(badge, @"^(\D*)([\d,]+)(\D*)$");
            if(m.Success && long.TryParse(m.Groups[2].Value.Replace(",", ""), out long bn)) badge = m.Groups[1].Value + (bn * 2).ToString("N0") + m.Groups[3].Value;
        }
        if(!string.IsNullOrEmpty(badge)) {
            float bw = MeasureG(badge, 12f) + 18f;
            Plate(s, "adc_badge", bx + 2.5f + 50f, by + 2.5f + 58f, bw, 21f, 0f);
            PxTextG(s, badge, bx + 2.5f + 50f + bw / 2f, by + 2.5f + 58f + 10.5f, 12f, Hex("#3a2400"));
        }
        // 설명 · 남은 횟수
        if(adState == 3) {
            PxTextG(s, c.doneText(), 180f, AdY + 149.5f, 13f, Hex("#7dff9a"), 1.4f);
            PxTextG(s, "광고 보상이 바로 들어갔어요", 180f, AdY + 172.6f, 10.5f, Hex("#9fb0d8"));
        } else if(adState == 2) {
            PxTextG(s, "광고를 불러오지 못했어요", 180f, AdY + 149.8f, 12.5f, Hex("#ff8a8a"), 1.2f);
            PxTextG(s, "인터넷을 확인하고 다시 해 주세요", 180f, AdY + 172.6f, 10.5f, Hex("#9fb0d8"));
        } else {
            PxTextG(s, c.desc, 180f, AdY + 149.5f, 12f, Color.white, 1.2f);   // +2: 화면 비교(shot_req_68·75·77)에서 미리보기보다 2px 위였어요 (칩이 없을 때 가운데로 내렸다가 사용자 "이전이 나은 것 같다"로 되돌림, 2026-11-29)
            string n = c.count != null ? c.count() : null;
            if(!string.IsNullOrEmpty(n)) {
                float tw = MeasureG(n, 10.5f), cw = 9f + 13f + 4f + tw + 9f, cx0 = 180f - cw / 2f, cy = AdY + 164f + 8.5f;
                Plate(s, "adc_chip", cx0, AdY + 164f, cw, 17f, 0f);
                var vi = PxAt("Video", s, cx0 + 9f + 6.5f, cy, 13f, 13f).gameObject.AddComponent<Image>();
                vi.sprite = Skin("ItemIcon_Video"); vi.preserveAspect = true; vi.raycastTarget = false;
                PxTextG(s, n, cx0 + 9f + 13f + 4f, cy, 10.5f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
            }
        }
        // 버튼
        float y = AdY + 198f;
        if(adState == 3) {
            Plate(s, "ad_btn_gold", AdX + 18f, y, 258f, 44f, 4f);
            PxTextG(s, "확인", 180f, y + 22f, 15f, Color.white, 2f);
            MdHit(s, AdX + 18f, y, 258f, 44f, AdClose);
        } else if(adState == 1) {
            Plate(s, "ad_btn_loading", AdX + 18f, y, 258f, 44f, 4f);
            float tw = MeasureG("불러오는 중…", 13.5f), x0 = 180f - (16f + 8f + tw) / 2f;
            adSpin = PxAt("Spin", s, x0 + 8f, y + 22f, 16f, 16f);
            var si = adSpin.gameObject.AddComponent<Image>(); si.sprite = MapSprite("adc_spin"); si.raycastTarget = false;
            PxTextG(s, "불러오는 중…", x0 + 24f, y + 22f, 13.5f, Color.white, 2f, TextAlignmentOptions.Left);
        } else {
            if(c.alt != null) {
                // 고르기 창: 왼쪽 = 다른 방법 (다이아 100 · 그냥 받기), 금색
                Plate(s, "ad_btn_gold", AdX + 18f, y, 92f, 44f, 4f);
                Sprite ai = c.altIcon != null ? Skin(c.altIcon) : null;
                float aw = MeasureG(c.altText, 14f), ax0 = AdX + 18f + 46f - ((ai != null ? 18f + 4f : 0f) + aw) / 2f;
                if(ai != null) {
                    var aim = PxAt("AltIcon", s, ax0 + 9f, y + 22f, 18f, 18f).gameObject.AddComponent<Image>();
                    aim.sprite = ai; aim.preserveAspect = true; aim.raycastTarget = false;
                }
                PxTextG(s, c.altText, ax0 + (ai != null ? 22f : 0f), y + 22f, 14f, Color.white, 2f, TextAlignmentOptions.Left);
                MdHit(s, AdX + 18f, y, 92f, 44f, AdAlt);
            } else {
                Plate(s, "ad_btn_gray", AdX + 18f, y, 92f, 44f, 4f);
                PxTextG(s, "다음에", AdX + 18f + 46f, y + 22f, 14f, Color.white, 2f);
                MdHit(s, AdX + 18f, y, 92f, 44f, AdCancel);
            }
            float px = AdX + 18f + 92f + 10f;
            Plate(s, "ad_btn_purple", px, y, 168f, 44f, 4f);
            string bt = adState == 2 ? "다시 해 보기" : c.btn;
            float tw = MeasureG(bt, 13.5f), x0 = px + 84f - (18f + 4f + tw) / 2f;
            var bi = PxAt("Video", s, x0 + 9f, y + 22f, 18f, 18f).gameObject.AddComponent<Image>();
            bi.sprite = Skin("ItemIcon_Video"); bi.preserveAspect = true; bi.raycastTarget = false;
            PxTextG(s, bt, x0 + 22f, y + 22f, 13.5f, Color.white, 2f, TextAlignmentOptions.Left);
            MdHit(s, px, y, 168f, 44f, AdPress);
        }
    }

    // ---- 재료가 모자랄 때 카드 (2026-12-01 사용자 "광고 같은 데서 재료 부족하면 쓰는 UI 그거 써 줘") — 광고 카드 A 와 같은 판 · 칸 · 배지 · 칩 · 버튼 자리
    //  제목 18 · ✕ · 가운데 칸 76 (그림 50) + 금색 배지 (가진 / 필요) · 설명 12 · 칩 (작은 그림 13 + 얻는 곳 10.5) · [확인] 금색 258
    RectTransform lackLayer;
    public void ShowLackCard(string title, Sprite icon, string badge, string desc, Sprite chipIcon, string chip)
    {
        MapFont();
        if(lackLayer != null) Destroy(lackLayer.gameObject);
        lackLayer = Stretch("LackCard", modalRoot);
        var cv = lackLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f));
        lackLayer.gameObject.AddComponent<GraphicRaycaster>();
        Stretch("Dim", lackLayer).gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var fit = lackLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", lackLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var s = PxBox("Card", frame, 0f, 0f, 360f, 780f);
        s.anchorMin = s.anchorMax = new Vector2(0.5f, 0.5f); s.pivot = new Vector2(0.5f, 0.5f); s.anchoredPosition = Vector2.zero;
        System.Action close = () => { if(lackLayer != null) Destroy(lackLayer.gameObject); lackLayer = null; };
        var hit = PxBox("Block", s, 0, 0, 360, 780);
        hit.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        MdHit(s, 0f, 0f, 360f, 780f, () => close());   // 바깥을 눌러도 닫혀요 (알림 창이라)
        Plate(s, "adc_panel", 30f, 259f, 300f, 262f, 6f);
        MdHit(s, 30f, 259f, 300f, 262f, () => { });     // 카드 안은 막기만
        PxTextG(s, title, 180f, AdY + 25.5f, 18f, Color.white, 2f);
        Plate(s, "ex_close", AdX + 254f, AdY + 10f, 30f, 30f, 4f);
        MdHit(s, AdX + 250f, AdY + 6f, 38f, 38f, () => close());
        float bx = AdX + 109f, by = AdY + 50f;
        Plate(s, "adc_box", bx, by, 76f, 76f, 4f);
        var im = PxAt("Icon", s, bx + 38f, by + 38f, 50f, 50f).gameObject.AddComponent<Image>();
        im.sprite = icon; im.preserveAspect = true; im.raycastTarget = false; if(icon == null) im.color = Color.clear;
        if(!string.IsNullOrEmpty(badge)) {
            float bw = MeasureN(badge, 12f) + 18f;
            Plate(s, "adc_badge", bx + 2.5f + 50f, by + 2.5f + 58f, bw, 21f, 0f);
            PxTextG(s, badge, bx + 2.5f + 50f + bw / 2f, by + 2.5f + 58f + 10.5f, 12f, Hex("#3a2400"));
        }
        PxTextG(s, desc, 180f, AdY + 149.5f, 12f, Color.white, 1.2f);
        if(!string.IsNullOrEmpty(chip)) {
            float tw = MeasureN(chip, 10.5f), cw = 9f + (chipIcon != null ? 13f + 4f : 0f) + tw + 9f, cx0 = 180f - cw / 2f, cy = AdY + 164f + 8.5f;
            Plate(s, "adc_chip", cx0, AdY + 164f, cw, 17f, 0f);
            if(chipIcon != null) { var ci = PxAt("ChipIcon", s, cx0 + 9f + 6.5f, cy, 13f, 13f).gameObject.AddComponent<Image>(); ci.sprite = chipIcon; ci.preserveAspect = true; ci.raycastTarget = false; }
            PxTextG(s, chip, cx0 + 9f + (chipIcon != null ? 17f : 0f), cy, 10.5f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        }
        float y = AdY + 198f;
        Plate(s, "ad_btn_gold", AdX + 18f, y, 258f, 44f, 4f);
        PxTextG(s, "확인", 180f, y + 22f, 15f, Color.white, 2f);
        MdHit(s, AdX + 18f, y, 258f, 44f, () => close());
        NumLetterSpace(lackLayer);   // 숫자 글자 사이 (배지 "0 / 1")
    }

    // ---- 광고 · 다이아를 쓰기 전 확인 (2026-12-02 사용자 "확인 버튼도 만들어 줘야지" — 증강 리롤 무료를 다 쓰면 ↻ 누르자마자 광고가 나왔어요)
    //  광고 카드 A 와 같은 판 · 칸 · 칩 · 버튼 자리 (ShowLackCard 와 같은 px): 제목 18 · ✕ · 가운데 칸 76 (그림 50) · 설명 12 · 칩 (남은 횟수 · 가진 다이아) 10.5
    //  버튼 (+198): [다음에] 회색 92 · 오른쪽 168 = 광고면 보라 ad_btn_purple + ▶(ItemIcon_Video), 다이아면 금색 ad_btn_gold + 다이아 그림
    RectTransform costLayer;
    public bool CostConfirmOpen => costLayer != null;
    //  altText 가 있으면 왼쪽 [다음에] 자리 = 금색 '다른 방법' 버튼 92 (그림 18 + 글 14) — 광고 카드 A 의 고르기 창과 같은 자리 (닫기는 ✕ · 바깥)
    //   (2026-12-02 사용자 "둘 중 하나 고르는 걸로 하자, 두 번째는": 증강 두 번째 리롤 = [💎 30] 또는 [▶ 광고])
    public void ShowCostConfirm(string title, Sprite icon, string desc, string chip, bool ad, string okText, System.Action onOk, string altText = null, string altIcon = null, System.Action onAlt = null)
    {
        MapFont();
        if(costLayer != null) Destroy(costLayer.gameObject);
        costLayer = Stretch("CostConfirm", modalRoot);
        var cv = costLayer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("ad_card_sort", 600f));
        costLayer.gameObject.AddComponent<GraphicRaycaster>();
        Stretch("Dim", costLayer).gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var fit = costLayer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", costLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        var s = PxBox("Card", frame, 0f, 0f, 360f, 780f);
        s.anchorMin = s.anchorMax = new Vector2(0.5f, 0.5f); s.pivot = new Vector2(0.5f, 0.5f); s.anchoredPosition = Vector2.zero;
        System.Action close = () => { if(costLayer != null) Destroy(costLayer.gameObject); costLayer = null; };
        var hit = PxBox("Block", s, 0, 0, 360, 780);
        hit.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        MdHit(s, 0f, 0f, 360f, 780f, () => close());   // 바깥을 누르면 닫혀요 (= 다음에)
        Plate(s, "adc_panel", 30f, 259f, 300f, 262f, 6f);
        MdHit(s, 30f, 259f, 300f, 262f, () => { });     // 카드 안은 막기만
        PxTextG(s, title, 180f, AdY + 25.5f, 18f, Color.white, 2f);
        Plate(s, "ex_close", AdX + 254f, AdY + 10f, 30f, 30f, 4f);
        MdHit(s, AdX + 250f, AdY + 6f, 38f, 38f, () => close());
        float bx = AdX + 109f, by = AdY + 50f;
        Plate(s, "adc_box", bx, by, 76f, 76f, 4f);
        var im = PxAt("Icon", s, bx + 38f, by + 38f, 50f, 50f).gameObject.AddComponent<Image>();
        im.sprite = icon != null ? icon : MapSprite("ap2_reroll32_on"); im.preserveAspect = true; im.raycastTarget = false;
        PxTextG(s, desc, 180f, AdY + 149.5f, 12f, Color.white, 1.2f);
        if(!string.IsNullOrEmpty(chip)) {
            float tw = MeasureN(chip, 10.5f), cw = 9f + tw + 9f, cx0 = 180f - cw / 2f;
            Plate(s, "adc_chip", cx0, AdY + 164f, cw, 17f, 0f);
            PxTextG(s, chip, cx0 + 9f, AdY + 164f + 8.5f, 10.5f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        }
        float y = AdY + 198f;
        if(!string.IsNullOrEmpty(altText)) {
            Plate(s, "ad_btn_gold", AdX + 18f, y, 92f, 44f, 4f);
            Sprite ai = !string.IsNullOrEmpty(altIcon) ? Skin(altIcon) : null;
            float aw = MeasureG(altText, 14f), ax0 = AdX + 18f + 46f - ((ai != null ? 18f + 4f : 0f) + aw) / 2f;
            if(ai != null) { var aim = PxAt("AltIcon", s, ax0 + 9f, y + 22f, 18f, 18f).gameObject.AddComponent<Image>(); aim.sprite = ai; aim.preserveAspect = true; aim.raycastTarget = false; }
            RlBold(PxTextG(s, altText, ax0 + (ai != null ? 22f : 0f), y + 22f, 14f, Color.white, 2f, TextAlignmentOptions.Left), AugBtnOl);   // 버튼 글 = 남색 외곽선 ([받기]와 같게)
            MdHit(s, AdX + 18f, y, 92f, 44f, () => { close(); onAlt?.Invoke(); });
        } else {
            Plate(s, "ad_btn_gray", AdX + 18f, y, 92f, 44f, 4f);
            RlBold(PxTextG(s, "다음에", AdX + 18f + 46f, y + 22f, 14f, Color.white, 2f), AugBtnOl);
            MdHit(s, AdX + 18f, y, 92f, 44f, () => close());
        }
        float px = AdX + 18f + 92f + 10f;
        Plate(s, ad ? "ad_btn_purple" : "ad_btn_gold", px, y, 168f, 44f, 4f);
        float bw = MeasureG(okText, 13.5f), x0 = px + 84f - (18f + 4f + bw) / 2f;
        var bi = PxAt("BtnIcon", s, x0 + 9f, y + 22f, 18f, 18f).gameObject.AddComponent<Image>();
        bi.sprite = Skin(ad ? "ItemIcon_Video" : "ItemIcon_Gem_Diamond_Purple"); bi.preserveAspect = true; bi.raycastTarget = false;
        RlBold(PxTextG(s, okText, x0 + 22f, y + 22f, 13.5f, Color.white, 2f, TextAlignmentOptions.Left), AugBtnOl);
        MdHit(s, px, y, 168f, 44f, () => { close(); onOk?.Invoke(); });
        // GameFontAll 은 부르지 않아요: 버튼 글 외곽선(PxTextG 2)이 지워졌어요 (2026-12-02 사용자 "테두리가 없다 문구에") — 광고 카드 · 부족 카드와 같게
        NumLetterSpace(costLayer);
    }

    // 성운 광석이 모자랄 때 (장비 강화 EquipUpgradeManager 에서)
    public void ShowNebulaLack(int g)
    {
        var z = AsteroidZone.Instance;
        string gn = AsteroidZone.GradeName[Mathf.Clamp(g, 0, 5)];
        ShowLackCard(AsteroidZone.SpecialName(g) + "이 모자라요", Resources.Load<Sprite>("Asteroid/ast_special" + g),
            (z != null ? z.Special(g) : 0) + " / 1", gn + " 장비는 강화할 때마다 1개씩 써요",
            Resources.Load<Sprite>("Asteroid/ast_g" + g), "우주 광산 " + gn + " 소행성에서 얻어요");   // 2026-12-01 사용자 "우주 광산으로 가자" (예전 소행성대)
    }
}
