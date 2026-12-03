using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 퀘스트 A (2026-11-28 사용자 "C 의 오늘 받는 상자 UI 를 A 에 넣어서 A 로")
//  미리보기: tools/ui_preview/others_preview.js 의 QA → previews/used/quest_A_single.png · 그림: render_sprites.js 의 q_*
// - 원래 업적 창(Tabs Above Buttons/Achievement)은 켜 둔 채 판·배경을 숨기고 그 위에 이 판 (출석·일일 뽑기와 같은 틀, AttendGachaUI 의 SheetHost)
// - 탭 일일 · 주간 · 업적 = AchievementManager 의 Daily_Datas · Weekly_Datas · Normal_Datas (원래 정렬: 받을 것 → 진행 중 → 받음)
// - 위 '오늘 N / M' 칸 + 상자 (일일·주간) = 원래 상자 버튼(DailyQuest_presentBox …). 업적 탭은 상자 칸 없이 바로 목록
// - 줄: 배경이 진행 막대 · 오른쪽 보상 칸이 금색이면 눌러서 받기 = 원래 AchievementData.Achieved (보상 처리 그대로)
//   원래 보상 팝업(Reward Tab, 광고 2배는 보상이 없는 버그였어요)은 닫고 작은 알림으로. 미확인 광석 보상은 고르는 창(OreEarnTab)이 그대로 떠요
// - [모두 받기] = 받을 수 있는 줄을 차례로 (광석 보상은 하나씩 받아요)
// - 줄이 많으면 판은 위 110 까지만 커지고 목록은 스크롤
// - quest_sheet_a 0 이면 원래 창
//
// 미리보기 값 (px, 360 × 780, 판 위 T, 판 테두리 3 → 안쪽 T+3)
//  제목 18 (+15) · ✕ 30 (318, +12) · 탭 바 332 × 34 (14, +51) 탭 106.67 × 28 글 12.5
//  오늘 칸 332 × 66 (14, +93): 제목 14 (+12, +8) · 설명 10 #9fb0d8 · 막대 240 × 10 (+12, +38) · 상자 칸 40 (오른쪽 10, +14) 아이콘 30
//  남은 시간 10.5 #9fb0d8 + [모두 받기 (n)] 92 × 26 (+169) · 줄 332 × 52 (+201, 58 간격): 아이콘 28 · 이름 13 · 진행 10.5 · 보상 칸 80 × 34
public partial class RemasterUI
{
    readonly SheetHost qsHost = new SheetHost { keep = new[] { "OreEarnTab" }, closePath = "Button_Back" };
    static int qsTab;   // 0 일일 · 1 주간 · 2 업적
    float qsNext, qsScroll = 1f;
    ScrollRect qsScrollRect;
    Coroutine qsClaimAll;
    const float QsTopMin = 110f;   // 판이 이보다 위로는 안 커져요 (위 재화 줄 아래)

    // 창이 켜지는 순간 바로 덮어야 해서(옛 창이 한 프레임도 안 보이게) 매 프레임 봐요. 내용 비교(QsKey)는 0.25초마다
    void UpdateQuestSheet()
    {
        QsPrune();
        AgUpdate(qsHost, "Achievement", Tuning.Get("quest_sheet_a", 1f) > 0f, QsBuild, () => {
            if(qsClaimAll != null && qsFrozenKey != null) return qsFrozenKey;   // 모두 받기 중엔 다시 안 그려요 (흔들림)
            if(qsHost.key != null && Time.unscaledTime < qsNext) return qsHost.key;
            qsNext = Time.unscaledTime + 0.25f;
            return QsKey();
        });
        QsLiveTick();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(qsHost.layer != null && Input.GetKeyDown(KeyCode.C)) QsDevAllDone();
#endif
    }

    // [개발] C: 퀘스트 창이 열려 있을 때 지금 탭의 퀘스트를 모두 '받을 수 있음'으로 (지금 단계만 · 보상은 안 줘요) — 모두 받기 시험 (2026-12-02 사용자)
    void QsDevAllDone()
    {
        var am = AchievementManager.instance;
        if(am == null) return;
        int n = 0;
        foreach(var d in QsList(am)) {
            if(d == null || d.hasEarnedPrize) continue;
            AchievementManager.DevDone[d] = d.CurrentQuest;
            n++;
        }
        am.SetQuestText();   // 바로 반영 (원래는 0.1초마다)
        qsHost.key = null; qsNext = 0f;
        Toast($"[시험] 이 탭 퀘스트 {n}개를 받을 수 있게 했어요 (보상은 안 들어가요)", Color.white, false, 1);
        Debug.Log($"[개발] C: 퀘스트 {n}개 다 한 걸로 (지금 단계만 · 보상 없음)");
    }

    // 진행 숫자 · 막대 · 남은 시간은 그 자리에서 값만 바꿔요 (2026-12-02 사용자 "모두 받기를 누르면 UI 들 특히 문구가 좌우로 떨려")
    //  예전엔 진행 값(처치 수 · 플레이 시간 …)이 열쇠(QsKey)에 들어 있어서, 원정이 도는 동안 적을 잡을 때마다 창 전체를 0.25초마다 다시 그렸어요
    //  → 새로 만든 숫자 글은 첫 프레임 글자 사이 0 → 다음 프레임 4 (NlApply) 로 바뀌며 좌우로 떨렸어요 (+ 렉)
    readonly List<(AchievementData d, RectTransform fill, TextMeshProUGUI prog)> qsLive = new List<(AchievementData, RectTransform, TextMeshProUGUI)>();
    TextMeshProUGUI qsLeftText;
    float qsLiveNext;
    void QsLiveTick()
    {
        if(qsHost.layer == null || Time.unscaledTime < qsLiveNext) return;
        qsLiveNext = Time.unscaledTime + 0.2f;
        foreach(var (d, fill, prog) in qsLive) {
            if(d == null) continue;
            if(prog != null) { string p = QsProg(d); if(prog.text != p) prog.text = p; }
            if(fill != null) {
                float pct = d.slider != null && d.slider.maxValue > 0f ? Mathf.Clamp01(d.slider.value / d.slider.maxValue) : 0f;
                bool on = pct > 0f;
                if(fill.gameObject.activeSelf != on) fill.gameObject.SetActive(on);
                float w = Mathf.Max(11f, 327f * pct) * K;
                if(Mathf.Abs(fill.sizeDelta.x - w) > 0.5f) fill.sizeDelta = new Vector2(w, fill.sizeDelta.y);
            }
        }
        if(qsLeftText != null) { string l = QsLeft(); if(qsLeftText.text != l) qsLeftText.text = l; }
    }
    string QsProg(AchievementData d) => d.SliderText != null && !string.IsNullOrEmpty(d.SliderText.text) ? d.SliderText.text.Replace("/", " / ") : $"{(int)(d.slider != null ? d.slider.value : 0)} / {(int)(d.slider != null ? d.slider.maxValue : 0)}";
    string QsLeft()
    {
        if(qsTab == 0) { var l = System.DateTime.Today.AddDays(1) - System.DateTime.Now; return $"{(int)l.TotalHours}시간 {l.Minutes}분 뒤 새로워져요"; }
        if(qsTab == 1) {
            int days = ((int)System.DayOfWeek.Sunday - (int)System.DateTime.Now.DayOfWeek + 7) % 7;
            var l = System.TimeSpan.FromDays(days) - System.DateTime.Now.TimeOfDay; if(l.TotalSeconds < 0) l += System.TimeSpan.FromDays(7);
            return $"{l.Days}일 {l.Hours}시간 뒤 새로워져요";
        }
        return "단계를 깰 때마다 보상";
    }

    // 타워·광산 퀘스트 빼기 (2026-11-28 사용자 "타워랑 광산 퀘스트는 빼 줘") — 타워는 없앨 예정, 광산은 아직 없어서 깰 수 없고,
    //  하나라도 남아 있으면 '다 하면 상자'를 영영 못 열어요. 이름에 타워·광산·광석·제철이 들어간 퀘스트를 목록에서 빼고 칸을 지워요
    //  (저장은 퀘스트 id 로 해서 다른 퀘스트 기록은 그대로). 다시 넣으려면 (플레이 다시 시작):
    //  quest_prune_tower 0 = 타워 퀘스트 다시 · quest_prune_mine 0 = 광산·광석·제철 퀘스트 다시 (광산은 기능을 없앤 게 아니라 나중에 다시 넣어요 — 2026-11-28 사용자)
    //  + 스탯 퀘스트 8개 ('데미지 스탯 @레벨 달성' …): 능력치 포인트를 없애고 레벨 보너스로 바꿔서 (2026-12-02 사용자 B안) 깰 수 없어요 — quest_prune_stat 0 = 다시
    bool qsPruned;
    static readonly string[] QsTowerWords = { "타워" }, QsMineWords = { "광산", "광석", "제철" }, QsStatWords = { "스탯" };
    void QsPrune()
    {
        if(qsPruned) return;
        var am = AchievementManager.instance;
        if(am == null || am.AchievementDatas == null) return;
        qsPruned = true;
        bool tower = Tuning.Get("quest_prune_tower", 1f) > 0f, mine = Tuning.Get("quest_prune_mine", 1f) > 0f;
        bool stat = StatsManager.LevelBonusOn && Tuning.Get("quest_prune_stat", 1f) > 0f;
        if(!tower && !mine && !stat) return;
        var parents = new[] { am.Daily_Datas_Parent, am.Weekly_Datas_Parent, am.Normal_Datas_Parent };
        int n = 0;
        foreach(var d in new List<AchievementData>(am.AchievementDatas)) {
            if(d == null) continue;
            string q = d.QuestName ?? "";
            bool hit = false;
            if(tower) foreach(var w in QsTowerWords) if(q.Contains(w)) hit = true;
            if(mine) foreach(var w in QsMineWords) if(q.Contains(w)) hit = true;
            if(stat) foreach(var w in QsStatWords) if(q.Contains(w)) hit = true;
            if(!hit) continue;
            am.AchievementDatas.Remove(d); am.Daily_Datas.Remove(d); am.Weekly_Datas.Remove(d); am.Normal_Datas.Remove(d);
            // 목록 칸 = 부모(Daily_Datas_Parent …)의 자식. 바로 떼어 내고 지워요 (원래 ReorderQuests 가 남은 칸을 못 찾아 멈추지 않게)
            Transform item = d.transform;
            while(item.parent != null && System.Array.IndexOf(parents, item.parent) < 0) item = item.parent;
            if(item.parent != null) { item.SetParent(null, false); Destroy(item.gameObject); } else Destroy(d.gameObject);
            n++;
        }
        if(n > 0) Debug.Log($"[퀘스트] 타워·광산·스탯 퀘스트 {n}개를 뺐어요");
    }

    List<AchievementData> QsList(AchievementManager am) => qsTab == 0 ? am.Daily_Datas : qsTab == 1 ? am.Weekly_Datas : am.Normal_Datas;
    static bool QsReady(AchievementData d) => d != null && d.isCompleted && !d.hasEarnedPrize;
    // 탭 빨간 점 (2026-11-30 빨간 점 점검: 옛 탭 알림은 숨겨지고 새 탭엔 없었어요) — 그 탭에 받을 퀘스트나 열 상자가 있으면
    static bool QsTabDot(AchievementManager am, int tab)
    {
        var list = tab == 0 ? am.Daily_Datas : tab == 1 ? am.Weekly_Datas : am.Normal_Datas;
        if(list != null) foreach(var d in list) if(QsReady(d)) return true;
        if(tab == 0) return am.DailyQuest_presentBox != null && am.DailyQuest_presentBox.interactable && !am.dailyRewarded;
        if(tab == 1) return am.WeeklyQuest_presentBox != null && am.WeeklyQuest_presentBox.interactable && !am.weeklyRewarded;
        return false;
    }

    string QsKey()
    {
        var am = AchievementManager.instance;
        if(am == null) return "";
        var sb = new System.Text.StringBuilder();
        sb.Append(qsTab).Append('|');   // 남은 시간 · 진행 값은 빼요 — 그 자리에서 바꿔요 (QsLiveTick)
        foreach(var d in QsList(am)) if(d != null) sb.Append(d.isCompleted ? 'c' : '-').Append(d.hasEarnedPrize ? 'e' : '-').Append(d.CurrentQuest).Append(',');
        for(int t = 0; t < 3; t++) sb.Append(QsTabDot(am, t) ? 'D' : '.');
        sb.Append(am.DailyQuest_presentBox != null && am.DailyQuest_presentBox.interactable).Append(am.dailyRewarded).Append(am.WeeklyQuest_presentBox != null && am.WeeklyQuest_presentBox.interactable).Append(am.weeklyRewarded);
        return sb.ToString();
    }

    // 퀘스트 이름 → 아이콘 (게임 그림, Resources/RemasterUI) · v3 false = 예전 그림 (새 그림이 아직 없을 때 QsRow 가 다시 불러요)
    static string QsIcon(string n, bool v3 = true)
    {
        n = n ?? "";
        v3 = v3 && IconV3On;   // ui_icon_v3 0 = 예전 그림
        if(n.Contains("플레이")) return "Icon_Timer";
        if(n.Contains("일일 퀘스트")) return "ItemIcon_Calendar_Check";
        if(n.Contains("보스") && !n.Contains("도감")) return "PictoIcon_Boss";
        if(n.Contains("도감")) return "ItemIcon_Book_1_Purple";
        if(n.Contains("몬스터") || n.Contains("처치")) return "ItemIcon_Skull";
        if(n.Contains("뽑기")) return "ItemIcon_Chest_Gold";
        if(n.Contains("광석") || n.Contains("광산") || n.Contains("제철")) return "Ore";
        if(n.Contains("타워")) return "ItemIcon_Map";
        if(n.Contains("행성")) return "ItemIcon_Earth";
        if(n.Contains("스테이지") || n.Contains("사냥터")) return "ItemIcon_Battle";
        if(n.Contains("스탯")) return v3 ? QsStatIcon(n) : "ItemIcon_Damage";
        if(n.Contains("목걸이") || n.Contains("반지") || n.Contains("유물") || n.Contains("장신구") || n.Contains("별의 핵") || n.Contains("고서")) return v3 ? QsEquipIcon(n) : "ItemIcon_Gear_Ring";
        if(n.Contains("레벨")) return "ItemIcon_Star_Gold";
        return "ItemIcon_Trophy_Gold";
    }
    // 스탯 퀘스트 = 그 스탯 그림 (2026-12-02 사용자 "설명이랑 아이콘이 안 맞아" — 예전엔 8개 다 폭발 그림)
    //  그림 = tools/ui_preview/ui_icons_v3.js (데미지 E = 구리 탄두 탄 + 맞은 빛 · 스턴 B = 소용돌이 + 별 · 나머지 A) → IconV3_Stat_* · 미리보기 previews/used/quest_icons_v2.png
    static string QsStatIcon(string n)
    {
        if(n.Contains("치명타 데미지")) return "IconV3_Stat_CritD";   // '데미지' 보다 먼저
        if(n.Contains("치명타")) return "IconV3_Stat_CritP";
        if(n.Contains("데미지")) return "IconV3_Stat_Dmg";
        if(n.Contains("공격속도") || n.Contains("공격 속도")) return "IconV3_Stat_Rate";
        if(n.Contains("총알속도") || n.Contains("총알 속도")) return "IconV3_Stat_BSpeed";
        if(n.Contains("스턴")) return "IconV3_Stat_Stun";
        if(n.Contains("경험치")) return "IconV3_Stat_Exp";
        if(n.Contains("골드")) return "IconV3_Stat_Gold";
        return "ItemIcon_Damage";
    }
    // 장비 퀘스트 = 상점 장비 뽑기 줄과 같은 장비 그림 (2026-12-02 사용자 "장비 5개는 우리 상점에 있는 거 쓸까")
    //  상점 = 씬 Offers/<Ring|Necklace|Relics|Accessory|Book> Gacha 의 ItemIcon (2D Pixel RPG Icon Pack) → 복사본 Resources/RemasterUI/EqIcon_* (점 필터 그대로)
    static string QsEquipIcon(string n)
    {
        if(n.Contains("반지")) return "EqIcon_Ring";
        if(n.Contains("목걸이")) return "EqIcon_Necklace";
        if(n.Contains("유물")) return "EqIcon_Relic";
        if(n.Contains("장신구") || n.Contains("별의 핵")) return "EqIcon_Accessory";
        if(n.Contains("고서")) return "EqIcon_Book";
        return "ItemIcon_Gear_Ring";
    }
    static string QsRewardName(AchievementData.rewardType t)
    {
        switch(t) {
            case AchievementData.rewardType.Diamond: return "다이아";
            case AchievementData.rewardType.Money: return "골드";
            case AchievementData.rewardType.AutoFarm: return "자동 사냥";
            case AchievementData.rewardType.NormalTicket: return "일반 뽑기권";
            case AchievementData.rewardType.SpecialTicket: return "스페셜 뽑기권";
            case AchievementData.rewardType.StoneTicket: return "강화석 뽑기권";
            case AchievementData.rewardType.UnminedOre: return "미확인 광석";
            default: return "부품";
        }
    }

    void QsBuild()
    {
        var am = AchievementManager.instance;
        if(am == null) return;
        var list = QsList(am);
        int n = list != null ? list.Count : 0, ready = 0;
        if(list != null) foreach(var d in list) if(QsReady(d)) ready++;
        bool card = qsTab != 2;
        float headY = card ? 169f : 93f, rowsY = card ? 201f : 125f;   // 판 안쪽 위(T+3) 기준이 아니라 판 위(T) 기준 (테두리 3 포함)
        float need = rowsY + Mathf.Max(1, n) * 58f - 6f + 20f;
        float H = Mathf.Min(need, MdNavY - QsTopMin), T = MdNavY - H;
        if(qsScrollRect != null) qsScroll = qsScrollRect.verticalNormalizedPosition;
        qsLive.Clear(); qsLeftText = null;
        var s = AgBody(qsHost, T, H, "q_sheet", "퀘스트");

        // 탭
        Plate(s, "q_tabs", 14f, T + 51f, 332f, 34f, 0f);
        string[] names = { "일일", "주간", "업적" };
        float tw = (332f - 6f - 6f) / 3f;
        for(int i = 0; i < 3; i++) {
            float x = 14f + 3f + i * (tw + 3f);
            bool on = i == qsTab;
            if(on) Plate(s, "q_tab_on", x, T + 54f, tw, 28f, 0f);
            PxTextG(s, names[i], x + tw / 2f, T + 68f, 12.5f, on ? Hex("#3a2400") : Hex("#cfd8ff"));
            if(QsTabDot(am, i)) Plate(s, "mn_dot", x + tw - 9f, T + 54f - 4f, 12f, 12f, 0f);   // 탭 오른쪽 위 모서리
            int k = i;
            MdHit(s, x, T + 54f, tw, 28f, () => { if(qsTab == k) return; qsTab = k; qsScroll = 1f; qsHost.key = null; qsNext = 0f; });
        }

        // 오늘 N / M + 상자 (일일 · 주간)
        if(card) {
            float cy = T + 93f, ix = 14f + 2.5f, iy = cy + 2.5f;
            Plate(s, "q_today", 14f, cy, 332f, 66f, 0f);
            int done = 0; foreach(var d in list) if(d != null && d.hasEarnedPrize) done++;
            string title = (qsTab == 0 ? "오늘 " : "이번 주 ") + done + " / " + n;
            PxTextG(s, title, ix + 12f, iy + 8f + 8.75f, 14f, Color.white, 1.6f, TextAlignmentOptions.Left);
            // ('다 하면 상자' 문구는 뺐어요 — 2026-12-02 사용자 "다 하면 상자 문구 빼 줘")
            Plate(s, "q_bar_bg", ix + 12f, iy + 38f, 240f, 10f, 0f);
            float f = n > 0 ? Mathf.Clamp01(done / (float)n) : 0f;
            if(f > 0f) Plate(s, "q_bar_g", ix + 12f, iy + 38f, Mathf.Max(10f, 240f * f), 10f, 0f);
            var box = qsTab == 0 ? am.DailyQuest_presentBox : am.WeeklyQuest_presentBox;
            bool opened = qsTab == 0 ? am.dailyRewarded : am.weeklyRewarded;
            bool canOpen = box != null && box.interactable && !opened;
            float bx = ix + 327f - 10f - 40f, by = iy + 14f;
            Plate(s, canOpen ? "q_chestbox_on" : "q_chestbox", bx, by, 40f, 40f, 0f);
            var ci = PxAt("Chest", s, bx + 20f, by + 20f, 30f, 30f).gameObject.AddComponent<Image>();
            ci.sprite = Skin("ItemIcon_Chest_Gold"); ci.preserveAspect = true; ci.raycastTarget = false;
            if(!canOpen) ci.color = new Color(1f, 1f, 1f, opened ? 0.35f : 0.6f);
            if(opened) { var ck = PxAt("Check", s, bx + 20f, by + 20f, 24f, 24f).gameObject.AddComponent<Image>(); ck.sprite = Skin("PictoIcon_Check_1"); ck.preserveAspect = true; ck.raycastTarget = false; }
            if(canOpen) MdHit(s, bx, by, 40f, 40f, () => QsOpenBox(am, qsTab == 0));
        }

        // 남은 시간 + 모두 받기
        float hy = T + headY + 13f;
        qsLeftText = PxTextG(s, QsLeft(), 16f, hy, 10.5f, Hex("#9fb0d8"), 0f, TextAlignmentOptions.Left);
        string allT = ready > 0 ? $"모두 받기 ({ready})" : "모두 받기";
        Plate(s, ready > 0 ? "q_pill_gold" : "q_pill_gray", 360f - 16f - 92f, T + headY, 92f, 26f, 4f);
        PxTextG(s, allT, 360f - 16f - 46f, hy, 11f, Color.white, 2f);
        if(ready > 0) MdHit(s, 360f - 16f - 92f, T + headY, 92f, 26f, () => { if(qsClaimAll == null) qsClaimAll = StartCoroutine(QsClaimAll(am, qsTab)); });

        // 줄 (넘치면 스크롤)
        float viewTop = T + rowsY, viewH = MdNavY - 20f - viewTop, rowsH = Mathf.Max(1, n) * 58f - 6f;
        Transform rows = s;
        float ry0 = viewTop;
        qsScrollRect = null;
        if(rowsH > viewH + 0.5f) {
            // 스크롤 끝 흐림(scroll_fade, GlobalStyleUI 와 같은 폭)은 우리가 직접 — 보는 칸을 위아래로 흐림 폭만큼 넓히고 목록 안 여백도 그만큼,
            //  그래서 맨 위·맨 아래에선 첫 줄·끝 줄이 안 흐려지고 스크롤할 때만 끝이 흐려져요 (2026-11-28 사용자: 퀘스트 목록 위가 흐릿해요)
            float fade = Mathf.Max(0f, Tuning.Get("scroll_fade", 30f)), fp = fade / K;
            var vp = PxBox("View", s, 0f, viewTop - fp, 360f, viewH + fp * 2f);
            vp.SetSiblingIndex(1);   // 판 바로 위 (넓힌 칸이 [모두 받기] 아래 끝을 덮어 눌리지 않던 것 막기)
            vp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
            var rm = vp.gameObject.AddComponent<RectMask2D>();
            rm.softness = new Vector2Int(0, Mathf.Max(1, Mathf.RoundToInt(fade)));   // 0 이 아니면 GlobalStyleUI 가 다시 손대지 않아요
            var content = PxBox("Rows", vp, 0f, 0f, 360f, rowsH + fp * 2f);
            var sr = vp.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40f;
            sr.viewport = vp; sr.content = content;
            qsScrollRect = sr;
            rows = content; ry0 = fp;
        }
        for(int i = 0; i < n; i++) QsRow(rows, list[i], ry0 + i * 58f);
        if(qsScrollRect != null) { Canvas.ForceUpdateCanvases(); qsScrollRect.verticalNormalizedPosition = qsScroll; }
    }

    void QsRow(Transform p, AchievementData d, float y)
    {
        if(d == null) return;
        bool ready = QsReady(d), got = d.hasEarnedPrize;
        var row = PxBox("Quest", p, 0f, 0f, 360f, 780f);
        if(got) row.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
        Plate(row, ready ? "q_row_done" : "q_row", 14f, y, 332f, 52f, 0f);
        float ix = 16.5f, iy = y + 2.5f;
        float pct = d.slider != null && d.slider.maxValue > 0f ? Mathf.Clamp01(d.slider.value / d.slider.maxValue) : 0f;
        if(got) pct = 1f;
        RectTransform fillRt = null;
        if(ready || got) Plate(row, "q_fill_g", ix, iy, 327f, 47f, 0f).color = ready ? Color.white : new Color(1f, 1f, 1f, 0f);
        else {   // 진행 막대는 늘 만들어 두고 (0 이면 꺼 둬요) 값만 바꿔요 (QsLiveTick)
            var fi = Plate(row, "q_fill_b", ix, iy, Mathf.Max(11f, 327f * pct), 47f, 0f);
            fi.gameObject.SetActive(pct > 0f);
            fillRt = fi.rectTransform;
        }
        string name = d.QuestText != null ? d.QuestText.text : d.QuestName;
        var ic = PxAt("Icon", row, ix + 8f + 16f, iy + 8f + 16f, 28f, 28f).gameObject.AddComponent<Image>();
        ic.sprite = Skin(QsIcon(name)) ?? Skin(QsIcon(name, false)); ic.preserveAspect = true; ic.raycastTarget = false;   // 새 그림이 없으면 예전 그림
        float room = 257.5f - 6f - (ix + 48f);
        float fs = 13f * Mathf.Min(1f, room / Mathf.Max(1f, MeasureG(name, 13f)));
        PxTextG(row, name, ix + 48f, iy + 7f + 8.1f, fs, Color.white, 1.6f, TextAlignmentOptions.Left);
        string prog = got ? "받음" : QsProg(d);
        var progTx = PxTextG(row, prog, ix + 48f, iy + 28f + 6.6f, 10.5f, ready ? Hex("#ffd23f") : Hex("#cfd8ff"), 0f, TextAlignmentOptions.Left);
        if(!got) qsLive.Add((d, fillRt, progTx));
        // 보상 칸 = 받기 버튼 (금색일 때)
        float bx = ix + 327f - 6f - 80f, by = iy + 7f;
        Plate(row, ready ? "q_rbtn_gold" : "q_rbtn_off", bx, by, 80f, 34f, ready ? 4f : 0f);
        if(got) {
            var ck = PxAt("Check", row, bx + 40f, by + 17f, 22f, 22f).gameObject.AddComponent<Image>();
            ck.sprite = Skin("PictoIcon_Check_1"); ck.preserveAspect = true; ck.raycastTarget = false;
        } else {
            string rv = d.rewardText != null ? d.rewardText.text.Replace("개", "") : "";
            float w = 18f + 2f + MeasureG(rv, 12f), x0 = bx + 40f - w / 2f;
            var ri = PxAt("Reward", row, x0 + 9f, by + 17f, 18f, 18f).gameObject.AddComponent<Image>();
            ri.sprite = d.rewardImage != null ? d.rewardImage.sprite : null; ri.preserveAspect = true; ri.raycastTarget = false;
            if(ri.sprite == null) ri.color = Color.clear; else if(!ready) ri.color = new Color(1f, 1f, 1f, 0.6f);
            PxTextG(row, rv, x0 + 20f, by + 17f, 12f, ready ? Color.white : new Color(1f, 1f, 1f, 0.6f), 1.2f, TextAlignmentOptions.Left);
            if(ready) MdHit(row, bx, by, 80f, 34f, () => QsClaim(d, true));
        }
    }

    // 원래 받기 (Achieved: 보상 + 다음 단계 + 저장). 원래 보상 팝업은 닫고 알림
    void QsClaim(AchievementData d, bool toast)
    {
        var am = AchievementManager.instance;
        if(d == null || am == null || !QsReady(d)) return;
        string what = QsRewardName(d.reType) + " " + (d.rewardText != null ? d.rewardText.text : "");
        d.Achieved();
        if(am.RewardTab != null) am.RewardTab.SetActive(false);
        if(toast) Toast(what.Trim() + " 받았어요", Color.white, false, 1);
        qsHost.key = null; qsNext = 0f;
    }

    // 모두 받기 (2026-11-30 사용자 "많이 켜져 있을 때 모두 받기 누르면 UI 들이 흔들리면서 이상하게 받아져"):
    //  예전엔 하나 받을 때마다 창 전체를 다시 그려서(줄 순서 · 글자 · 창 높이가 바뀜) 0.12초마다 목록이 들썩였어요
    //  → 받는 건 예전처럼 하나씩 (Achieved 가 받을 때마다 저장해서 겹치지 않게), 그동안 창은 그대로 두고 끝나면 한 번만 다시 그려요 (QsKey 가 멈춘 키를 돌려줘요)
    //  다음 단계도 이미 깼으면 이어서 받아요
    IEnumerator QsClaimAll(AchievementManager am, int tab)
    {
        int got = 0;
        qsFrozenKey = qsHost.key;
        var list = new List<AchievementData>(tab == 0 ? am.Daily_Datas : tab == 1 ? am.Weekly_Datas : am.Normal_Datas);
        // 한 번에 다 받아요 (2026-12-02 사용자 "렉이 걸리고 모두 받기가 바로 안 받아지고 시간이 좀 걸려")
        //  예전: 받을 때마다 0.12초 기다림 + 저장(클라우드까지) + 소리 · 못 받는 퀘스트(보상 칸 모자람)를 50번까지 다시 시도하며 에러 로그
        //  지금: 같은 프레임에 받고, 못 받은 퀘스트는 다시 안 해요 · 저장 · 소리는 끝에 한 번
        var stuck = new HashSet<AchievementData>();
        AchievementData.BatchClaim = true;
        try {
            for(int pass = 0; pass < 50; pass++) {
                bool any = false;
                foreach(var d in list) {
                    if(stuck.Contains(d) || !QsReady(d) || d.reType == AchievementData.rewardType.UnminedOre) continue;   // 광석은 고르는 창이 떠서 하나씩
                    int cq = d.CurrentQuest; bool earned = d.hasEarnedPrize;
                    d.Achieved();
                    if(am.RewardTab != null) am.RewardTab.SetActive(false);
                    if(d.CurrentQuest == cq && d.hasEarnedPrize == earned) { stuck.Add(d); continue; }   // 못 받았어요 (다시 안 해요)
                    got++; any = true;
                }
                if(!any) break;
            }
        } finally { AchievementData.BatchClaim = false; }
        if(got > 0) {
            if(SoundManager.Instance != null) SoundManager.Instance.Invoke("playAchieveSFX", 0f);
            if(DataPersistenceManager.instance != null) _ = DataPersistenceManager.instance.SaveGame();   // 저장은 한 번
            Toast($"보상 {got}개를 받았어요", Color.white, false, 1);
        }
        yield return null;
        qsFrozenKey = null;
        qsClaimAll = null;
        qsHost.key = null; qsNext = 0f;
    }
    string qsFrozenKey;

    // 원래 상자 버튼 (getDailyReward · getWeeklyReward). 원래 상자 팝업은 닫고 알림
    void QsOpenBox(AchievementManager am, bool daily)
    {
        var b = daily ? am.DailyQuest_presentBox : am.WeeklyQuest_presentBox;
        if(b == null || !b.interactable) return;
        b.onClick.Invoke();
        var pop = daily ? am.DailyBoxRewardTab : am.WeeklyBoxRewardTab;
        if(pop != null) pop.SetActive(false);
        Toast(daily ? "오늘 상자를 열었어요" : "이번 주 상자를 열었어요", Color.white, false, 1);
        qsHost.key = null; qsNext = 0f;
    }
}
