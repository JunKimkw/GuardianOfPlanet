using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 장비 창 맨 위 장착 칸 줄 아래 '지금 낀 세트' 띠 (2026-11-26 사용자: 세트 효과 자리 A·B·C 중 "B가 훨씬 좋다")
// - 미리보기 tools/ui_preview/set_preview.js 의 B 와 같은 모양. 판·점 그림은 render_sprites.js 의 es_* (크롬으로 찍음)
// - 장착 칸 판(Group_Slots)을 아래로 EsGrow 만큼 늘리고, 그 아래 장비 정보·버튼·가방은 그만큼 내려요
// - 가장 많이 낀 세트 하나를 보여 줘요: 이름 · 점(낀 개수/세트 크기) · 지금 효과(노랑) · 다음 단계 (오른쪽)
// - 2026-12-04 사용자 A (previews/used/set2_A_single.png · tools/ui_preview/set2_preview.js): 세트가 두 개 켜지면 같은 띠를 한 줄 더 (5px 아래)
//   그때만 장착 판을 한 줄 (EsRow2 = 30px) 더 늘리고 아래 정보 · 버튼 · 가방을 그만큼 더 내려요 (두 번째 세트가 꺼지면 되돌려요)
public partial class RemasterUI
{
    const float EsGrow = 107f;   // 늘리는 높이 (게임 단위) = 띠 위 여백 7 + 띠 75 + 아래 여백 25
    const float EsW = 324f, EsH = 25f, EsPad = 6.9f, EsGap = 5.75f;   // 띠 크기·안쪽 여백·사이 (미리보기 px, 1px = 3단위)
    const float EsRow2 = 30f;   // 두 번째 띠 줄 (미리보기 px): 사이 5 + 띠 25
    RectTransform esMiddle, esBar, esContent, esBar2, esContent2, esDraw;
    RectTransform esSlots, esInfo, esPreset, esBtns, esBag;
    HorizontalOrVerticalLayoutGroup esLay;
    float esOldH, esExtra;   // esExtra = 지금 더 늘린 높이 (게임 단위, 0 또는 EsRow2 × K)
    string esKey;

    void UpdateEquipSetBar()
    {
        if(esMiddle == null && !SetupEquipSetBar()) return;
        if(!esMiddle.gameObject.activeInHierarchy) return;
        EqLayout();   // 고른 장비 칸 자리 (원래 코드가 옮겨도 다시)
        string key;
        if(EquipSets.Best(out var st, out int now)) {
            key = $"{st}_{now}_{Tuning.Get("equip_set_scale", 1f):0.###}";
            if(EquipSets.Second(st, out var st2, out int now2, 1)) key += $"|{st2}_{now2}";
        }
        else key = "none";
        if(key == esKey && esContent != null) return;
        esKey = key;
        BuildEquipSetBar();
    }

    // 장착 판을 더 늘리기 · 되돌리기 (SetupEquipSetBar 가 EsGrow 를 늘린 것과 같은 방법 · 차이만큼)
    void EsSetExtra(float extra)
    {
        float d = extra - esExtra;
        if(Mathf.Abs(d) < 0.01f || esMiddle == null) return;
        esExtra = extra;
        esMiddle.sizeDelta += new Vector2(0f, d);
        // 위 끝은 그대로: 기준점이 가운데면 반만큼 내리고, 정렬 줄 설정 뒤 (기준점 = 위 끝) 엔 그대로 (자리는 ApplyBagLayout 이 매 프레임)
        esMiddle.anchoredPosition -= new Vector2(0f, d * (1f - esMiddle.pivot.y));
        if(esSlots != null) esSlots.sizeDelta += new Vector2(0f, d);
        if(esLay != null) esLay.padding.bottom += Mathf.RoundToInt(d);
        if(esPreset != null) esPreset.anchoredPosition += new Vector2(0f, d / 2f);
        if(esInfo != null) esInfo.anchoredPosition -= new Vector2(0f, d / 2f);
        if(esBtns != null) esBtns.anchoredPosition -= new Vector2(0f, d / 2f);
        // 가방 (부위 탭 · 칸): 정렬 줄 설정 뒤엔 ApplyBagLayout 이 저장값 (soMidH · soBagTop) 으로 매 프레임 자리를 맞춰서 → 저장값을 같이 고쳐요
        //  (2026-12-04 사용자 "창이 밑 UI 랑 겹쳐져" — 예전엔 저장값이 그대로라 늘어난 판이 부위 탭을 덮었어요)
        if(soBag != null) { soMidH += d; soBagTop -= d; }
        else if(esBag != null) esBag.offsetMax -= new Vector2(0f, d);
    }

    // 장비 창 배치 바꾸기 (한 번)
    bool SetupEquipSetBar()
    {
        var em = EquipManager.Instance;
        if(em == null || em.EquipNameText == null) return false;
        var plate = em.EquipNameText.transform.parent;
        var info = plate != null ? plate.parent as RectTransform : null;
        var mid = info != null ? info.parent as RectTransform : null;
        if(mid == null || mid.name != "Middle") return false;
        var slots = mid.Find("Group_Slots") as RectTransform;
        if(slots == null) return false;
        esMiddle = mid;
        float g = EsGrow, oldH = slots.sizeDelta.y;
        // 가운데 기준인 Middle 을 아래로 늘리면 안쪽 칸들이 g/2 내려가요 → 장착 칸·프리셋은 제자리, 정보·버튼은 g 만큼 아래
        mid.sizeDelta += new Vector2(0f, g);
        mid.anchoredPosition -= new Vector2(0f, g / 2f);
        slots.sizeDelta += new Vector2(0f, g);   // 위 끝은 그대로, 아래로 g 늘어나요
        var lay = slots.GetComponent<HorizontalOrVerticalLayoutGroup>();
        if(lay != null) lay.padding.bottom += Mathf.RoundToInt(g);   // 칸은 원래 높이 안에서 가운데
        var preset = mid.Find("Equip Set") as RectTransform;
        if(preset != null) preset.anchoredPosition += new Vector2(0f, g / 2f);
        info.anchoredPosition -= new Vector2(0f, g / 2f);
        var btns = mid.Find("Buttons") as RectTransform;
        if(btns != null) btns.anchoredPosition -= new Vector2(0f, g / 2f);
        var bag = mid.parent != null ? mid.parent.Find("Equips") as RectTransform : null;
        if(bag != null) bag.offsetMax -= new Vector2(0f, g);   // 가방 위 끝을 g 내려요
        esSlots = slots; esLay = lay; esPreset = preset; esInfo = info; esBtns = btns; esBag = bag; esOldH = oldH; esExtra = 0f;   // 두 번째 띠 줄 (EsSetExtra) 용
        // 띠 (장착 칸 판 안, 원래 아래 끝에서 7 아래)
        esBar = Rect("SetBar (remaster)", slots, new Vector2(EsW * K, EsH * K), Vector2.zero);
        esBar.anchorMin = esBar.anchorMax = new Vector2(0f, 1f);
        esBar.pivot = new Vector2(0f, 1f);
        esBar.anchoredPosition = new Vector2((slots.sizeDelta.x - EsW * K) / 2f, -(oldH + 7f));
        esBar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        Plate(esBar, "es_bar", 0f, 0f, EsW, EsH, 0f);
        // 띠를 누르면 세트 창 (2026-11-26 사용자: 미리보기 A 의 창)
        JobHit(esBar, "Hit", 0f, 0f, EsW, EsH, () => {
            if(!EquipSets.Best(out var t, out _)) return;
            if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
            ShowSetInfo(t);
        });
        return true;
    }

    void BuildEquipSetBar()
    {
        if(esContent != null) Destroy(esContent.gameObject);
        if(esContent2 != null) { Destroy(esContent2.gameObject); esContent2 = null; }
        esContent = PxBox("Content", esBar, 0f, 0f, EsW, EsH);
        esDraw = esContent;
        float cy = EsH / 2f;
        Color dim = Hex("#c9b8ff");
        bool two = false;
        if(!EquipSets.Best(out var st, out int now)) {
            var t = PxText(esContent, "세트 효과 없음", EsW / 2f, cy, 9f, dim);   // 2026-12-04 사용자 고름 (예전 "세트 장비를 2개 이상 끼면 세트 효과가 켜져요")
            GameFont(t, false);
        } else {
            EsRow(st, now);
            // 두 번째 세트 (2026-12-04 사용자 A): 같은 띠를 한 줄 더 · 장착 판을 그만큼 더 늘려요
            if(EquipSets.Second(st, out var st2, out int now2, 1)) {
                two = true;
                EnsureEsBar2();
                esContent2 = PxBox("Content", esBar2, 0f, 0f, EsW, EsH);
                esDraw = esContent2;
                EsRow(st2, now2);
                esDraw = esContent;
            }
        }
        if(esBar2 != null) esBar2.gameObject.SetActive(two);
        EsSetExtra(two ? EsRow2 * K : 0f);
    }

    // 띠 한 줄: 이름 · 점 (낀 개수 / 세트 크기) · 지금 효과 (노랑) · 다 모으면 오른쪽 '세트 완성' — esDraw 안에
    void EsRow(Equips.SetType st, int now)
    {
        float cy = EsH / 2f;
        Color dim = Hex("#c9b8ff"), yellow = Hex("#ffe14a"), edge = Hex("#10142a");
        int size = EquipSets.SizeOf(st);
        float x = EsPad;
        x = EsSeg(EquipSets.SetName(st), x, cy, 10.9f, Color.white, edge, true) + EsGap;
        // 점: 미리보기 14px(+여백 1.5×2) → 8px, 한 칸 9.8px
        for(int k = 0; k < size; k++) Plate(esDraw, k < now ? "es_pip_on" : "es_pip_off", x + 0.85f + k * 9.8f, cy - 4f, 8f, 8f, 0f);
        x += size * 9.8f + EsGap;
        if(now >= 2) EsSeg(EquipSets.TierText(st, Mathf.Min(now, size)), x, cy, 10.35f, yellow, edge, true);
        else EsSeg($"2개부터 {EquipSets.TierText(st, 2)}", x, cy, 9f, dim, edge, false);
        // '다음 N개 +x%' 는 뺐어요 (2026-12-04 사용자 "이 문구 없애 줘") — 단계는 세트 창에서 봐요
        if(now >= size) EsSeg("세트 완성", EsW - EsPad, cy, 8.05f, yellow, edge, false, true);
    }

    // 두 번째 띠 (첫 띠 바로 아래 5px · 같은 그림 · 누르면 그 세트 창)
    void EnsureEsBar2()
    {
        if(esBar2 != null || esSlots == null) return;
        esBar2 = Rect("SetBar2 (remaster)", esSlots, new Vector2(EsW * K, EsH * K), Vector2.zero);
        esBar2.anchorMin = esBar2.anchorMax = new Vector2(0f, 1f);
        esBar2.pivot = new Vector2(0f, 1f);
        esBar2.anchoredPosition = new Vector2(esBar.anchoredPosition.x, -(esOldH + 7f + EsRow2 * K));
        esBar2.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        Plate(esBar2, "es_bar", 0f, 0f, EsW, EsH, 0f);
        JobHit(esBar2, "Hit", 0f, 0f, EsW, EsH, () => {
            if(!EquipSets.Best(out var t, out _) || !EquipSets.Second(t, out var t2, out _, 1)) return;
            if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
            ShowSetInfo(t2);
        });
    }

    // 글자 하나 놓기 (왼쪽 끝 x, right 면 오른쪽 끝 x). 게임 글꼴로 바꾼 뒤 실제 폭으로 다시 맞춰요. 돌려주는 값 = 오른쪽 끝 x
    float EsSeg(string s, float x, float cy, float size, Color c, Color edge, bool outline, bool right = false)
    {
        var t = PxText(esDraw != null ? esDraw : esContent, s, x, cy, size, c, outline ? 1f : 0f, edge, right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
        if(outline) GameFont(t, true, edge); else GameFont(t, false);
        t.color = c;
        float w = t.GetPreferredValues(s, 99999f, 99999f).x / K;
        var rt = t.rectTransform;
        rt.sizeDelta = new Vector2((w + 2f) * K, rt.sizeDelta.y);
        rt.anchoredPosition = new Vector2((right ? x - w / 2f : x + w / 2f) * K, rt.anchoredPosition.y);
        return x + w;
    }

    // ---- 세트 창 (set_preview.js 의 A 창, 스크린샷 px × 0.575 = 미리보기 px). 틀 360 × 780, 가운데 (180, 390)
    void ShowSetInfo(Equips.SetType st)
    {
        if(!EnsureBuilt()) return;
        MapFont();
        var old = modalRoot.Find("SetInfo");
        if(old != null) Destroy(old.gameObject);
        var layer = Stretch("SetInfo", modalRoot);
        layer.SetAsLastSibling();
        var dim = Stretch("Dim", layer);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => { if(layer != null) Destroy(layer.gameObject); });
        var box = Rect("Box", layer, new Vector2(1080, 780 * K), Vector2.zero);

        int size = EquipSets.SizeOf(st), now = EquipSets.EquippedCount(st);
        int rows = Mathf.Max(1, size - 1);
        const float wx = 42f, ww = 276f, rowStep = 29.9f;
        float wh = 241.5f + (rows - 3) * rowStep;
        float wy = 390f - wh / 2f;
        Plate(box, "es_win", wx, wy, ww, wh, 4f).raycastTarget = true;   // 판을 눌러도 닫히지 않게
        // 위 보라 '세트' 칩
        Plate(box, "es_chip", 180f - 34.5f, wy - 19.55f, 69f, 32.2f, 3f);
        GameFont(PxText(box, "세트", 180f, wy - 3.45f, 13.8f, Color.white, 1f, Hex("#10142a")), true, Hex("#10142a"));
        // 제목 (2026-12-04 사용자: "'같은 세트를 많이 낄수록 … 올라요' 문구 없애 줘 · 세트 이름은 내려서 가운데")
        //  → 설명 줄을 빼고, 이름을 '세트' 칩 아래 끝(wy + 12.65)과 부위 칸 위 끝(wy + 59.8) 사이 가운데(wy + 36.2)에
        GameFont(PxText(box, EquipSets.SetName(st), 180f, wy + 36.2f, 16.1f, Color.white, 1f, Navy), true);
        // 부위 칸: 낀 부위 = 노란 테, 안 낀 부위 = 어둡게
        var pieces = EquipSets.Pieces(st);
        const float pb = 47.15f, pg = 8.05f;
        float px0 = 180f - (pieces.Count * pb + (pieces.Count - 1) * pg) / 2f, py = wy + 59.8f;
        for(int i = 0; i < pieces.Count; i++) {
            bool on = EquipSets.IsWorn(st, pieces[i].part);
            float x = px0 + i * (pb + pg);
            Plate(box, on ? "es_slot_on" : "es_slot_off", x, py, pb, pb, 0f);
            // 안쪽 = 그 장비 등급 색 (가방 칸과 같은 색, 2026-11-26 사용자). 안 낀 부위는 조금 어둡게
            var inner = Plate(box, "es_slot_grade", x + 3.45f, py + 3.45f, 40.25f, 40.25f, 0f);
            Color gc = EquipFrame.GradeColor(pieces[i].grade);
            inner.color = on ? gc : Color.Lerp(gc, Color.black, 0.45f);
            var irt = PxAt("Piece", box, x + pb / 2f, py + pb / 2f, 34f, 34f);
            var im = irt.gameObject.AddComponent<Image>();
            im.sprite = pieces[i].sprite; im.preserveAspect = true; im.raycastTarget = false;
            // 안 가진 장비 = 검은 그림자, 가졌지만 안 낀 장비 = 어둡게
            if(!pieces[i].owned) im.color = Color.black;
            else if(!on) im.color = new Color(0.4f, 0.4f, 0.4f);
            // 가졌지만 안 낀 부위: 누르면 창을 닫고 가방의 그 장비로 가서 두 번 콩콩 (2026-11-26 사용자)
            if(pieces[i].owned && !on) {
                int part = pieces[i].part;
                JobHit(box, "Find" + i, x, py, pb, pb, () => {
                    if(layer != null) Destroy(layer.gameObject);
                    var target = EquipSets.OwnedPiece(st, part);
                    if(target != null) EqFindStart(target);
                });
            }
        }
        // 단계 줄: 지금 단계 = 노란 줄, 켜진 단계 = 밝은 줄, 아직 = 어두운 줄 + 자물쇠
        for(int k = 0; k < rows; k++) {
            int n = k + 2;
            bool on = now >= n, sel = n == Mathf.Min(now, size);
            float y = wy + 118.45f + k * rowStep, x = wx + 13.8f;
            Plate(box, sel ? "es_row_sel" : on ? "es_row_on" : "es_row_off", x, y, 248.4f, 25.3f, 0f);
            bool edge = on && !sel;
            // 'n개' = 칩 없이 큰 글자 + 세로 구분선 (2026-12-04 사용자 C · previews/used/set_tier_C_single.png · set_tier_preview.js)
            //  글자 11.5 (왼쪽 x + 8, 줄 가운데) · 지금 줄 #3a2000 · 켜짐 흰색 + 남색 외곽선 1.1 · 잠김 #9fb0d8 / 구분선 1.3 × 14 (x + 40.5)
            var nt = PxText(box, $"{n}개", x + 8f, y + 12.65f, 11.5f, sel ? Hex("#3a2000") : on ? Color.white : Hex("#9fb0d8"), edge ? 1.1f : 0f, Navy, TextAlignmentOptions.Left);
            GameFont(nt, edge);
            var div = PxAt("TierDiv", box, x + 40.5f + 0.65f, y + 12.65f, 1.3f, 14f).gameObject.AddComponent<Image>();
            div.color = sel ? new Color(58f / 255f, 32f / 255f, 0f, 0.35f) : on ? new Color(1f, 1f, 1f, 0.35f) : new Color(159f / 255f, 176f / 255f, 216f / 255f, 0.25f);
            div.raycastTarget = false;
            var tt = PxText(box, EquipSets.TierText(st, n), x + 48.3f, y + 12.65f, 10.9f, sel ? Hex("#3a2000") : on ? Color.white : Hex("#9fb0d0"), edge ? 1f : 0f, Navy, TextAlignmentOptions.Left);
            GameFont(tt, edge);
            var ic = PxIcon(box, on ? "Icon_Check03_l" : "Icon_Lock03", x + 248.4f - 6.9f - 7.5f, y + 12.1f, 14.95f);
            if(!on) ic.color = new Color(1f, 1f, 1f, 0.7f);
        }
        // 확인
        float oy = wy + 209.3f + (rows - 3) * rowStep;
        Plate(box, "es_ok", 134f, oy, 92f, 25.3f, 3f);
        GameFont(PxText(box, "확인", 180f, oy + 12.65f, 11.5f, Color.white, 1f, Navy), true);
        JobHit(box, "Ok", 134f, oy, 92f, 25.3f, () => { if(layer != null) Destroy(layer.gameObject); });
        StartCoroutine(SlideIn(box, 1f));   // 아래에서 올라와요 (모든 창)
    }
    // 받침 있으면 '이', 없으면 '가' (공격력이 · 공격 속도가)
    static string EsIGa(string w)
    {
        if(string.IsNullOrEmpty(w)) return w;
        char c = w[w.Length - 1];
        bool jong = c >= 0xAC00 && c <= 0xD7A3 && (c - 0xAC00) % 28 != 0;
        return w + (jong ? "이" : "가");
    }

    // ---- 장착 칸을 누르면 가방에서 그 장비 찾아 주기 (2026-12-03 사용자 "장비 누르면 밑에 장비 목록에서 찾아 주고 점프하듯이 표시")
    //  EquipingData.EquipUISelect (장착 5칸) 가 불러요 · Tuning equip_slot_find 0 = 예전 (고르기만)
    static RemasterUI eqFindInst;
    Coroutine eqFindCo;
    List<RectTransform> eqFindKids;
    List<Vector2> eqFindBase;
    public static void FindInBag(EquipFrame f)
    {
        if(f == null || Tuning.Get("equip_slot_find", 1f) < 0.5f) return;
        if(eqFindInst == null) eqFindInst = FindFirstObjectByType<RemasterUI>();
        if(eqFindInst != null && eqFindInst.isActiveAndEnabled) eqFindInst.EqFindStart(f);
    }
    // 하나씩만: 앞의 찾기가 아직 뛰는 중이면 멈추고 그림 자리를 되돌린 뒤 새로 시작 (빨리 여러 번 눌러도 그림이 떠 있지 않게)
    void EqFindStart(EquipFrame f)
    {
        if(eqFindCo != null) StopCoroutine(eqFindCo);
        EqFindRestore();
        eqFindCo = StartCoroutine(GoToEquip(f));
    }
    void EqFindRestore()
    {
        if(eqFindKids != null)
            for(int i = 0; i < eqFindKids.Count; i++) if(eqFindKids[i] != null) eqFindKids[i].anchoredPosition = eqFindBase[i];
        eqFindKids = null; eqFindBase = null;
    }

    // ---- 가방에서 장비 찾아 주기: 그 부위 탭으로 바꾸고 → 보이게 스크롤 → 두 번 점프
    IEnumerator GoToEquip(EquipFrame f)
    {
        if(f == null) yield break;
        // 1. 탭: 이 장비가 들어 있는 칸 묶음을 objectsToSwap 으로 가진 TabGroup 을 찾아 그 탭을 골라요
        foreach(var tg in FindObjectsByType<TabGroup>(FindObjectsInactive.Include)) {
            if(tg == null || tg.objectsToSwap == null || tg.tabButtons == null) continue;
            int idx = -1;
            for(int i = 0; i < tg.objectsToSwap.Count && idx < 0; i++)
                if(tg.objectsToSwap[i] != null && f.transform.IsChildOf(tg.objectsToSwap[i].transform)) idx = i;
            if(idx < 0) continue;
            // 2026-12-04 사용자 "장착 칸 누르면 이동하는데 부위 탭 줄이 안 바뀌어" → 진짜 탭 누르기와 똑같이 (TabButton · Button 의 누르기를 모두 불러요)
            foreach(var b in tg.tabButtons) if(b != null && b.transform.GetSiblingIndex() == idx) {
                if(UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.ExecuteEvents.Execute(b.gameObject, new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                else tg.SelectTabbyIndex(b);
                break;
            }
            break;
        }
        yield return null;   // 탭이 켜지고 칸 배치가 끝나게
        Canvas.ForceUpdateCanvases();
        // 2. 스크롤: 장비가 보이는 칸 가운데쯤 오게 (0.3초)
        var sr = f.GetComponentInParent<ScrollRect>();
        if(sr != null && sr.content != null) {
            var content = sr.content;
            var view = sr.viewport != null ? sr.viewport : (RectTransform)sr.transform;
            float itemY = -content.InverseTransformPoint(f.transform.position).y;          // 내용 맨 위에서 장비까지
            float maxY = Mathf.Max(0f, content.rect.height - view.rect.height);
            float goal = Mathf.Clamp(itemY - view.rect.height * 0.5f, 0f, maxY);
            float from = content.anchoredPosition.y, t = 0f;
            sr.velocity = Vector2.zero;
            while(t < 0.3f && content != null) {
                t += Time.unscaledDeltaTime;
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Lerp(from, goal, Mathf.SmoothStep(0f, 1f, t / 0.3f)));
                yield return null;
            }
        }
        // 3. 두 번 점프 (칸 배치는 그대로 두고, 장비 칸 안의 그림들을 위로 들었다 내려요)
        if(f == null) yield break;
        var kids = new List<RectTransform>();
        var basePos = new List<Vector2>();
        foreach(Transform c in f.transform) if(c is RectTransform rt) { kids.Add(rt); basePos.Add(rt.anchoredPosition); }
        eqFindKids = kids; eqFindBase = basePos;   // 중간에 멈추면 EqFindRestore 가 되돌려요
        float h = Tuning.Get("equip_find_jump", 40f);
        for(int j = 0; j < 2; j++) {
            float t = 0f, dur = 0.32f, hh = j == 0 ? h : h * 0.6f;
            while(t < dur && f != null) {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float y = 4f * k * (1f - k) * hh;   // 포물선
                for(int i = 0; i < kids.Count; i++) if(kids[i] != null) kids[i].anchoredPosition = basePos[i] + new Vector2(0f, y);
                yield return null;
            }
        }
        for(int i = 0; i < kids.Count; i++) if(kids[i] != null) kids[i].anchoredPosition = basePos[i];
        eqFindKids = null; eqFindBase = null;
    }

    // ---- 가방 정렬 칩 줄 B안 (2026-11-26 사용자 "추천대로 B"): 부위 탭 바로 아래, 칩 5개 + ↓↑. sort_preview.js 의 B
    //   스크린샷 px → 게임 단위 ×1.709 (1080 / 632), 미리보기 px = 단위 / 3
    const float SoRowH = 85f;                      // 끼우는 줄 높이 (단위) = 스크린샷 50px
    const float SoChipW = 54.7f, SoChipH = 19.4f, SoGap = 3.4f, SoArrowW = 22.8f;   // 미리보기 px
    RectTransform soRow;
    string soKey;
    // 가방을 크게 (2026-11-26 사용자: "장비가 너무 안 보여, 장비가 메인이 돼야") — 위 장비 정보 영역을 위 기준으로 줄이고 가방을 그만큼 올려요
    RectTransform soBag;
    float soMidH, soBagTop, soMidTop, soMenuH;
    float soBtnUp;   // 장착 · 강화 · 합성 버튼 줄을 올린 만큼 (게임 단위, equip_btn_up)
    RectTransform soPanel;
    readonly System.Collections.Generic.List<RectTransform> soViews = new System.Collections.Generic.List<RectTransform>();

    void UpdateEquipSortBar()
    {
        if(soRow == null && !SetupEquipSortBar()) return;
        if(!soRow.gameObject.activeInHierarchy) return;
        ApplyBagLayout();
        RqLayoutButtons();   // 추천 장착 · 분해하기 폭 (화면마다 프리셋 끝 ~ 판 끝이 달라요)
        string key = EquipSorting.Mode + "_" + EquipSorting.Ascending;
        if(key == soKey) return;
        soKey = key;
        BuildEquipSortBar();
    }

    // 매 프레임 (tuning 바로 반영): 위 영역 크기 equip_top_scale, 가방 칸 위 끝 = 정렬 칩 아래 + equip_bag_under_sort (원래 Tabs 위에서 105)
    void ApplyBagLayout()
    {
        float sc = Mathf.Clamp(Tuning.Get("equip_top_scale", 0.85f), 0.5f, 1f);
        var v3 = new Vector3(sc, sc, 1f);
        if(esMiddle.localScale != v3) esMiddle.localScale = v3;
        float bagTop = soBagTop + (1f - sc) * soMidH;
        // 위 판을 '창 맨 위 ~ 가방 위 끝' 사이 세로 가운데로 (2026-11-26 사용자: "좀 더 올려서 가운데로") + equip_top_lift 만큼 더 위로
        float gapBelow = (soMidTop - sc * soMidH) - bagTop;          // 판 아래 끝 ~ 가방 위 끝
        float d = Tuning.Get("equip_top_center", 1f) > 0f ? (-soMidTop - gapBelow) / 2f : 0f;
        d += Tuning.Get("equip_top_lift", 0f);
        float midY = soMidTop + d;
        // 아이폰 노치 (2026-12-04 사용자 "판 자체를 좀 내리자, 아이폰에서는 위가 가려져"): 판 위 끝(창 위에서 -midY)이 안전선 + equip_safe_gap 보다 위면
        //  모자란 만큼 판과 가방 위 끝을 같이 내려요. 노치 없는 폰 · 에디터 Game 창은 그대로 (안전선 0)
        var win = soBag.parent as RectTransform;
        GenSafe(win != null ? win.rect.height : 2340f, out float safeTop, out _);
        if(safeTop > 0f) {
            float need = safeTop + Tuning.Get("equip_safe_gap", 12f);
            if(-midY < need) { float push = need + midY; midY -= push; bagTop -= push; }
        }
        if(Mathf.Abs(soBag.offsetMax.y - bagTop) > 0.01f) soBag.offsetMax = new Vector2(soBag.offsetMax.x, bagTop);
        // 장착 · 강화 · 합성 버튼 줄을 위로 (2026-12-04 사용자 "세 버튼 높이 좀만 올려 줘") — 바뀐 만큼만 더해요 (다른 코드의 += 와 같이 써도 되게)
        if(esBtns != null) { float up = Tuning.Get("equip_btn_up", 18f); if(Mathf.Abs(up - soBtnUp) > 0.01f) { esBtns.anchoredPosition += new Vector2(0f, up - soBtnUp); soBtnUp = up; } }
        if(Mathf.Abs(esMiddle.anchoredPosition.y - midY) > 0.01f) esMiddle.anchoredPosition = new Vector2(esMiddle.anchoredPosition.x, midY);
        // 판 양옆 넓히기 (위 영역 바깥으로 equip_top_panel_wide 씩, 단위)
        if(soPanel != null) {
            float wx = Tuning.Get("equip_top_panel_wide", 36f);
            var om = new Vector2(wx, 0f);
            if(soPanel.offsetMax != om) { soPanel.offsetMax = om; soPanel.offsetMin = -om; }
        }
        // 가방 칸(스크롤 칸) 위 끝 = 정렬 칩 아래 끝 + equip_bag_under_sort (2026-11-28 사용자 사진: 맨 위일 때도 첫 줄이 정렬 줄 바로 아래 ~30단위)
        //  예전: 가방 칸 묶음(Tabs) 위 끝에서 12 아래 (equip_bag_top_inset) → 맨 위일 때 칩 아래 ~58단위 비어 보였어요
        //  칩 아래 끝 (탭 줄 아래 끝 기준) = 4px × 1.709 + equip_sort_down + 칩 높이(SoChipH × K). Tabs 위 끝 = 탭 줄 아래 끝 + SoRowH
        //  첫 줄 = 칸 위 끝 + 격자 위 여백(30 × 0.85) → 칩 아래 약 30단위. 흐림(scroll_fade 30)은 칩 바로 아래에서 시작해요
        float sortDown = Tuning.Get("equip_sort_down", 12f);
        float chipBottom = 4f * 1.709f + sortDown + SoChipH * K;
        float inset = chipBottom - SoRowH + Tuning.Get("equip_bag_under_sort", 0f);
        // 스크롤해도 장비가 정렬 줄에 붙지 않게 (2026-12-02 사용자 "스크롤하면 등급 · 강화 · 잠재력 UI 에 너무 가까워져, 지금 이미지만큼 딱 되게"):
        //  예전 = 보는 칸 위 끝이 칩 바로 아래 + 격자 위 여백 30 (흐림 30 안) → 스크롤하면 장비가 흐려지면서 칩 바로 밑까지 올라왔어요
        //  지금 = 보는 칸 위 끝을 '맨 위일 때 첫 줄 자리 − 흐림' 까지 내리고, 격자 위 여백 · 흐림을 equip_bag_fade (6) 로 줄여요
        //  → 맨 위일 때 모습은 그대로, 스크롤하면 그 선에서 잘려요 (equip_bag_clip 0 = 예전)
        float bagFade = Mathf.Max(1f, Tuning.Get("equip_bag_fade", 6f));
        foreach(var v in soViews) {
            if(v == null) continue;
            float want = -(inset + SoClipExtra(v, bagFade));
            if(Mathf.Abs(v.offsetMax.y - want) > 0.01f) v.offsetMax = new Vector2(v.offsetMax.x, want);
        }
        // 정렬 줄(등급·강화·잠재력·세트·최신): 탭 줄 아래 4px + equip_sort_down 단위 더 아래 (2026-11-28 사용자 "얘네 조금만 내려 줘")
        if(soRow != null) {
            float sy = -(soMenuH + 4f * 1.709f + sortDown);
            if(Mathf.Abs(soRow.anchoredPosition.y - sy) > 0.01f) soRow.anchoredPosition = new Vector2(soRow.anchoredPosition.x, sy);
        }
    }

    // 보는 칸 하나: 처음 격자 위 여백(원래 30, 처음 본 값 기억)을 흐림 폭만 남기고 보는 칸 위 끝으로 옮겨요
    //  돌려주는 값 = 보는 칸 위 끝을 더 내릴 양 (칸 부모 단위 · 격자 배율 반영). 흐림은 위아래 같이 바뀌어요 (아래는 여백 30 이 그대로라 끝 줄은 안 흐려요)
    readonly System.Collections.Generic.Dictionary<RectTransform, int> soPadTop0 = new System.Collections.Generic.Dictionary<RectTransform, int>();
    float SoClipExtra(RectTransform v, float fade)
    {
        var sr = v.GetComponentInParent<ScrollRect>();
        var content = sr != null ? sr.content : null;
        var lg = content != null ? content.GetComponent<LayoutGroup>() : null;
        if(lg == null) return 0f;
        if(!soPadTop0.TryGetValue(v, out int p0)) { p0 = Mathf.Max(lg.padding.top, 30); soPadTop0[v] = p0; }   // 30 = 원래 여백 (GlobalStyleUI 흐림 30 과 같아요)
        bool on = Tuning.Get("equip_bag_clip", 1f) > 0f;
        int f = on ? Mathf.RoundToInt(fade) : p0;
        if(lg.padding.top != f) { lg.padding.top = f; LayoutRebuilder.MarkLayoutForRebuild(content); }
        var rm = v.GetComponent<RectMask2D>();
        int soft = on ? f : Mathf.RoundToInt(Tuning.Get("scroll_fade", 30f));
        if(rm != null && rm.softness.y != soft) rm.softness = new Vector2Int(rm.softness.x, soft);
        if(!on) return 0f;
        float k = v.parent != null && v.parent.lossyScale.y > 0f ? content.lossyScale.y / v.parent.lossyScale.y : 1f;
        return (p0 - f) * k;
    }

    bool SetupEquipSortBar()
    {
        if(esMiddle == null) return false;   // 장비 창을 찾은 뒤 (SetupEquipSetBar)
        var bag = esMiddle.parent != null ? esMiddle.parent.Find("Equips") as RectTransform : null;
        var menu = bag != null ? bag.Find("Menu") as RectTransform : null;
        var tabs = bag != null ? bag.Find("Tabs") as RectTransform : null;
        if(bag == null || menu == null || tabs == null) return false;
        tabs.offsetMax -= new Vector2(0f, SoRowH);   // 칸 묶음 위 끝을 한 줄만큼 내려요
        // 위 영역(Middle)은 위 끝 기준으로 줄일 수 있게 pivot 을 위로 (자리는 그대로)
        float top = esMiddle.anchoredPosition.y + esMiddle.rect.height * (1f - esMiddle.pivot.y);
        esMiddle.pivot = new Vector2(esMiddle.pivot.x, 1f);
        esMiddle.anchoredPosition = new Vector2(esMiddle.anchoredPosition.x, top);
        soMidTop = top;
        // 버튼 줄 여백 (2026-11-26 사용자: "버튼들이 끝에 딱 붙어 있어 답답해"): 판 아래를 늘려 버튼 밑 여백, 버튼 줄 양옆·사이 여백
        float padB = Tuning.Get("equip_btn_pad_bottom", 30f);
        esMiddle.sizeDelta += new Vector2(0f, padB);   // pivot 이 위라서 아래로만 늘어요
        bag.offsetMax -= new Vector2(0f, padB);         // 가방도 그만큼 아래로 (판과 겹치지 않게)
        var btnRow = esMiddle.Find("Buttons");
        var hl = btnRow != null ? btnRow.GetComponent<HorizontalLayoutGroup>() : null;
        if(hl != null) {
            int side = Mathf.RoundToInt(Tuning.Get("equip_btn_pad_side", 32f));
            hl.padding.left = side; hl.padding.right = side;
            hl.spacing = Tuning.Get("equip_btn_gap", 16f);
        }
        soMidH = esMiddle.rect.height;
        // 배경 나누기 (2026-11-26 사용자: 한 색보다 나눈 게 좋아 보여 → 추천): 위 영역 = 테두리 있는 둥근 판, 바깥 바탕·맨 위 띠 = 진한 파랑
        // 판은 위 영역과 따로 (양옆으로 더 넓게, 2026-11-26 사용자: "창을 좀 더 키워 봐 오른쪽 왼쪽으로") — 위 영역 자체 배경은 투명
        var midImg = esMiddle.GetComponent<Image>();
        if(midImg != null) midImg.color = new Color(1f, 1f, 1f, 0f);
        soPanel = Rect("TopPanel (remaster)", esMiddle, Vector2.zero, Vector2.zero);
        soPanel.anchorMin = Vector2.zero; soPanel.anchorMax = Vector2.one; soPanel.pivot = new Vector2(0.5f, 0.5f);
        soPanel.SetAsFirstSibling();   // 맨 뒤
        var pimg = soPanel.gameObject.AddComponent<Image>();
        pimg.sprite = MapSprite("eq_top_panel");
        pimg.type = Image.Type.Sliced; pimg.pixelsPerUnitMultiplier = 1f;
        pimg.raycastTarget = false;
        Color back = Hex("#123a8c");
        var winImg = bag.parent != null ? bag.parent.GetComponent<Image>() : null;
        if(winImg != null) winImg.color = back;
        var topbar = bag.parent != null ? bag.parent.Find("Topbar") : null;
        var tbImg = topbar != null ? topbar.GetComponent<Image>() : null;
        if(tbImg != null) tbImg.color = back;
        // 맨 위 띠 오른쪽 '일괄 분해' (2026-11-26: 분해 창 A 를 여는 곳)
        // → 1·2·3·4 프리셋 줄 오른쪽 빈자리로 (2026-11-28 사용자: 일괄 분해가 잘려요 — 맨 위 띠는 화면 위 끝·노치에 걸려요)
        //  Equip Set(472×50, 왼쪽 위 기준) 안 px: 오른쪽 끝 = 장착 칸 상자 오른쪽 (Equip Set 왼쪽에서 약 914 단위), 높이 = 프리셋 칸(75)
        // 오른쪽 끝 = 아래 회색 장착 칸 판(Group_Slots) 오른쪽 끝 (2026-11-28 사용자: "일괄 분해 오른쪽 끝이랑 밑에 회색 오른쪽 끝을 맞춰 줘")
        //  → 회색 판에 오른쪽 위 기준으로 붙여요 (화면 비율이 달라도 끝이 맞아요). 높이 = 프리셋 탭 줄 (회색 판 위 끝에서 dismantle_btn_up 위)
        var gs = bag.parent != null ? bag.parent.Find("Middle/Group_Slots") as RectTransform : null;
        if(gs != null && EqRecOn) {
            // 추천 장착 A (2026-12-02): [추천 장착] [분해하기] 같은 폭 두 개 (EquipRecommendUI.cs)
            RqSetupButtons(gs, () => { if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX(); ShowDismantle(true); });
        } else if(gs != null) {
            float bx = 0f, bw = 92f, bh = 25f;
            var holder = new GameObject("Dismantle (remaster)", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(gs, false);
            holder.anchorMin = holder.anchorMax = new Vector2(1f, 1f);
            holder.pivot = new Vector2(1f, 0f);
            holder.sizeDelta = new Vector2(bw * K, bh * K);
            holder.anchoredPosition = new Vector2(0f, Tuning.Get("dismantle_btn_up", 20f));
            holder.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;   // 회색 판엔 가로 정렬이 있어요
            Plate(holder, "mg_btn_p", bx, 0f, bw, bh, 3f);
            GameFont(PxText(holder, "분해하기", bx + bw / 2f, bh / 2f, 11.5f, Color.white, 1f, MgEdge), true, MgEdge);   // '일괄 분해' → '분해하기' (2026-11-28 사용자: 한 개 분해 버튼을 없애서 이름 바꿔요)
            JobHit(holder, "OpenDismantle", bx, 0f, bw, bh, () => { if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX(); ShowDismantle(true); });
        } else if(topbar != null) {
            float th = ((RectTransform)topbar).rect.height / K;
            Plate(topbar, "mg_btn_p", 360f - 12f - 92f, (th - 30f) / 2f, 92f, 30f, 3f);
            GameFont(PxText(topbar, "분해하기", 360f - 12f - 46f, th / 2f, 12f, Color.white, 1f, MgEdge), true, MgEdge);
            JobHit(topbar, "OpenDismantle", 360f - 12f - 92f, (th - 30f) / 2f, 92f, 30f, () => { if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX(); ShowDismantle(true); });
        }
        soBag = bag; soBagTop = bag.offsetMax.y;
        EqRestyle(bag);   // 장비 창 A 배치 + 남색 (2026-11-28)
        foreach(Transform t in tabs) { var v = t.Find("Viewport") as RectTransform; if(v != null) soViews.Add(v); }
        soRow = Rect("SortBar (remaster)", bag, Vector2.zero, Vector2.zero);
        soRow.anchorMin = new Vector2(0.5f, 1f); soRow.anchorMax = new Vector2(0.5f, 1f); soRow.pivot = new Vector2(0.5f, 1f);
        float w = 5f * SoChipW + SoArrowW + 5f * SoGap;
        soRow.sizeDelta = new Vector2(w * K, SoRowH);
        soMenuH = menu.rect.height;
        soRow.anchoredPosition = new Vector2(0f, -(soMenuH + 4f * 1.709f + Tuning.Get("equip_sort_down", 12f)));   // 탭 줄 아래 4px + 조금 더 (ApplyBagLayout 에서 매 프레임)
        return true;
    }

    void BuildEquipSortBar()
    {
        for(int i = soRow.childCount - 1; i >= 0; i--) Destroy(soRow.GetChild(i).gameObject);
        int mode = EquipSorting.Mode;
        for(int i = 0; i < 5; i++) {
            int ii = i;
            float x = i * (SoChipW + SoGap);
            bool on = i == mode;
            Plate(soRow, on ? "so_chip_on" : "so_chip_off", x, 0f, SoChipW, SoChipH, on ? 2f : 0f);
            var t = PxText(soRow, EquipSorting.SortNames[i], x + SoChipW / 2f, SoChipH / 2f, 9.1f, on ? Color.white : Hex("#cfe2ff"), on ? 1f : 0f, MgEdge);
            GameFont(t, on, MgEdge);
            JobHit(soRow, "Sort" + i, x, 0f, SoChipW, SoChipH, () => {
                if(EquipSorting.Mode == ii) return;
                EquipSorting.Mode = ii;
                if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
            });
        }
        float ax = 5f * (SoChipW + SoGap);
        Plate(soRow, EquipSorting.Ascending ? "so_arrow_up" : "so_arrow_dn", ax, 0f, SoArrowW, SoChipH, 2f);
        JobHit(soRow, "SortDir", ax, 0f, SoArrowW, SoChipH, () => {
            EquipSorting.Ascending = !EquipSorting.Ascending;
            if(SoundManager.Instance != null) SoundManager.Instance.playClickSFX();
        });
    }

    // ---- 장비 창 A 배치 + B 색 (2026-11-28 사용자 "장비 창은 A 좋은데 색감은 B처럼", previews/used/equip2_abcd.png · equip2_preview.js)
    // - 색: 바탕·맨 위 띠 #10153a, 위 판·정보 판·칸은 남색 그림 (eq_top_panel_n · eq_info_n · eq_box_n)
    // - 고른 장비(Equip Info, 게임 단위 · 왼쪽 위 기준): 아이콘 칸 (30, 30, 252) · 등급 배지는 아이콘 위 가운데 · 이름은 오른쪽 위 (318, 30) 왼쪽 맞춤
    //   별 10개는 이름 밑 (318, 99) · 능력치는 그 밑 (318, 168, 664 × 314)
    // - equip_style_a 0 이면 예전 그대로
    void EqRestyle(RectTransform bag)
    {
        if(Tuning.Get("equip_style_a", 1f) <= 0f) return;
        var win = bag.parent;
        Color navy = Hex("#10153a");
        var wi = win != null ? win.GetComponent<Image>() : null; if(wi != null) wi.color = navy;
        var tb = win != null ? win.Find("Topbar") : null; var tbi = tb != null ? tb.GetComponent<Image>() : null; if(tbi != null) tbi.color = navy;
        if(soPanel != null) { var pi = soPanel.GetComponent<Image>(); if(pi != null) pi.sprite = MapSprite("eq_top_panel_n"); }
        var menu = bag.Find("Menu"); var mi = menu != null ? menu.GetComponent<Image>() : null; if(mi != null) mi.color = Hex("#141a44");
        // 가방 바탕 (부위 탭 판 5개, 원래 #022c72 파랑) → 미리보기 A·B 바탕 남색 (2026-11-28 화면 비교 shot_req_15)
        var bagTabs = bag.Find("Tabs");
        if(bagTabs != null) foreach(Transform t in bagTabs) { var ti = t.GetComponent<Image>(); if(ti != null) ti.color = navy; }
        var info = esMiddle != null ? esMiddle.Find("Equip Info") as RectTransform : null;
        if(info == null) return;
        EqSprite(info, "eq_info_n");
        foreach(var n in new[] { "Equip Grade", "Equip Stats" }) { var t = info.Find(n); if(t != null) EqSprite(t, "eq_box_n"); }
        // 아이콘 뒤 어두운 상자는 미리보기 C 에 없어요 → 투명 (누르는 자리는 그대로)
        { var t = info.Find("Equip Image"); var ii = t != null ? t.GetComponent<Image>() : null; if(ii != null) ii.color = new Color(1f, 1f, 1f, 0f); }
        var nm = info.Find("Equip Name"); var nmi = nm != null ? nm.GetComponent<Image>() : null; if(nmi != null) nmi.color = new Color(1f, 1f, 1f, 0f);
        eqInfo = info;
        EqLayout();
    }

    // 고른 장비 칸 = 미리보기 C (2026-11-28 사용자 "장비는 C로, 별은 상세 스탯 오른쪽 끝이랑 맞게" · previews/used/equip_detail_abc.png · equip_detail_preview.js)
    //  미리보기 좌표 = 카드 테두리(3px) 안쪽 기준 (안쪽 341 × 184 px). 미리보기 카드는 347 × 190 이지만 게임 카드의 보이는 크기는
    //  (Equip Info − 그림자 여백 24) / 3 = 약 338.7 × 182 px 라서, 안쪽 크기 비율(eqSx · eqSy)로 옮겨요 (2026-11-28 화면 비교 shot_req_17:
    //  예전엔 px × 3 그대로라 상세 스탯 칸이 오른쪽 테두리에 붙고, 아이콘이 3px 왼쪽 위로 어긋났어요)
    //  게임 단위 (Equip Info 왼쪽 위에서) = 12(그림자 여백) + 3 × (3(테두리) + px × 비율)
    //  맨 위 머리 띠 (등급 색으로 물듦, 높이 36): 가운데 이름 / 왼쪽 아이콘 86 (10, 46) + 아래 등급 알약 (25, 140) / 오른쪽 별 (108, 위 46) · 상세 스탯 (108, 70, 229 × 108)
    //  원래 등급·이름 글자·판은 숨기고 같은 글을 따라 써요 (원래 코드가 크기를 다시 정해서). 창이 보일 때마다 자리를 다시 맞춰요
    RectTransform eqInfo;
    TextMeshProUGUI eqGradeTx, eqNameTx, eqHeadTx; Image eqGradePill, eqHead;
    Image eqEmptySlot, eqEmptyPill; TextMeshProUGUI eqEmptyQ, eqEmptyTitle, eqEmptyHint1, eqEmptyHint2; GameObject[] eqFakeBtns;   // 아무것도 안 골랐을 때 (미리보기 B)
    float eqSx = 1f, eqSy = 1f;
    float EqX(float px) => 12f + 3f * (3f + px * eqSx);
    float EqY(float py) => 12f + 3f * (3f + py * eqSy);
    void EqLayout()
    {
        if(eqInfo == null || Tuning.Get("equip_style_a", 1f) <= 0f) return;
        var info = eqInfo;
        if(info.rect.width > 100f && info.rect.height > 100f) {
            eqSx = ((info.rect.width - 24f) / 3f - 6f) / 341f;
            eqSy = ((info.rect.height - 24f) / 3f - 6f) / 184f;
        }
        void Place(Transform t, float cx, float cy, float w, float h)
        {
            var rt = t as RectTransform; if(rt == null) return;
            var a = new Vector2(0f, 1f); var pos = new Vector2(cx, -cy); var size = new Vector2(w, h);
            if(rt.anchorMin != a || rt.anchorMax != a) { rt.anchorMin = rt.anchorMax = a; }
            if(rt.pivot != new Vector2(0.5f, 0.5f)) rt.pivot = new Vector2(0.5f, 0.5f);
            if(rt.sizeDelta != size) rt.sizeDelta = size;
            if(rt.anchoredPosition != pos) rt.anchoredPosition = pos;
        }
        var img = info.Find("Equip Image");
        if(img != null) {
            float isz = 86f * 3f * eqSx;
            Place(img, EqX(53f), EqY(89f), isz, isz);
            // 미리보기 C = 등급 색 아이콘이 86px 칸을 꽉 채워요 (예전: 1.1배라 작게 들어가고 둘레에 어두운 상자가 보였어요 — 2026-11-28 화면 비교 shot_req_15)
            var fr = img.Find("Equip Frame") as RectTransform;
            if(fr != null) {
                float fw = Mathf.Max(fr.rect.width, fr.rect.height), k = fw > 1f ? isz / fw : 1.1f;
                if(Mathf.Abs(fr.localScale.x - k) > 0.001f) fr.localScale = new Vector3(k, k, 1f);
            }
        }
        var st = info.Find("Equip Stats");
        if(st != null) Place(st, EqX(108f + 114.5f), EqY(70f + 54f), 229f * 3f * eqSx, 108f * 3f * eqSy);
        var stars = info.Find("Stars") as RectTransform;
        if(stars != null) {
            var hl = stars.GetComponent<HorizontalLayoutGroup>(); if(hl != null && hl.childAlignment != TextAnchor.MiddleLeft) hl.childAlignment = TextAnchor.MiddleLeft;
            float pw = 0f, ph = 46f; int n = 0;
            foreach(RectTransform c in stars) { if(!c.gameObject.activeSelf) continue; pw += c.rect.width; ph = Mathf.Max(ph, c.rect.height); n++; }
            if(hl != null) pw += hl.spacing * Mathf.Max(0, n - 1) + hl.padding.left + hl.padding.right;
            if(pw > 1f) {
                float k = 229f * 3f * eqSx / pw;   // 오른쪽 끝 = 상세 스탯 칸 오른쪽 끝 (108 + 229)
                var a = new Vector2(0f, 1f);
                if(stars.anchorMin != a || stars.anchorMax != a) { stars.anchorMin = stars.anchorMax = a; }
                if(stars.pivot != new Vector2(0f, 0.5f)) stars.pivot = new Vector2(0f, 0.5f);
                var size = new Vector2(pw, ph); if(stars.sizeDelta != size) stars.sizeDelta = size;
                if(Mathf.Abs(stars.localScale.x - k) > 0.001f) stars.localScale = new Vector3(k, k, 1f);
                var pos = new Vector2(EqX(108f), -(EqY(46f) + ph * k / 2f)); if(stars.anchoredPosition != pos) stars.anchoredPosition = pos;
            }
        }
        EqLabels(info, info.Find("Equip Grade"), info.Find("Equip Name"));
        if(esMiddle != null) EqColors(esMiddle);
    }

    // 프리셋 1~4 · 장착/강화/합성 버튼 색 = 미리보기 A (equip2_preview.js, 2026-11-28 화면 비교 shot_req_15)
    //  프리셋: 고른 것 빨강(eq_set_on) / 나머지 보라(eq_set_off). 원래 TabGroup 이 색을 바꿔도 매 프레임 흰색 + 우리 그림으로
    //  버튼: 장착·장착 해제 = 금 · 강화 = 파랑 · 합성 = 초록 · 누를 수 없으면 회색 (모든 창 공통)
    static readonly (string name, string sprite)[] EqBtnSprites = {
        ("Button_Equip", "eq_btn_gold"), ("Button_Unequip", "eq_btn_gold"), ("Button_Upgrade", "eq_btn_blue"), ("Button_Fuse", "eq_btn_green") };
    void EqColors(Transform mid)
    {
        var em = EquipManager.Instance; int cur = em != null ? em.CurrentSet : 0;
        for(int i = 0; i < 4; i++) {
            var t = mid.Find("Equip Set/Set" + (i + 1)); var im = t != null ? t.GetComponent<Image>() : null; if(im == null) continue;
            var s = MapSprite(i == cur ? "eq_set_on" : "eq_set_off");
            if(s != null && im.sprite != s) { im.sprite = s; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; }
            if(im.color != Color.white) im.color = Color.white;
        }
        foreach(var (n, sp) in EqBtnSprites) {
            var t = mid.Find("Buttons/" + n); var im = t != null ? t.GetComponent<Image>() : null; if(im == null) continue;
            var b = t.GetComponent<Button>();
            if(b != null && b.transition == Selectable.Transition.SpriteSwap) b.transition = Selectable.Transition.ColorTint;   // 눌렀을 때 원래 하늘색 그림이 나오지 않게
            var s = MapSprite(b != null && !b.interactable ? "eq_btn_gray" : sp);
            if(s != null && im.sprite != s) { im.sprite = s; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; }
            if(im.color != Color.white) im.color = Color.white;
        }
        EqFakeButtons(mid, em != null && em.SelectedEquip == null);
    }

    // 아무것도 안 골랐을 때 버튼 줄 = 회색 [장 착][강 화][합 성] (미리보기 B). 원래 버튼은 그때 꺼져 있어서, 같은 줄(가로 정렬)에 누를 수 없는 회색 판을 대신 켜요
    //  크기·정렬·글자 = 원래 [강 화] 버튼을 따라 해요 (글자 오브젝트를 복사). 장비를 고르면 끄고 원래 버튼이 나와요
    void EqFakeButtons(Transform mid, bool on)
    {
        var row = mid.Find("Buttons"); if(row == null) return;
        if(eqFakeBtns == null) {
            var refBtn = row.Find("Button_Upgrade") as RectTransform;
            var refTx = refBtn != null ? refBtn.GetComponentInChildren<TMP_Text>(true) : null;
            if(refBtn == null || refTx == null) return;
            string[] labels = { "장 착", "강 화", "합 성" };
            var refLe = refBtn.GetComponent<LayoutElement>();
            eqFakeBtns = new GameObject[labels.Length];
            for(int i = 0; i < labels.Length; i++) {
                var go = new GameObject("EmptyBtn" + i + " (remaster)", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                var rt = (RectTransform)go.transform; rt.SetParent(row, false); rt.sizeDelta = refBtn.sizeDelta;
                var im = go.GetComponent<Image>(); im.sprite = MapSprite("eq_btn_gray"); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; im.raycastTarget = false;
                var le = go.GetComponent<LayoutElement>();
                if(refLe != null) {
                    le.minWidth = refLe.minWidth; le.preferredWidth = refLe.preferredWidth; le.flexibleWidth = refLe.flexibleWidth;
                    le.minHeight = refLe.minHeight; le.preferredHeight = refLe.preferredHeight; le.flexibleHeight = refLe.flexibleHeight;
                }
                var tx = Instantiate(refTx.gameObject, rt, false).GetComponent<TMP_Text>();
                tx.text = labels[i]; tx.raycastTarget = false;
                go.SetActive(false);
                eqFakeBtns[i] = go;
            }
        }
        foreach(var g in eqFakeBtns) if(g != null && g.activeSelf != on) g.SetActive(on);
    }

    void EqLabels(RectTransform info, Transform grade, Transform name)
    {
        var gtx = grade != null ? grade.GetComponentInChildren<TMP_Text>(true) : null;
        var ntx = name != null ? name.GetComponentInChildren<TMP_Text>(true) : null;
        var gImg = grade != null ? grade.GetComponent<Image>() : null; if(gImg != null && gImg.enabled) gImg.enabled = false;
        if(gtx != null && gtx.enabled) gtx.enabled = false;
        if(ntx != null && ntx.enabled) ntx.enabled = false;
        float vw = (info.rect.width - 24f) / 3f;   // 칸 그림의 보이는 폭 (px)
        if(eqHead == null) {
            // 원래 칸 글자(능력치·Lv)만 먼저 다듬고, 우리 글자는 그 뒤에 만들어요 (CrispTexts 가 우리 글자까지 다른 글꼴로 바꿨어요 — 2026-11-28 화면 비교 shot_req_15)
            CrispTexts(info, true);
            // Plate·PxTextG 는 px × 3 이라 그림자 여백 4px 를 더해요. 글자 = 원래 게임 글꼴 + 외곽선 (미리보기와 같은 글꼴)
            eqHead = Plate(info, "eq_head", 7f, 7f, vw - 6f, 33f, 0f, "GradeHead (remaster)");   // 카드 테두리(3px) 안쪽에 딱 (2026-11-28 사용자: 띠 아랫줄이 오른쪽으로 튀어나와요)
            eqHeadTx = PxTextG(info, "", 4f + 12f, 4f + 17f, 11f, Color.white, 1.2f, TextAlignmentOptions.Left);
            eqNameTx = PxTextG(info, "", 4f + vw / 2f, 4f + 17f, 15f, Color.white, 1.6f, TextAlignmentOptions.Center, vw - 120f);
            eqNameTx.enableAutoSizing = true; eqNameTx.fontSizeMax = 15f * K; eqNameTx.fontSizeMin = 9f * K;
            eqGradePill = Plate(info, "eq_grade_pill", 4f + 25f, 4f + 140f, 56f, 18f, 3f, "GradePill (remaster)");
            eqGradeTx = PxTextG(info, "", 4f + 53f, 4f + 149f, 10f, Color.white, 1.2f);
            // 아무것도 안 골랐을 때 = 미리보기 B (2026-11-28 사용자 "B 좋다", previews/used/equip_empty_abc_B선택.png · equip_empty_preview.js)
            //  띠 = 같은 eq_head 를 흰색 19% 로 (왼쪽 .10 → 오른쪽 투명) + "장비를 골라 주세요" (14, #cfd8ff, 외곽선 1.4)
            //  아이콘 자리 = 점선 칸 eq_empty_slot (86) + "?" (30, #9fb0d8) · 등급 자리 = 회색 알약 eq_pill_empty (56 × 18)
            //  상세 스탯 칸 안 = "능력치" (12, #9fb0d8) + "장비를 누르면 여기에 나와요" (10, #7d8bb5), 외곽선 없이 · 버튼 줄 = 회색 [장 착][강 화][합 성] (누를 수 없음, EqFakeButtons)
            eqEmptySlot = Plate(info, "eq_empty_slot", 0f, 0f, 86f, 86f, 0f, "EmptySlot (remaster)");
            eqEmptyQ = PxTextG(info, "?", 0f, 0f, 30f, Hex("#9fb0d8"), 1.6f);
            // "?" 는 글자가 커서 원래 재질 외곽선이 두꺼운 검정으로 보였어요 (미리보기 = 얇은 남색 1.6px) → 외곽선을 반으로, 색은 남색 (2026-11-28 화면 비교 shot_req_33)
            {
                var qm = new Material(eqEmptyQ.fontSharedMaterial);
                qm.SetFloat(ShaderUtilities.ID_OutlineWidth, qm.GetFloat(ShaderUtilities.ID_OutlineWidth) * Tuning.Get("equip_empty_q_outline", 0.5f));
                qm.SetColor(ShaderUtilities.ID_OutlineColor, Navy);
                eqEmptyQ.fontSharedMaterial = qm;
            }
            eqEmptyPill = Plate(info, "eq_pill_empty", 0f, 0f, 56f, 18f, 0f, "EmptyPill (remaster)");
            eqEmptyTitle = PxTextG(info, "장비를 골라 주세요", 0f, 0f, 14f, Hex("#cfd8ff"), 1.4f);
            eqEmptyHint1 = PxTextG(info, "능력치", 0f, 0f, 12f, Hex("#9fb0d8"), 0f);
            eqEmptyHint2 = PxTextG(info, "장비를 누르면 여기에 나와요", 0f, 0f, 10f, Hex("#7d8bb5"), 0f);
        }
        // 아무것도 안 골랐을 때 원래 코드는 등급 '글자' 오브젝트를 꺼요 (EquipManager: GradeText.gameObject.SetActive(false)) → 등급 칸이 아니라 글자를 봐요 (2026-11-28 사용자: 안 골랐는데 전설 띠가 나와요)
        // 띠·이름·알약 자리를 매번 미리보기 좌표 → 게임 (EqX · EqY, 위 EqLayout 설명). 처음 만들 때 폭이 달랐을 수 있어요
        //  띠 (0, 0, 341 × 36) · 이름 가운데 (170.5, 16.5) · 등급 알약 (25, 140, 56 × 18, 그림자 여백 3) · 알약 글자 가운데 (53, 149)
        {
            void Box(RectTransform rt, float xu, float yu, float w, float h, float pad)
            {
                var p = new Vector2(xu - pad * K, -(yu - pad * K)); var s = new Vector2((w + pad * 2f) * K, (h + pad * 2f) * K);
                if(rt.anchoredPosition != p) rt.anchoredPosition = p;
                if(rt.sizeDelta != s) rt.sizeDelta = s;
            }
            void At(RectTransform rt, float xu, float yu) { var p = new Vector2(xu, -yu); if(rt.anchoredPosition != p) rt.anchoredPosition = p; }
            Box(eqHead.rectTransform, EqX(0f), EqY(0f), 341f * eqSx, 36f * eqSy, 0f);
            At(eqNameTx.rectTransform, EqX(170.5f), EqY(16.5f));
            Box(eqGradePill.rectTransform, EqX(25f), EqY(140f), 56f, 18f, 3f);
            At(eqGradeTx.rectTransform, EqX(53f), EqY(149f));
            // 빈 상태 (미리보기 B): 점선 칸은 고른 뒤 아이콘과 같은 가운데 (53, 89) · 같은 크기 · 띠 글 (170.5, 18) · 스탯 칸 안 두 줄 (222.5, 116 / 133)
            float half = 43f * eqSx * 3f;
            Box(eqEmptySlot.rectTransform, EqX(53f) - half, EqY(89f) - half, 86f * eqSx, 86f * eqSx, 0f);
            At(eqEmptyQ.rectTransform, EqX(53f), EqY(89f));
            Box(eqEmptyPill.rectTransform, EqX(25f), EqY(140f), 56f, 18f, 0f);
            At(eqEmptyTitle.rectTransform, EqX(170.5f), EqY(18f));
            At(eqEmptyHint1.rectTransform, EqX(222.5f), EqY(116f));
            At(eqEmptyHint2.rectTransform, EqX(222.5f), EqY(133f));
        }
        bool showG = gtx != null && gtx.gameObject.activeInHierarchy && !string.IsNullOrEmpty(gtx.text);
        var emgr = EquipManager.Instance;
        bool empty = emgr != null && emgr.SelectedEquip == null;   // 아무것도 안 골랐어요 (원래 코드: SelectedEquip = null + 버튼 4개 끔)
        if(eqGradePill.gameObject.activeSelf != showG) { eqGradePill.gameObject.SetActive(showG); eqGradeTx.gameObject.SetActive(showG); }
        bool headOn = showG || empty;
        if(eqHead.gameObject.activeSelf != headOn) eqHead.gameObject.SetActive(headOn);
        foreach(var g in new Graphic[] { eqEmptySlot, eqEmptyQ, eqEmptyPill, eqEmptyTitle, eqEmptyHint1, eqEmptyHint2 })
            if(g != null && g.gameObject.activeSelf != empty) g.gameObject.SetActive(empty);
        if(eqHeadTx.gameObject.activeSelf) eqHeadTx.gameObject.SetActive(false);   // 머리 띠 왼쪽 등급 글은 뺐어요 (2026-11-28 사용자: 아래 알약에 이미 나와요)
        if(empty) {
            var ec = new Color(1f, 1f, 1f, 0.19f);   // 미리보기 B 띠: 흰색 .10 → .03 → 투명 (eq_head 는 .53 → .13 → 0)
            if(eqHead.color != ec) eqHead.color = ec;
        }
        if(showG) {
            if(eqGradeTx.text != gtx.text) { eqGradeTx.text = gtx.text; eqHeadTx.text = gtx.text; }
            var gc = gtx.color; gc.a = 1f;
            if(gc.r + gc.g + gc.b > 2.7f) gc = Hex("#9aa6b8");   // 흰 글자 등급(일반) = 회색
            if(eqGradePill.color != gc) eqGradePill.color = gc;
            if(eqHead.color != gc) eqHead.color = gc;
        }
        bool showN = ntx != null && ntx.gameObject.activeInHierarchy && !string.IsNullOrEmpty(ntx.text);
        if(eqNameTx.gameObject.activeSelf != showN) eqNameTx.gameObject.SetActive(showN);
        if(showN && eqNameTx.text != ntx.text) eqNameTx.text = ntx.text;
    }

    void EqSprite(Transform t, string sprite)
    {
        var im = t.GetComponent<Image>(); if(im == null) return;
        im.sprite = MapSprite(sprite); im.color = Color.white;
        im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f;
    }
}
