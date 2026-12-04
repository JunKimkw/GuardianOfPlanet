// 혜성탄 「흰 불꽃 앞머리」 (2026-12-04 사용자 "별가루" → "너무 화려해 · 정신 없어" → "묵직함 · 앞쪽은 하얗게 날아가는 연출" → H3 가 제일 낫다 →
//  "너 입맛대로 제일 멋지고 적이 많을 때 어수선하지 않게") — 미리보기 previews/used/comet3_H3.gif 바탕 (tools/art/fusion_shots_gif.py comet3 H3)
//  한 장에 꼬리 + 머리 (1단위 칸 · 디더 없음):
//   꼬리 = 지나온 길(32점까지)을 따라 하나로 이어진 띠: 반폭 0.5 + 6.5 × (1 − u)² (머리 쪽 넓은 김 → 가는 줄)
//          색 띠: u < 0.12 흰 · < 0.3 옅은 하늘 · < 0.55 하늘 · 그 뒤 파랑 (끝으로 갈수록 옅게) — u = 머리에서 거리 ÷ 그리는 꼬리 길이 (+ 끝날 때 _P.y)
//   머리 = 앞이 둥글고 뒤로 1.9배 늘어난 물방울 (반지름 13 × 크기 배율): 밝기 = 1.3 × (1 − q) + 0.25 × 앞쪽 → 흰 · 옅은 하늘 · 하늘 · 파랑 반투명
Shader "Remaster/PxCometTail"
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
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Grid;      // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _Pts[32];   // xy = 꼬리 점 (월드, 0 = 머리) · z = 머리에서 길이 (단위)
            float4 _P;         // x = 점 수 · y = 끝날 때 더하는 u · z = 그리는 꼬리 길이 (단위) · w = 머리 진하기 (0 = 없음)
            float4 _Head;      // xy = 머리 (월드) · zw = 날아가는 방향
            float4 _Q;         // x = 머리 크기 배율 · y = 꼬리 굵기 배율

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float4 Over(float4 acc, float3 c, float a)
            {
                acc.rgb = c * a + acc.rgb * (1.0 - a);
                acc.a = a + acc.a * (1.0 - a);
                return acc;
            }

            static const float3 WHITE = float3(250.0, 253.0, 255.0) / 255.0;
            static const float3 PALE = float3(226.0, 246.0, 255.0) / 255.0;
            static const float3 SKY = float3(170.0, 222.0, 255.0) / 255.0;
            static const float3 BLUE = float3(124.0, 200.0, 255.0) / 255.0;
            static const float3 DEEP = float3(110.0, 160.0, 240.0) / 255.0;

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);

                // 꼬리 (가장 안쪽으로 들어간 마디의 u)
                int n = (int)(_P.x + 0.5);
                float total = max(_P.z, 1e-3);
                float best = 1e9, bestU = 1.0;
                for(int k = 0; k < 31; k++)
                {
                    if(k + 1 >= n) break;
                    float2 a = _Pts[k].xy, b = _Pts[k + 1].xy;
                    float2 ab = b - a;
                    float h = saturate(dot(w - a, ab) / max(dot(ab, ab), 1e-10));
                    float d = length(w - (a + ab * h)) / un;
                    float u = lerp(_Pts[k].z, _Pts[k + 1].z, h) / total + _P.y;
                    float om = saturate(1.0 - u);
                    float hw = (0.5 + 6.5 * om * om) * _Q.y;
                    if(u < 1.0 && d < hw && d - hw < best) { best = d - hw; bestU = u; }
                }
                if(best <= 0.0)
                {
                    float u = bestU;
                    float3 c = u < 0.12 ? WHITE : (u < 0.3 ? PALE : (u < 0.55 ? SKY : BLUE));
                    float al = u < 0.55 ? 0.95 : 0.9 * (1.0 - (u - 0.55) / 0.45) + 0.1;
                    acc = Over(acc, c, al);
                }

                // 머리 (앞이 둥근 물방울)
                if(_P.w > 0.0)
                {
                    float2 rel = (w - _Head.xy) / un;
                    float2 dv = _Head.zw;
                    float a = dot(rel, dv), b = dot(rel, float2(-dv.y, dv.x));
                    float R = 13.0 * _Q.x;
                    float qa = a < 0.0 ? a / 1.9 : a;
                    float q = length(float2(qa, b)) / R;
                    float hh = saturate(1.3 * (1.0 - q) + 0.25 * a / R);
                    float4 hc = float4(0.0, 0.0, 0.0, 0.0);
                    if(hh >= 0.6) hc = float4(WHITE, 1.0);
                    else if(hh >= 0.4) hc = float4(PALE, 1.0);
                    else if(hh >= 0.22) hc = float4(SKY, 1.0);
                    else if(hh >= 0.08) hc = float4(DEEP, 0.7);
                    if(hc.a > 0.0) acc = Over(acc, hc.rgb, hc.a * _P.w);
                }
                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
