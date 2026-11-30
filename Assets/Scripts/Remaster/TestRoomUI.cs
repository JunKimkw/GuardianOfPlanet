using System;
using UnityEngine;

// [개발] 테스트실 (2026-11-30 사용자: "몬스터 없이 내가 배경, 몬스터, 우주선, 총알(블랙홀 폭탄 다 포함) 확인할 수 있는 테스트실")
//  O 키 (원정 전투 중, 에디터·개발 빌드). 배경 = 행성 14개 픽셀 바닥 (PixelGround.TestPlanet) · 우주선 = 진화 1~4단계 (PixelShip.DevStage)
//  적 = 없음 / 그 행성 적 4종 실제 크기로 멈춤·무적 / 적 20 무적 / 보스 · 무기·합체·블랙홀·폭탄·종결은 연습장(P)에서 하나씩 골라 쏴 봐요
public partial class RemasterUI
{
    static string[] TrPlanetNames => PlanetNames.Names;   // 신화 행성 이름 (PlanetNames.cs)

    public void ShowTestRoom()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        var p = OpenModal(new Vector2(980, 1100), out Action close);
        BuildTestRoom(p, close);
#endif
    }

    void BuildTestRoom(RectTransform p, Action close)
    {
        for(int i = p.childCount - 1; i >= 0; i--) Destroy(p.GetChild(i).gameObject);
        Action refresh = () => BuildTestRoom(p, close);
        Title(p, "[개발] 테스트실", 400, 50, 940);
        Label(p, "원정 전투 중에 써요. 창을 닫으면 그대로 보여요", new Vector2(900, 44), new Vector2(0, 335), 26, TextDim);

        // 배경 (행성 14개)
        int cur = TestPlanet >= 0 ? TestPlanet : Mathf.Max(0, PgPlanet());
        Label(p, "배경", new Vector2(900, 44), new Vector2(0, 270), 30, Color.white, TMPro.FontStyles.Bold);
        var arrow = new Vector2(150, 80);
        Btn(p, "◀", arrow, new Vector2(-330, 195), BBlue, () => { TestPlanet = (cur + 13) % 14; refresh(); }, 34);
        Btn(p, $"{cur + 1} · {TrPlanetNames[cur]}", new Vector2(420, 80), new Vector2(-40, 195), TestPlanet >= 0 ? BGreen : BGray, () => { }, 30);
        Btn(p, "▶", arrow, new Vector2(250, 195), BBlue, () => { TestPlanet = (cur + 1) % 14; refresh(); }, 34);
        Btn(p, "원래\n행성", new Vector2(110, 80), new Vector2(395, 195), BGray, () => { TestPlanet = -1; refresh(); }, 22);

        // 우주선 진화
        Label(p, "우주선 진화", new Vector2(900, 44), new Vector2(0, 110), 30, Color.white, TMPro.FontStyles.Bold);
        string[] stN = { "1 가디언", "2 Mk.II", "3 Mk.III", "4 레전드" };
        for(int i = 0; i < 4; i++) {
            int st = i + 1;
            Btn(p, stN[i], new Vector2(210, 80), new Vector2(-345 + i * 230, 35), PixelShip.LiveStage == st ? BPurple : BGray,
                () => { PixelShip.DevStage = st; refresh(); }, 28);
        }

        // 적
        Label(p, "적", new Vector2(900, 44), new Vector2(0, -50), 30, Color.white, TMPro.FontStyles.Bold);
        var b = new Vector2(210, 80);
        Btn(p, "적 없음", b, new Vector2(-345, -125), BGreen, () => { mgr.DebugArenaStart(0); refresh(); }, 28);
        Btn(p, "이 행성\n적 전부", b, new Vector2(-115, -125), BGreen, () => { mgr.DebugArenaPlanetMobs(cur); refresh(); }, 24);
        Btn(p, "적 20\n(무적)", b, new Vector2(115, -125), BGreen, () => { mgr.DebugArenaStart(20); AugmentManager.DebugArenaInvincible = true; refresh(); }, 24);
        // 보스: 고른 행성의 중간 · 관문 보스 (2026-11-30 사용자: 예전 '보스 추가' 는 원정 단계 보스가 나왔어요)
        Btn(p, "중간\n보스", new Vector2(100, 80), new Vector2(290, -125), BRed, () => mgr.DebugArenaBoss(0), 22);
        Btn(p, "관문\n보스", new Vector2(100, 80), new Vector2(400, -125), BRed, () => mgr.DebugArenaBoss(1), 22);
        // 적 왕복 (걷기 모션 보기) · 적 처치 (죽는 모션 보기) — 2026-11-30 사용자 요청
        Btn(p, AugmentManager.DebugPatrol ? "적 왕복\n켜짐" : "적 왕복\n꺼짐", new Vector2(440, 76), new Vector2(-230, -210), AugmentManager.DebugPatrol ? BGreen : BGray,
            () => { AugmentManager.DebugPatrol = !AugmentManager.DebugPatrol; refresh(); }, 24);
        Btn(p, "적 처치\n(죽는 모션)", new Vector2(440, 76), new Vector2(230, -210), BRed, () => { mgr.DebugArenaKillAll(); refresh(); }, 24);

        // 무기 · 총알 (연습장)
        Label(p, "총알 · 블랙홀 · 폭탄 · 종결은 연습장에서 무기를 하나씩 골라 봐요 (적이 있어야 쏴요)", new Vector2(900, 44), new Vector2(0, -280), 24, TextDim);
        Btn(p, "연습장 열기 (P)", new Vector2(420, 84), new Vector2(-220, -360), BYellow, () => { close(); ShowDebugArena(); }, 30);
        Btn(p, "닫기", new Vector2(300, 84), new Vector2(260, -360), BGray, () => close(), 34);
        Label(p, "O 테스트실 · P 연습장 · E 우주선 진화 · U 종결 · F7 속도 · F12 스크린샷", new Vector2(940, 40), new Vector2(0, -435), 22, TextDim);
    }
}
