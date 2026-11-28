using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 게임 전체에서 쓰는 메시지 창 (2026-11-26 사용자: "에러 메시지 창을 따로 만들자, 게임 전체에 다 쓸 수 있는 걸로")
// 모양 = 미리보기 previews/msg.png 의 A안(위에 아이콘 배지) + B안의 모은 정도 막대 (사용자: "A 의 UI 에 B 의 바")
// - ShowMessage("제목", "내용")                                        : 글만
// - ShowMessage("광석이 모자라요", "…", icon: "OreGem", have: 30, need: 1250, hint: "광석은 광산에서 캐요") : 배지 + 막대 + 작은 안내
// - ShowMessage("게임 초기화", "…", "초기화", onOk, cancel: "취소")       : 묻는 창 [취소][초기화] — 취소·바깥을 누르면 아무것도 안 해요
// - 리마스터 UI 맨 위 레이어(Modals, 정렬 20)라 원래 UI·다른 창 위에서도 화면 전체가 어두워져요. 바깥·확인을 누르면 닫혀요
public partial class RemasterUI
{
    static readonly System.Text.RegularExpressions.Regex MsgErrRx = new System.Text.RegularExpressions.Regex("부족|모자라|없어요|할 수 없|수 없어요|못 |못해");
    static bool MsgIsError(string title, string body) => MsgErrRx.IsMatch(title ?? "") || MsgErrRx.IsMatch((body ?? "").Split('\n')[0]);

    public void ShowMessage(string title, string body, string button = "확인", Action onOk = null,
                            string icon = null, long have = -1, long need = -1, string hint = null, string cancel = null)
    {
        if(!EnsureBuilt()) return;
        // 에러 창 → 경고 알림 (2026-11-29 사용자 "게임 안 다른 에러 메시지도 다 이걸로"): 묻는 창·할 일(onOk)이 없고 글이 에러면
        //  "다이아가 부족해요 · 다이아 1,000개가 필요해요" 처럼 한두 줄 알림으로. error_toast 0 이면 예전 창
        if(onOk == null && string.IsNullOrEmpty(cancel) && Tuning.Get("error_toast", 1f) > 0f && MsgIsError(title, body)) {
            // 한 줄로 (2026-11-29 사용자: 두 줄이 되니까 좀 이상해요). 제목이 짧은 설명이면 뒤 글이 짧을 때만 '·' 로 붙여요
            string first = (body ?? "").Split('\n')[0].Trim();
            string msg = title;
            bool weakTitle = title.Length <= 6 && !MsgErrRx.IsMatch(title);   // "초기화" · "입장권 추가" 같은 제목만 있으면 뜻이 안 보여서 글을 써요
            if(weakTitle && first.Length > 0) msg = first;
            else if(first.Length > 0 && first.Length <= 12 && first != title && !(have >= 0 && need >= 0)) msg += " · " + first;
            Toast(msg, new Color(1f, 0.85f, 0.5f), false, 0);
            return;
        }
        MapFont();
        var layer = Stretch("Message", modalRoot);
        layer.SetAsLastSibling();
        var dim = Stretch("Dim", layer);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        // cancel 을 주면 묻는 창: 바깥을 누르면 취소 (2026-11-27 점검: 초기화 확인 창에서 바깥을 눌러도 onOk = 초기화가 됐어요)
        //  done = 두 번 눌러도 한 번만
        bool ask = !string.IsNullOrEmpty(cancel), done = false;
        Action close = () => { if(done) return; done = true; if(layer != null) Destroy(layer.gameObject); onOk?.Invoke(); };
        Action dismiss = () => { if(done) return; done = true; if(layer != null) Destroy(layer.gameObject); };
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => { if(ask) dismiss(); else close(); });

        // 미리보기 360 × 780 틀을 화면 가운데에. 판 = 왼쪽 40 · 폭 280, 높이는 들어가는 것에 맞춰요
        var box = Rect("Box", layer, new Vector2(1080, 780 * K), Vector2.zero);
        bool badge = !string.IsNullOrEmpty(icon), bar = need > 0 && have >= 0, small = !string.IsNullOrEmpty(hint);
        int lines = string.IsNullOrEmpty(body) ? 0 : Mathf.Clamp(body.Split('\n').Length + Mathf.FloorToInt(MeasureText(body, 12.5f) / 250f), 1, 6);
        // 세로 칸: 제목 38~62 · 본문 줄마다 20 · 막대 30 · 안내 22 · 버튼 44 + 아래 24
        float cy = badge ? 38f : 26f;   // 배지가 없으면 제목을 위로 (2026-11-28 사용자: 제목을 조금 위로, 위아래 여백 고르게)
        float titleY = cy + 12f - (badge ? 0f : Tuning.Get("msg_title_up", 6f)); cy += 26f;   // 제목만 조금 더 위로 (2026-11-28 사용자)
        float bodyY = cy + lines * 10f; cy += lines * 20f + (lines > 0 ? 6f : 0f);
        float barY = cy; if(bar) cy += 34f;
        float hintY = cy + 8f; if(small) cy += 22f;
        float okY = cy + 8f; cy += 8f + 44f + 20f;
        float h = cy, y = 390f - h * 0.5f, x = 40f;

        Plate(box, "wjA_sheet", x, y, 280f, h, 7f).raycastTarget = true;   // 판을 눌러도 닫히지 않게
        if(badge) {   // 위에 아이콘 배지 (판 위로 34 나와요)
            Plate(box, "msg_badge", 148f, y - 34f, 64f, 64f, 18f);
            PxIcon(box, icon, 180f, y - 2f, 44f);
        }
        BtnText(box, title, 180f, y + titleY, 19f);
        if(lines > 0) {
            var t = PxText(box, body, 180f, y + bodyY, 12.5f, Hex("#e6efff"), 0f, null, TextAlignmentOptions.Center, 250f);
            GameFont(t, false);   // 원래 게임 한글 글꼴
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = new Vector2(250f * K, lines * 20f * K);
        }
        if(bar) {   // 모은 정도 막대 (왼쪽 24 · 폭 232 · 높이 26): 채움 + 가운데 "아이콘 30 / 1,250"
            float bx = x + 24f;
            Plate(box, "msg_bar", bx, y + barY, 232f, 26f, 0f);
            float ratio = Mathf.Clamp01(need > 0 ? (float)((double)have / need) : 0f);
            if(ratio > 0f) Plate(box, "msg_bar_fill", bx + 2f, y + barY + 2f, Mathf.Max(22f, 228f * ratio), 22f, 0f);
            string label = $"{GameManager.MoneyString(have)} / {GameManager.MoneyString(need)}";
            float iw = badge ? 16f + 4f : 0f;
            var lt = BtnText(box, label, 180f, y + barY + 13f, 12f);
            float tw = lt.GetPreferredValues(label).x / K;   // 실제로 쓴 글꼴의 폭
            float left = 180f - (iw + tw) * 0.5f;
            lt.rectTransform.anchoredPosition = new Vector2((left + iw + tw * 0.5f) * K, lt.rectTransform.anchoredPosition.y);
            if(badge) PxIcon(box, icon, left + 8f, y + barY + 13f, 16f);
        }
        if(small) GameFont(PxText(box, hint, 180f, y + hintY, 11f, Hex("#cfe4ff")), false);
        if(ask) {
            // 두 버튼 (폭 116 · 사이 12, 판 가운데 180 기준): 왼쪽 취소(밝은 회청색) · 오른쪽 확인(노랑)
            Plate(box, "msg_btn_no", 58f, y + okY, 116f, 44f, 5f);
            BtnText(box, cancel, 116f, y + okY + 22f, 17f);
            var no = PxBox("Cancel", box, 58f, y + okY, 116f, 44f);
            no.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
            no.gameObject.AddComponent<Button>().onClick.AddListener(() => dismiss());
            Plate(box, "msg_btn_s", 186f, y + okY, 116f, 44f, 5f);
            BtnText(box, button, 244f, y + okY + 22f, 17f, edge: OnYellow);
            var yes = PxBox("Ok", box, 186f, y + okY, 116f, 44f);
            yes.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
            yes.gameObject.AddComponent<Button>().onClick.AddListener(() => close());
        } else {
            Plate(box, "msg_btn", 110f, y + okY, 140f, 44f, 5f);
            BtnText(box, button, 180f, y + okY + 22f, 17f, edge: OnYellow);
            var hit = PxBox("Ok", box, 110f, y + okY, 140f, 44f);
            hit.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() => close());
        }
        StartCoroutine(PopIn(box, Mathf.Clamp(Tuning.Get("msg_scale", 0.85f), 0.5f, 1.2f)));   // 창 크기 (사용자: 조금만 작게)
    }
}
