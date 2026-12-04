using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 게임 전체 공통 모양 (2026-11-28 사용자: "게임에 있는 모든 스크롤을 방금 적용한 것처럼 해 줘 (버튼 가리는 그런 거 다 신경 써 줘), 모든 닫기 버튼을 회색 닫기 버튼으로")
// 1) 스크롤: 모든 ScrollRect 의 보는 칸(viewport) 끝을 부드럽게 흐려요 (RectMask2D softness = scroll_fade, 기본 30 단위)
//    - 보는 칸은 넓히지 않아요 → 위 탭·버튼을 덮지 않아요 (흐림은 보는 칸 안쪽에서만)
//    - 처음 열었을 때 첫 줄·끝 줄이 흐려지지 않게, 내용이 정렬 묶음(LayoutGroup)이면 그 방향 안쪽 여백을 흐림 폭 이상으로 (원래 여백이 크면 그대로)
//    - 이미 흐림이 있는 칸(증강·도감 등 우리가 직접 만든 칸)과 너무 작은 칸은 건드리지 않아요
// 2) 닫기: 원래 게임 창의 빨간 동그라미 ✕ (닫기 아이콘 Icon_Close01·02 · closeIcon 을 가진 버튼) → 공통 회색 ✕ 그림 (ex_close)
//    - 버튼 판 그림을 ex_close 로 바꾸고 안의 닫기 아이콘은 숨겨요. 누르는 기능은 원래 그대로
// - 장면이 켜질 때와 그 뒤 5초마다 새로 생긴 것만 (한 번 바꾼 건 다시 안 건드려요). global_style 0 이면 꺼요 (이미 바꾼 건 그대로)
public partial class RemasterUI
{
    float gsNext;
    readonly HashSet<int> gsDone = new HashSet<int>();

    // 창이 열리면 곧 한 번 훑어요 (닫기 ✕ 회색 · 스크롤 흐림 · 숫자 사이) — UpdatePageSlides 가 불러요
    //  (2026-12-04 렉 투어: 창마다 장면 전체를 훑어 9ms → 그 창 안만 훑어요)
    readonly List<GameObject> gsKickPages = new List<GameObject>();
    float gsKickAt;
    void GsKick(GameObject page) { if(page == null) return; if(!gsKickPages.Contains(page)) gsKickPages.Add(page); gsKickAt = Time.unscaledTime + 0.3f; }
    void GsKickRun()
    {
        if(gsKickPages.Count == 0 || Time.unscaledTime < gsKickAt) return;
        var pages = gsKickPages.ToArray(); gsKickPages.Clear();
        if(Tuning.Get("global_style", 1f) <= 0f) return;
        float fade = Tuning.Get("scroll_fade", 30f), v = NlValue;
        var close = MapSprite("ex_close");
        foreach(var pg in pages) {
            if(pg == null) continue;
            foreach(var t in pg.GetComponentsInChildren<TMP_Text>(true)) { NsAttach(t); if(NsIsMiwon(t.font)) NlApply(t, v); }
            foreach(var sr in pg.GetComponentsInChildren<ScrollRect>(true)) if(sr != null && gsDone.Add(sr.GetInstanceID())) GsFadeScroll(sr, fade);
            if(close == null) continue;
            foreach(var img in pg.GetComponentsInChildren<Image>(true)) {
                if(img == null || img.sprite == null) continue;
                string n = img.sprite.name;
                if(!(n.StartsWith("Icon_Close") || n == "closeIcon") || !gsDone.Add(img.GetInstanceID())) continue;
                GsGrayClose(img, close);
            }
        }
    }
    void UpdateGlobalStyle()
    {
        NsTick();   // 숫자 사이 넓히기 (매 프레임: 새로 그려진 미원 글자)
        GsKickRun();
        if(Time.unscaledTime < gsNext) return;
        gsNext = Time.unscaledTime + Tuning.Get("gs_scan_sec", 20f);   // 렉 줄이기 (2026-12-04: 5초마다 34ms) → 20초 + 창이 열릴 때 (GsKick) · 켜진 것만 훑어요
        NsScan();
        if(Tuning.Get("global_style", 1f) <= 0f) return;
        MapFont();
        float fade = Tuning.Get("scroll_fade", 30f);
        foreach(var sr in FindObjectsByType<ScrollRect>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
            if(sr == null || !gsDone.Add(sr.GetInstanceID())) continue;
            GsFadeScroll(sr, fade);
        }
        var close = MapSprite("ex_close");
        if(close == null) return;
        foreach(var img in FindObjectsByType<Image>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
            if(img == null || img.sprite == null) continue;
            string n = img.sprite.name;
            if(!(n.StartsWith("Icon_Close") || n == "closeIcon")) continue;
            if(!gsDone.Add(img.GetInstanceID())) continue;
            GsGrayClose(img, close);
        }
    }

    void GsFadeScroll(ScrollRect sr, float fade)
    {
        var view = sr.viewport != null ? sr.viewport : sr.transform as RectTransform;
        if(view == null) return;
        var rm = view.GetComponent<RectMask2D>();
        if(rm != null && rm.softness != Vector2Int.zero) return;   // 이미 흐림이 있어요 (우리가 만든 칸)
        bool vert = sr.vertical, hor = sr.horizontal && !sr.vertical;
        float size = vert ? view.rect.height : view.rect.width;
        if(size > 0f && size < fade * 4f) return;   // 너무 작은 칸
        if(rm == null) rm = view.gameObject.AddComponent<RectMask2D>();   // 원래 Mask(그림 모양 자르기)가 있으면 둘 다 써요
        int f = Mathf.RoundToInt(fade);
        rm.softness = vert ? new Vector2Int(0, f) : hor ? new Vector2Int(f, 0) : new Vector2Int(f, f);
        // 첫 줄·끝 줄이 흐려지지 않게 안쪽 여백
        var lg = sr.content != null ? sr.content.GetComponent<LayoutGroup>() : null;
        if(lg != null) {
            // 원래 여백이 흐림 폭보다 작을 때만 모자란 만큼 채워요 (2026-11-28 사용자: 장비 가방 맨 위 여백이 너무 커요 — 원래 30 + 흐림 30 이 쌓였어요)
            if(vert) { lg.padding.top = Mathf.Max(lg.padding.top, f); lg.padding.bottom = Mathf.Max(lg.padding.bottom, f); }
            else if(hor) { lg.padding.left = Mathf.Max(lg.padding.left, f); lg.padding.right = Mathf.Max(lg.padding.right, f); }
            LayoutRebuilder.MarkLayoutForRebuild(sr.content);
        }
    }

    static void GsGrayClose(Image icon, Sprite close)
    {
        // 닫기 버튼 = 아이콘을 가진 가까운 Button (2 단계 위까지)
        Transform t = icon.transform; Button btn = null;
        for(int i = 0; i < 3 && t != null; i++, t = t.parent) { btn = t.GetComponent<Button>(); if(btn != null) break; }
        var plate = btn != null ? btn.GetComponent<Image>() : null;
        if(plate != null && plate != icon) {
            if(plate.sprite == close) { icon.enabled = false; return; }
            plate.sprite = close; plate.type = Image.Type.Simple; plate.preserveAspect = true; plate.color = Color.white;
            plate.rectTransform.localScale *= 1.2f;   // 그림자 여백(4/38) 만큼 보이는 판이 작아져서 원래 크기에 맞춰요
            // 판 아래 닫기 아이콘·테두리는 숨겨요
            foreach(var im in plate.GetComponentsInChildren<Image>(true)) {
                if(im == plate || im.sprite == null) continue;
                string n = im.sprite.name;
                if(n.StartsWith("Icon_Close") || n == "closeIcon") im.enabled = false;
            }
        } else {
            // 판이 없는 닫기(아이콘만 있는 버튼): 아이콘 자리에 회색 ✕
            icon.sprite = close; icon.type = Image.Type.Simple; icon.preserveAspect = true; icon.color = Color.white;
        }
    }

    // ---- Claude 의 스크린샷 요청 (에디터만): Tuning/tuning.txt 의 shot_request 가 바뀌면 previews/shots/shot_req_<번호>.png
    //  (에디터는 tuning.txt 를 1초마다 다시 읽어요. 플레이를 시작할 때의 값은 기준으로만 쓰고 찍지 않아요)
    float shotReqSeen = float.NaN;
    void UpdateShotRequest()
    {
#if UNITY_EDITOR
        float v = Tuning.Get("shot_request", 0f);
        if(float.IsNaN(shotReqSeen)) { shotReqSeen = v; return; }
        if(v == shotReqSeen) return;
        shotReqSeen = v;
        DevTools.ScreenshotNamed("shot_req_" + Mathf.RoundToInt(v));
#endif
    }

    // ---- 미리보기와 같은 글꼴로 글자 (2026-11-28 규칙: 미리보기 글꼴 = 원래 게임 글꼴 Miwon = GameFont)
    //  PxText 는 주아(MapFont)라서 미리보기와 달라요. 새로 만드는 창의 글자는 이걸 써요
    TextMeshProUGUI PxTextG(Transform parent, string text, float cx, float cy, float size, Color color, float ow = 0f, TextAlignmentOptions align = TextAlignmentOptions.Center, float boxW = 0f)
    {
        var t = PxText(parent, text, cx, cy, size, color, ow, Navy, align, boxW);
        GameFont(t, ow > 0f);
        t.color = color;
        NlApply(t, NlValue, true);   // 숫자 글자 사이를 처음부터 (2026-12-02: 다음 프레임에 넣으면 창을 다시 그릴 때마다 숫자가 한 번 옆으로 튀었어요)
        return t;
    }

    // ---- 이미 PxText(주아)로 만든 창의 글을 한 번에 미리보기 글꼴로 (CrispTexts 대신)
    //  CrispTexts 는 외곽선 있는 글만 바꾸면서 크기를 0.82 배로 줄이고(map_crisp_scale), 숫자만 있는 글은 숫자 글꼴로 바꿔요. 외곽선 없는 글은 주아 그대로
    //  → 미리보기보다 글자가 작고 글꼴이 섞였어요 (2026-11-28 화면 비교: 원정 창 shot_req_39 · 증강 자세히 창 shot_req_40)
    //  여기선 모든 글을 미원(GameFont)으로, 크기는 그대로(= 미리보기 px), 외곽선 있던 글은 같은 외곽선 색으로. 바꾼 글은 CrispTexts 가 다시 안 건드려요
    // 창 글 = 미리보기 크기 그대로 (GameFontAll) · ui_text_full 0 이면 예전처럼 0.82 배 (CrispTexts) — 2026-11-28 외출 중 작업 4: 상단 바 · 메뉴 판 · 서랍 · 던전 · 행성 지도 · 적 정보 창
    // 숫자 글씨 글자 사이 (2026-11-28 사용자: "상점 원화에 있는 넓이 글씨 값으로 이미지에 있는 애들도" — 상점 값 = characterSpacing 4)
    //  root 아래에서 숫자가 들어간 글씨만 (ID 처럼 긴 영문·숫자 줄은 빼요). ui_num_letter_space 0 이면 안 바꿔요
    void NumLetterSpace(Transform root)
    {
        float v = Tuning.Get("ui_num_letter_space", 4f);
        if(root == null || v <= 0f) return;
        foreach(var t in root.GetComponentsInChildren<TMP_Text>(true)) {
            if(t == null) continue;
            string s = t.text ?? "";
            if(s.StartsWith("ID") || s.Length > 24) continue;
            bool dig = false; foreach(char ch in s) if(ch >= '0' && ch <= '9') { dig = true; break; }
            if(dig && Mathf.Abs(t.characterSpacing - v) > 0.01f) t.characterSpacing = v;
        }
    }

    void FullText(Transform root)
    {
        if(Tuning.Get("ui_text_full", 1f) > 0f) GameFontAll(root); else CrispTexts(root, true);
    }

    void GameFontAll(Transform root)
    {
        if(root == null) return;
        foreach(var t in root.GetComponentsInChildren<TMP_Text>(true)) {
            if(t == null) continue;
            var m = t.fontSharedMaterial;
            bool ol = m != null && m.IsKeywordEnabled("OUTLINE_ON") && m.HasProperty("_OutlineWidth") && m.GetFloat("_OutlineWidth") > 0f;
            Color c = t.color, oc = ol && m.HasProperty("_OutlineColor") ? m.GetColor("_OutlineColor") : Navy;
            GameFont(t, ol, ol ? oc : (Color?)null);
            t.color = c;
            crispDone.Add(t);
        }
    }

    // ---- 숫자 사이 넓히기 (2026-11-28 사용자: "내 게임에 수치 표시하는데 저 글꼴 쓰면 간격 좀 넓혀 봐" — "Lv.64" · "23.7Et" 숫자가 붙어 보여요)
    //  미원 글꼴(원래 Minwon_Line_Black · 우리 MiwonGameUI · Miwon SDF …)을 쓰는 모든 글에 전처리(NumSpacing)를 붙여요:
    //  숫자끼리 바로 이어진 곳에서만 글자 사이를 num_cspace em(기본 0.05) 넓혀요. 한글·영문·기호·쉼표·점 양옆은 그대로, 마지막 숫자 뒤도 그대로
    //  - 글이 그려질 때(TEXT_CHANGED) 미원 글꼴이면 다음 프레임에 붙이고 다시 그려요 (그려지는 도중에 다시 그리면 안 돼서). 5초마다 장면 전체도 한 번 더 훑어요
    //  - 서식 글(richText) 이 꺼진 글 · 입력 칸 글은 건드리지 않아요 (태그가 그대로 보이거나 커서가 어긋나요)
    //  - num_cspace 를 바꾸면 붙인 글을 모두 다시 그려요 (0 = 끔)
    static bool nsHooked;
    static readonly List<TMP_Text> nsPending = new List<TMP_Text>();
    readonly List<TMP_Text> nsTexts = new List<TMP_Text>();
    float nsEm = -1f;

    static bool NsIsMiwon(TMP_FontAsset f)
    {
        if(f == null) return false;
        string n = f.name;
        return n.IndexOf("Miwon", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Minwon", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
    static void NsOnTextChanged(Object o)
    {
        var t = o as TMP_Text;
        if(t == null || !NsIsMiwon(t.font)) return;
        if(t.textPreprocessor == null) nsPending.Add(t);
        nlPending.Add(t);
    }
    // ---- 숫자가 든 글은 글자 사이 전체를 ui_num_letter_space(4) 로 — 모든 창에, 글이 바뀔 때마다 (NumLetterSpace 와 같은 값)
    //  2026-12-02 사용자: 상점 재화 "264,735" · 가속 "10분" · 행성 버프 "482" · 현재 데미지 "417CI" 가 붙어 보여요
    //  창마다 넣던 NumLetterSpace 는 만들 때 한 번뿐이라 나중에 바뀌는 글(재화 값 등)엔 안 먹었어요. 위 숫자 사이(0.05em)는 그대로 같이 써요
    //  더 넓게 정해 둔 글은 그대로 · 긴 글(24자 넘음) · ID · 입력 칸은 빼요. ui_num_space_all 0 = 끔
    static readonly HashSet<TMP_Text> nlPending = new HashSet<TMP_Text>();
    // 넓히기에서 뺄 글 (자기 글자 사이를 따로 정하고 자주 다시 칠하는 글 — 서로 0 ↔ 4 로 바꿔 좌우로 떨렸어요, 2026-12-03 우주선 강화 카드)
    static readonly HashSet<TMP_Text> nlSkip = new HashSet<TMP_Text>();
    static void NlSkip(TMP_Text t) { if(t != null) nlSkip.Add(t); }
    // 넓혀 둔 글 (다른 코드가 다시 좁히면 그 코드에 맡겨요 — 2026-12-03 사용자 "게임 전체적으로 좌우로 흔들리는 문구가 많은 것 같아")
    static readonly HashSet<TMP_Text> nlDone = new HashSet<TMP_Text>();
    // now = 글꼴을 바꾸는 그 자리에서 바로 (GameFont · StyleGameFont · PxTextG) — 같은 프레임에 0 → 4 라 떨리지 않아요
    static void NlApply(TMP_Text t, float v, bool now = false)
    {
        if(t == null || v <= 0f || t.characterSpacing >= v - 0.01f) return;
        if(nlSkip.Contains(t)) return;
        // 다음 프레임 넓히기(글 바뀜 · 5초 훑기)인데 예전에 넓힌 글이 다시 좁혀져 있으면 = 다른 코드가 자기 글자 사이를 정한 글 → 싸우지 않고 맡겨요 (번갈아 떨림 방지)
        if(!now && nlDone.Contains(t)) { nlSkip.Add(t); return; }
        string s = t.text ?? "";
        if(s.Length == 0 || s.Length > 24 || s.StartsWith("ID")) return;
        bool dig = false; foreach(char ch in s) if(ch >= '0' && ch <= '9') { dig = true; break; }
        if(!dig || t.GetComponentInParent<TMP_InputField>(true) != null) return;
        // 한글이 3글자 이상 이어지면 (문장 · '돌리기! (3)' 같은 버튼 글) 빼요 — 숫자가 붙었다 떨어지며 글자 사이가 바뀌어 보였어요 (2026-12-02 사용자)
        //  숫자 표시('264,735' · '10분' · '1시간' · '417CI' · '무기 Lv.50')만 넓혀요
        int run = 0; foreach(char ch in s) { if(ch >= '가' && ch <= '힣') { if(++run >= 3) return; } else run = 0; }
        t.characterSpacing = v;
        nlDone.Add(t);
    }
    // 글꼴을 바꾼 자리에서 바로 숫자 글자 사이 (미원 글꼴일 때만 — 글 바뀜 넓히기와 같은 대상)
    void NlNow(TMP_Text t) { if(t != null && NsIsMiwon(t.font)) NlApply(t, NlValue, true); }
    static float NlValue => Tuning.Get("ui_num_space_all", 1f) > 0f ? Tuning.Get("ui_num_letter_space", 4f) : 0f;
    void NsAttach(TMP_Text t)
    {
        if(t == null || t.textPreprocessor != null || !t.richText || !NsIsMiwon(t.font)) return;
        if(t.GetComponentInParent<TMP_InputField>(true) != null) return;
        t.textPreprocessor = NumSpacing.I;
        nsTexts.Add(t);
        if(NumSpacing.Em != null) t.ForceMeshUpdate(true, true);
    }
    // 매 프레임 (UpdateGlobalStyle 맨 앞)
    void NsTick()
    {
        if(!nsHooked) { nsHooked = true; TMPro_EventManager.TEXT_CHANGED_EVENT.Add(NsOnTextChanged); }
        float em = Mathf.Max(0f, Tuning.Get("num_cspace", 0.05f));
        if(Mathf.Abs(em - nsEm) > 0.0001f) {
            nsEm = em;
            NumSpacing.Em = em > 0f ? em.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "em" : null;
            nsTexts.RemoveAll(x => x == null);
            foreach(var t in nsTexts) t.ForceMeshUpdate(true, true);
        }
        if(nsPending.Count > 0) {
            var list = nsPending.ToArray(); nsPending.Clear();
            foreach(var t in list) NsAttach(t);
        }
        if(nlPending.Count > 0) {
            var list = new TMP_Text[nlPending.Count]; nlPending.CopyTo(list); nlPending.Clear();
            float v = NlValue;
            foreach(var t in list) NlApply(t, v);
        }
    }
    // 5초마다 장면 전체 (꺼져 있던 글도)
    void NsScan()
    {
        nlDone.RemoveWhere(x => x == null); nlSkip.RemoveWhere(x => x == null);   // 지워진 글 정리 (목록이 끝없이 커지지 않게)
        float v = NlValue;
        foreach(var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { NsAttach(t); if(NsIsMiwon(t.font)) NlApply(t, v); }
    }
    // 글 폭 재기 (넓힌 숫자 사이까지): GetPreferredValues(글) 은 전처리를 안 거쳐서 숫자가 많으면 좁게 재요
    //  (2026-11-28 화면 비교 shot_req_25: 레벨 배지 "452" 줄이기 · 강화 창 숫자 줄 사이가 그만큼 틀렸어요)
    static float NsPrefW(TMP_Text t, string s)
    {
        if(t == null) return 0f;
        bool sp = NumSpacing.Em != null && t.richText && NsIsMiwon(t.font) && t.GetComponentInParent<TMP_InputField>(true) == null;
        return t.GetPreferredValues(sp ? NumSpacing.I.PreprocessText(s) : s, 99999f, 99999f).x;
    }
    // ---- 렉 기록 (2026-12-04 사용자 "모든 창들 렉 걸리는 애들이 있어 · 게임 전체 확인"): 에디터에서만 · Tuning lag_log 1
    //  ① 한 프레임이 lag_frame_ms (60) 보다 길면 "[렉] 프레임 …ms" + 그 프레임에 오래 걸린 창 업데이트 (1ms 넘은 것) 를 콘솔(Editor.log)에
    //  ② 창 업데이트 하나가 lag_item_ms (8) 를 넘으면 바로 "[렉] UpdateXxx …ms"
    readonly System.Diagnostics.Stopwatch lagSw = new System.Diagnostics.Stopwatch();
    double lagLast;
    readonly System.Text.StringBuilder lagFrame = new System.Text.StringBuilder(), lagPrev = new System.Text.StringBuilder();
    bool lagOn;
    void LagStart()
    {
        lagOn = Application.isEditor && Tuning.Get("lag_log", 1f) > 0f;
        if(!lagOn) return;
        lagPrev.Clear(); lagPrev.Append(lagFrame); lagFrame.Clear();
        float dt = Time.unscaledDeltaTime * 1000f;
        if(dt > Tuning.Get("lag_frame_ms", 60f) && Time.frameCount > 60)
            Debug.Log($"[렉] 프레임 {dt:0}ms · 창 업데이트: {(lagPrev.Length > 0 ? lagPrev.ToString() : "1ms 넘은 것 없음 (다른 스크립트)")} · 열린 창: {LagOpenPages()}");
        lagSw.Restart(); lagLast = 0;
        LagTourTick();
    }
    // ---- 렉 투어 (2026-12-04 사용자 "너가 혼자 열면서 확인해 봐"): Tuning dev_lag_tour 숫자 +1 → 창을 하나씩 켜고 (2초) 끄고 (1초) "[렉투어]" 줄을 남겨요 (에디터 · 플레이 중)
    //  도감은 몬스터 → 증강 일반 · 규칙 · 무기 탭까지. 코루틴 · 람다 없이 (Hot Reload 로 바로 들어가게)
    const int LagTourCount = 13;
    static string LagTourPage(int i, out string parent)
    {
        parent = i >= 11 ? "Tabs" : "Tabs Above Buttons";
        switch(i) {
            case 0: return "Collection"; case 1: return "Gacha Panel"; case 2: return "Shop"; case 3: return "Buffs"; case 4: return "Settings"; case 5: return "Achievement";
            case 6: return "Attendance Tab"; case 7: return "Daily Gacha"; case 8: return "Package"; case 9: return "LeaderBoards"; case 10: return "Equipment"; case 11: return "Player Info"; default: return "Upgrade Ship";
        }
    }
    float lagTourSeen = -1f, lagTourNext;
    int lagTourStep = -1, lagTourSub;
    GameObject lagTourGo;
    void LagTourTick()
    {
        float v = Tuning.Get("dev_lag_tour", 0f);
        if(lagTourSeen < 0f) lagTourSeen = v;
        if(v > lagTourSeen) { lagTourSeen = v; lagTourStep = 0; lagTourSub = 0; lagTourNext = Time.unscaledTime + 0.5f; Debug.Log("[렉투어] 시작"); }
        if(lagTourStep < 0 || Time.unscaledTime < lagTourNext) return;
        int n = LagTourCount;
        if(lagTourStep >= n) { Debug.Log("[렉투어] 끝"); lagTourStep = -1; return; }
        string name = LagTourPage(lagTourStep, out string parent);
        if(lagTourSub == 0) {   // 열기
            lagTourGo = GenFindPage(name, parent);
            if(lagTourGo == null) { Debug.Log("[렉투어] 못 찾음 " + name); lagTourStep++; return; }
            Debug.Log("[렉투어] 열기 " + name);
            lagTourGo.SetActive(true); lagTourSub = 1; lagTourNext = Time.unscaledTime + 2f; return;
        }
        if(name == "Collection" && lagTourSub >= 1 && lagTourSub <= 4) {   // 도감: 증강 도감 일반 → 규칙 → 무기 → 몬스터로
            if(lagTourSub == 1) { Debug.Log("[렉투어] 도감 → 증강 일반"); CoSetMode(1); dxTab = 0; }
            else if(lagTourSub == 2) { Debug.Log("[렉투어] 증강 규칙"); dxTab = 1; coKey = null; coNext = 0f; coContent = null; }
            else if(lagTourSub == 3) { Debug.Log("[렉투어] 증강 무기"); dxTab = 2; coKey = null; coNext = 0f; coContent = null; }
            else { Debug.Log("[렉투어] 몬스터 도감으로"); dxTab = 0; CoSetMode(0); }
            lagTourSub++; lagTourNext = Time.unscaledTime + 2f; return;
        }
        // 닫기
        Debug.Log("[렉투어] 닫기 " + name);
        if(lagTourGo != null) lagTourGo.SetActive(false);
        lagTourSub = 0; lagTourStep++; lagTourNext = Time.unscaledTime + 1f;
    }
    void LagMark(string name)
    {
        if(!lagOn) return;
        double now = lagSw.Elapsed.TotalMilliseconds, ms = now - lagLast;
        lagLast = now;
        if(ms >= 1.0) lagFrame.Append(name).Append(' ').Append(ms.ToString("0.0")).Append("ms ");
        if(ms >= Tuning.Get("lag_item_ms", 8f)) Debug.Log($"[렉] {name} {ms:0.0}ms · 열린 창: {LagOpenPages()}");
        lagLast = lagSw.Elapsed.TotalMilliseconds;   // 기록(Debug.Log) 시간은 다음 항목에 안 넣어요
    }
    // 열린 창 이름 (Canvas/Tabs Above Buttons 아래 켜진 것)
    string LagOpenPages()
    {
        var t = GameObject.Find("Canvas/Tabs Above Buttons");
        if(t == null) return "-";
        var sb = new System.Text.StringBuilder();
        foreach(Transform c in t.transform) if(c.gameObject.activeInHierarchy) sb.Append(c.name).Append(' ');
        return sb.Length > 0 ? sb.ToString() : "-";
    }
}

// 글 전처리: 숫자 덩어리 안 글자 사이만 넓혀요 (<cspace>). 태그(<color=#7DFF9A> 같은) 안 숫자는 건드리지 않아요
sealed class NumSpacing : ITextPreprocessor
{
    public static readonly NumSpacing I = new NumSpacing();
    public static string Em = "0.05em";   // 예: "0.05em", null = 끔 (첫 프레임 전에 재는 글도 맞게 기본값으로 시작, NsTick 이 num_cspace 로 바꿔요)
    static readonly System.Text.RegularExpressions.Regex Tag = new System.Text.RegularExpressions.Regex(@"<[^<>]*>");
    static readonly System.Text.RegularExpressions.Regex Run = new System.Text.RegularExpressions.Regex(@"\d{2,}");   // 숫자끼리 바로 붙은 곳만 (쉼표·점 양옆은 그대로)
    public string PreprocessText(string text)
    {
        if(Em == null || string.IsNullOrEmpty(text)) return text;
        var sb = new System.Text.StringBuilder(text.Length + 32);
        int last = 0;
        foreach(System.Text.RegularExpressions.Match m in Tag.Matches(text)) {
            Wrap(sb, text, last, m.Index - last);
            sb.Append(m.Value);
            last = m.Index + m.Length;
        }
        Wrap(sb, text, last, text.Length - last);
        return sb.ToString();
    }
    // 숫자끼리 이어진 곳만: "6,063" → "6,<cspace=0.05em>06</cspace>3" · "84" → "<cspace=0.05em>8</cspace>4" (마지막 숫자 뒤엔 안 넓혀요)
    //  2026-11-28 사용자 "63 이랑 84 뭔가 이상한데": 0.1em 에 쉼표·점까지 넓혔더니 쉼표가 앞 숫자에서 떨어지고 63 · 84 가 갈라져 보였어요
    //  → 쉼표·점 양옆은 그대로, 숫자 사이만 0.05em (화면 비교 shot_req_26~28: 0 · 0.05 · 0.1)
    static void Wrap(System.Text.StringBuilder sb, string s, int start, int len)
    {
        if(len <= 0) return;
        string part = s.Substring(start, len);
        int p = 0;
        foreach(System.Text.RegularExpressions.Match m in Run.Matches(part)) {
            sb.Append(part, p, m.Index - p);
            sb.Append("<cspace=").Append(Em).Append('>').Append(m.Value, 0, m.Length - 1).Append("</cspace>").Append(m.Value[m.Length - 1]);
            p = m.Index + m.Length;
        }
        sb.Append(part, p, part.Length - p);
    }
}
