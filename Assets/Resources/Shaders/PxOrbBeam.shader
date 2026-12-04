// 종결 궤도 포격 픽셀판 A 「나선 광선」 빔 (2026-12-04 사용자 "궤도 포격 픽셀판 디자인하자" → "A로 해줘")
//  미리보기 previews/used/고르기_궤도포격.html — 식은 tools/art/orbital_strike_gif.py draw_beam_A 와 같아요
//  칸 = 게임 2단위 (미리보기 1px) · 화면 한 픽셀이 칸보다 크면 칸 안 맞춤
//  빔 (_P.w = 0): 반폭 half (칸) · 모으기 k (0~1)
//   바깥 남색 22% (half) · 파랑 45% (0.62 × half) · 하늘 (심 + 2) · 심 2.5 + 4k (흰 → 뜨거운 흰)
//   두 가닥: 옆으로 ± (0.62 × half − 1) × (1 − 0.65k) × sin(거리/15 − 시간 × 9) · 앞으로 지나는 쪽 밝은 하늘 · 뒤쪽 파랑 (심에 가려요)
//  렌즈 빛 (_P.w = 1): 렌즈 둘레 반지름 4.5 흰 · 7 하늘 60% (위성 그림 위에 따로 그려요)
Shader "Remaster/PxOrbBeam"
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

            float4 _Grid;    // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _Beam;    // xy = 렌즈 (월드) · zw = 빔 끝 (월드)
            float4 _P;       // x = 반폭 (칸) · y = 모으기 0~1 · z = 시간 (초) · w = 0 빔 / 1 렌즈 빛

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

            static const float3 CY0 = float3(190.0, 248.0, 255.0) / 255.0;
            static const float3 CY1 = float3(110.0, 226.0, 255.0) / 255.0;
            static const float3 CY2 = float3(60.0, 170.0, 255.0) / 255.0;
            static const float3 CY3 = float3(40.0, 110.0, 225.0) / 255.0;
            static const float3 CY4 = float3(28.0, 62.0, 160.0) / 255.0;
            static const float3 HOT = float3(255.0, 246.0, 220.0) / 255.0;

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z * 2.0;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;
                float2 a0 = _Beam.xy;
                float2 rel = (w - a0) / un;
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);
                if(_P.w > 0.5)
                {
                    float dl = length(rel);
                    if(dl < 4.5) acc = Over(acc, float3(1.0, 1.0, 1.0), 1.0);
                    else if(dl < 7.0) acc = Over(acc, CY1, 0.6);
                    if(acc.a <= 0.002) discard;
                    return acc;
                }
                float2 dv = _Beam.zw - a0;
                float L = length(dv) / un;
                float2 u = dv / max(length(dv), 1e-6);
                float2 n = float2(-u.y, u.x);
                float s = dot(rel, u), side = dot(rel, n), aw = abs(side);
                float hw = _P.x, k = _P.y, t = _P.z;
                if(s > 0.0 && s < L)
                {
                    float core = 2.5 + 4.0 * k;
                    if(aw < hw) acc = Over(acc, CY4, 0.22);
                    if(aw < hw * 0.62) acc = Over(acc, CY3, 0.45);
                    if(aw < core + 2.0) acc = Over(acc, CY1, 1.0);
                    if(aw < core) acc = Over(acc, lerp(float3(1.0, 1.0, 1.0), HOT, k), 1.0);
                    float amp = (hw * 0.62 - 1.0) * (1.0 - 0.65 * k);
                    float ph = s / 15.0 - t * 9.0;
                    [unroll]
                    for(int j = 0; j < 2; j++)
                    {
                        float sg = j == 0 ? 1.0 : -1.0;
                        float off = sg * amp * sin(ph);
                        bool front = cos(ph) * sg > 0.0;
                        if(abs(side - off) < 1.1)
                        {
                            if(front) acc = Over(acc, CY0, 1.0);
                            else if(aw > core) acc = Over(acc, CY2, 1.0);
                        }
                    }
                }
                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
