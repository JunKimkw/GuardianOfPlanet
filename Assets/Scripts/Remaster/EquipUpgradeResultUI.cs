using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 장비 강화 결과 창 B + 강화 임팩트 (2026-11-28 사용자 "B로 가자" · "강화 임팩트 넣어 줘")
// 미리보기: previews/used/equip_up_result_abc_B선택.png (tools/ui_preview/equip_up_result_preview.js 의 B)
// - 원래 결과 창(Upgrade Panel/UpgradeResult)이 켜지면: 원래 값(성공/실패 · N성 > M성 · 능력치 줄 · 확인)은 그대로 쓰고 모양만 B 로
//   창 판 없이 어두운 바탕 위에 큰 제목 · 큰 아이콘 + 고정 빛줄기 · 별 10 · N성 → M성 · 능력치 2칸 칩 · 확인
// - 임팩트: ① 모으기 (아이콘이 떨리며 빛이 모여요) ② 터짐 (성공 = 흰 번쩍 + 빛줄기 + 반짝이, 실패 = 붉은 번쩍 + 흔들림) ③ 결과 등장 (제목 톡 · 칩 올라옴)
//   빛줄기는 돌지 않아요 (규칙). 화면을 누르면 바로 끝으로. 길이 = upgrade_fx_charge · upgrade_fx_burst · upgrade_fx_reveal, upgrade_fx 0 이면 임팩트 없이 바로
// - 좌표 = 미리보기 px (폭 360, 1px = 3단위), 내용 전체를 화면 세로 가운데에
public partial class RemasterUI
{
    RectTransform erRes, erFrame, erBack, erFront, erSkip;
    bool erWasOn, erBuilt, erSkipNow;
    Coroutine erFx;
    TextMeshProUGUI erTitle, erLevel, erStars, erBtnTx;
    Image erRays, erGlow, erFlash, erBtn;
    CanvasGroup erFrontCg, erStatsCg;
    readonly List<RectTransform> erSparks = new List<RectTransform>();
    float erH = 430f;                 // 내용 높이 (px)
    Vector2 erShake;                  // 흔들림 (px)
    float erIconScale = 1f;           // 아이콘 크기 배율 (임팩트)
    static readonly Regex ErLvRe = new Regex(@"(\d+)\s*성\s*>\s*(\d+)\s*성");

    // UpdateEquipUpB 끝에서 (강화 창이 보일 때)
    void UpdateEquipUpResult()
    {
        if(euPanel == null) return;
        if(erRes == null) { erRes = euPanel.Find("UpgradeResult") as RectTransform; if(erRes == null) return; }
        bool on = erRes.gameObject.activeInHierarchy;
        if(!on) { if(erWasOn) { erWasOn = false; if(erFx != null) { StopCoroutine(erFx); erFx = null; } } return; }
        if(!erBuilt) { ErBuild(); erBuilt = true; }
        if(!erWasOn) {   // 방금 열렸어요 → 임팩트
            erWasOn = true;
            ErRefresh();
            if(erFx != null) StopCoroutine(erFx);
            erFx = StartCoroutine(ErPlay(ErSuccess()));
        }
        ErLayout();
        ErStarImages();
    }

    static void ErCenter(RectTransform rt, float cx, float cy) { rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(cx * K, -cy * K); }
    bool ErSuccess() { var t = erFrame.Find("Title/Text (TMP)"); var tm = t != null ? t.GetComponent<TMP_Text>() : null; return tm == null || tm.text.Contains("성공"); }

    void ErBuild()
    {
        erFrame = erRes.Find("Frame") as RectTransform;
        // 바탕: 남색 어둠 (원래 바탕 그림 색만)
        // 바탕: 원래 그림은 투명한 부분이 있어 뒤 창이 비쳤어요 (2026-11-28 화면 비교) → 단색 그림으로, 진하기는 ErLayout 에서 (upgrade_result_dim)
        var rbg = erRes.GetComponent<Image>(); if(rbg != null) { rbg.sprite = MapSprite("eur_white"); rbg.type = Image.Type.Simple; }
        // 원래 창 판 · 자르기 · 스크롤 끄기 (판을 화면 가득으로 펴서 우리가 자리 잡아요)
        var fi = erFrame.GetComponent<Image>(); if(fi != null) fi.enabled = false;
        foreach(var m in erFrame.GetComponents<RectMask2D>()) m.enabled = false;
        foreach(var m in erFrame.GetComponents<ScrollRect>()) m.enabled = false;
        erFrame.anchorMin = Vector2.zero; erFrame.anchorMax = Vector2.one; erFrame.offsetMin = erFrame.offsetMax = Vector2.zero;
        var tt = erFrame.Find("Title/Text (TMP)"); if(tt != null) tt.GetComponent<TMP_Text>().enabled = false;
        var lv = erFrame.Find("Level"); if(lv != null) lv.GetComponent<TMP_Text>().enabled = false;
        var acc = erFrame.Find("AcceptButton"); if(acc != null) SetCg(Cg(acc.gameObject), false);
        var es = erFrame.Find("Equip Stats") as RectTransform;
        if(es != null) {
            var ei = es.GetComponent<Image>(); if(ei != null) ei.enabled = false;
            foreach(var m in es.GetComponents<RectMask2D>()) m.enabled = false;
            foreach(var m in es.GetComponents<LayoutGroup>()) m.enabled = false;
            foreach(var m in es.GetComponents<ContentSizeFitter>()) m.enabled = false;
            es.anchorMin = Vector2.zero; es.anchorMax = Vector2.one; es.offsetMin = es.offsetMax = Vector2.zero;
            erStatsCg = Cg(es.gameObject);
            foreach(Transform row in es) ErRow(row as RectTransform);
        }
        // 우리 판 두 장: 뒤(빛줄기 · 모이는 빛) · 앞(제목 · 별 · 단계 · 확인 · 번쩍 · 반짝이)
        erBack = new GameObject("ResultBack (remaster)", typeof(RectTransform)).GetComponent<RectTransform>();
        erBack.SetParent(erRes, false); erBack.SetSiblingIndex(erFrame.GetSiblingIndex());
        erFront = new GameObject("ResultFront (remaster)", typeof(RectTransform)).GetComponent<RectTransform>();
        erFront.SetParent(erRes, false); erFront.SetAsLastSibling();
        foreach(var b in new[] { erBack, erFront }) { b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f); b.pivot = new Vector2(0.5f, 0.5f); }
        // 빛줄기 · 모이는 빛: 가운데 (180, 129) 기준으로 커지고 작아져요
        erRays = Plate(erBack, "eur_rays", 80f, 29f, 200f, 200f, 0f); ErCenter(erRays.rectTransform, 180f, 129f);
        erGlow = Plate(erBack, "eu_glow", 106f, 55f, 148f, 148f, 0f); ErCenter(erGlow.rectTransform, 180f, 129f);
        erFrontCg = erFront.gameObject.AddComponent<CanvasGroup>();
        erTitle = PxText(erFront, "", 180f, 20f, 30f, Color.white, 2.4f, Navy); GameFont(erTitle, true);
        erStars = PxText(erFront, "", 180f, 229f, 18f, Color.white, 1f, Navy, TextAlignmentOptions.Center, 300f); erStars.richText = true;
        for(int i = 0; i < 10; i++) {   // 별 그림 (2026-12-03 사용자 "별 아이콘"): 장비 창 · 강화 창과 같은 별 — 글자 별(erStars)은 색 정보만 쓰고 안 보이게 (ErStarImages)
            var rt = new GameObject("ErStar" + i, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(erStars.transform, false); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var im = rt.gameObject.AddComponent<Image>(); im.raycastTarget = false; im.preserveAspect = true; erStImg[i] = im;
        }
        erLevel = PxText(erFront, "", 180f, 253f, 15f, Color.white, 1.6f, Navy); GameFont(erLevel, true);
        erBtn = Plate(erFront, "eur_btn_gold", 105f, 0f, 150f, 42f, 4f);
        erBtnBlue = Plate(erFront, "ap_btn_blue", 105f, 0f, 150f, 42f, 4f);   // 강화 복구 뒤 파란 [확인] (EgApply)
        erBtnBlue.color = new Color(1f, 1f, 1f, 0f);
        erBtnTx = PxText(erFront, "확인", 180f, 21f, 17f, Color.white, 2f, Navy); GameFont(erBtnTx, true); erBtnTx.color = Color.white;
        var hit = PxBox("Ok", erFront, 105f, 0f, 150f, 42f);
        hit.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        erOkBtn = hit.gameObject.AddComponent<Button>();
        erOkBtn.onClick.AddListener(() => {
            if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
            var a = erFrame.Find("AcceptButton"); var ab = a != null ? a.GetComponent<Button>() : null; if(ab != null) ab.onClick.Invoke();
        });
        // 번쩍 (화면 가득) · 반짝이 12개 · 건너뛰기 (누르면 바로 끝)
        var fl = Stretch("Flash", erRes); fl.SetAsLastSibling();
        erFlash = fl.gameObject.AddComponent<Image>(); erFlash.sprite = MapSprite("eur_white"); erFlash.raycastTarget = false; erFlash.color = new Color(1, 1, 1, 0);
        for(int i = 0; i < 12; i++) {
            var sp = Plate(erFront, "eur_spark", 168f, 117f, 24f, 24f, 0f); ErCenter(sp.rectTransform, 180f, 129f);
            sp.color = new Color(1f, 0.85f, 0.3f, 0f); erSparks.Add(sp.rectTransform);
        }
        EgBuild();   // 강화 복구 연출 물건 (보호권으로 지켰을 때만 보여요)
        erSkip = Stretch("Skip", erRes); erSkip.SetAsLastSibling();
        erSkip.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        erSkip.gameObject.AddComponent<Button>().onClick.AddListener(() => erSkipNow = true);
        erSkip.gameObject.SetActive(false);
    }

    // ==== 강화 복구 연출 (보호권으로 지켰을 때) — 2026-12-02 사용자 "강화 실패가 뜨고 0.5초 있다가 (확인 못 누르게) 보호막이 강화하는 느낌 · 위 문구를 파란 '강화 복구' 로"
    //  → "너 입맛대로 멋지게". 미리보기 tools/ui_preview/equip_guard_fx2_preview.js → previews/new/equip_guard_fx2.gif · .png (시간표 그대로, 선형 = CSS linear)
    //  시각 t = 미리보기 초 (실패 결과가 다 나온 때 = 1.2). 결과 px (가운데 아이콘 180 · 129):
    //   ③ 실패 결과 '강화 실패' 빨강 · 지킬 별 흐림 (#ff4f5e88) · 'N성 → N−1성' 빨강 · [확인] 회색 50% 잠김
    //   ④ 1.2~1.45 맥박 eg_pulse 148 (뒤 판) · 흐린 별 떨림 (1.25~1.4, ±14°)
    //   ⑤ 1.45~1.8 파란 번쩍 #5fb0ff .38 (앞 판 아래) · 1.48~ 보호막 eg_dome 160 (1.4 → .96 → 1.02 → 1) · 붉은 빛줄기 사라짐 (1.45~1.7) — 빛기둥 eg_beam · 파란 빛줄기는 12-02 사용자 "빛줄기 같은 건 없애 봐"로 뺐어요 (upgrade_guard_beam 1 = 다시)
    //   ⑥ 1.8~2.32 빛 알갱이 eg_sp 12 × 12개 (반지름 140 → 0, 1.2 → .5배, 3묶음 0.06초 차) · 아이콘 1 → 1.12 → 1 (1.95~2.2) · 물결 eg_wave 2번 (1.85 · 2.0, 1 → 1.6) · 날아가는 빛 eg_fly (2.0~2.23, 아이콘 → 별)
    //   ⑦ 2.2~2.42 별: 흐린 별 사라짐 · 켜진 별 1.7배 #bfe6ff → 1배 #ff5a5a · 별 빛 eg_sglow 34 · 제목 '강화 실패' 납작 → '강화 복구!' #6fb6ff (0 → 1.15 → 1) · 단계 줄 '16성 → 16성' (보호권 문구는 뺐어요)
    //   ⑧ 2.4~2.76 보호막 1 → 1.25 흐려짐 · 빛 알갱이 10개 밖으로 (70 → 125) · [확인] 파랑 ap_btn_blue (.9 → 1.06 → 1)
    //  화면을 누르면 끝으로 — 단 실패 결과가 보이고 upgrade_guard_hold(0.5)초 동안은 무시 · 끝날 때까지 [확인] 못 눌러요 · upgrade_guard_speed 1 (빠르게 하려면 크게)
    bool erGuard; int erGuardK, erGuardN; string erGuardTitle, erGuardLevel, erGuardStars, erGuardFailLevel;
    Image egPulse, egBeam, egDome, egW1, egW2, egFly, egSGlow, egFlashB, erBtnBlue;
    Image egStarOff, egStarOn;   // 복구 연출 별 (2026-12-03 글자 ★ → 별 그림)
    readonly List<Image> egIn = new List<Image>(), egOut = new List<Image>();
    Button erOkBtn;
    Vector2 egStarPx;
    bool egStarsSwapped;
    const float EgStart = 1.2f, EgEnd = 2.8f;
    static readonly Color EgBlue = new Color32(0x6f, 0xb6, 0xff, 0xff);

    void EgBuild()
    {
        egPulse = Plate(erBack, "eg_pulse", 106f, 55f, 148f, 148f, 0f); ErCenter(egPulse.rectTransform, 180f, 129f);
        var fb = Stretch("FlashBlue", erRes); fb.SetSiblingIndex(erFront.GetSiblingIndex());   // 앞 판 아래 (빛기둥 · 보호막 · 글은 위)
        egFlashB = fb.gameObject.AddComponent<Image>(); egFlashB.sprite = MapSprite("eur_white"); egFlashB.raycastTarget = false;
        egBeam = Plate(erFront, "eg_beam", 145f, -40f, 70f, 240f, 0f);
        { var rt = egBeam.rectTransform; rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2(180f * K, 40f * K); }   // 위 가운데 기준 (아래로 늘어나요)
        egDome = Plate(erFront, "eg_dome", 100f, 49f, 160f, 160f, 0f); ErCenter(egDome.rectTransform, 180f, 129f);
        egW1 = Plate(erFront, "eg_wave", 100f, 49f, 160f, 160f, 0f); ErCenter(egW1.rectTransform, 180f, 129f);
        egW2 = Plate(erFront, "eg_wave", 100f, 49f, 160f, 160f, 0f); ErCenter(egW2.rectTransform, 180f, 129f);
        for(int i = 0; i < 12; i++) { var s = Plate(erFront, "eg_sp", 174f, 123f, 12f, 12f, 0f); egIn.Add(s); }
        for(int i = 0; i < 10; i++) { var s = Plate(erFront, "eg_sp", 174f, 123f, 12f, 12f, 0f); egOut.Add(s); }
        egFly = Plate(erFront, "eg_fly", 173f, 122f, 14f, 14f, 10f); ErCenter(egFly.rectTransform, 180f, 129f);
        // 그리는 순서 = 미리보기: 빛기둥 · 보호막 · 물결 · 빛 알갱이 · 날아가는 빛은 제목 · 별 · 단계 글 · 버튼 뒤 (앞 판 맨 앞으로)
        int idx = 0;
        foreach(var g in new Graphic[] { egBeam, egDome, egW1, egW2 }) g.transform.SetSiblingIndex(idx++);
        foreach(var g in egIn) g.transform.SetSiblingIndex(idx++);
        foreach(var g in egOut) g.transform.SetSiblingIndex(idx++);
        egFly.transform.SetSiblingIndex(idx++);
        // 별 (흐린 별 · 켜진 별) 은 별 줄 위, 별 빛은 그 위 (미리보기 s-glow 가 별 위)
        { float ss = ErStarSize(); egStarOff = Plate(erFront, "es_gold", 0f, 0f, ss, ss, 0f, "EgStarOff"); egStarOff.sprite = EuStarSprite();
          egStarOn = Plate(erFront, "es_gold", 0f, 0f, ss, ss, 0f, "EgStarOn"); var pr = EuPrismSprite(); egStarOn.sprite = pr != null ? pr : EuStarSprite(); }
        egSGlow = Plate(erFront, "eg_sglow", 163f, 212f, 34f, 34f, 0f); ErCenter(egSGlow.rectTransform, 180f, 229f);
        EgShow(false);
    }
    void EgShow(bool on)
    {
        foreach(var g in new Graphic[] { egPulse, egFlashB, egBeam, egDome, egW1, egW2, egFly, egSGlow, egStarOff, egStarOn }) if(g != null) g.gameObject.SetActive(on);
        foreach(var g in egIn) g.gameObject.SetActive(on);
        foreach(var g in egOut) g.gameObject.SetActive(on);
    }

    // (시각, 값) 쌍을 선 따라 (CSS linear 와 같게) · 처음보다 앞 = 첫 값 · 끝보다 뒤 = 끝 값
    static float KF(float t, params float[] kv)
    {
        if(t <= kv[0]) return kv[1];
        for(int i = 2; i < kv.Length; i += 2)
            if(t <= kv[i]) return Mathf.Lerp(kv[i - 1], kv[i + 1], (t - kv[i - 2]) / Mathf.Max(1e-5f, kv[i] - kv[i - 2]));
        return kv[kv.Length - 1];
    }
    static void EgA(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }
    static void EgS(Graphic g, float sx, float sy) => g.rectTransform.localScale = new Vector3(sx, sy, 1f);

    // 별 줄 글 (예전 ErRefresh 와 같은 색): m = 지금 성, hi = 밝게 할 별, lost = 잃은 별, lostCol = 잃은 별 색
    // ---- 결과 창 별 그림 (2026-12-03): 장비 창 · 강화 창과 같은 별 (EuStarSprite · 11 ~ 20성 EuPrismSprite)
    //  글자 별 erStars 는 색으로 상태만 알려 줘요 (ErStarsText) → 같은 줄에 그림 10개, 글자는 안 보이게 (canvasRenderer 투명)
    //  색 → 그림: #ffd23f · #fff6a0 금색 / #ff5a5a · #fff6a1 프리즘 / #141a44 빈 칸 (0,0,0,.6) / #ff4f5e88 잃은 별 (1,.31,.37,.53) / #ff4f5e00 안 보임
    //  크기 er_star_size 26 · 사이 er_star_gap 2 (가운데 180, 229 · 별 줄 크기 연출을 같이 따라가요)
    readonly Image[] erStImg = new Image[10];
    string erStSeen;
    static readonly System.Text.RegularExpressions.Regex ErStColRe = new System.Text.RegularExpressions.Regex("<color=(#[0-9a-fA-F]{6,8})>");
    float ErStarSize() => Mathf.Clamp(Tuning.Get("er_star_size", 26f), 10f, 34f);
    float ErStarGap() => Mathf.Clamp(Tuning.Get("er_star_gap", 2f), 0f, 8f);
    float ErStarDy() => Tuning.Get("er_star_dy", 12f);   // 위로 올리기 px (2026-12-03 사용자 "별들 위치 좀 올려 줘")
    void ErStarImages()
    {
        if(erStImg[0] == null || erStars == null) return;
        var base0 = EuStarSprite(); if(base0 == null) return;   // 그림이 없으면 예전 글자 별 그대로
        if(erStars.canvasRenderer.GetAlpha() != 0f) erStars.canvasRenderer.SetAlpha(0f);
        float ss = ErStarSize(), p = ss + ErStarGap();
        string tx = erStars.text ?? "";
        bool changed = tx != erStSeen; erStSeen = tx;
        var ms = changed ? ErStColRe.Matches(tx) : null;
        var prism = EuPrismSprite();
        for(int i = 0; i < 10; i++) {
            var im = erStImg[i]; var rt = im.rectTransform;
            var sd = new Vector2(ss * K, ss * K); if(rt.sizeDelta != sd) rt.sizeDelta = sd;
            var ap = new Vector2((i - 4.5f) * p * K, ErStarDy() * K); if(rt.anchoredPosition != ap) rt.anchoredPosition = ap;
            if(!changed) continue;
            string col = ms != null && i < ms.Count ? ms[i].Groups[1].Value.ToLowerInvariant() : "#141a44";
            Sprite sp = base0; Color c = Color.white;
            switch(col) {
                case "#ff5a5a": case "#fff6a1": sp = prism != null ? prism : base0; c = prism != null ? Color.white : new Color(1f, 0f, 0.085289f, 1f); break;
                case "#141a44": c = new Color(0f, 0f, 0f, 0.6f); break;
                case "#ff4f5e88": c = new Color(1f, 0.31f, 0.37f, 0.53f); break;
                case "#ff4f5e00": c = new Color(1f, 1f, 1f, 0f); break;
            }
            if(im.sprite != sp) im.sprite = sp;
            im.color = c;
        }
        if(egStarOff != null) { var sd = new Vector2(ss * K, ss * K); egStarOff.rectTransform.sizeDelta = sd; egStarOn.rectTransform.sizeDelta = sd; }
    }

    static string ErStarsText(int m, int hi, int lost, string lostCol)
    {
        var sb = new System.Text.StringBuilder();
        for(int i = 0; i < 10; i++) {
            string col = i == hi ? (i < m - 10 ? "#fff6a1" : "#fff6a0") : i == lost ? lostCol : i < m - 10 ? "#ff5a5a" : i < m ? "#ffd23f" : "#141a44";
            sb.Append("<color=").Append(col).Append(">★</color>"); if(i < 9) sb.Append("<space=0.1em>");
        }
        return sb.ToString();
    }

    // 별 k 의 가운데 (결과 px) — 별 줄 글자 자리에서
    Vector2 EgStarCenter(int k)
    {
        if(erStImg[0] != null && k >= 0 && k < 10) {   // 별 그림의 실제 자리 (ErStarImages 가 놓은 곳)
            float p = ErStarSize() + ErStarGap();
            var rt0 = erStImg[k].rectTransform; rt0.anchoredPosition = new Vector2((k - 4.5f) * p * K, ErStarDy() * K);
            var lp0 = erFront.InverseTransformPoint(rt0.position);
            return new Vector2((lp0.x + 540f) / K, (erH * K / 2f - lp0.y) / K);
        }
        erStars.ForceMeshUpdate();
        var ti = erStars.textInfo; int seen = 0;
        for(int i = 0; i < ti.characterCount; i++) {
            var ch = ti.characterInfo[i];
            if(ch.character != '★') continue;
            if(seen++ != k) continue;
            var w = erStars.transform.TransformPoint((ch.bottomLeft + ch.topRight) / 2f);
            var lp = erFront.InverseTransformPoint(w);
            return new Vector2((lp.x + 540f) / K, (erH * K / 2f - lp.y) / K);
        }
        return new Vector2(180f - 90f + k * 20f, 229f);
    }

    // 시각 t 의 모습 (④ ~ ⑧)
    void EgApply(float t)
    {
        EgA(egPulse, KF(t, 1.2f, 0f, 1.3f, 0.55f, 1.38f, 0.1f, 1.45f, 0.6f, 1.6f, 0.25f, 2.05f, 0.7f, 2.3f, 0f));
        { float s = KF(t, 1.2f, 0.6f, 1.3f, 0.8f, 1.45f, 0.85f, 1.6f, 1f, 2.05f, 1.05f, 2.3f, 1.2f); EgS(egPulse, s, s); }
        egFlashB.color = new Color(0.373f, 0.69f, 1f, KF(t, 1.45f, 0f, 1.5f, 0.38f, 1.8f, 0f));
        // 빛기둥 · 파란 빛줄기는 뺐어요 (12-02 사용자 "빛줄기 같은 건 없애 봐") — upgrade_guard_beam 1 이면 다시 켜져요
        bool beamOn = Tuning.Get("upgrade_guard_beam", 0f) > 0f;
        EgA(egBeam, beamOn ? KF(t, 1.42f, 0f, 1.52f, 1f, 1.62f, 1f, 1.85f, 0f) : 0f);
        EgS(egBeam, KF(t, 1.42f, 1f, 1.52f, 1f, 1.62f, 1.25f, 1.85f, 0.4f), KF(t, 1.42f, 0f, 1.52f, 1f));
        EgA(egDome, KF(t, 1.48f, 0f, 1.62f, 1f, 2.4f, 1f, 2.6f, 0f));
        { float s = KF(t, 1.48f, 1.4f, 1.62f, 0.96f, 1.72f, 1.02f, 1.8f, 1f, 2.05f, 1.04f, 2.2f, 1f, 2.4f, 1f, 2.6f, 1.25f); EgS(egDome, s, s); }
        EgA(egW1, KF(t, 1.85f, 0f, 1.87f, 0.9f, 2.2f, 0f)); { float s = KF(t, 1.85f, 1f, 2.2f, 1.6f); EgS(egW1, s, s); }
        EgA(egW2, KF(t, 2.0f, 0f, 2.02f, 0.8f, 2.35f, 0f)); { float s = KF(t, 2.0f, 1f, 2.35f, 1.6f); EgS(egW2, s, s); }
        for(int i = 0; i < egIn.Count; i++) {
            float a = i / 12f * Mathf.PI * 2f + 0.2f, s0 = 1.8f + (i % 3) * 0.06f, f = KF(t, s0, 1f, s0 + 0.24f, 0f);
            EgA(egIn[i], KF(t, s0, 0f, s0 + 0.03f, 1f, s0 + 0.24f, 0.9f, s0 + 0.26f, 0f));
            float sc = KF(t, s0, 1.2f, s0 + 0.24f, 0.5f); EgS(egIn[i], sc, sc);
            ErCenter(egIn[i].rectTransform, 180f + Mathf.Cos(a) * 140f * f, 129f + Mathf.Sin(a) * 140f * f);
        }
        for(int i = 0; i < egOut.Count; i++) {
            float a = i / 10f * Mathf.PI * 2f, r = KF(t, 2.4f, 70f, 2.72f, 125f);
            EgA(egOut[i], KF(t, 2.4f, 0f, 2.42f, 1f, 2.72f, 0f));
            float sc = KF(t, 2.4f, 1f, 2.72f, 0.4f); EgS(egOut[i], sc, sc);
            ErCenter(egOut[i].rectTransform, 180f + Mathf.Cos(a) * r, 129f + Mathf.Sin(a) * r);
        }
        { float f = KF(t, 2.0f, 0f, 2.2f, 1f); var p = Vector2.Lerp(new Vector2(180f, 129f), egStarPx, f);
          EgA(egFly, KF(t, 2.0f, 0f, 2.03f, 1f, 2.2f, 1f, 2.23f, 0f)); float s = KF(t, 2.2f, 1f, 2.23f, 1.6f); EgS(egFly, s, s); ErCenter(egFly.rectTransform, p.x, p.y); }
        erIconScale = KF(t, 1.95f, 1f, 2.05f, 1.12f, 2.2f, 1f);
        { float u = KF(t, 1.45f, 0f, 1.7f, 1f);   // 붉은 빛줄기는 사라져요 (beamOn 이면 예전처럼 파랑으로)
          erRays.color = Color.Lerp(new Color(1f, 0.31f, 0.37f, 0.22f), beamOn ? new Color(0.435f, 0.714f, 1f, 0.33f) : new Color(1f, 0.31f, 0.37f, 0f), u); }
        // 별: 흐린 별 (떨림) → 켜진 별 (톡) · 별 빛
        egStarOff.color = new Color(1f, 0.31f, 0.37f, 0.53f * KF(t, 2.2f, 1f, 2.24f, 0f));
        egStarOff.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -KF(t, 1.25f, 0f, 1.3f, -14f, 1.35f, 12f, 1.4f, 0f));
        { float on = KF(t, 2.2f, 0f, 2.24f, 1f), s = KF(t, 2.2f, 1f, 2.24f, 1.7f, 2.36f, 1f), cu = KF(t, 2.24f, 0f, 2.36f, 1f);
          var c = Color.Lerp(new Color32(0xbf, 0xe6, 0xff, 0xff), EuPrismSprite() != null ? (Color32)Color.white : new Color32(0xff, 0x5a, 0x5a, 0xff), cu); c.a = on; egStarOn.color = c; EgS(egStarOn, s, s); }
        EgA(egSGlow, KF(t, 2.2f, 0f, 2.24f, 1f, 2.45f, 0f)); { float s = KF(t, 2.2f, 0.4f, 2.24f, 1.3f, 2.45f, 1.8f); EgS(egSGlow, s, s); }
        // 제목: '강화 실패' 납작 → '강화 복구!' 파랑 톡
        if(t < 2.28f) {
            erTitle.text = "강화 실패"; var c = Hex("#ff8a8a"); c.a = KF(t, 2.2f, 1f, 2.28f, 0f); erTitle.color = c;
            EgS(erTitle, 1f, KF(t, 2.2f, 1f, 2.28f, 0f));
        } else {
            erTitle.text = erGuardTitle; var c = EgBlue; c.a = KF(t, 2.28f, 0f, 2.34f, 1f); erTitle.color = c;
            EgS(erTitle, KF(t, 2.28f, 1f, 2.34f, 1.15f, 2.42f, 1f), KF(t, 2.28f, 0f, 2.34f, 1.15f, 2.42f, 1f));
        }
        // 단계 줄
        if(t < 2.3f) { erLevel.text = erGuardFailLevel; var c = Hex("#ff8a8a"); c.a = KF(t, 2.24f, 1f, 2.3f, 0f); erLevel.color = c; }
        else { erLevel.text = erGuardLevel; erLevel.color = new Color(1f, 1f, 1f, KF(t, 2.3f, 0f, 2.34f, 1f)); }
        // [확인]: 회색 50% (잠김) → 파랑
        EgA(erBtn, KF(t, 2.6f, 0.5f, 2.7f, 0f));
        EgA(erBtnBlue, KF(t, 2.6f, 0f, 2.68f, 1f)); { float s = KF(t, 2.6f, 0.9f, 2.68f, 1.06f, 2.76f, 1f); EgS(erBtnBlue, s, s); }
        erBtnTx.color = t < 2.6f ? Hex("#c8d0e6") : Color.white;
        // 다 켜진 별은 별 줄 글로 바꿔요 (겹친 별 그림은 끔)
        if(t >= 2.36f && !egStarsSwapped) { egStarsSwapped = true; erStars.text = erGuardStars; egStarOff.gameObject.SetActive(false); egStarOn.gameObject.SetActive(false); }
    }

    // 실패 결과 위에 이어서 (ErPlay 끝 · 건너뛰기 · 임팩트 끔에서)
    IEnumerator EgPlay()
    {
        erSkipNow = false;
        erSkip.gameObject.SetActive(true);   // [확인] 위를 덮어서 끝날 때까지 못 눌러요 · 누르면 끝으로 (처음 hold 초는 무시)
        if(erOkBtn != null) erOkBtn.interactable = false;
        EgShow(true); egStarsSwapped = false;
        egStarPx = EgStarCenter(erGuardK);
        erStars.text = ErStarsText(erGuardN - 1, -1, erGuardK, "#ff4f5e00");   // 잃은 별은 이제 겹친 그림이 (떨리고 · 다시 켜져요)
        ErCenter(egStarOff.rectTransform, egStarPx.x, egStarPx.y); ErCenter(egStarOn.rectTransform, egStarPx.x, egStarPx.y); ErCenter(egSGlow.rectTransform, egStarPx.x, egStarPx.y);
        float hold = Tuning.Get("upgrade_guard_hold", 0.5f), speed = Mathf.Max(0.2f, Tuning.Get("upgrade_guard_speed", 1f));
        for(float t = EgStart; t < EgEnd; t += Time.unscaledDeltaTime * speed) {
            if(erSkipNow) { if(t - EgStart < hold) erSkipNow = false; else break; }
            EgApply(t);
            yield return null;
        }
        EgFinish();
    }
    void EgFinish()
    {
        EgShow(true);
        EgApply(EgEnd);
        EgShow(false);
        erIconScale = 1f;
        erStars.text = erGuardStars;
        erSkip.gameObject.SetActive(false);
        if(erOkBtn != null) erOkBtn.interactable = true;
    }

    // 능력치 칩 하나 (157 × 40): [아이콘 18 · 이름 9px (위) / 값 11.5px + 바뀐 값 (아래)]
    void ErRow(RectTransform row)
    {
        if(row == null) return;
        var bg = row.GetComponent<Image>(); if(bg == null) bg = row.gameObject.AddComponent<Image>();
        bg.sprite = MapSprite("eur_chip"); bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1f; bg.color = Color.white; bg.raycastTarget = false;
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f); row.pivot = new Vector2(0.5f, 0.5f);
        row.sizeDelta = new Vector2(157f * K, 40f * K);
        var usp = row.GetComponent<Upgrade_StatsPrefab>();
        TMP_Text val = usp != null ? usp.StatsNumber : null, label = null;
        foreach(var t in row.GetComponentsInChildren<TMP_Text>(true)) if(t != val) { label = t; break; }
        foreach(Transform c in row) {
            var im = c.GetComponent<Image>(); if(im == null || c.GetComponent<TMP_Text>() != null) continue;
            var rt = (RectTransform)c; rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(18f * K, 18f * K); rt.anchoredPosition = new Vector2(17f * K, 0f); im.preserveAspect = true;
            // 2026-12-03 사용자 "얘도 아이콘 바꿔야지": 강화 창 능력치 C안과 같은 아이콘 (정보 창 IconV3 세트, EuStatIcon)
            // 예전 덧그림(칼 · 화살표, 아이콘의 자식)은 꺼요 — 정보 창 아이콘과 같게 (2026-12-03 사용자 "치명타 피해 아이콘이 달라")
            if(usp != null) { var sp = Skin(EuStatIcon(usp._type)); if(sp != null) { im.sprite = sp; im.color = Color.white; foreach(var ki in im.GetComponentsInChildren<Image>(true)) if(ki != im) ki.enabled = false; } }
            break;
        }
        void Txt(TMP_Text t, float y, float size, Color col, bool outline)
        {
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 0.5f);
            // 글 왼쪽 30 → 34 (2026-12-03 사용자 "아이콘이랑 수치랑 조금 가까워서 조금만 더 오른쪽으로", 아이콘 오른쪽 끝 26 · 사이 8)
            rt.sizeDelta = new Vector2(120f * K, size * 1.5f * K); rt.anchoredPosition = new Vector2(34f * K, -y * K);
            t.enableAutoSizing = false; t.fontSize = size * K; t.alignment = TextAlignmentOptions.MidlineLeft; t.textWrappingMode = TextWrappingModes.NoWrap;
            GameFont(t, outline); t.color = col;
        }
        if(label != null) { Txt(label, 13f, 9f, Hex("#9fb0d8"), false); if(usp != null) label.text = EuStatName(usp._type); }   // 이름도 강화 창과 같게 (공격력 · 치명타 확률 …)
        if(val != null) Txt(val, 27f, 11.5f, Color.white, true);
    }

    // 열릴 때 한 번: 글 · 색 · 별
    void ErRefresh()
    {
        bool ok = ErSuccess();
        erTitle.text = ok ? "강화 성공!" : "강화 실패"; erTitle.color = ok ? Hex("#ffd23f") : Hex("#ff8a8a");
        int n = 0, m = 0;
        var lv = erFrame.Find("Level"); var lt = lv != null ? lv.GetComponent<TMP_Text>() : null;
        if(lt != null) { var mm = ErLvRe.Match(lt.text); if(mm.Success) { int.TryParse(mm.Groups[1].Value, out n); int.TryParse(mm.Groups[2].Value, out m); } }
        erLevel.text = $"{n}성 → {m}성"; erLevel.color = ok ? Color.white : Hex("#ff8a8a");
        // 별: 10성까지 금색, 11~20 성은 빨강으로 다시. 이번에 켜진 별은 밝게, 잃은 별은 흐린 빨강
        int hi = ok && m > 0 ? (m - 1) % 10 : -1, lost = !ok && n > m ? (n - 1) % 10 : -1;
        erStars.text = ErStarsText(m, hi, lost, "#ff4f5e88");
        erBtn.sprite = MapSprite("eur_btn_gold");   // 2026-12-03 사용자 "실패했을 때도 확인 버튼 노란색으로" (예전: 실패 = 회색)
        erRays.color = ok ? new Color(1f, 0.82f, 0.25f, 0.45f) : new Color(1f, 0.31f, 0.37f, 0.22f);
        // 강화 복구 연출 (보호권으로 지켰을 때, EgPlay): 처음엔 떨어진 것처럼 (N성 → N−1성 · 잃은 별 = 겹친 흐린 별 그림), 끝나면 복구
        erGuard = !ok && EnhanceRules.LastGuarded && n > 10;
        EgShow(false);
        EgA(erBtn, 1f); EgA(erBtnBlue, 0f); EgS(erBtnBlue, 1f, 1f); EgS(erTitle, 1f, 1f); erBtnTx.color = Color.white;
        if(erOkBtn != null) erOkBtn.interactable = true;
        if(erGuard) {
            erGuardK = (n - 1) % 10;
            erGuardFailLevel = $"{n}성 → {n - 1}성";
            erGuardTitle = "강화 복구!";
            erGuardLevel = $"{n}성 → {n}성";   // '· 보호권으로 지켰어요 (남은 N장)' 은 뺐어요 (12-02 사용자 "그 문구는 빼 줘")
            erGuardStars = ErStarsText(n, -1, -1, "");
            erGuardN = n;
            erLevel.text = erGuardFailLevel;
            erStars.text = ErStarsText(n - 1, -1, erGuardK, "#ff4f5e88");   // 실패처럼 잃은 별 흐림 (EgPlay 가 그 자리를 겹친 그림 egStarOff 로 바꿔요)
            erBtn.sprite = MapSprite("eur_btn_gray"); EgA(erBtn, 0.5f); erBtnTx.color = Hex("#c8d0e6");   // 잠긴 [확인] = 회색 (비활성 규칙)
            if(erOkBtn != null) erOkBtn.interactable = false;
        }
        // 능력치 바뀐 값 색: 초록 #7dff9a · 빨강 #ff8a8a (원래 green · red)
        var es = erFrame.Find("Equip Stats");
        if(es != null) foreach(var t in es.GetComponentsInChildren<TMP_Text>(true)) {
            string s = t.text;
            string r = s.Replace("<color=\"green\">", "<color=#7DFF9A>").Replace("<color=green>", "<color=#7DFF9A>").Replace("<color=\"red\">", "<color=#FF8A8A>").Replace("<color=red>", "<color=#FF8A8A>");
            if(r != s) t.text = r;
        }
    }

    // 자리: 내용 높이 erH 를 화면 세로 가운데에
    void ErLayout()
    {
        var rbg = erRes.GetComponent<Image>();
        // 미리보기 바탕 = rgba(6,9,30,.75) 위 검정 → #05071a 불투명 (2026-11-28 화면 비교: 0.95 도 뒤 글자가 비쳤어요)
        if(rbg != null) { var dc = new Color(5f / 255f, 7f / 255f, 23f / 255f, Tuning.Get("upgrade_result_dim", 1f)); if(rbg.color != dc) rbg.color = dc; }
        var es = erFrame.Find("Equip Stats") as RectTransform;
        var rows = new List<RectTransform>();
        if(es != null) foreach(Transform r in es) if(r.gameObject.activeSelf) rows.Add((RectTransform)r);
        int nr = (rows.Count + 1) / 2;
        float gridTop = 272f, gridH = nr > 0 ? nr * 40f + (nr - 1) * 6f : 0f, btnTop = gridTop + gridH + 14f;
        erH = btnTop + 42f + 4f;
        var size = new Vector2(1080f, erH * K);
        var pos = erShake * K + new Vector2(0f, 0f);
        foreach(var b in new[] { erBack, erFront }) { if(b.sizeDelta != size) b.sizeDelta = size; if(b.anchoredPosition != pos) b.anchoredPosition = pos; }
        // 확인 버튼 줄
        var br = erBtn.rectTransform; var bp = new Vector2((105f - 4f) * K, -(btnTop - 4f) * K); if(br.anchoredPosition != bp) br.anchoredPosition = bp;
        if(erBtnBlue != null) ErCenter(erBtnBlue.rectTransform, 180f, btnTop + 21f);   // 파란 [확인] (강화 복구) — 가운데 기준으로 톡
        var bt = erBtnTx.rectTransform; var tp = new Vector2(180f * K, -(btnTop + 21f) * K); if(bt.anchoredPosition != tp) bt.anchoredPosition = tp;
        var hit = erFront.Find("Ok") as RectTransform; if(hit != null) { var hp = new Vector2(105f * K, -btnTop * K); if(hit.anchoredPosition != hp) hit.anchoredPosition = hp; }
        // 아이콘 (가운데 180 · 129, 112px)
        var icon = erFrame.Find("Equip Frame") as RectTransform;
        if(icon != null) {
            float s = 112f * K / Mathf.Max(1f, icon.rect.width) * erIconScale;
            if(Mathf.Abs(icon.localScale.x - s) > 0.0005f) icon.localScale = new Vector3(s, s, 1f);
            ErPut(icon, 180f, 129f);
        }
        // 능력치 칩 2칸 (왼쪽 20 · 오른쪽 183, 157 × 40, 사이 6)
        for(int i = 0; i < rows.Count; i++) ErPut(rows[i], (i % 2 == 0 ? 20f : 183f) + 78.5f, gridTop + (i / 2) * 46f + 20f);
    }

    void ErPut(RectTransform rt, float cx, float cy)
    {
        var c = new Vector2(0.5f, 0.5f);
        if(rt.anchorMin != c || rt.anchorMax != c) { rt.anchorMin = c; rt.anchorMax = c; }
        if(rt.pivot != c) rt.pivot = c;
        var wp = erFront.TransformPoint(new Vector3(cx * K - 540f, erH * K / 2f - cy * K, 0f));
        if(((Vector2)rt.position - (Vector2)wp).sqrMagnitude > 1e-4f) rt.position = new Vector3(wp.x, wp.y, rt.position.z);
    }

    IEnumerator ErPlay(bool ok)
    {
        erSkipNow = false;
        bool fx = Tuning.Get("upgrade_fx", 1f) > 0f;
        float tc = Tuning.Get("upgrade_fx_charge", 0.55f), tb = Tuning.Get("upgrade_fx_burst", 0.3f), tr = Tuning.Get("upgrade_fx_reveal", 0.35f);
        var sparkDir = new Vector2[erSparks.Count];
        for(int i = 0; i < sparkDir.Length; i++) { float a = i / (float)sparkDir.Length * Mathf.PI * 2f + 0.26f; sparkDir[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
        void SparkAt(int i, float r, float alpha, float scale)
        {
            var s = erSparks[i]; s.anchoredPosition = new Vector2((180f + sparkDir[i].x * r) * K, -(129f - sparkDir[i].y * r) * K);
            s.localScale = new Vector3(scale, scale, 1f);
            var im = s.GetComponent<Image>(); var col = im.color; col.a = alpha; im.color = col;
        }
        void Final()
        {
            erShake = Vector2.zero; erIconScale = 1f;
            erFrontCg.alpha = 1f; if(erStatsCg != null) { erStatsCg.alpha = 1f; erStatsCg.blocksRaycasts = true; }
            erRays.rectTransform.localScale = Vector3.one; var rc = erRays.color; rc.a = ok ? 0.45f : 0.22f; erRays.color = rc;
            var gc = erGlow.color; gc.a = 0f; erGlow.color = gc;
            erTitle.rectTransform.localScale = Vector3.one; erStars.rectTransform.localScale = Vector3.one;
            erFlash.color = new Color(1, 1, 1, 0);
            for(int i = 0; i < erSparks.Count; i++) SparkAt(i, 0f, 0f, 1f);
            erSkip.gameObject.SetActive(false);
        }
        if(!fx) { Final(); if(erGuard) EgFinish(); erFx = null; yield break; }   // 임팩트 끔: 복구된 모습 바로
        erSkip.gameObject.SetActive(true);
        // 처음 모습: 결과 글 · 칩 · 버튼 숨김, 빛줄기 없음, 아이콘만
        erFrontCg.alpha = 0f; if(erStatsCg != null) { erStatsCg.alpha = 0f; erStatsCg.blocksRaycasts = false; }
        { var rc = erRays.color; rc.a = 0f; erRays.color = rc; }
        erGlow.color = ok ? new Color(1f, 0.85f, 0.35f, 0f) : new Color(1f, 0.45f, 0.45f, 0f);
        // ① 모으기: 아이콘이 점점 세게 떨리고 커져요 · 빛이 모여요 · 반짝이가 안쪽으로
        for(float t = 0f; t < tc && !erSkipNow; t += Time.unscaledDeltaTime) {
            float e = t / tc;
            erIconScale = 0.82f + 0.2f * e;
            float amp = 1f + 4f * e; erShake = new Vector2(Random.Range(-amp, amp), Random.Range(-amp, amp));
            var gc = erGlow.color; gc.a = 0.9f * e; erGlow.color = gc;
            erGlow.rectTransform.localScale = Vector3.one * (1.4f - 0.5f * e);
            for(int i = 0; i < erSparks.Count; i++) SparkAt(i, 150f * (1f - Mathf.Repeat(e * 1.5f + i * 0.08f, 1f)), 0.8f * e, 0.6f);
            yield return null;
        }
        if(erSkipNow) { Final(); if(erGuard) yield return EgPlay(); erFx = null; yield break; }   // 건너뛰어도 복구 연출은 (처음 0.5초는 못 넘겨요)
        // ② 터짐: 번쩍 · 빛줄기 펼침 · 반짝이 밖으로 (실패 = 붉은 번쩍 + 흔들림)
        if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
        for(float t = 0f; t < tb && !erSkipNow; t += Time.unscaledDeltaTime) {
            float e = t / tb, o = 1f - (1f - e) * (1f - e);
            erFlash.color = ok ? new Color(1f, 1f, 0.92f, 0.85f * (1f - e)) : new Color(1f, 0.25f, 0.3f, 0.55f * (1f - e));
            erIconScale = ok ? Mathf.Lerp(1.18f, 1f, o) : Mathf.Lerp(0.9f, 1f, o);
            erShake = ok ? Vector2.zero : new Vector2(Mathf.Sin(t * 90f) * 7f * (1f - e), Mathf.Cos(t * 70f) * 3f * (1f - e));
            erRays.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, o);
            var rc = erRays.color; rc.a = (ok ? 0.45f : 0.22f) * o; erRays.color = rc;
            var gc = erGlow.color; gc.a = 0.9f * (1f - e); erGlow.color = gc;
            for(int i = 0; i < erSparks.Count; i++) SparkAt(i, ok ? 30f + 150f * o : 0f, ok ? 1f - e : 0f, ok ? 1f : 0f);
            yield return null;
        }
        if(erSkipNow) { Final(); if(erGuard) yield return EgPlay(); erFx = null; yield break; }   // 건너뛰어도 복구 연출은 (처음 0.5초는 못 넘겨요)
        erShake = Vector2.zero; erIconScale = 1f; erFlash.color = new Color(1, 1, 1, 0);
        for(int i = 0; i < erSparks.Count; i++) SparkAt(i, 0f, 0f, 1f);
        // ③ 결과 등장: 제목 톡 (크게 → 제자리) · 별 톡 · 칩 · 버튼 나타나요
        for(float t = 0f; t < tr && !erSkipNow; t += Time.unscaledDeltaTime) {
            float e = t / tr, back = 1f + 2.2f * Mathf.Pow(e - 1f, 3f) + 1.2f * Mathf.Pow(e - 1f, 2f);   // 조금 넘쳤다 돌아오는 곡선
            erFrontCg.alpha = Mathf.Clamp01(e * 2f);
            erTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, back);
            erStars.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, Mathf.Clamp01(e * 1.5f));
            if(erStatsCg != null) erStatsCg.alpha = Mathf.Clamp01(e * 1.6f - 0.3f);
            yield return null;
        }
        Final();
        if(erGuard) yield return EgPlay();   // 강화 복구 연출 (보호권으로 지켰을 때)
        erFx = null;
    }
}
