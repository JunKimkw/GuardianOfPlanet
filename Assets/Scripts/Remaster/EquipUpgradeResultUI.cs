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
        erLevel = PxText(erFront, "", 180f, 253f, 15f, Color.white, 1.6f, Navy); GameFont(erLevel, true);
        erBtn = Plate(erFront, "eur_btn_gold", 105f, 0f, 150f, 42f, 4f);
        erBtnTx = PxText(erFront, "확인", 180f, 21f, 17f, Color.white, 2f, Navy); GameFont(erBtnTx, true); erBtnTx.color = Color.white;
        var hit = PxBox("Ok", erFront, 105f, 0f, 150f, 42f);
        hit.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        hit.gameObject.AddComponent<Button>().onClick.AddListener(() => {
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
        erSkip = Stretch("Skip", erRes); erSkip.SetAsLastSibling();
        erSkip.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
        erSkip.gameObject.AddComponent<Button>().onClick.AddListener(() => erSkipNow = true);
        erSkip.gameObject.SetActive(false);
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
            break;
        }
        void Txt(TMP_Text t, float y, float size, Color col, bool outline)
        {
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(124f * K, size * 1.5f * K); rt.anchoredPosition = new Vector2(30f * K, -y * K);
            t.enableAutoSizing = false; t.fontSize = size * K; t.alignment = TextAlignmentOptions.MidlineLeft; t.textWrappingMode = TextWrappingModes.NoWrap;
            GameFont(t, outline); t.color = col;
        }
        if(label != null) Txt(label, 13f, 9f, Hex("#9fb0d8"), false);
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
        var sb = new System.Text.StringBuilder();
        for(int i = 0; i < 10; i++) {
            string col = i == hi ? "#fff6a0" : i == lost ? "#ff4f5e88" : i < m - 10 ? "#ff5a5a" : i < m ? "#ffd23f" : "#141a44";
            sb.Append("<color=").Append(col).Append(">★</color>"); if(i < 9) sb.Append("<space=0.1em>");
        }
        erStars.text = sb.ToString();
        erBtn.sprite = MapSprite(ok ? "eur_btn_gold" : "eur_btn_gray");
        erRays.color = ok ? new Color(1f, 0.82f, 0.25f, 0.45f) : new Color(1f, 0.31f, 0.37f, 0.22f);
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
        if(!fx) { Final(); erFx = null; yield break; }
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
        if(erSkipNow) { Final(); erFx = null; yield break; }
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
        if(erSkipNow) { Final(); erFx = null; yield break; }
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
        erFx = null;
    }
}
