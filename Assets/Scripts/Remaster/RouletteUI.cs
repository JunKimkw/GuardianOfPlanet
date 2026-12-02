using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 기본총 룰렛 A (2026-11-28 사용자 "A 좋은데 밑에서 올라오는 창이 아니라 증강 뽑기처럼 배경 없이"
//  = previews/used/roulette_A_single.png · tools/ui_preview/roulette_preview.js 의 A)
// 미리보기 px (폰 360 × 780) 그대로. 판 없이 어두운 막 위에:
//  제목 "기본총 룰렛" 22 (y 105) · "스테이지를 깰 때마다 한 번 · 9스테이지까지" 11 #cfd8ff (y 129)
//  기계 rl_machine (24, 150, 312 × 222 — 2026-11-28 206 → 222): 전구 11개 (8, 사이 9, y 161) · 릴 창 rl_window (43, 181, 274 × 130) · 릴 3개 rl_reel (51.5 + 87.7 × i, 189.5, 81.7 × 113)
//   · 가운데 빨간 줄 (y 244.5, 2) · [돌리기!] rl_btn_gold (105, 319, 150 × 32) — 안 누르면 rl_auto_seconds 뒤 저절로
//  멈추면: 결과 띠 (16, 386, 328 × 40) 그림 24 · "탄 +1발!" 16 · 설명 10.5 / 받은 것 판 rl_got (16, 440) — 칩 26 (새 칩은 빛) / [확인] (105, 564, 150 × 42)
// rl_ui_a 0 이면 예전 슬롯머신
public partial class RemasterUI
{
    const float RlCell = 113f / 3f;   // 릴 한 칸 높이 (px)

    // 버튼 글 = 미리보기 .btn (남색 외곽선 2px). 원래 게임 글꼴 외곽선은 15px 글에서 얇아 금색 버튼 위에서 안 보였어요 (2026-11-28 사용자 "돌리기 문구에 테두리가 없어")
    //  굵기 = rl_btn_outline × 글 크기 비율 (15px 이상 1, 13px 0.6): 13px [환생하기] 에선 0.3 이 글자 속까지 덮었어요 (2026-11-28 화면 비교 shot_req_56)
    readonly Dictionary<int, Material> rlBoldMats = new Dictionary<int, Material>();
    void RlBold(TMP_Text t, float mul = 1f)
    {
        if(t == null || t.fontSharedMaterial == null) return;
        float px = t.fontSize / K;
        float w = Tuning.Get("rl_btn_outline", 0.3f) * Mathf.Clamp((px - 10f) / 5f, 0.3f, 1f) * mul;
        int key = Mathf.RoundToInt(w * 1000f);
        if(!rlBoldMats.TryGetValue(key, out var m) || m == null) {
            m = new Material(t.fontSharedMaterial);
            m.EnableKeyword("OUTLINE_ON");
            m.SetColor(ShaderUtilities.ID_OutlineColor, Navy);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, w);
            // 외곽선은 반이 글자 안쪽으로 들어가 흰 글이 가늘어져요 → 글자 면을 그만큼 넓혀요 (shot_req_57)
            m.SetFloat(ShaderUtilities.ID_FaceDilate, w * Tuning.Get("rl_btn_dilate", 0.9f));
            rlBoldMats[key] = m;
        }
        t.fontSharedMaterial = m;
    }

    static string RlDesc(string id)
    {
        switch(id) {
            case "dmg": return "기본총 공격력이 올라가요";
            case "speed": return "기본총이 더 빨리 쏴요";
            case "shot": return "기본총이 한 번에 1발 더";
            case "pierce": return "탄이 적 1마리를 더 뚫어요";
            case "crit": return "치명타가 더 잘 터져요";
            case "jackpot": return "공격력과 연사가 함께!";
            case "dud": return "아쉽지만 조금은 세져요";
        }
        return "";
    }
    static Color RlCol(string id)
    {
        switch(id) {
            case "dmg": return Hex("#ff7a5a");
            case "speed": return Hex("#3aa0ff");
            case "shot": return Hex("#7dff9a");
            case "pierce": return Hex("#ffa21a");
            case "crit": return Hex("#ff5a8a");
            case "jackpot": return Hex("#ffd23f");
            default: return Hex("#8a93b8");
        }
    }
    // 건너뛰기 알림 한 줄: "공격력 +20%" · "대박 (공격력 +40% · 연사 +20%)"
    static string RlOneLine(string id)
    {
        var p = AugmentManager.RouletteName(id).Replace("!", "").Split('\n');
        return p.Length >= 3 ? $"{p[0]} ({p[1]} · {p[2]})" : string.Join(" ", p);
    }
    // 여러 결과 → 오른 능력치 한 줄 "공격력 +40% · 탄 +1" (자리 비운 동안 룰렛, OfflineProgress 알림)
    public string RlSummary(List<string> got) => string.Join(" · ", RlStats(got, null).ConvertAll(r => r.name + " " + r.val));
    // 칩 글 (한 줄): "공격력 +20%"
    static string RlChipText(string id) =>AugmentManager.RouletteName(id).Split('\n')[0] + (id == "jackpot" ? "" : " " + (AugmentManager.RouletteName(id).Split('\n').Length > 1 ? AugmentManager.RouletteName(id).Split('\n')[1] : ""));

    // 그림 하나 (가운데 cx, cy, 크기 s px)
    void RlSym(Transform parent, string id, float cx, float cy, float s, float alpha = 1f)
    {
        if(id == "jackpot") { var t = PxTextG(parent, "7", cx, cy, s * 0.8f, new Color(1f, 0.23f, 0.29f, alpha), 2f); return; }
        var img = PxAt("Sym", parent, cx, cy, s, s).gameObject.AddComponent<Image>();
        img.sprite = Skin(SlotIcon(id)); img.preserveAspect = true; img.raycastTarget = false;
        var c = id == "pierce" && !IconV3On ? new Color(1f, 0.55f, 0.15f) : Color.white; c.a = alpha;   // 예전 흰 화살표만 주황으로 (새 관통 그림은 색이 있어요)
        img.color = img.sprite != null ? c : Color.clear;
    }

    bool ShowRouletteA(string[] ids, string result, Action onDone)
    {
        if(Tuning.Get("rl_ui_a", 1f) <= 0f) return false;
        MapFont();
        var layer = Stretch("Roulette", modalRoot);
        var cv = layer.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = Mathf.RoundToInt(Tuning.Get("aug_pick_sort", 500f));
        layer.gameObject.AddComponent<GraphicRaycaster>();
        var dimRt = Stretch("Dim", layer);
        dimRt.gameObject.AddComponent<Image>().color = new Color(5f / 255f, 7f / 255f, 26f / 255f, 0.62f);
        var fit = layer.gameObject.AddComponent<RemasterWidthFit>();
        var frame = Rect("Frame", layer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = frame; fit.Apply();
        // 판 전체를 rl_sheet_dy 만큼 아래로 (2026-12-02 사용자 "룰렛판을 가운데로 배치되게" — 기계가 위 150 ~ 372 라 화면 위쪽에 몰려 보였어요)
        //  60 = 기계 210 ~ 432 · 다 돌린 뒤 [확인] 624 ~ 666 (아래 메뉴 710 위)
        //  능력치 줄이 많으면 [확인] 이 아래 메뉴(710)에 닿지 않게 덜 내려요 (이번에 늘 수 있는 줄 = 지금 + 2 (대박), 최대 5)
        int rlRows = Mathf.Min(5, Mathf.Max(1, RlStats(new List<string>(RlGotSrc), null).Count) + 2);
        float rlDy = Mathf.Clamp(700f - (440f + RlGotH(rlRows) + 16f + 42f + 3f), 0f, Tuning.Get("rl_sheet_dy", 60f));
        var s = PxBox("Sheet", frame, 0f, rlDy, 360f, 780f);
        openModals++;
        MdHideFor(true);
        Action close = () => {
            if(layer != null) Destroy(layer.gameObject);
            rlDevGot = null;   // [개발] Shift+R 예시는 이 창에서만
            openModals = Mathf.Max(0, openModals - 1);
            MdHideFor(false);
            RefreshHUD();
        };

        PxTextG(s, "기본총 룰렛", 180f, 105f, 22f, Color.white, 2f);
        PxTextG(s, "스테이지를 깰 때마다 한 번 · 9스테이지까지", 180f, 129f, 11f, Hex("#cfd8ff"), 0f);
        // 기계 · 전구
        Plate(s, "rl_machine", 24f, 150f, 312f, 222f, 0f);   // 206 → 222: [돌리기!] 가 기계 안에 들어가게 (2026-11-28 사용자)
        var bulbs = new List<Image>();
        for(int i = 0; i < 11; i++) bulbs.Add(Plate(s, i % 2 == 1 ? "rl_bulb_on" : "rl_bulb_off", 91f + i * 17f, 161f, 8f, 8f, 4f));
        // 릴
        Plate(s, "rl_window", 43f, 181f, 274f, 130f, 0f);
        int n = ids.Length;
        var strips = new RectTransform[3];
        float rw = (274f - 5f - 24f) / 3f;
        for(int r = 0; r < 3; r++) {
            float rx = 51.5f + r * (rw + 6f), ry = 189.5f;
            var reel = Plate(s, "rl_reel", rx, ry, rw, 113f, 0f).rectTransform;
            reel.gameObject.AddComponent<RectMask2D>();
            var strip = PxBox("Strip", reel, 0f, 0f, rw, RlCell * n * 3);
            for(int j = 0; j < n * 3; j++) RlSym(strip, ids[j % n], rw / 2f, RlCell * (j + 0.5f), 32f);
            strips[r] = strip;
            RlSetStrip(strip, 0f, n);
        }
        MtSolid(s, 45.5f, 243.5f, 269f, 2f, Hex("#ff3a4a"));
        // 돌리기!
        var spinImg = Plate(s, "rl_btn_gold", 105f, 319f, 150f, 32f, 4f);
        var spinTx = PxTextG(s, "돌리기!", 180f, 335f, 15f, Color.white, 1.6f);
        RlBold(spinTx, AugBtnOl);   // 굵기 = 증강 화면 버튼과 같게 0.6 (2026-12-02 사용자 "돌리기 선이 너무 굵어")
        bool started = false, finished = false, resultShown = false;
        Action finish = () => { if(finished) return; finished = true; close(); onDone?.Invoke(); };   // [확인] · 건너뛰기 · 저절로 닫힘 중 한 번만
        Action go = null;
        go = () => {
            if(started || layer == null) return;
            started = true;
            spinImg.sprite = MapSprite("ap_btn_gray"); spinTx.text = "돌리기!"; spinTx.color = Hex("#c8d0e6");
            StartCoroutine(RlSpin(ids, result, strips, bulbs, s, finish, () => resultShown = true));
        };
        MdHit(s, 105f, 319f, 150f, 32f, () => go());
        // 지금까지 받은 것 (아직 이번 결과 없이)
        // 결과 띠 자리는 늘 보여요 — 돌리기 전엔 빈 띠만 (2026-11-28 사용자 "결과 띠는 항상 보이게, 안 뽑았을 때 띠만")
        var resEmpty = Plate(s, "rl_res_dud", 16f, 386f, 328f, 40f, 0f); resEmpty.gameObject.name = "ResEmpty";
        GameFontAll(s);
        RlGotPanel(s, null);   // GameFontAll 뒤에 (능력치 판 글 외곽선이 지워졌어요, 2026-12-02)
        // 건너뛰기 (2026-12-02 사용자 "접속 중일 때 룰렛이 좋은데 스킵이 필요할 것 같아 너무 귀찮아") — rl_skip 0 = 없음
        //  오른쪽 위 회색 알약 q_pill_gray (272, 92, 72 × 26 · 제목 줄 가운데 y 105) · "건너뛰기" 11 흰색 외곽선 2 (퀘스트 [모두 받기] 와 같은 알약 · 글)
        //  누르면 돌리기 · 멈춤 연출 없이 결과를 바로 받고 닫아요 + 알림 한 줄 (결과가 이미 보이면 알림 없이 닫기만)
        if(Tuning.Get("rl_skip", 1f) > 0f) {
            const float skW = 72f, skH = 26f, skX = 344f - skW, skY = 92f;
            Plate(s, "q_pill_gray", skX, skY, skW, skH, 4f);
            PxTextG(s, "건너뛰기", skX + skW / 2f, skY + skH / 2f, 11f, Color.white, 2f);
            MdHit(s, skX - 6f, skY - 6f, skW + 12f, skH + 12f, () => {
                if(finished) return;
                bool tell = !resultShown;
                finish();
                if(tell) Toast($"기본총 룰렛 · {RlOneLine(result)}", Color.white, false, 1);
            });
        }
        RlBold(spinTx, AugBtnOl);   // GameFontAll 이 재질을 다시 바꿔서 그 뒤에 (외곽선이 안 보였어요)
        StartCoroutine(RlAuto(spinTx, () => started, () => go()));
        return true;
    }

    IEnumerator RlAuto(TextMeshProUGUI tx, Func<bool> started, Action go)
    {
        float left = Mathf.Max(1f, Tuning.Get("rl_auto_seconds", 5f));
        while(left > 0f) {
            if(tx == null || started()) yield break;
            tx.text = $"돌리기! ({Mathf.CeilToInt(left)})";
            left -= Time.unscaledDeltaTime;
            yield return null;
        }
        if(!started()) go();
    }

    // 띠 위치: pos 가 늘수록 그림이 아래로. 창 가운데 칸 = 2n - (pos mod n)
    static void RlSetStrip(RectTransform strip, float pos, int n)
    {
        float c = 2 * n - Mathf.Repeat(pos, n);
        strip.anchoredPosition = new Vector2(0f, (RlCell * (c + 0.5f) - 113f / 2f) * K);
    }

    // 받은 것 판 → '기본총 능력치' 줄 목록 A (2026-12-02 사용자 "지금까지 뭐 얻은지보다 어떤 능력치 오른지만" → "A 로 해 줘")
    //  미리보기 = previews/used/roulette_low3_abc_A선택.png (tools/ui_preview/roulette_low3_preview.js A). 예전: 돌린 결과마다 색 칩 + 오른쪽 위 노란 합계 한 줄
    //  판 rl_got (16, 440, 328 × h) h = 8 + 16 + 6 + 줄 × 26 + (줄 − 1) × 4 + 10 · 머리 "기본총 능력치" 11 #cfd8ff 외곽선 1 (왼쪽 26, 가운데 y 456)
    //  줄 rl_srow 312 × 26 (24, 470 + k × 30) — 0 이 아닌 능력치만 (공격력 · 연사 · 탄 · 관통 · 치명 순)
    //   그림 17 (가운데 x 42.5) · 이름 11 흰색 외곽선 1 (왼쪽 58) · 합계 13 #ffd23f 외곽선 1 (오른쪽 326)
    //   방금 오른 줄 = rl_srow_up (초록 14%) + 합계 왼쪽 6 에 ▲ rl_tri_up 8 × 6 + 3 + "+20%" 9.5 #7dff9a 외곽선 1 (대박 = 공격력 · 연사 둘 다)
    //  아직 없으면 줄 자리에 "아직 없어요" 10.5 #7d8bb5
    float RlGotPanel(RectTransform s, string add)   // 돌려주는 값 = 판 아래 끝 (px)
    {
        var old = s.Find("Got"); if(old != null) Destroy(old.gameObject);
        var g = PxBox("Got", s, 0f, 0f, 360f, 780f);
        var got = new List<string>(RlGotSrc);
        if(add != null) got.Add(add);
        var st = RlStats(got, add);
        float h = RlGotH(Mathf.Max(1, st.Count));
        Plate(g, "rl_got", 16f, 440f, 328f, h, 0f);
        PxTextG(g, "기본총 능력치", 26f, 456f, 11f, Hex("#cfd8ff"), 1f, TextAlignmentOptions.Left);
        if(st.Count == 0) PxTextG(g, "아직 없어요", 180f, 483f, 10.5f, Hex("#7d8bb5"), 0f);
        for(int k = 0; k < st.Count; k++) {
            var r = st[k]; float y = 470f + k * 30f, cy = y + 13f;
            Plate(g, r.up != null ? "rl_srow_up" : "rl_srow", 24f, y, 312f, 26f, 0f);
            RlSym(g, r.id, 42.5f, cy, 17f);
            PxTextG(g, r.name, 58f, cy, 11f, Color.white, 1f, TextAlignmentOptions.Left);
            float vw = MeasureN(r.val, 13f);
            PxTextG(g, r.val, 326f, cy, 13f, Hex("#ffd23f"), 1f, TextAlignmentOptions.Right);
            if(r.up != null) {
                float ux = 326f - vw - 6f, uw = MeasureN(r.up, 9.5f);
                PxTextG(g, r.up, ux, cy, 9.5f, Hex("#7dff9a"), 1f, TextAlignmentOptions.Right);
                Plate(g, "rl_tri_up", ux - uw - 3f - 8f, cy - 3f, 8f, 6f, 0f);
            }
        }
        // (GameFontAll 은 부르지 않아요 — PxTextG 가 이미 게임 글꼴 + 외곽선, 다시 부르면 외곽선이 지워져요)
        return 440f + h;
    }
    // [개발] Shift+R: 아래 판에만 보여 줄 예시 결과 (실제 받은 결과는 그대로, 창을 닫으면 없어져요)
    List<string> rlDevGot;
    IEnumerable<string> RlGotSrc => rlDevGot != null ? (IEnumerable<string>)rlDevGot : mgr.RouletteResults;
    static readonly string[][] RlDevSets = {
        new[] { "shot", "dmg" },                                              // 2종
        new[] { "shot", "dmg", "pierce", "jackpot" },                         // 4종 (공격력 · 연사 · 탄 · 관통)
        new[] { "shot", "dmg", "pierce", "jackpot", "crit", "speed", "dmg" }, // 5종 모두
    };
    public void DevRouletteSample(int set) { rlDevGot = new List<string>(RlDevSets[Mathf.Clamp(set, 0, RlDevSets.Length - 1)]); }
    static float RlGotH(int rows) => 8f + 16f + 6f + rows * 26f + (rows - 1) * 4f + 10f;

    // 능력치 합계 (0 이 아닌 것만, 표시 순서) + 방금(add) 오른 값
    List<(string id, string name, string val, string up)> RlStats(List<string> got, string add)
    {
        float rd = Tuning.Get("rl_dmg", 0.2f), rs = Tuning.Get("rl_speed", 0.12f), rc = Tuning.Get("rl_crit", 5f);
        float jd = Tuning.Get("rl_jackpot_dmg", 0.4f), js = Tuning.Get("rl_jackpot_speed", 0.2f), dd = Tuning.Get("rl_dud", 0.03f);
        float dmg = 0f, spd = 0f, crit = 0f; int shot = 0, pierce = 0;
        foreach(var id in got) {
            if(id == "dmg") dmg += rd; else if(id == "speed") spd += rs;
            else if(id == "shot") shot++; else if(id == "pierce") pierce++; else if(id == "crit") crit += rc;
            else if(id == "jackpot") { dmg += jd; spd += js; }
            else if(id == "dud") dmg += dd;
        }
        float uD = add == "dmg" ? rd : add == "jackpot" ? jd : add == "dud" ? dd : 0f;
        float uS = add == "speed" ? rs : add == "jackpot" ? js : 0f;
        var L = new List<(string, string, string, string)>();
        if(dmg > 0f) L.Add(("dmg", "공격력", $"+{dmg * 100f:0.#}%", uD > 0f ? $"+{uD * 100f:0.#}%" : null));
        if(spd > 0f) L.Add(("speed", "연사", $"+{spd * 100f:0.#}%", uS > 0f ? $"+{uS * 100f:0.#}%" : null));
        if(shot > 0) L.Add(("shot", "탄", $"+{shot}", add == "shot" ? "+1" : null));
        if(pierce > 0) L.Add(("pierce", "관통", $"+{pierce}", add == "pierce" ? "+1" : null));
        if(crit > 0f) L.Add(("crit", "치명", $"+{crit:0.#}%p", add == "crit" ? $"+{rc:0.#}%p" : null));
        return L;
    }

    // close = 닫고 결과 받기 (한 번만) · onResult = 결과 띠가 보인 순간
    IEnumerator RlSpin(string[] ids, string result, RectTransform[] strips, List<Image> bulbs, RectTransform s, Action close, Action onResult)
    {
        int n = ids.Length;
        var stops = new string[] { result, result, result };
        if(result == "dud") {
            var pool = new List<string>();
            foreach(var id in ids) if(id != "dud" && id != "jackpot") pool.Add(id);
            int a = UnityEngine.Random.Range(0, pool.Count), b = (a + UnityEngine.Random.Range(1, pool.Count)) % pool.Count;
            stops[0] = pool[a]; stops[1] = "dud"; stops[2] = pool[b];
        }
        float total = Mathf.Max(0.8f, Tuning.Get("rl_spin_seconds", 2.2f));
        var dur = new float[] { total * 0.6f, total * 0.8f, total };
        var end = new float[3];
        for(int r = 0; r < 3; r++) { int k = Mathf.Max(0, Array.IndexOf(ids, stops[r])); end[r] = (3 + r) * n + (n - k) % n; }
        float t = 0f, blink = 0f; bool phase = false;
        var on = MapSprite("rl_bulb_on"); var off = MapSprite("rl_bulb_off");
        while(t < total) {
            if(s == null) yield break;
            t += Time.unscaledDeltaTime;
            for(int r = 0; r < 3; r++) { float u = Mathf.Clamp01(t / dur[r]); RlSetStrip(strips[r], end[r] * (1f - Mathf.Pow(1f - u, 3f)), n); }
            blink += Time.unscaledDeltaTime;
            if(blink >= 0.1f) { blink = 0f; phase = !phase; for(int i = 0; i < bulbs.Count; i++) bulbs[i].sprite = (i % 2 == 0) == phase ? on : off; }
            yield return null;
        }
        if(s == null) yield break;
        for(int r = 0; r < 3; r++) {
            RlSetStrip(strips[r], end[r], n);
            // 멈추면 미리보기처럼: 가운데 그림 크게(32 → 44) · 위아래 이웃은 작게(×0.8) 흐리게(0.35) (2026-11-28 화면 비교 shot_req_49)
            int ci = Mathf.RoundToInt(2 * n - Mathf.Repeat(end[r], n));
            for(int j = 0; j < strips[r].childCount; j++) {
                var ch = strips[r].GetChild(j) as RectTransform; var gr = ch.GetComponent<Graphic>();
                if(j == ci) ch.localScale = Vector3.one * (44f / 32f);
                else if(j == ci - 1 || j == ci + 1) { ch.localScale = Vector3.one * 0.8f; if(gr != null) { var c = gr.color; c.a = 0.35f; gr.color = c; } }
            }
        }
        int flashes = result == "jackpot" ? 8 : result == "dud" ? 0 : 3;
        for(int f = 0; f < flashes * 2; f++) {
            if(s == null) yield break;
            foreach(var b in bulbs) b.sprite = f % 2 == 0 ? on : off;
            yield return new WaitForSecondsRealtime(0.09f);
        }
        if(s == null) yield break;
        for(int i = 0; i < bulbs.Count; i++) bulbs[i].sprite = i % 2 == 1 ? on : off;
        // 결과 띠 (16, 370, 328 × 40): 그림 24 · 이름 16 · 설명 10.5 — 가운데 한 덩어리
        string head = RlChipText(result).TrimEnd('!');   // 느낌표 없이 (2026-12-02 사용자 "느낌표는 빼 줘" — 대박도 같이)
        Color hc = result == "dud" ? Hex("#cfd8ff") : result == "jackpot" ? Hex("#ffd23f") : Hex("#7dff9a");
        var empty = s.Find("ResEmpty"); if(empty != null) Destroy(empty.gameObject);
        Plate(s, result == "jackpot" ? "rl_res_jack" : result == "dud" ? "rl_res_dud" : "rl_res_on", 16f, 386f, 328f, 40f, 0f);
        string desc = RlDesc(result);
        float w = 24f + 8f + MeasureG(head, 16f) + 8f + MeasureG(desc, 10.5f), x0 = 180f - w / 2f;
        RlSym(s, result, x0 + 12f, 406f, 24f);
        PxTextG(s, head, x0 + 32f, 406f, 16f, hc, 1.6f, TextAlignmentOptions.Left);
        PxTextG(s, desc, x0 + 32f + MeasureG(head, 16f) + 8f, 406.5f, 10.5f, Hex("#e6efff"), 0f, TextAlignmentOptions.Left);
        float gb = RlGotPanel(s, result);
        // 확인: 미리보기 위 548. 받은 것이 많아 판이 길어지면 판 아래 16 (2026-11-28 화면 비교 shot_req_49: 3줄이면 겹쳤어요)
        float by = Mathf.Max(564f, gb + 16f);
        Plate(s, "ap_btn_green", 105f, by, 150f, 42f, 4f);
        var okTx = PxTextG(s, "확인", 180f, by + 21f, 18f, Color.white, 1.6f);
        MdHit(s, 105f, by, 150f, 42f, () => close());
        // 여기선 GameFontAll 을 부르지 않아요: 판 전체에 다시 걸려 [돌리기!] · 능력치 판 글 외곽선이 지워졌어요 (2026-12-02 사용자 "돌리기 두 개가 좀 달라") — 새 글은 모두 PxTextG
        RlBold(okTx, AugBtnOl);   // [확인] 도 같게 (사용자 "확인 버튼도 너무 굵어")
        onResult?.Invoke();
        // 안 눌러도 rl_ok_seconds 뒤 저절로 닫혀요 — [돌리기! (5)] 처럼 [확인 (4)] (2026-12-02: 켜 둔 채 자리를 비우면 원정이 멈춘 채 [확인] 만 기다렸어요) · 0 = 안 닫힘
        float left = Tuning.Get("rl_ok_seconds", 4f);
        if(left <= 0f) yield break;
        while(left > 0f) {
            if(s == null || okTx == null) yield break;
            okTx.text = $"확인 ({Mathf.CeilToInt(left)})";
            left -= Time.unscaledDeltaTime;
            yield return null;
        }
        if(s != null) close();
    }
}
