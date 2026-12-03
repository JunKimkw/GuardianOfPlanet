using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 가속 고르기 B (2026-11-30 사용자 "x2 랑 x2.5 의 시간을 어떻게 알려 주냐" → "B 좋다")
//  미리보기: tools/ui_preview/speed_time_preview.js 의 B (previews/new/speed_time_abc.png) · 그림 = render_sprites.js 의 md_speed_blue / purple · sp_*
//  메인 화면 속도 알약(70, 616, 38 × 30)을 누르면 위로 작은 판이 떠서 x1 · x1.5 · x2 (남은 시간) · x2.5 (남은 시간) 을 골라요
//   알약 색 = 지금 속도 (x1 · x1.5 회색 md_speed · x2 파랑 · x2.5 보라). 판 밖을 누르면 닫혀요
//   시간이 없는 가속은 흐리게(0.5) + '상점' → 누르면 상점 가속 탭으로
//  미리보기 값 (px, 360 × 780)
//   | 판 | (8, 466) 162 × 140 · 여백 3 | sp_panel |
//   | 줄 i | (14, 474 + 32 i) 150 × 28 · 고른 줄 = sp_row_on | 안쪽 여백 8 |
//   | 작은 알약 | 줄 안 (8, 4) 40 × 20 · 글 10.5 흰 외곽선 1.6 (가운데 28) | sp_mini_gray / blue / purple |
//   | 시계 · 시간 | 시계 13 (가운데 60.5) · 시간 10 흰 (없으면 #9fb0d8) 외곽선 1.2 (왼쪽 73) | Icon_Timer |
//   | 상점 · ✓ | 오른쪽 142 · 상점 9.5 #ffd23f · ✓ = Icon_Check03_l 15 (가운데 135.5) | |
public partial class RemasterUI
{
    RectTransform spdLayer;
    Image mdSpeedImg;
    float spdNext;
    // 판 자리 (미리보기 px · 판 왼쪽 위). 원정 = (8, 466) · 행성 네모 버튼 B = 오른쪽 아래 (PlanetBtnUI.cs) · spdPlanet = 행성 버튼이 연 판 (원정 서랍이 닫지 않게)
    float spdX = 8f, spdY = 466f;
    bool spdPlanet;

    void SpdToggle()
    {
        if(spdLayer != null) { SpdClose(); return; }
        if(mdBase == null) return;
        SpdOpenAt(mdBase, 8f, 466f, false);
    }
    void SpdOpenAt(Transform parent, float x, float y, bool planet)
    {
        if(spdLayer != null) SpdClose();
        spdX = x; spdY = y; spdPlanet = planet;
        spdLayer = PxBox("SpeedPick", parent, 0f, 0f, 360f, 780f);
        spdLayer.SetAsLastSibling();
        spdNext = 0f;
        SpdBuild();
    }
    void SpdClose() { if(spdLayer != null) Destroy(spdLayer.gameObject); spdLayer = null; }

    static readonly string[] SpdLabel = { "x1", "x1.5", "x2", "x2.5" };
    static float SpdValue(int i) => i == 0 ? 1f : i == 1 ? 1.5f : i == 2 ? 2f : GameManager.FastSpeed;
    static float SpdTime(int i) { var p = Player.instance; return p == null ? 0f : i == 2 ? p.AutoShootTime : i == 3 ? p.Speed25Time : 0f; }
    static bool SpdHave(int i) => i < 2 || SpdTime(i) > 0f;
    static string SpdClock(float sec) { int s = Mathf.Max(0, Mathf.FloorToInt(sec)); return $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}"; }

    void SpdBuild()
    {
        foreach(Transform ch in spdLayer) Destroy(ch.gameObject);
        var s = spdLayer;
        // 판 밖 = 닫기
        var outImg = PxBox("Out", s, 0f, 0f, 360f, 780f).gameObject.AddComponent<Image>();
        outImg.color = new Color(0f, 0f, 0f, 0.001f);
        outImg.gameObject.AddComponent<Button>().onClick.AddListener(SpdClose);
        Plate(s, "sp_panel", spdX, spdY, 162f, 140f, 3f).raycastTarget = true;
        float cur = GameManager.DisplaySpeed;
        for(int i = 0; i < 4; i++) {
            int k = i;
            bool have = SpdHave(i), on = Mathf.Abs(cur - SpdValue(i)) < 0.01f;
            var row = PxBox("Row" + i, s, spdX + 6f, spdY + 8f + 32f * i, 150f, 28f);
            if(!have) row.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
            if(on) Plate(row, "sp_row_on", 0f, 0f, 150f, 28f, 0f);
            Plate(row, i < 2 ? "sp_mini_gray" : i == 2 ? "sp_mini_blue" : "sp_mini_purple", 8f, 4f, 40f, 20f, 0f);
            PxTextG(row, SpdLabel[i], 28f, 14f, 10.5f, Color.white, 1.6f);
            if(i >= 2) {
                var ic = PxAt("Timer", row, 60.5f, 14f, 13f, 13f).gameObject.AddComponent<Image>();
                ic.sprite = Skin("Icon_Timer"); ic.preserveAspect = true; ic.raycastTarget = false;
                PxTextG(row, SpdClock(SpdTime(i)), 73f, 14f, 10f, have ? Color.white : Hex("#9fb0d8"), 1.2f, TextAlignmentOptions.Left);
            }
            if(!have) PxTextG(row, "상점", 142f, 14f, 9.5f, Hex("#ffd23f"), 1.2f, TextAlignmentOptions.Right);
            else if(on) { var ck = PxAt("Check", row, 135.5f, 14f, 15f, 15f).gameObject.AddComponent<Image>(); ck.sprite = Skin("Icon_Check03_l"); ck.preserveAspect = true; ck.raycastTarget = false; }   // 체크 A (2026-11-30 사용자 "A로 해줘"): 게임 초록 체크 15
            MdHit(row, 0f, 0f, 150f, 28f, () => SpdPick(k));
        }
    }

    void SpdPick(int i)
    {
        if(!SpdHave(i)) {
            // 시간이 없으면 묻는 창 → [상점 가기] 면 상점 가속 탭으로 (2026-11-30 사용자 "상점에서 구매하시겠습니까 뜨는 창")
            //  아래 메뉴 상점 버튼 = 원래 상점 열기
            SpdClose();
            string nm = i == 2 ? "2배 가속" : "2.5배 가속";
            ShowMessage(nm, $"{nm} 시간이 없어요\n상점에서 구매할까요?", "상점 가기", () => {
                // 아래 메뉴 탭은 Button.onClick 이 아니라 ButtonData(누르기 이벤트)로 페이지를 열어요 → 진짜로 누른 것처럼 (2026-11-30 "상점가기 눌러도 안가져")
                var bb = GameObject.Find("Bottom Buttons");
                var shop = bb != null ? bb.transform.Find("Shop") : null;
                if(shop != null && UnityEngine.EventSystems.EventSystem.current != null) {
                    ShopOpenTab(2); ShopJumpToLabel(nm);   // 그 가속 구역으로 스크롤 (2026-11-30 사용자 "x2배는 x2배 있는 스크롤로")
                    UnityEngine.EventSystems.ExecuteEvents.Execute(shop.gameObject, new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                }
            }, icon: "Icon_Timer", cancel: "취소");
            return;
        }
        GameManager.SetDisplaySpeed(SpdValue(i));
        if(GameManager.instance != null) GameManager.instance.saveGameSpeedandAuto(GameManager.DisplaySpeed * GameManager.SpeedBase, WeaponManager.instance != null && WeaponManager.instance.shootType == WeaponManager.ShootType.AutoShoot);
        SpdClose();
    }

    // UpdateMainDrawer 에서: 알약 색 · 판 시간 (0.5 초마다)
    void SpdUpdate(bool pillsShown)
    {
        if(mdSpeedImg != null) {
            float d = GameManager.DisplaySpeed;
            string want = Mathf.Abs(d - GameManager.FastSpeed) < 0.01f ? "md_speed_purple" : Mathf.Abs(d - 2f) < 0.01f ? "md_speed_blue" : "md_speed";
            var sp = MapSprite(want);
            if(mdSpeedImg.sprite != sp) mdSpeedImg.sprite = sp;
        }
        if(spdLayer == null || spdPlanet) return;   // 행성 버튼이 연 판은 PlanetBtnUI 가 새로 그려요
        if(!pillsShown) { SpdClose(); return; }
        if(Time.unscaledTime < spdNext) return;
        spdNext = Time.unscaledTime + 0.5f;
        SpdBuild();
    }
}
