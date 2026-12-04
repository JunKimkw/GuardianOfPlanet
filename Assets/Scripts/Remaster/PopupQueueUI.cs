using System.Collections.Generic;
using UnityEngine;

// 창 줄 세우기 (2026-12-01 사용자: "게임에 접속하면 출석 보상 · 증강 · 룰렛 같은 밀렸던 게 한 번에 되잖아, 창들이 겹치지 않고 한 번에 한 창씩")
//  1) 공지 창 (Canvas/Tabs Above Buttons/Notification 의 자식: 신규 출석 선물 · 업데이트 안내 · 행성 클리어 이벤트)
//     NotificationManager.checkObjSetwtf 가 1초마다 한꺼번에 켜요 → 정해진 순서로 맨 앞 하나만 보이고, 나머지는 그 창이 닫힐 때까지 숨겨 둬요 (CanvasGroup)
//  2) 증강 뽑기 · 기본총 룰렛 · 무기 칸 고르기 (AugmentManager): 위쪽 창(공지 · 출석 · 상점 등 Tabs Above Buttons)이 하나라도 열려 있으면 기다렸다가,
//     다 닫히면 하나씩 이어서 (AugmentManager.LateUpdate · QueuePull 이 WindowOpen 을 봐요)
//  Tuning popup_queue 0 이면 예전처럼 (한꺼번에)
public partial class RemasterUI
{
    static readonly string[] PqOrder = { "New User Present", "Update Info", "PlanetClearEvent" };   // 먼저 보일 순서 (목록에 없는 공지는 그 뒤)
    Transform pqTabsAbove, pqNotif;
    readonly Dictionary<GameObject, CanvasGroup> pqCg = new Dictionary<GameObject, CanvasGroup>();
    readonly List<Transform> pqActive = new List<Transform>();
    bool pqWindow;

    // 위쪽 창(공지 · 출석 · 일일 뽑기 · 상점 · 설정 …)이 열려 있나 — 증강 뽑기 · 룰렛은 이게 false 일 때만 떠요
    public bool WindowOpen => pqWindow && Tuning.Get("popup_queue", 1f) > 0f;

    void UpdatePopupQueue()
    {
        if(pqTabsAbove == null) {
            var go = GameObject.Find("Canvas/Tabs Above Buttons");
            if(go == null) return;
            pqTabsAbove = go.transform;
            pqNotif = pqTabsAbove.Find("Notification");
        }
        bool on = Tuning.Get("popup_queue", 1f) > 0f;
        // 1) 공지 창: 켜진 것 중 순서가 가장 앞인 하나만
        GameObject show = null;
        pqActive.Clear();
        if(pqNotif != null) foreach(Transform t in pqNotif) if(t.gameObject.activeSelf) pqActive.Add(t);
        if(pqActive.Count > 0) {
            int best = int.MaxValue;
            foreach(var t in pqActive) {
                int r = System.Array.IndexOf(PqOrder, t.name); if(r < 0) r = PqOrder.Length + t.GetSiblingIndex();
                if(r < best) { best = r; show = t.gameObject; }
            }
        }
        foreach(var t in pqActive) {
            bool vis = !on || t.gameObject == show;
            var cg = PqCg(t.gameObject);
            if(cg.alpha != (vis ? 1f : 0f) || cg.blocksRaycasts != vis) { cg.alpha = vis ? 1f : 0f; cg.blocksRaycasts = vis; cg.interactable = vis; }
        }
        // 2) 위쪽 창이 하나라도 열려 있나 (늘 켜진 칸은 빼요)
        string why = show != null ? "Notification/" + show.name : null;
        if(why == null) foreach(Transform t in pqTabsAbove) {
            if(!t.gameObject.activeSelf || System.Array.IndexOf(AstAlwaysOn, t.name) >= 0) continue;
            why = t.name; break;
        }
        // 3) 아래 메뉴 페이지 · 우리가 만든 창도 '열린 창' (2026-12-02 사용자 "밑에서 어떤 창을 켜도 원정 스테이지는 멈추지 마 ·
        //    대신 증강 뽑기 · 룰렛 등은 현재 열려 있는 창이 닫히면") — 원정은 계속 가고, 고르기 창만 닫힐 때까지 기다려요
        if(why == null) why = PqOtherWindow();
        pqWindow = why != null;
        // 어떤 창이 증강을 막고 있는지 (바뀔 때만 콘솔에) — 켜진 채 남는 창이 있으면 증강이 안 떠서, 찾기 쉽게
        if(why != pqWhy) { pqWhy = why; if(why != null && Tuning.Get("popup_log", 0f) > 0f) Debug.Log($"[창 줄] 열린 창: {why} → 증강 뽑기 · 룰렛은 닫힌 뒤에"); }
    }
    string pqWhy;

    // '열린 창'으로 안 보는 것 (증강 고르기 · 룰렛이 그 위에 바로 떠요)
    //  - 고르기 창 자신 (증강 고르기 · 룰렛 · 규칙 카드 · 가진 증강 고르기) · 스테이지 결과 (잠깐)
    //  - 보기만 하는 창 (2026-12-02 사용자: Claude 가 고른 '같이 떠도 괜찮은 창' 중 랭킹 · 도감만 빼고 = 증강 창 · 계열 창 · 세트 정보 · 직업 정보 · 정보 페이지 · 행성 지도)
    static readonly string[] PqModalSkip = { "AugPick", "Roulette", "RuleWindow", "AugSelect", "ResultA", "AugWindow", "TagSheet", "SetInfo", "JobInfo", "PassiveInfo" };
    static readonly string[] PqTabsSkip = { "Player Info" };
    Transform pqTabs;
    string PqOtherWindow()
    {
        if(Tuning.Get("popup_wait_all", 1f) <= 0f) return null;   // 0 = 예전 (위쪽 창만 기다려요)
        if(pqTabs == null) { var tg = GameObject.Find("Canvas/Tabs"); if(tg != null) pqTabs = tg.transform; }
        if(pqTabs != null) foreach(Transform t in pqTabs) if(t.gameObject.activeSelf && System.Array.IndexOf(PqTabsSkip, t.name) < 0) return "Tabs/" + t.name;   // 강화 페이지 (정보는 빼요)
        if(modalRoot != null) foreach(Transform t in modalRoot) {
            if(!t.gameObject.activeSelf || System.Array.IndexOf(PqModalSkip, t.name) >= 0) continue;
            return "Modals/" + t.name;   // 환생 창 · 확인 창 · 광고 카드 · 보상 카드 · 장비 합성 …
        }
        // 행성 지도는 같이 떠도 돼요 (둘러보는 중 · 출격하면 어차피 원정이 멈춰요)
        if(dsPage != null && dsPage.activeInHierarchy) return "던전";
        return null;
    }

    CanvasGroup PqCg(GameObject go)
    {
        if(pqCg.TryGetValue(go, out var cg) && cg != null) return cg;
        cg = go.GetComponent<CanvasGroup>();
        if(cg == null) cg = go.AddComponent<CanvasGroup>();
        pqCg[go] = cg;
        return cg;
    }
}
