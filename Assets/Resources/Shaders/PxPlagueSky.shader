// 종결 역병의 비 픽셀판 — 하늘 A 「구름 그림자」 (2026-12-05 사용자 "A로하자")
//  미리보기 previews/used/고르기_역병의비_하늘.html — 식은 tools/art/plague_rain_gif.py 의 sky_A 와 흐림
//  화면 전체를 곱하기로 어둡게 (Blend DstColor Zero): 흐림 = 1 − k × (0.16, 0.10, 0.18)
//  구름 그림자 = 노이즈 두 겹 (120칸 · 46칸) 이 왼쪽 아래로 천천히 흘러가요 (초당 10~14칸 · 38~44칸)
//   노이즈 > th 이면 × (0.86, 0.90, 0.84) · th + 0.12 이면 × (0.74, 0.80, 0.72) · th = 0.5 + (1 − k) × 0.45 (흐려질 때 그림자가 넓어져요)
//  칸 = 게임 2단위 (바닥 칸과 같은 칸) · 무늬 노이즈는 미리보기(sin 해시)와 달라 모양만 달라요
Shader "Remaster/PxPlagueSky"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend DstColor Zero

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Grid;    // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _P;       // x = 시간 (초) · y = 흐림 세기 k (0~1)

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float Hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float VNoise(float2 x, float seed)
            {
                x += seed * float2(37.17, 11.93);
                float2 i = floor(x), f = x - i;
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash12(i), b = Hash12(i + float2(1.0, 0.0)), c = Hash12(i + float2(0.0, 1.0)), d = Hash12(i + float2(1.0, 1.0));
                return a + (b - a) * u.x + (c - a) * u.y + (a - b - c + d) * u.x * u.y;
            }

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z * 2.0;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float X = g.x, Y = -g.y;                 // 미리보기 좌표 (y 아래)
                float t = _P.x, k = saturate(_P.y);
                float n = VNoise(float2((X + t * 10.0) / 120.0, (Y - t * 38.0) / 120.0), 3.0) * 0.65
                        + VNoise(float2((X + t * 14.0) / 46.0, (Y - t * 44.0) / 46.0), 4.0) * 0.35;
                float th = 0.5 + (1.0 - k) * 0.45;
                float3 m = 1.0 - k * float3(0.16, 0.1, 0.18);
                if(k > 0.0)
                {
                    if(n > th + 0.12) m *= float3(0.74, 0.8, 0.72);
                    else if(n > th) m *= float3(0.86, 0.9, 0.84);
                }
                return float4(m, 1.0);
            }
            ENDCG
        }
    }
}
