using System.Collections.Generic;

// 행성 이름 = 그리스·로마 신화의 신 (2026-11-30 사용자: "게임 스토리가 이어지게 그리스 로마 신화에 맞게 행성 이름 바꿔 줘" → "그 이름표대로 진행해 줘")
//  이야기: 판도라의 상자가 열리며 타르타로스의 봉인이 깨지고, 괴물들이 땅속에서 기어 나와 신들의 행성 14곳을 덮쳐요.
//   수호자는 대지의 여신 가이아의 행성에서 출발해 행성마다 신을 구하고 축복을 받으며 나아가요. 그다음 올림포스(제우스) → 마지막 타르타로스(크로노스)
//  장면(SampleScene)의 Planet.PlanetName 은 그대로 두고, 시작할 때 이 표로 바꿔 끼워요 (행성 28칸 = 보통 14 + 어려움 14, 같은 순서)
//  바닥 그림(PixelGround)은 예전 키 이름 그대로예요 (behemoth = 가이아 …)
//  행성 그림도 신에 맞게 (Resources/PlanetArt/planet_0~13.png = 이미 가진 Pixel_planets 묶음에서 고름): 가이아 지구형 · 아르테미스 숲 · 판 청록 늪 · 헤파이스토스 용암 ·
//   헤카테 자홍 소용돌이 · 디오니소스 포도주빛 · 닉스 블랙홀 · 아폴론 태양 · 데메테르 밀빛 사막 · 보레아스 얼음 · 아레스 붉은 화성 · 아테나 기계 · 아프로디테 분홍 별 · 포세이돈 바다
public static class PlanetNames
{
    public static readonly string[] Names = {
        "가이아", "아르테미스", "판", "헤파이스토스", "헤카테", "디오니소스", "닉스",
        "아폴론", "데메테르", "보레아스", "아레스", "아테나", "아프로디테", "포세이돈",
    };

    public static void Apply(List<Planet> planets)
    {
        if(planets == null) return;
        for(int i = 0; i < planets.Count; i++)
            if(planets[i] != null) {
                planets[i].PlanetName = Names[i % Names.Length];
                var sp = UnityEngine.Resources.Load<UnityEngine.Sprite>("PlanetArt/planet_" + (i % Names.Length));
                if(sp != null) planets[i].PlanetSprite = sp;
            }
    }
}
