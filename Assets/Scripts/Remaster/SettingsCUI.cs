using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Services.Authentication;

// 설정 C + 구매 내역 A (2026-11-29 사용자: 설정 창 "C 좋다", 구매 내역 "A 로")
//  미리보기: tools/ui_preview/settings2_preview.js 의 SC → previews/used/settings_abc_C선택.png
//            tools/ui_preview/purchase_log_preview.js 의 SA → previews/used/purchase_log_ab_A선택.png
//  그림: render_sprites.js 의 st_* (+ aw_sheet · ex_close · q_sheet · md_glass · rk_row · sh_tile · ad_btn_gray)
// - 예전 설정 페이지(Canvas/Tabs Above Buttons/Settings)가 열리면 그 위를 덮어요. 동작은 SettingsUI.cs (예전 리마스터 설정) 와 같아요
//   소리 막대 = 원래 Setting.changeMusicVolume / changeSFXVolume · 토글 opt_0~2 · 언어 · 이용 약관 = 원래 버튼
// - settings_c 0 이면 원래 창
//
// 미리보기 값 (px, 360 × 780): 판 aw_sheet (0, 34) · 제목 19 (y 60) · ✕ (318, 46)
//  프로필 st_profile (16, 88) 328 × 78: 배 칸 st_avatar (28, 100) 52 · 배 42 · 이름 16 (92, 112) · 'ID … · 로그인' 10 #cfd8ff (92, 134) · 버전 9.5 #9fb0d8 (92, 149) · [ID 복사] st_chip 오른쪽 −10 (y 100) h 24
//  칸 st_tile (16 + c × 112, 178 + r × 72) 104 × 64: 그림 26 (+22) · 글 11 (+48)
//  소리 st_card (16, 330) 328 × 78: 그림 22 (41, 357/389) · 글 12.5 (58) · 막대 st_sl_bg (138, 353/385) 150 × 10 · 손잡이 18 · % 11 (298)
//  게임 st_card (16, 418) 328 × 150: 언어 (y 442) 칩 · 토글 줄 (y 478 · 514 · 550) 글 12.5 · 아래 글 9.5 · 토글 st_tog 42 × 24 (288)
//  초기화 st_reset (가운데, 588) 글 12 #ff8a8a
public partial class RemasterUI
{
    GameObject scPage;
    RectTransform scLayer, scCard, scLogLayer;
    bool scOptApplied;

    void UpdateSettingsC()
    {
        if(!scOptApplied && Time.frameCount > 10) { scOptApplied = true; ApplyOptions(); }   // 토글 값 (게임 시작 뒤 한 번)
        if(scPage == null) { scPage = GenFindPage("Settings", "Tabs Above Buttons"); if(scPage == null) return; }
        if(!scPage.activeInHierarchy) { if(scLayer != null) { Destroy(scLayer.gameObject); scLayer = null; scCard = null; scLogLayer = null; } return; }
        if(scLayer == null) {
            MapFont();
            scLayer = Stretch("SettingsC", scPage.transform);
            scLayer.SetAsLastSibling();
            scLayer.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            var fit = scLayer.gameObject.AddComponent<RemasterWidthFit>();
            var frame = Rect("Frame", scLayer, new Vector2(1080, 2340), Vector2.zero);
            fit.target = frame; fit.Apply();
            scCard = PxBox("Card", frame, 0f, 0f, 360f, 780f);
            ScBuild();
        }
    }

    Button ScOrig(string path) { var t = scPage != null ? scPage.transform.Find(path) : null; return t != null ? t.GetComponent<Button>() : null; }

    void ScBuild()
    {
        if(scCard == null) return;
        foreach(Transform ch in scCard) Destroy(ch.gameObject);
        var s = scCard;
        Plate(s, "aw_sheet", 0f, 34f, 360f, 746f, 0f).raycastTarget = true;
        PxTextG(s, "설정", 180f, 60f, 19f, Color.white, 2f);
        Plate(s, "ex_close", 318f, 46f, 30f, 30f, 4f);
        MdHit(s, 314f, 42f, 38f, 38f, () => GenPageBack(scPage));
        // 프로필
        Plate(s, "st_profile", 16f, 88f, 328f, 78f, 4f);
        Plate(s, "st_avatar", 28f, 100f, 52f, 52f, 0f);
        RtIcon(s, $"ship_icon_{PixelShip.LiveStage}", 54f, 126f, 42f);   // 새 픽셀 우주선 (2026-11-30)
        bool signed = AuthenticationService.Instance.IsSignedIn;
        string id = signed ? AuthenticationService.Instance.PlayerId : "";
        string nick = Player.instance != null && !string.IsNullOrEmpty(Player.instance.PlayerName) ? UserNameManager.Display(Player.instance.PlayerName) : "수호자";
        string how = PlayerPrefs.HasKey("GoogleLogIn") ? "구글 로그인" : PlayerPrefs.HasKey("GuestLogIn") ? "게스트" : "로그인 전";
        string idShort = id.Length > 10 ? id.Substring(0, 4) + "…" + id.Substring(id.Length - 4) : (id.Length > 0 ? id : "-");
        float cw0 = MeasureG("ID 복사", 10.5f) + 20f;
        nick = RtFit(nick, 16f, 344f - 10f - cw0 - 8f - 92f, out float nfs);   // 긴 이름이 [ID 복사]와 겹쳤어요 (shot_req_106)
        PxTextG(s, nick, 92f, 112f, nfs, Color.white, 1.6f, TextAlignmentOptions.Left);
        PxTextG(s, $"ID {idShort} · {how}", 92f, 134f, 10f, Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        PxTextG(s, "버전 " + Application.version, 92f, 149f, 9.5f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        float cw = MeasureG("ID 복사", 10.5f) + 20f, cx = 344f - 10f - cw;
        Plate(s, "st_chip", cx, 112f, cw, 24f, 0f);
        PxTextG(s, "ID 복사", cx + cw / 2f, 124f, 10.5f, Color.white, 1f);
        MdHit(s, cx - 4f, 108f, cw + 8f, 32f, () => { GUIUtility.systemCopyBuffer = id; Toast("ID 를 복사했어요", Color.white, false, 2); });
        // 칸 6개
        var tiles = new (string ic, string nm, System.Action act)[] {
            ("ItemIcon_Money_Bill", "구매 내역", ScLogOpen),   // 흰 아이콘 → 색 아이콘 (2026-11-29 사용자: 하얀 아이콘이 너무 싫어)
            ("ItemIcon_MemoPad", "이용 약관", () => { var b = ScOrig("Popup08_Topbar_Divided/Button_Terms"); if(b != null) b.onClick.Invoke(); }),
            ("ItemIcon_Key_Gold", "개인정보", () => { var ad = AdmobManager.Instance; if(ad != null && ad.IsPrivacyOptionsRequired()) ad.ShowPrivacyOptionsForm(); else Toast("이 지역은 따로 정할 광고 동의 설정이 없어요", Color.white, false, 2); }),
            ("ItemIcon_Star_Gold", "리뷰", () => {
#if UNITY_IOS
                Application.OpenURL("https://apps.apple.com/us/app/%EA%B0%80%EB%94%94%EC%96%B8-%EC%98%A4%EB%B8%8C-%ED%94%8C%EB%9E%98%EB%8B%9B-%EB%B0%A9%EC%B9%98%ED%98%95-rpg/id6483863042");
#else
                Application.OpenURL("https://play.google.com/store/apps/details?id=com.aragames.guardianofplanet");
#endif
            }),
            ("ItemIcon_Book_1_Purple", "도움말", () => ShowMessage("도움말", "원정에서 스테이지를 올리고, 막히면 장비·무기를 키워요\n행성 모드와 던전에서 재료를 모아요\n장비는 같은 등급 3개를 합성할 수 있어요")),
            ("badge:#ff6a6a:PictoIcon_Exit", "로그아웃", () => ShowMessage("로그아웃", "로그아웃하고 첫 화면으로 돌아갈까요?", "로그아웃", () => { var s2 = StSetting(); GenPageBack(scPage); if(s2 != null) s2.SignOut(); }, cancel: "취소")),
        };
        for(int k = 0; k < tiles.Length; k++) {
            float x = 16f + (k % 3) * 112f, y = 178f + (k / 3) * 72f;
            Plate(s, "st_tile", x, y, 104f, 64f, 4f);
            ScIcon(s, tiles[k].ic, x + 52f, y + 22f, 26f);
            PxTextG(s, tiles[k].nm, x + 52f, y + 48f, 11f, Color.white, 1.6f);
            var act = tiles[k].act;
            MdHit(s, x, y, 104f, 64f, () => act());
        }
        // 소리
        Plate(s, "st_card", 16f, 330f, 328f, 78f, 0f);
        var st = StSetting();
        ScSlider(s, 357f, "badge:#a070ff:Icon_Music", "배경음악", st != null && st.musicSliders != null && st.musicSliders.Length > 0 ? st.musicSliders[0] : null, sl => st.changeMusicVolume(sl));
        ScSlider(s, 389f, "badge:#4a9cff:PictoIcon_Sound", "효과음", st != null && st.SFXSliders != null && st.SFXSliders.Length > 0 ? st.SFXSliders[0] : null, sl => st.changeSFXVolume(sl));
        // 게임
        Plate(s, "st_card", 16f, 418f, 328f, 164f, 0f);   // 150 → 164: '30fps · 배터리 절약'이 아래 선에 붙었어요 (2026-11-29 사용자)
        PxTextG(s, "언어", 30f, 442f, 12.5f, Color.white, 1.6f, TextAlignmentOptions.Left);
        var langBtn = ScOrig("Popup08_Topbar_Divided/Middle/Group_List/Language/Button_Language");
        string lang = langBtn != null ? (langBtn.GetComponentInChildren<TMP_Text>(true)?.text ?? "한국어") : "한국어";
        float lw = MeasureG(lang, 11.5f) + 24f;
        Plate(s, "st_chip", 330f - lw, 430f, lw, 24f, 0f);
        PxTextG(s, lang, 330f - lw / 2f, 442f, 11.5f, Color.white, 1f);
        if(langBtn != null) MdHit(s, 330f - lw - 4f, 426f, lw + 8f, 32f, () => langBtn.onClick.Invoke());
        string[] tn = { "데미지 숫자 보기", "화면 꺼짐 방지", "저사양 모드" }, ts = { null, null, "30fps · 배터리 절약" };
        for(int k = 0; k < 3; k++) {
            int kk = k; float cy = 478f + k * 36f;
            if(ts[k] == null) PxTextG(s, tn[k], 30f, cy, 12.5f, Color.white, 1.6f, TextAlignmentOptions.Left);
            else { PxTextG(s, tn[k], 30f, cy - 6f, 12.5f, Color.white, 1.6f, TextAlignmentOptions.Left); PxTextG(s, ts[k], 30f, cy + 9f, 9.5f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left); }
            bool on = OptOn(k);
            Plate(s, on ? "st_tog_on" : "st_tog_off", 288f, cy - 12f, 42f, 24f, 0f);
            Plate(s, "st_tog_knob", on ? 288f + 42f - 3f - 18f : 288f + 3f, cy - 9f, 18f, 18f, 0f);
            MdHit(s, 280f, cy - 16f, 58f, 32f, () => { PlayerPrefs.SetInt("opt_" + kk, OptOn(kk) ? 0 : 1); ApplyOptions(); ScBuild(); });
        }
        // 초기화 (묻는 창 [취소][초기화])
        float rw = MeasureG("게임 초기화", 12f) + 28f;
        Plate(s, "st_reset", 180f - rw / 2f, 602f, rw, 28f, 0f);
        PxTextG(s, "게임 초기화", 180f, 616f, 12f, Hex("#ff8a8a"), 1f);
        MdHit(s, 180f - rw / 2f, 598f, rw, 36f, () => ShowMessage("게임 초기화", "모든 진행이 지워져요. 되돌릴 수 없어요", "초기화", () => { if(DataPersistenceManager.instance != null) DataPersistenceManager.instance.DeleteGame(); }, cancel: "취소"));
        CrispTexts(scLayer, true);
    }

    // 아이콘: "badge:#색:그림" = 색 칸(sh_tile) 위에 흰 그림 (색 있는 그림이 없는 것 — 로그아웃 · 소리)
    void ScIcon(Transform s, string icon, float cx, float cy, float size)
    {
        if(!icon.StartsWith("badge:")) { RtIcon(s, icon, cx, cy, size); return; }
        var p = icon.Split(':');
        Plate(s, "sh_tile", cx - size / 2f, cy - size / 2f, size, size, 0f).color = Hex(p[1]);
        RtIcon(s, p[2], cx, cy, size * 0.72f);
    }

    // 소리 막대 한 줄 (cy = 줄 가운데)
    void ScSlider(Transform s, float cy, string icon, string name, Slider sl, System.Action<Slider> apply)
    {
        ScIcon(s, icon, 41f, cy, 22f);
        PxTextG(s, name, 58f, cy, 12.5f, Color.white, 1.6f, TextAlignmentOptions.Left);
        Plate(s, "st_sl_bg", 138f, cy - 5f, 150f, 10f, 0f);
        if(sl == null) return;
        var fill = Plate(s, "st_sl_fill", 138f, cy - 5f, 150f, 10f, 0f);
        var knob = PxAt("Knob", s, 138f, cy, 18f, 18f);
        var ki = knob.gameObject.AddComponent<Image>(); ki.sprite = MapSprite("st_knob"); ki.raycastTarget = false;
        var pct = PxTextG(s, "", 302f, cy, 11f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Left);
        System.Action show = () => {
            float f = Mathf.InverseLerp(sl.minValue, sl.maxValue, sl.value);
            fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(10f, 150f * f) * K, fill.rectTransform.sizeDelta.y);
            knob.anchoredPosition = new Vector2((138f + 150f * f) * K, -cy * K);
            pct.text = Mathf.RoundToInt(f * 100f) + "%";
        };
        show();
        var hit = PxBox("Drag_" + name, s, 138f - 8f, cy - 14f, 150f + 16f, 28f);
        hit.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        var d = hit.gameObject.AddComponent<GenDrag>();
        d.pad = 8f * K;
        d.onFrac = f => { sl.value = Mathf.Lerp(sl.minValue, sl.maxValue, f); apply(sl); show(); };
    }

    // ---- 구매 내역 A (2026-11-29). 기록 = IAPManager.PurchaseLog (계정 저장)
    //  판 q_sheet (0, 310) 360 × 470 · 제목 19 (+28) · 합계 md_glass (16, +52) 328 × 56: '총 결제' 10.5 · 금액 17 #ffe14a | '결제 횟수' · 'N건' 17
    //  줄 rk_row (16, +120 + k × 54) 328 × 48: 그림 칸 sh_tile 32 (색) · 이름 13 (66, −8) · 날짜 9.5 #9fb0d8 (+9) · 가격 13 #ffe14a 오른쪽 332 (4줄 넘으면 스크롤)
    //  안내 10 #9fb0d8 (+340) · [닫기] ad_btn_gray (80, +400) 200 × 40
    void ScLogOpen()
    {
        if(scCard == null) return;
        if(scLogLayer != null) Destroy(scLogLayer.gameObject);
        scLogLayer = PxBox("PurchaseLog", scCard, 0f, 0f, 360f, 780f);
        scLogLayer.SetAsLastSibling();
        var dim = PxBox("Dim", scLogLayer, -200f, -400f, 760f, 1600f);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(ScLogClose);
        var s = PxBox("Sheet", scLogLayer, 0f, 0f, 360f, 780f);
        const float Y = 310f;
        Plate(s, "q_sheet", 0f, Y, 360f, 480f, 0f).raycastTarget = true;
        PxTextG(s, "구매 내역", 180f, Y + 28f, 19f, Color.white, 2f);
        var log = IAPManager.instance != null ? IAPManager.instance.PurchaseLog.Reverse().ToList() : new List<PurchaseRecord>();
        // 합계 (가장 많이 쓴 통화 기준, 다른 통화가 섞이면 '외')
        string mainCur = log.GroupBy(r => r.currency ?? "").OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "KRW";
        double sum = log.Where(r => (r.currency ?? "") == mainCur).Sum(r => r.price);
        bool mixed = log.Any(r => (r.currency ?? "") != mainCur);
        Plate(s, "md_glass", 16f, Y + 52f, 328f, 56f, 0f);
        PxTextG(s, "총 결제", 98f, Y + 70f, 10.5f, Hex("#cfd8ff"));
        PxTextG(s, ScMoney(sum, mainCur) + (mixed ? " 외" : ""), 98f, Y + 90f, 17f, Hex("#ffe14a"), 1.6f);
        Plate(s, "st_divider", 179f, Y + 65f, 2f, 30f, 0f);
        PxTextG(s, "결제 횟수", 262f, Y + 70f, 10.5f, Hex("#cfd8ff"));
        PxTextG(s, log.Count + "건", 262f, Y + 90f, 17f, Color.white, 1.6f);
        // 목록 (스크롤)
        var view = PxBox("List", s, 0f, Y + 118f, 360f, 214f);
        view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, Mathf.RoundToInt(10f * K));
        view.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        var content = PxBox("Content", view, 0f, 0f, 360f, Mathf.Max(214f, 2f + log.Count * 54f));
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.content = content; sr.viewport = view; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40f;
        for(int k = 0; k < log.Count; k++) {
            var r = log[k]; float y = 2f + k * 54f, cy = y + 24f;
            Plate(content, "rk_row", 16f, y, 328f, 48f, 0f);
            var (ic, col, nm) = ScProduct(r.id);
            var tileImg = Plate(content, "sh_tile", 24f, cy - 16f, 32f, 32f, 0f); tileImg.color = Hex(col);
            RtIcon(content, ic, 40f, cy, 24f);
            PxTextG(content, nm, 66f, cy - 8f, 13f, Color.white, 1.6f, TextAlignmentOptions.Left);
            string date = System.DateTime.TryParse(r.time, null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt) ? dt.ToLocalTime().ToString("yyyy.MM.dd") : "";
            PxTextG(content, date, 66f, cy + 9f, 9.5f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
            PxTextG(content, ScMoney(r.price, r.currency), 332f, cy, 13f, Hex("#ffe14a"), 1.2f, TextAlignmentOptions.Right);
        }
        if(log.Count == 0) PxTextG(s, "아직 구매 내역이 없어요", 180f, Y + 200f, 13f, Hex("#cfd8ff"), 1.2f);
        PxTextG(s, "2026년 11월 29일부터 이 계정에서 결제한 것만 보여요", 180f, Y + 346f, 10f, Hex("#9fb0d8"));
        Plate(s, "ad_btn_gray", 80f, Y + 400f, 200f, 40f, 4f);
        PxTextG(s, "닫기", 180f, Y + 420f, 15f, Color.white, 2f);
        MdHit(s, 80f, Y + 400f, 200f, 40f, ScLogClose);
        CrispTexts(scLogLayer, true);
        StartCoroutine(SlideIn(s, 1f));
    }

    void ScLogClose()
    {
        if(scLogLayer != null) Destroy(scLogLayer.gameObject);
        scLogLayer = null;
    }

    static string ScMoney(double v, string cur)
    {
        if(string.IsNullOrEmpty(cur) || cur == "KRW") return "₩" + v.ToString("N0");
        if(cur == "USD") return "$" + v.ToString("0.00");
        return cur + " " + v.ToString("0.##");
    }

    // 상품 id → 그림 · 칸 색 · 이름
    static (string icon, string col, string name) ScProduct(string id)
    {
        string s = (id ?? "").ToLowerInvariant();
        var m = System.Text.RegularExpressions.Regex.Match(s, @"(\d+)");
        string num = m.Success && long.TryParse(m.Groups[1].Value, out long n) ? n.ToString("N0") : "";
        if(s.Contains("noads")) return ("ItemIcon_Video", "#3aa0ff", "광고 제거");
        if(s.Contains("speed")) return ("ItemIcon_Battle", "#ff364d", "게임 속도 2배");
        if(s.Contains("starter")) return ("ItemIcon_Chest_Gold", "#e0a020", "초보자 패키지 " + num);
        if(s.Contains("package")) return ("ItemIcon_Chest_Gold", "#e0a020", "패키지");
        if(s.Contains("gacha")) return ("ItemIcon_Chest_Skull", "#bc93ff", "장비 뽑기");
        if(s.Contains("diamond")) return ("ItemIcon_Gem_Diamond_Purple", "#7a4ae0", "다이아 " + num);
        if(s.Contains("auto")) return ("ItemIcon_Battle", "#ff364d", "자동 사냥");
        return ("ItemIcon_Chest_Gold", "#e0a020", id);
    }
}
