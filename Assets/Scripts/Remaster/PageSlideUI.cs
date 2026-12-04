using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 모든 창이 아래에서 올라와요 (2026-11-28 사용자: "지금부터 모든 창은 뽑기처럼 아래에서 올라오는 애니메이션 넣어 줘")
// - 새 창(합성·분해·자동 분해·세트·던전 입장·패시브 설명·OpenModal 창들): PopIn 대신 SlideIn
// - 장면의 원래 창(장비·도감·버프·랭킹·설정·상점·업적·출석·일일 뽑기·패키지·타워·정보·던전): 켜지는 순간을 보고 아래에서 올려요
// - 작은 메시지 창·토스트·결과 카드는 그대로 (창이 아니에요). 시간은 page_slide_time (기본 0.25초), page_slide 0 이면 꺼요
public partial class RemasterUI
{
    // 아래에서 올라오기: 지금 자리에서 부모 높이만큼 아래 → 제자리 (끝이 부드럽게 멈춰요). fit = 크기 (PopIn 과 같은 뜻)
    IEnumerator SlideIn(RectTransform rt, float fit = 1f)
    {
        if(rt == null) yield break;
        rt.localScale = new Vector3(fit, fit, 1f);
        if(Tuning.Get("page_slide", 1f) <= 0f) yield break;
        var par = rt.parent as RectTransform;
        float h = par != null && par.rect.height > 0f ? par.rect.height : 2048f;
        Vector2 home = rt.anchoredPosition, from = home - new Vector2(0f, h);
        float dur = Mathf.Max(0.05f, Tuning.Get("page_slide_time", 0.25f)), t = 0f;
        rt.anchoredPosition = from;
        while(rt != null && t < dur) {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur), e = 1f - Mathf.Pow(1f - k, 3f);
            rt.anchoredPosition = Vector2.LerpUnclamped(from, home, e);
            yield return null;
        }
        if(rt != null) rt.anchoredPosition = home;
    }

    // ---- 원래 창들: 켜지는 순간 아래에서
    static readonly (string name, string parent)[] SlidePages = {
        ("Equipment", "Tabs Above Buttons"), ("Achievement", "Tabs Above Buttons"),   // 도감은 새 판(CollectionSheetUI)이 스스로 올라와요
        ("Attendance Tab", "Tabs Above Buttons"), ("Daily Gacha", "Tabs Above Buttons"), ("Settings", "Tabs Above Buttons"),
        ("Tower", "Tabs Above Buttons"), ("Shop", "Tabs Above Buttons"), ("Package", "Tabs Above Buttons"),
        ("Buffs", "Tabs Above Buttons"), ("LeaderBoards", "Tabs Above Buttons"), ("Upgrade Ship", "Tabs"),   // 정보 창(InfoSheetUI)·던전(DungeonSheetUI)은 새 판이 스스로 올라와요
    };
    readonly Dictionary<string, GameObject> slidePage = new Dictionary<string, GameObject>();
    readonly Dictionary<GameObject, bool> slideWasOn = new Dictionary<GameObject, bool>();
    readonly Dictionary<GameObject, Vector2> slideHome = new Dictionary<GameObject, Vector2>();
    readonly Dictionary<GameObject, Coroutine> slideRun = new Dictionary<GameObject, Coroutine>();

    // 강화 창을 장비 창과 같은 색으로 (2026-11-28 사용자: "강화 창도 장비랑 똑같은 창으로") — 판 남보라(69,78,156) → 장비 창 파랑 #123a8c, 지붕 → 조금 밝은 파랑
    void RecolorUpgrade(GameObject page)
    {
        if(Tuning.Get("upgrade_recolor", 1f) <= 0f) return;
        var bg = page.transform.Find("Upgrade"); var top = page.transform.Find("Upgrade/Top");
        var bi = bg != null ? bg.GetComponent<UnityEngine.UI.Image>() : null; var ti = top != null ? top.GetComponent<UnityEngine.UI.Image>() : null;
        // 색: 다른 창(원정·증강·정보)과 같은 남색 (2026-11-28 사용자 "얘도 UI 색감이나 스타일 바꿔 줘"). 예전: 판 #123a8c · 지붕 #1c4bb0
        if(bi != null) bi.color = Hex("#232b62");
        if(ti != null) ti.color = Hex("#2c3570");
        // 아래 메뉴와 붙어 있지 않게: 판 위 끝은 그대로, 아래 끝을 아래 메뉴(180) 위 24 로 (장비·정보·뽑기 창처럼 자기 아래 테두리가 보여요)
        var rt = bg as RectTransform;
        // 판을 줄이지 않고 통째로 올려요 (아래쪽에 붙은 무기 목록이 +1·+10·+100 을 덮지 않게, 2026-11-28 사용자) + 위로 upgrade_extra_height 만큼 더 크게
        if(rt != null) {
            float lift = 180f + Tuning.Get("upgrade_bottom_gap", 24f);
            rt.offsetMin = new Vector2(rt.offsetMin.x, rt.offsetMin.y + lift);
            rt.offsetMax = new Vector2(rt.offsetMax.x, rt.offsetMax.y + lift + Tuning.Get("upgrade_extra_height", -120f));
        }
        // 무기 목록 칸: 원래는 판 가운데 고정 높이라 창이 커지면 아래가 비었어요 → 판에 맞춰 늘려요 (위 = +1·+10·+100 아래, 아래 = 판 아래 테두리 위)
        var sr = page.transform.Find("Upgrade/ScrollRect") as RectTransform;
        if(sr != null) {
            sr.anchorMin = new Vector2(0f, 0f); sr.anchorMax = new Vector2(1f, 1f);
            sr.offsetMin = new Vector2(0f, Tuning.Get("upgrade_list_bottom", 16f));   // 44 → 16: 판 아래 테두리 바로 위까지 (2026-11-28 사용자: 맨 밑 여백을 사진 정도로)
            sr.offsetMax = new Vector2(0f, -Tuning.Get("upgrade_list_top", 294f));   // 264 → 294: 수량 줄과 목록 사이 여백 8px (2026-11-28 사용자 "여백 좀 더")   // 264 = 수량 줄 아래 끝 (2026-11-28 사용자: 스크롤이 x1 x10 x100 을 가려요 — 252 면 12 단위 겹쳤어요)   // 262 → 200 → 230 (2026-11-28 사용자: 줄였다가 "밑에 여백 좀 늘려 줘")
            // 스크롤 기준 칸: 장면에선 판 전체(Upgrade)로 잡혀 있어 맨 위로 올리면 목록 위쪽이 +1·+10·+100 뒤로 숨었어요
            //  (원래는 위 여백 278 로 가렸어요) → 목록 칸(viewport)으로 (2026-11-28 사용자: 맨 위까지 스크롤이 안 돼요)
            var scroll = sr.GetComponent<ScrollRect>();
            var vp = sr.Find("viewport") as RectTransform;
            if(scroll != null) {
                scroll.viewport = vp != null ? vp : sr;
                // ScrollRect 는 기준 칸을 m_ViewRect 에 한 번 기억해 두고 viewport 를 바꿔도 안 지워요 → 같이 비워서 새 칸을 다시 읽게
                var f = typeof(ScrollRect).GetField("m_ViewRect", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if(f != null) f.SetValue(scroll, null);
                scroll.StopMovement();
                var ct = scroll.content;
                if(ct != null) ct.anchoredPosition = new Vector2(ct.anchoredPosition.x, 0f);   // 맨 위에서 시작
            }
        }
        // 목록 끝 여백: 원래 아래 210 (아래 메뉴에 가려지던 때 몫) → 30, 위 → 20 (2026-11-28 사용자: 끝까지 내리면 여백이 너무 커요)
        var content = page.transform.Find("Upgrade/ScrollRect/viewport/Contents");
        var vl = content != null ? content.GetComponent<VerticalLayoutGroup>() : null;
        if(vl != null) {
            // + 스크롤 끝 흐림 폭 (GlobalStyleUI 가 더한 여백을 여기서 덮어써서 같이 더해요)
            int fade = Tuning.Get("global_style", 1f) > 0f ? Mathf.RoundToInt(Tuning.Get("scroll_fade", 30f)) : 0;
            vl.padding.top = Mathf.RoundToInt(Tuning.Get("upgrade_list_pad_top", 0f)) + fade;
            // 맨 밑까지 내렸을 때 마지막 카드 아래 = 목록 칸 아래 16 + 이 여백 18 + 카드 그림자 여백 12 ≈ 15px (흐림 30 과 겹치지 않는 만큼) — 2026-11-28 사용자 사진 기준
            vl.padding.bottom = Mathf.RoundToInt(Tuning.Get("upgrade_list_pad_bottom", 18f));
            // 무기 줄 판: 회색 → 남색 카드 (eq_info_n, 장비 창과 같은 그림)
            var card = Resources.Load<Sprite>("PlanetMap/eq_info_n");
            if(card != null) foreach(Transform row in content) {
                var ri = row.GetComponent<Image>();
                if(ri != null && ri.sprite != null && ri.sprite.name == "ItemFrame03_Single_Gray") { ri.sprite = card; ri.color = Color.white; ri.type = Image.Type.Sliced; ri.pixelsPerUnitMultiplier = 1f; }
                if(ri == null || row.Find("Strip (remaster)") != null) continue;
                // 강화 창 A (2026-11-28 사용자 "A 스타일로, 창 크기는 유지"): 왼쪽 무기 색 띠 (우주선 금색 · 다른 무기 파랑)
                var strip = new GameObject("Strip (remaster)", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                strip.SetParent(row, false);
                // 미리보기 A 그대로: 카드 왼쪽 테두리 바로 안 (그림자 여백 12 + 테두리 9 = 21), 폭 5px(15), 카드 높이 전체에서 위아래 10px(30)씩 뺀 길이
                //  세로로 늘어나게 붙여요 — 개조 줄(WeaponJobOldUI)이 카드 높이를 늘리면서 안 늘어나는 물건은 위로 올려서, 예전엔 띠가 카드 위로 튀어나갔어요
                //  패시브·개조 바닥과 아이콘은 UpdateUpgradeTabs 에서 넓힌 만큼 안쪽으로 옮겨 띠와 안 겹쳐요
                strip.anchorMin = new Vector2(0f, 0f); strip.anchorMax = new Vector2(0f, 1f); strip.pivot = new Vector2(0f, 0.5f);
                strip.offsetMin = new Vector2(21f, 51f); strip.offsetMax = new Vector2(36f, -51f);
                var si = strip.GetComponent<Image>(); si.sprite = Resources.Load<Sprite>("PlanetMap/up_strip"); si.type = Image.Type.Sliced; si.pixelsPerUnitMultiplier = 1f;
                si.color = row.name == "MainWeapon" ? Hex("#ffd23f") : Hex("#3aa0ff"); si.raycastTarget = false;
                var le = strip.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
                // 카드 좌우를 넓혀요 (2026-11-28 사용자: "우주선 전체 UI 크기를 오른쪽 왼쪽을 좀 넓혀 봐"). 안 내용은 가운데 기준이라 그대로 가운데
                var rrt = (RectTransform)row;
                rrt.sizeDelta += new Vector2(Tuning.Get("upgrade_card_widen", 48f), 0f);
                // 설명 글 밝게 · 레벨 노랑
                var stx = row.Find("GUI - TraitName/Stats"); var stt = stx != null ? stx.GetComponent<TMPro.TMP_Text>() : null; if(stt != null) stt.color = Hex("#cfd8ff");
                var line = row.Find("GUI - TraitName/Line"); if(line != null) line.gameObject.SetActive(false);   // 이름 밑 검은 선 (미리보기 A 에 없어요)
                var lvx = row.Find("GUI - TraitName/Level"); var lvt = lvx != null ? lvx.GetComponent<TMPro.TMP_Text>() : null; if(lvt != null) lvt.color = Hex("#ffe14a");
                // 글꼴 = 미리보기 A (원래 게임 글꼴 + 외곽선, 자간 0) — 예전: "Lv.1020" 자간이 넓고, 설명 글에 외곽선이 없었어요 (2026-11-28 화면 비교 shot_req_21, 사용자 "맞춰 줘")
                if(stt != null) { GameFont(stt, true); stt.characterSpacing = 0f; stt.color = Hex("#cfd8ff"); }
                if(lvt != null) { GameFont(lvt, true); lvt.characterSpacing = 0f; lvt.color = Hex("#ffe14a"); }
            }
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)content);
        }
    }

    // 강화 창 +1 · +10 · +100 = 노란 탭 바 (증강 창 탭과 같은 그림). 고른 칸 = WeaponManager 의 구매 단위
    GameObject upPage;

    // 강화 창 무기 줄 그림 (2026-12-04 사용자: 미리보기 previews/new/upgrade_icons_abc 의 'A 장착형' + 게임 우주선에도 장착)
    //  예전 craftpix 부품 그림 → Resources/PixelShip/icon_<무기>.png (가디언 + 그 무기 양쪽, tools/art/weapon_ships.py icons)
    //  미리보기 그대로 그림 한 칸 = 1px = 3단위, 아이콘 칸(150) 가운데 · 점 필터. upgrade_wicon 0 = 더 안 바꿔요 (예전 그림은 플레이를 다시 시작하면)
    readonly Dictionary<string, Sprite> upIcons = new Dictionary<string, Sprite>();
    static SideWeapon ShopWeapon(WeaponShopBase s)
    {
        if(s is DoubleGunShop) return SideWeapon.DoubleGun;
        if(s is BomberShop) return SideWeapon.Bomber;
        if(s is TrackingGunShop) return SideWeapon.TrackingGun;
        if(s is PoisonShop) return SideWeapon.Poison;
        if(s is OrbitalShop) return SideWeapon.Orbital;
        if(s is LazerShop) return SideWeapon.Lazer;
        if(s is strLazerShop) return SideWeapon.StrLaser;
        if(s is SniperGunShop) return SideWeapon.Sniper;
        if(s is BounceGunShop) return SideWeapon.BounceGun;
        if(s is MeteorShop) return SideWeapon.Meteor;
        return SideWeapon.None;
    }
    void UpWeaponIcon(Transform row)
    {
        if(Tuning.Get("upgrade_wicon", 1f) <= 0f) return;
        var shop = row.GetComponent<WeaponShopBase>();
        if(shop == null) return;
        string key = shop is MainWeaponShop ? "main" : PixelShip.WeaponKey(ShopWeapon(shop));
        if(key == null) return;
        var wi = row.Find("GUI - Image/WeaponImage") as RectTransform;
        var img = wi != null ? wi.GetComponent<Image>() : null;
        if(img == null) return;
        if(!upIcons.TryGetValue(key, out var sp)) { sp = Resources.Load<Sprite>("PixelShip/icon_" + key); upIcons[key] = sp; }
        if(sp == null) return;
        if(img.sprite != sp) { img.sprite = sp; img.preserveAspect = true; img.color = Color.white; }
        var c5 = new Vector2(0.5f, 0.5f);
        if(wi.anchorMin != c5 || wi.anchorMax != c5) { wi.anchorMin = c5; wi.anchorMax = c5; }
        if(wi.pivot != c5) wi.pivot = c5;
        var size = new Vector2(sp.rect.width * 3f, sp.rect.height * 3f);
        if(wi.sizeDelta != size) wi.sizeDelta = size;
        if(wi.anchoredPosition != Vector2.zero) wi.anchoredPosition = Vector2.zero;
        if(wi.localScale != Vector3.one) wi.localScale = Vector3.one;
        if(wi.localRotation != Quaternion.identity) wi.localRotation = Quaternion.identity;
    }

    void UpdateUpgradeTabs()
    {
        if(Tuning.Get("upgrade_recolor", 1f) <= 0f) return;
        if(upPage == null) { upPage = GenFindPage("Upgrade Ship", "Tabs"); if(upPage == null) return; }
        if(!upPage.activeInHierarchy) return;
        // 닫기 ✕ = 미리보기 그대로: 제목 띠(위 6 ~ 102) 안 세로 가운데, 오른쪽에서 8px. 공통 회색 ✕ 를 1.2배로 키우면서 기준점(오른쪽 위) 때문에 왼쪽 아래로 밀렸어요 (2026-11-28 사용자)
        var cl = upPage.transform.Find("Upgrade/Button_Close") as RectTransform;
        if(cl != null) {
            var a1 = new Vector2(1f, 1f); if(cl.anchorMin != a1 || cl.anchorMax != a1) { cl.anchorMin = cl.anchorMax = a1; }
            if(cl.pivot != new Vector2(0.5f, 0.5f)) cl.pivot = new Vector2(0.5f, 0.5f);
            var cs = new Vector2(114f, 114f); if(cl.sizeDelta != cs) cl.sizeDelta = cs;
            if(cl.localScale != Vector3.one) cl.localScale = Vector3.one;
            // 미리보기 A 자리: 제목 띠(위 6 ~ 138) 안 세로 가운데, 오른쪽에서 25px (2026-11-28 화면 비교로 찾음: 예전엔 이 줄이 주석에 묻혀 ✕ 가 창 모서리에 붙어 있었어요)
            //  upgrade_close_left · upgrade_close_down 은 미리보기 자리에서 더 옮길 때 (단위, 기본 0)
            var cp = new Vector2(-(6f + 24f + 45f) - Tuning.Get("upgrade_close_left", 0f), -(6f + 66f) - Tuning.Get("upgrade_close_down", 0f));
            if(cl.anchoredPosition != cp) cl.anchoredPosition = cp;
        }
        // 제목 띠 높이 96 → 132 (2026-11-28 사용자: X 가 들어가게 우주선 강화 띠를 키워 줘). 위 끝(6)은 그대로
        var topBand = upPage.transform.Find("Upgrade/Top") as RectTransform;
        if(topBand != null) {
            if(topBand.pivot.y != 1f) { topBand.pivot = new Vector2(topBand.pivot.x, 1f); topBand.anchoredPosition = new Vector2(topBand.anchoredPosition.x, -6f); }
            if(topBand.sizeDelta.y != 132f) topBand.sizeDelta = new Vector2(topBand.sizeDelta.x, 132f);
        }
        var num = upPage.transform.Find("Upgrade/UpgradeNumber") as RectTransform;
        var wm = WeaponManager.instance;
        if(num == null || wm == null || wm.Shops == null || wm.Shops.Count == 0 || wm.Shops[0] == null) return;
        // 2026-11-28 사용자 "여기 UI 아예 다르게, 네 스타일대로": 탭 바 대신 따로 떨어진 게임 버튼 세 개 (고른 칸 금색 · 안 고른 칸 남색, 흰 글자 + 남색 외곽선)
        var oldBar = num.Find("TabBar (remaster)"); if(oldBar != null && oldBar.gameObject.activeSelf) oldBar.gameObject.SetActive(false);
        // 카드를 넓힌 만큼 왼쪽에 붙은 물건(아이콘 · 패시브/개조 바닥)을 반만큼 안쪽으로 → 미리보기처럼 내용이 가운데, 띠와 안 겹쳐요
        //  (아이콘 원래 x 111, 바닥 원래 x 18 = 6px. 바닥은 개조 줄이 나중에 만들 수 있어서 매번 맞춰요)
        float half = Tuning.Get("upgrade_card_widen", 48f) / 2f;
        var contents = upPage.transform.Find("Upgrade/ScrollRect/viewport/Contents");
        if(contents != null) foreach(Transform row in contents) {
            if(row.Find("Strip (remaster)") == null) continue;   // 넓힌 카드만
            var gi = row.Find("GUI - Image") as RectTransform;
            if(gi != null && Mathf.Abs(gi.anchoredPosition.x - (111f + half)) > 0.5f) gi.anchoredPosition = new Vector2(111f + half, gi.anchoredPosition.y);
            UpWeaponIcon(row);   // 무기 줄 그림 = 가디언 + 그 무기 장착 (2026-12-04)
            // 잠긴 무기 덮개(Cover): 카드의 보이는 테두리에 딱 (카드 그림의 그림자 여백 4px = 12 단위 안쪽) · 카드와 같은 둥글기 (2026-11-28 사용자: 가리는 게 UI 보다 커요)
            var cov = row.Find("Cover") as RectTransform;
            if(cov != null) {
                var cvi = cov.GetComponent<Image>(); var cvs = MapSprite("up_cover");
                if(cvi != null && cvi.sprite != cvs) { cvi.sprite = cvs; cvi.type = Image.Type.Sliced; cvi.pixelsPerUnitMultiplier = 1f; }
                var inset = new Vector2(12f, 12f);
                if(cov.offsetMin != inset || cov.offsetMax != -inset) { cov.anchorMin = Vector2.zero; cov.anchorMax = Vector2.one; cov.offsetMin = inset; cov.offsetMax = -inset; }
                // 자물쇠: 덮개 맨 위 고정이라 카드가 길어지며 혼자 떠 보였어요 (2026-11-28 사용자) → '잠금 해제 조건' 글(가운데 -10, 높이 94.5) 바로 위에 붙여요
                var lk = cov.Find("LockIcon") as RectTransform;
                if(lk != null) {
                    var c5 = new Vector2(0.5f, 0.5f);
                    if(lk.anchorMin != c5 || lk.anchorMax != c5) { lk.anchorMin = c5; lk.anchorMax = c5; }
                    if(lk.pivot != new Vector2(0.5f, 0f)) lk.pivot = new Vector2(0.5f, 0f);
                    var lp = new Vector2(0f, -10f + 94.5f / 2f + Tuning.Get("upgrade_lock_gap", 0f)); if(lk.anchoredPosition != lp) lk.anchoredPosition = lp;
                }
                UpLockBoxC(row, cov);   // '잠금 해제 조건' 아래 회색 알약 → C 칸
            }
            var fl = row.Find("JobFloor (remaster)") as RectTransform;
            if(fl != null && Mathf.Abs(fl.anchoredPosition.x - (18f + half)) > 0.5f) fl.anchoredPosition = new Vector2(18f + half, fl.anchoredPosition.y);
            // 레벨 "Lv.1020" 을 무기 이름 바로 오른쪽에 (2026-11-28 사용자 "Lv.1020 저걸 우주선 이름 오른쪽에 붙여 줘". 예전: 칸 오른쪽 끝에 맞춤)
            //  사이 = upgrade_lv_gap 단위, 글자 밑줄(baseline)을 이름과 맞춰요. 이름 길이가 무기마다 달라서 매번 실제 글자 끝을 재요
            var tnT = row.Find("GUI - TraitName/TraitName"); var lvT = row.Find("GUI - TraitName/Level");
            var tnt = tnT != null ? tnT.GetComponent<TMPro.TMP_Text>() : null; var lvt = lvT != null ? lvT.GetComponent<TMPro.TMP_Text>() : null;
            if(tnt != null && lvt != null) {
                if(lvt.horizontalAlignment != TMPro.HorizontalAlignmentOptions.Left) lvt.horizontalAlignment = TMPro.HorizontalAlignmentOptions.Left;
                var ni = tnt.textInfo; var li = lvt.textInfo;
                if(ni != null && li != null && ni.characterCount > 0 && li.characterCount > 0) {
                    var nrt = tnt.rectTransform; var lrt = lvt.rectTransform;
                    float nameRight = nrt.localPosition.x + tnt.textBounds.max.x * nrt.localScale.x;
                    float nameBase = nrt.localPosition.y + ni.characterInfo[0].baseLine * nrt.localScale.y;
                    float lx = nameRight + Tuning.Get("upgrade_lv_gap", 18f) - lvt.textBounds.min.x * lrt.localScale.x;
                    float ly = nameBase - li.characterInfo[0].baseLine * lrt.localScale.y;
                    var lp = new Vector3(lx, ly, lrt.localPosition.z);
                    if((lrt.localPosition - lp).sqrMagnitude > 0.25f) lrt.localPosition = lp;
                }
            }
        }
        // 목록 위·아래 끝 흐림 (2026-11-28 사용자: 스크롤이니까 흐리게 하는 효과): 목록 칸(viewport)에 RectMask2D + softness.
        //  장면에선 판 전체(Upgrade)에 RectMask2D 가 있어서 공통 흐림이 판 가장자리에 붙었을 수 있어요 → 판 쪽은 흐림 없이
        {
            int fadeU = Mathf.RoundToInt(Tuning.Get("scroll_fade", 30f));
            var upRm = upPage.transform.Find("Upgrade") != null ? upPage.transform.Find("Upgrade").GetComponent<RectMask2D>() : null;
            if(upRm != null && upRm.softness != Vector2Int.zero) upRm.softness = Vector2Int.zero;
            var vpT = upPage.transform.Find("Upgrade/ScrollRect/viewport");
            if(vpT != null) {
                var vrm = vpT.GetComponent<RectMask2D>(); if(vrm == null) vrm = vpT.gameObject.AddComponent<RectMask2D>();
                var sf = new Vector2Int(0, fadeU); if(vrm.softness != sf) vrm.softness = sf;
            }
        }
        int size = wm.Shops[0].purchaseSize;
        // ---- 한 번에 올리기 수량 = 미리보기 A (2026-11-28 사용자 "A 좋다", previews/used/buyamt_abc_A선택.png · buyamt_preview.js)
        //  UpgradeNumber 칸(높이 그대로) 안: 왼쪽 글 "한 번에 올리기" (12px · #cfd8ff · 외곽선 1.2) / 오른쪽 어두운 판 168 × 32px 안에 칸 52 × 26px 세 개 (안쪽 3 · 사이 3)
        //  고른 칸 = 금색 판 + 흰 글 13px 외곽선 1.4, 안 고른 칸 = 투명 + #cfd8ff 글 (외곽선 없음). 글은 ×1 · ×10 · ×100
        //  누르기는 원래 버튼(X1·X10·X100) 그대로 — 정렬 묶음을 끄고 자리·크기만 옮겨요
        var hlg = num.GetComponent<HorizontalOrVerticalLayoutGroup>(); if(hlg != null && hlg.enabled) hlg.enabled = false;
        // 줄 폭: 원래는 자동 폭 맞춤(ContentSizeFitter)이라 정렬을 끄니 폭이 0 이 돼서 글·칸이 뒤바뀌었어요 (2026-11-28 스크린샷)
        //  → 자동 맞춤을 끄고 창 폭에 맞춰 양옆 24 단위 (카드 테두리와 같은 줄) · 높이 96 · 세로 자리는 원래 그대로
        var csf = num.GetComponent<ContentSizeFitter>(); if(csf != null && csf.enabled) csf.enabled = false;
        {
            var aMin = new Vector2(0f, 1f); var aMax = new Vector2(1f, 1f);
            if(num.anchorMin != aMin || num.anchorMax != aMax) { num.anchorMin = aMin; num.anchorMax = aMax; num.pivot = new Vector2(0.5f, 0.5f); }
            var ns = new Vector2(-48f, 96f); if(num.sizeDelta != ns) num.sizeDelta = ns;
            // 세로 = 제목 띠 아래(138)와 첫 카드 위(294) 사이 가운데 (위아래 틈 30 = 10px 씩, 2026-11-28 사용자: 좀 내리고 가운데에)
            // 세로 = 제목 띠 아래(138)와 첫 카드 위(264 + 흐림 30 + 그림자 여백 12 = 306) 사이 가운데 222
            var np = new Vector2(0f, -222f); if(num.anchoredPosition != np) num.anchoredPosition = np;
            // 수량 줄을 목록보다 위에 그려요 (스크롤한 카드가 아래 끝을 덮지 않게)
            var srT = num.parent != null ? num.parent.Find("ScrollRect") : null;
            if(srT != null && num.GetSiblingIndex() < srT.GetSiblingIndex()) num.SetSiblingIndex(srT.GetSiblingIndex());
        }
        float W = num.rect.width, Hh = num.rect.height;
        float gw = 168f * K, gh = 32f * K, gx = W - gw, gy = (Hh - gh) / 2f;
        if(num.Find("BuyGroup (remaster)") == null) {
            var gr = new GameObject("BuyGroup (remaster)", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            gr.SetParent(num, false); gr.SetAsFirstSibling();
            var gi2 = gr.GetComponent<Image>(); gi2.sprite = MapSprite("bq_group"); gi2.type = Image.Type.Sliced; gi2.pixelsPerUnitMultiplier = 1f; gi2.raycastTarget = false;
            var lb = PxText(num, "한 번에 올리기", 0f, 0f, 12f, Hex("#cfd8ff"), 1.2f, Navy, TMPro.TextAlignmentOptions.Left);
            lb.gameObject.name = "BuyLabel (remaster)";
            GameFont(lb, true); lb.color = Hex("#cfd8ff");   // 미리보기와 같은 원래 게임 글꼴 (주아가 아니라)
        }
        {
            var gr = num.Find("BuyGroup (remaster)") as RectTransform;
            gr.anchorMin = gr.anchorMax = new Vector2(0f, 1f); gr.pivot = new Vector2(0f, 1f);
            gr.sizeDelta = new Vector2(gw, gh); gr.anchoredPosition = new Vector2(gx, -gy);
            var lb = num.Find("BuyLabel (remaster)") as RectTransform;
            if(lb != null) {
                lb.anchorMin = lb.anchorMax = new Vector2(0f, 1f); lb.pivot = new Vector2(0f, 0.5f);
                // 왼쪽 끝 = 첫 무기 카드의 노란 띠 왼쪽 끝 (2026-11-28 사용자). 실제 화면 자리를 읽어서 맞춰요
                float lx = 0f;
                var cts = upPage.transform.Find("Upgrade/ScrollRect/viewport/Contents");
                RectTransform firstStrip = null;
                if(cts != null) foreach(Transform r in cts) { if(!r.gameObject.activeInHierarchy) continue; firstStrip = r.Find("Strip (remaster)") as RectTransform; if(firstStrip != null) break; }
                if(firstStrip != null) {
                    firstStrip.GetWorldCorners(upCorners);
                    lx = num.InverseTransformPoint(upCorners[0]).x + num.rect.width * num.pivot.x;   // 줄 왼쪽 끝 기준
                }
                var lp = new Vector2(lx, -Hh / 2f); if((lb.anchoredPosition - lp).sqrMagnitude > 0.25f) lb.anchoredPosition = lp;
            }
        }
        Sprite on = MapSprite("bq_on");
        int k = 0;
        foreach(var (n, v) in new[] { ("X1", 1), ("X10", 10), ("X100", 100) }) {
            var b = num.Find(n) as RectTransform; if(b == null) { k++; continue; }
            bool sel = size == v;
            b.anchorMin = b.anchorMax = new Vector2(0f, 1f); b.pivot = new Vector2(0f, 1f);
            var bs = new Vector2(52f * K, 26f * K); if(b.sizeDelta != bs) b.sizeDelta = bs;
            var bp = new Vector2(gx + (3f + k * 55f) * K, -(gy + 3f * K)); if(b.anchoredPosition != bp) b.anchoredPosition = bp;
            var im = b.GetComponent<Image>();
            if(im != null) {
                if(im.sprite != on) { im.sprite = on; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; }
                var c = sel ? Color.white : new Color(1f, 1f, 1f, 0f);   // 안 고른 칸은 투명 (누르기는 그대로)
                if(im.color != c) im.color = c;
            }
            var tx = b.GetComponentInChildren<TMPro.TMP_Text>(true);
            if(tx != null) {
                string label = "x" + v;   // 원래 게임 글꼴에 있는 글자로 (× 는 없을 수 있어요)
                bool restyle = tx.text != label || upLastSize != size || tx.fontSize != 13f * K;
                if(tx.text != label) tx.text = label;
                var trt = tx.rectTransform; if(trt.anchorMin != Vector2.zero || trt.anchorMax != Vector2.one) { trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero; }
                if(restyle) {
                    tx.enableAutoSizing = false; tx.fontSize = 13f * K; tx.alignment = TMPro.TextAlignmentOptions.Center;
                    GameFont(tx, sel);   // 원래 게임 글꼴: 고른 칸 = 원래 테두리, 안 고른 칸 = 테두리 없음
                }
                var tc = sel ? Color.white : Hex("#cfd8ff"); if(tx.color != tc) tx.color = tc;
            }
            k++;
        }
        upLastSize = size;
    }
    int upLastSize = -1;
    static readonly Vector3[] upCorners = new Vector3[4];

    void UpdatePageSlides()
    {
        UpdateUpgradeTabs();
        if(Tuning.Get("page_slide", 1f) <= 0f) return;
        foreach(var (name, parent) in SlidePages) {
            string key = parent + "/" + name;
            if(!slidePage.TryGetValue(key, out var go) || go == null) {
                go = GenFindPage(name, parent);
                if(go == null) continue;
                slidePage[key] = go;
                if(name == "Upgrade Ship") RecolorUpgrade(go);
                slideWasOn[go] = go.activeInHierarchy;   // 처음 찾았을 때 이미 켜져 있으면 올리지 않아요
                slideHome[go] = ((RectTransform)go.transform).anchoredPosition;
                continue;
            }
            bool on = go.activeInHierarchy;
            slideWasOn.TryGetValue(go, out bool was);
            if(on && !was) {
                var rt = (RectTransform)go.transform;
                if(slideRun.TryGetValue(go, out var c) && c != null) StopCoroutine(c);
                rt.anchoredPosition = slideHome[go];   // 지난번에 중간에 닫혔어도 제자리에서 시작
                slideRun[go] = StartCoroutine(SlideIn(rt, rt.localScale.x));
                GsKick(go);   // 새로 열린 창 꾸미기 훑기 (GlobalStyleUI)
            } else if(!on && was) {
                if(slideRun.TryGetValue(go, out var c) && c != null) StopCoroutine(c);
                ((RectTransform)go.transform).anchoredPosition = slideHome[go];
            }
            slideWasOn[go] = on;
        }
    }

    // ---- 잠긴 우주선 '잠금 해제 조건' 칸 C (2026-12-02 사용자 "잠금 해제 조건은 지금 있는 거 똑같이, 가이아 행성 클리어 UI 만" → "C 로", 행성 그림 없이)
    //  미리보기 = previews/used/ship_lock3_abc_C선택.png (tools/ui_preview/ship_lock_preview.js C). 자물쇠 · '잠금 해제 조건' 제목은 그대로
    //  칸 up_lockbox 160 × 42 (그림자 3) = 원래 회색 알약(149 × 33, LockText 의 부모) 가운데 + 2px 아래
    //   두 줄 가운데 정렬: "가이아 행성" 13.5 #ffd23f 외곽선 1 (칸 위 + 14.75) / "클리어" 10 #cfd8ff (칸 위 + 29.25)
    //  원래 알약 그림 · 글은 숨기고, 행성 이름은 원래 글(WeaponShopBase: "<행성> 행성 클리어")을 따라 써요. ship_lock_c 0 = 예전
    void UpLockBoxC(Transform row, RectTransform cov)
    {
        bool on = Tuning.Get("ship_lock_c", 1f) > 0f;
        var shop = row.GetComponent<WeaponShopBase>();
        if(shop == null || shop.LockText == null) return;
        var pill = shop.LockText.transform.parent as RectTransform;
        if(pill == null || pill == cov) return;
        var pillImg = pill.GetComponent<Image>();
        if(pillImg != null && pillImg.enabled == on) pillImg.enabled = !on;
        if(shop.LockText.enabled == on) shop.LockText.enabled = !on;
        var box = cov.Find("LockBoxC (remaster)") as RectTransform;
        if(!on) { if(box != null) box.gameObject.SetActive(false); return; }
        if(box == null) {
            MapFont();
            box = Rect("LockBoxC (remaster)", cov, new Vector2(160f * K, 42f * K), Vector2.zero);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            Plate(box, "up_lockbox", 0f, 0f, 160f, 42f, 3f);
            var t1 = PxTextG(box, "", 80f, 14.75f, 13.5f, Hex("#ffd23f"), 1f); t1.name = "Planet";
            PxTextG(box, "클리어", 80f, 29.25f, 10f, Hex("#cfd8ff"), 0f);
        }
        if(!box.gameObject.activeSelf) box.gameObject.SetActive(true);
        // 자리: 원래 알약 가운데 + 2px 아래 (덮개 안 좌표)
        Vector3 c = cov.InverseTransformPoint(pill.TransformPoint(pill.rect.center)) + new Vector3(0f, -2f * K, 0f);
        if((box.localPosition - c).sqrMagnitude > 0.25f) box.localPosition = c;
        // 행성 이름 = 원래 글에서 " 클리어" 를 뺀 것
        string src = shop.LockText.text ?? "";
        string pn = src.EndsWith(" 클리어") ? src.Substring(0, src.Length - 4) : src;
        var tp = box.Find("Planet") as RectTransform;
        var tt = tp != null ? tp.GetComponent<TMPro.TMP_Text>() : null;
        if(tt != null && tt.text != pn) tt.text = pn;
    }
}
