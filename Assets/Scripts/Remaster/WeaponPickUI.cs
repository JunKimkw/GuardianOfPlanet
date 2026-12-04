using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 새 무기 고르기 창 B '우주선 미리보기' (2026-12-04 사용자: "새 무기! (25스테이지)" 창 "UI 바꿔줘" → B, "앞 쌍발총 뒤 폭격기 문구는 없애줘")
//  레이아웃 = Resources/UIGen/weapon_pick.json (tools/ui_preview/export_layout.js weapon_pick "weaponPick(true)" · 미리보기 ui_proposals.js weaponPick)
//  비교용 previews/used/weapon_pick_B_single.png (tools/ui_preview/weapon_pick_single.js)
//  미리보기 값 (px, 폰 360×780 · 1px = 3단위):
//   | 요소 | 자리 · 크기 | 색 · 글자 |
//   | 제목 title | 가운데, 위 84 | 26 흰색 |   | 설명 sub | 위 122 | 13 #cfd8ff (몇 스테이지 · 어디에 다는지) |
//   | 원 ring | 70, 142, 220×220 | #2c3570→#1a1f44 |   | 우주선 ship | 92, 164, 176×176 = 그림 88칸 × 2 (픽셀 2배) |
//   | 무기 설명 desc | 위 376 | 13 #cfd8ff |
//   | 카드 c0~c2 | 14 + j×113.33, 404, 105.33×118 · 띠 bar(무기 색) · 고른 테 sel #ffd23f · 아이콘 icon 46칸 자리(그림 1배) · 이름 14 · Lv 12 #ffe14a |
//   | [장착] ok | 105, 546, 150×50 초록 |   | 시간 막대 tfill | 70, 610, 220×6 #ffd23f · 글 tleft 11 #9fb0d8 |
//  우주선 = 지금 진화 단계 그림 + 지금 단 무기 + 고른 무기를 그 칸 자리에 (PixelShip 과 같은 그림 · 같은 대칭 자리)
//  카드를 누르면 고르기 · [장착] 또는 weapon_pick_auto 초 뒤 고른 카드로. weapon_pick_new 0 = 예전 막대 창
public partial class RemasterUI
{
    // 무기 하는 일 (한 줄, 실제 무기 코드 Mugi/Weapon 기준 · 12-04 사용자 "총에 대한 설명도 바꾸자") · 카드 띠 색
    static string WeaponBlurb(SideWeapon w)
    {
        switch(w) {
            case SideWeapon.DoubleGun: return "두 총구가 따로 조준해 쉬지 않고 쏴요";
            case SideWeapon.Bomber: return "적이 가장 많이 모인 곳에 폭탄을 던져요";
            case SideWeapon.TrackingGun: return "적을 록온해 미사일을 한꺼번에 쏴요";
            case SideWeapon.Poison: return "사방으로 독탄을 뿌려 독 지대를 깔아요";
            case SideWeapon.Orbital: return "우주선 둘레를 도는 드론이 가까운 적을 쏴요";
            case SideWeapon.Lazer: return "빙글 돌며 닿는 적을 계속 공격해요";
            case SideWeapon.StrLaser: return "적이 모인 곳에 블랙홀을 열어 빨아들여요";
            case SideWeapon.Sniper: return "조준한 뒤 늘 치명타인 한 발을 쏴요";
            case SideWeapon.BounceGun: return "맞히면 다음 적으로 튕겨 가는 탄";
            case SideWeapon.Meteor: return "경고 원을 띄우고 하늘에서 운석을 떨어뜨려요";
        }
        return "";
    }
    static Color WeaponColor(SideWeapon w)
    {
        string h;
        switch(w) {
            case SideWeapon.DoubleGun: h = "#6fb6ff"; break;
            case SideWeapon.Bomber: h = "#ff9a3a"; break;
            case SideWeapon.TrackingGun: h = "#ff8a8a"; break;
            case SideWeapon.Poison: h = "#7dff9a"; break;
            case SideWeapon.Orbital: h = "#cfd8ff"; break;
            case SideWeapon.Lazer: h = "#5fdcff"; break;
            case SideWeapon.StrLaser: h = "#c08bff"; break;
            case SideWeapon.Sniper: h = "#ffd23f"; break;
            case SideWeapon.BounceGun: h = "#b8ee4a"; break;
            case SideWeapon.Meteor: h = "#ffb347"; break;
            default: h = "#ffffff"; break;
        }
        ColorUtility.TryParseHtmlString(h, out var c);
        return c;
    }
    // 칸 → 우주선에 다는 자리 (PixelShip 과 같아요)
    public static string MountWhere(int slot) => slot == 0 ? "우주선 코 옆 양쪽" : slot == 1 ? "날개 뒤쪽 양쪽" : slot == 2 ? "등 가운데" : "";

    GenView wpView;
    readonly Image[] wpShip = new Image[5];   // 불꽃 · 우주선 · 부품 3

    // 새 창으로 띄웠으면 true (레이아웃이 없거나 꺼져 있으면 false → 예전 창)
    bool ShowWeaponPickB(string title, string sub, List<SideWeapon> options, Action<SideWeapon> onPick, int slot)
    {
        if(Tuning.Get("weapon_pick_new", 1f) <= 0f || options == null || options.Count == 0) return false;
        var v = GenBuild("weapon_pick", "WeaponPick", true, null, new Color(5f / 255f, 8f / 255f, 20f / 255f, 0.78f));
        if(v == null) return false;
        wpView = v;
        openModals++;   // 다른 창(증강 뽑기 등)이 이 창이 닫힐 때까지 기다리게 (예전 OpenModal 과 같이)
        int n = Mathf.Min(3, options.Count);

        GenText(v, "title", string.IsNullOrEmpty(title) ? "새 무기" : title);
        GenText(v, "sub", sub ?? "");
        GenShow(v, "sub", !string.IsNullOrEmpty(sub));
        GenShow(v, "ship", false);   // 빈 자리 칸 (그림은 아래에서)

        // 카드 수가 3장보다 적으면 가운데로 모아요
        float shift = (3 - n) * 113.33f / 2f;
        for(int j = 0; j < 3; j++) {
            string ck = "c" + j;
            if(j >= n) { GenShow(v, ck, false); continue; }
            if(shift != 0f && v.objs.TryGetValue(ck, out var lst)) {
                foreach(var g in lst) if(g != null) ((RectTransform)g.transform).anchoredPosition += new Vector2(shift * K, 0f);
                foreach(var key in new List<string>(v.rects.Keys))
                    if(key == ck || key.StartsWith(ck + ".")) { var r = v.rects[key]; v.rects[key] = new UnityEngine.Rect(r.x + shift, r.y, r.width, r.height); }
            }
            var w = options[j];
            GenTextFit(v, ck + ".name", AugmentDefs.WeaponName(w), 96f);
            GenText(v, ck + ".lv", "Lv." + mgr.WeaponLevel(w));
            if(v.objs.TryGetValue(ck + ".bar", out var bl)) foreach(var g in bl) { var im = g != null ? g.GetComponent<Image>() : null; if(im != null) im.color = WeaponColor(w); }
            GenShow(v, ck + ".icon", false);
            var icon = Resources.Load<Sprite>("PixelShip/icon_" + PixelShip.WeaponKey(w));
            if(icon != null && v.rects.TryGetValue(ck + ".icon", out var ir)) {
                var img = PxAt("WpIcon" + j, v.box, ir.x + ir.width / 2f, ir.y + ir.height / 2f, icon.rect.width, icon.rect.height).gameObject.AddComponent<Image>();
                img.sprite = icon; img.raycastTarget = false;
            }
        }

        // 우주선 (불꽃 · 몸 · 부품 3): 그림 한 칸 = 2px
        for(int i = 0; i < wpShip.Length; i++) wpShip[i] = null;
        if(v.rects.TryGetValue("ship", out var sr)) {
            float cx = sr.x + sr.width / 2f, cy = sr.y + sr.height / 2f;
            for(int i = 0; i < wpShip.Length; i++) {
                var im = PxAt("WpShip" + i, v.box, cx, cy, 176f, 176f).gameObject.AddComponent<Image>();
                im.raycastTarget = false; im.enabled = false;
                wpShip[i] = im;
            }
        }

        int sel = 0;
        bool done = false;
        float left = Tuning.Get("weapon_pick_auto", 30f);
        Action refresh = () => {
            for(int j = 0; j < n; j++) GenShow(v, "c" + j + ".sel", j == sel);
            GenText(v, "desc", WeaponBlurb(options[sel]));
            WpShipDraw(options[sel], slot);
        };
        Action pick = () => {
            if(done) return;
            done = true;
            openModals = Mathf.Max(0, openModals - 1);
            GenClose(v);
            if(wpView == v) wpView = null;
            RefreshHUD();
            onPick?.Invoke(options[sel]);
        };
        for(int j = 0; j < n; j++) { int jj = j; GenHit(v, "c" + j, () => { sel = jj; refresh(); }); }
        GenHit(v, "ok", () => pick());
        refresh();

        // 시간 막대 (0 = 자동 고르기 없음 → 막대 · 글 숨김)
        RectTransform fill = null; float fillW = 0f;
        if(v.objs.TryGetValue("tfill", out var fl) && fl.Count > 0 && fl[0] != null) { fill = (RectTransform)fl[0].transform; fillW = fill.sizeDelta.x; }
        if(left <= 0f) { GenShow(v, "tfill", false); GenShow(v, "tleft", false); }
        else StartCoroutine(WpTimer(v, left, fill, fillW, () => done, pick));
        return true;
    }

    IEnumerator WpTimer(GenView v, float total, RectTransform fill, float fillW, Func<bool> isDone, Action pick)
    {
        float t = total;
        while(!isDone() && v.layer != null) {
            t -= Time.unscaledDeltaTime;   // 고르는 동안 게임이 멈춰 있어서 실제 시간으로
            if(fill != null) fill.sizeDelta = new Vector2(fillW * Mathf.Clamp01(t / total), fill.sizeDelta.y);   // 왼쪽 위 기준이라 오른쪽부터 줄어요
            GenText(v, "tleft", Mathf.Max(0, Mathf.CeilToInt(t)) + "초 뒤 자동으로 골라요");
            if(t <= 0f) { pick(); yield break; }
            yield return null;
        }
    }

    // 우주선 그림: 지금 진화 단계 + 지금 단 무기 + 고른 무기를 그 칸 자리에
    void WpShipDraw(SideWeapon chosen, int slot)
    {
        if(wpShip[0] == null) return;
        PixelShip.UiSprites(out var ship, out var flame, out _);
        var m = new SideWeapon[3];
        if(mgr != null) mgr.ShipMounts(m); else m[0] = m[1] = m[2] = SideWeapon.None;
        for(int i = 0; i < 3; i++) if(m[i] == chosen) m[i] = SideWeapon.None;   // 같은 무기가 두 자리에 안 나오게
        if(slot >= 0 && slot < 3) m[slot] = chosen;
        Set(wpShip[0], flame); Set(wpShip[1], ship);
        for(int i = 0; i < 3; i++) Set(wpShip[2 + i], m[i] != SideWeapon.None ? PixelShip.MountSprite(m[i], i) : null);

        void Set(Image im, Sprite s) { im.sprite = s; im.enabled = s != null; }
    }
}
