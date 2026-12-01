using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 맞았을 때만 HP 막대 (2026-11-30 사용자: "목숨 항상 표시 말고 적한테 맞았을 때만 표시되고 사라지게" → N2 "HP 막대 좋다")
//  미리보기: previews/new/life_hit3_abcd.gif 의 N2 (tools/art/life_hit3_gif.py)
//  - 평소엔 없어요. 적이 우주선에 닿아 목숨(실드)이 줄면 (InfiniteStage.LoseShield → OnLifeLost)
//    우주선 위에 [HP ▮▮▮▯▯] 가 hit_hp_show 초 보였다가 hit_hp_fade 초 동안 사라지고, 화면 가장자리가 0.6초 붉게 번져요
//  - 칸 = 최대 목숨 (시작 실드 3 + 증강 보너스, 더 많으면 그만큼). 남은 칸 파랑 · 잃은 칸 회색 · 방금 잃은 칸은 하얗게 번쩍하고 떨어져요
//  - 2026-11-30 사용자 "d 로": previews/new/life_n2_abcd.gif 의 d (tools/art/life_n2_gif.py) 와 똑같이
//    GIF 1칸 = 폰 2픽셀 → 미리보기 px = GIF 칸 ÷ 1.5: 'HP' 5.3px #9fd8ff (외곽선 남색) · 칸 4.7 × 4 · 사이 1 · 판 테두리 1 · 판 남색
//    막대 가운데 = 우주선 가운데에서 위로 hit_hp_dy 29 (GIF 44칸)
//  - 실제 화면에서 너무 작아 (shot_req_132) hit_hp_scale 2 배로 그려요 (칸 9.4 × 8 · 'HP' 10.6) · 높이 hit_hp_dy 32
//  - 목숨이 1 개 남으면 (d): 칸이 빨강 #ff5a6a, 0.55~1 로 hit_hp_danger_blinks(3)번 깜빡이고 사라져요 (hit_hp_danger 0 이면 끔, 2026-12-01 예전엔 끝없이)
//  - 옛날 UI 아래 캔버스(underRoot)에 그려서 창이 열리면 창 뒤로 가요. 위쪽 줄의 ❤ 숫자는 top_show_hp 0 이면 숨겨요 (MainTopUI)
public partial class RemasterUI
{
    static int hpBefore, hpAfter, hpMax = 3;
    static float hpHitAt = -99f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void HpResetStatics() { hpHitAt = -99f; hpBefore = hpAfter = 0; hpMax = 3; }

    // InfiniteStage.LoseShield 에서 불러요
    public static void OnLifeLost(int before, int after, int max)
    {
        hpBefore = Mathf.Max(0, before); hpAfter = Mathf.Max(0, after); hpMax = Mathf.Max(1, Mathf.Max(max, before));
        hpHitAt = Time.unscaledTime;
    }

    RectTransform hpBox;
    CanvasGroup hpCg;
    Image hpVig;
    readonly List<Image> hpSegs = new List<Image>();
    readonly List<Image> hpSegHi = new List<Image>();
    readonly List<Vector2> hpSegHome = new List<Vector2>();
    int hpBuiltN = -1;
    bool hpDangerWas;           // 지난 프레임에 목숨 1 개였나 (1 개가 된 순간을 찾아요)
    float hpDangerAt = -99f;    // 목숨 1 개가 된 시각

    void UpdateHitHp()
    {
        if(underRoot == null) return;
        float u = Time.unscaledTime - hpHitAt;
        // 붉은 가장자리 (0.6초)
        if(hpVig == null) {
            var vr = Stretch("HitVignette", underRoot);
            hpVig = vr.gameObject.AddComponent<Image>();
            hpVig.sprite = MapSprite("hp_vignette");
            if(hpVig.sprite != null && hpVig.sprite.border.sqrMagnitude > 0f) { hpVig.type = Image.Type.Sliced; hpVig.pixelsPerUnitMultiplier = 1f; }
            hpVig.raycastTarget = false;
        }
        float va = u >= 0f && u < 0.6f ? (1f - u / 0.6f) * Tuning.Get("hit_vignette", 1f) : 0f;
        hpVig.enabled = va > 0.001f;
        if(hpVig.enabled) hpVig.color = new Color(1f, 1f, 1f, va);

        // HP 막대
        float show = Tuning.Get("hit_hp_show", 2f), fade = Mathf.Max(0.01f, Tuning.Get("hit_hp_fade", 0.4f));
        float a = u < 0f ? 0f : u < 0.12f ? u / 0.12f : u < show ? 1f : Mathf.Clamp01(1f - (u - show) / fade);
        // 목숨 1 개: 빨갛게 깜빡여요 (d). 1 개가 된 순간부터 hit_hp_danger_blinks(3)번만 깜빡이고 사라져요
        //  (2026-12-01 사용자 "HP1 일 때 계속 뜨는데 처음 3번만 뜨고 안 뜨게". 0 = 예전처럼 끝없이)
        var st = InfiniteStage.Instance;
        bool danger = Tuning.Get("hit_hp_danger", 1f) > 0f && st != null && st.IsRunning && st.playerHealth == 1;
        if(danger && !hpDangerWas) hpDangerAt = Time.unscaledTime;
        hpDangerWas = danger;
        if(danger) {
            hpAfter = 1;
            int blinks = Tuning.GetInt("hit_hp_danger_blinks", 3);
            const float w = 9f;                                   // 깜빡임 빠르기 (한 번 = 2π/9 ≈ 0.7초)
            float du = Time.unscaledTime - hpDangerAt, dur = blinks * 2f * Mathf.PI / w;
            if(blinks <= 0) a = Mathf.Max(a, 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * w)));
            else if(du < dur) a = Mathf.Max(a, 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Cos(du * w)));   // 밝게 시작해서 밝게 끝나요
            else a = Mathf.Max(a, Mathf.Clamp01(1f - (du - dur) / fade));                         // 그 뒤 hit_hp_fade 동안 사라짐
        }
        bool on = Tuning.Get("hit_hp", 1f) > 0f && a > 0f;
        var wm = WeaponManager.instance;
        var cam = Camera.main;
        if(!on || wm == null || wm.mainWeapon == null || cam == null) { if(hpBox != null && hpBox.gameObject.activeSelf) hpBox.gameObject.SetActive(false); return; }
        if(hpBox == null || hpBuiltN != hpMax) BuildHitHp(hpMax);
        if(!hpBox.gameObject.activeSelf) hpBox.gameObject.SetActive(true);
        Vector2 sp = cam.WorldToScreenPoint(wm.mainWeapon.transform.position);
        if(RectTransformUtility.ScreenPointToLocalPointInRectangle(underRoot, sp, null, out Vector2 lp))
            hpBox.anchoredPosition = lp + new Vector2(0f, Tuning.Get("hit_hp_dy", 32f) * K);
        // 크기 배율 (2026-11-30 사용자 "HP 바가 너무 작아" — 미리보기 크기는 몬스터 무리에 묻혀 안 읽혔어요 shot_req_132) · 가운데 기준으로 커져요
        float hs = Mathf.Max(0.5f, Tuning.Get("hit_hp_scale", 2f));
        hpBox.localScale = new Vector3(hs, hs, 1f);
        hpCg.alpha = a;
        Color onC = danger || hpAfter <= 1 ? Hex("#ff5a6a") : Hex("#4fd2ff"), offC = Hex("#3c425a"), hiC = danger || hpAfter <= 1 ? Hex("#ffc0c8") : Hex("#c8f5ff");
        for(int k = 0; k < hpSegs.Count; k++) {
            Color c; Vector2 off = Vector2.zero; float sa = 1f; bool hi = false;
            if(k < hpAfter) { c = onC; hi = true; }
            else if(k < hpBefore && u < 0.45f) {
                if(u < 0.12f) c = Color.white;                       // 방금 잃은 칸: 하얗게 번쩍
                else { float v = (u - 0.12f) / 0.33f; c = onC; off = new Vector2(0f, -v * 5.3f) * K; sa = 1f - v; hi = true; }   // 떨어지며 사라짐 (GIF 8칸)
            } else c = offC;
            c.a = sa;
            hpSegs[k].color = c;
            hpSegs[k].rectTransform.anchoredPosition = hpSegHome[k] + off;
            hpSegHi[k].color = hi ? new Color(hiC.r, hiC.g, hiC.b, sa) : Color.clear;
        }
    }

    void BuildHitHp(int n)
    {
        if(hpBox != null) Destroy(hpBox.gameObject);
        hpSegs.Clear(); hpSegHi.Clear(); hpSegHome.Clear();
        hpBuiltN = n;
        const float pad = 1f, gap = 1f, h = 4f, labelW = 8.7f;
        float segW = Mathf.Min(4.7f, (40f - pad * 2f - (n - 1) * gap) / n);   // 칸이 많으면 막대가 40px 을 넘지 않게
        float bgW = pad * 2f + n * segW + (n - 1) * gap, total = labelW + bgW;
        hpBox = new GameObject("HitHp", typeof(RectTransform)).GetComponent<RectTransform>();
        hpBox.SetParent(underRoot, false);
        hpBox.anchorMin = hpBox.anchorMax = hpBox.pivot = new Vector2(0.5f, 0.5f);
        hpBox.sizeDelta = new Vector2(total * K, (h + pad * 2f) * K);   // labelW + 2 는 'HP' 자리
        hpCg = hpBox.gameObject.AddComponent<CanvasGroup>();
        hpCg.blocksRaycasts = false; hpCg.interactable = false;
        var lab = PxText(hpBox, "HP", labelW / 2f, (h + pad * 2f) / 2f, 5.3f, Hex("#9fd8ff"), 1f, Navy);
        lab.raycastTarget = false;
        var bg = Plate(hpBox, "tb_white", labelW, 0f, bgW, h + pad * 2f, 0f); bg.color = Navy;
        for(int k = 0; k < n; k++) {
            float x = labelW + pad + k * (segW + gap);
            var seg = Plate(hpBox, "tb_white", x, pad, segW, h, 0f, "Seg" + k);
            var hi = Plate(seg.transform, "tb_white", 0f, 0f, segW, 0.67f, 0f, "Hi");   // 위 밝은 줄 (GIF 1칸)
            hpSegs.Add(seg); hpSegHi.Add(hi); hpSegHome.Add(seg.rectTransform.anchoredPosition);
        }
        GameFontAll(hpBox);
    }
}
