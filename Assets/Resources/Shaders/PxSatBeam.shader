// 위성 레이저 빔 C2 「나선」 (2026-12-04 사용자 "위성레이저의 이 레이저 바꾸고 싶어" → "나선으로 · 시작할 때 두 가닥 사이를 좀 더 줄여줘")
//  미리보기 previews/new/sat_beam_C2.gif — 식은 tools/art/sat_beam_gif.py (C2) 와 같아요. 1단위 칸 (화면 한 픽셀 > 1단위면 칸 안 맞춤)
//  가운데 줄: 반폭 0.5 → 1.5 → 2.5 → 3.5 (세기 1/4 마다 · 12-04 "점점 두껍게") (흰 → 뜨거운 흰) + 테 1칸 파랑 반투명
//  두 가닥: 옆으로 ± (반폭 + amp0 × (1 − 세기) + 0.7) × sin(거리/9 − 시간 × 7) · 앞으로 지나는 쪽 하늘색 · 뒤쪽 파랑 (줄에 가려요)
//  맞는 자리: 반지름 4 + 6 × 세기 (+ 천천히 숨 쉬기 ±1) 빛 — 바깥 하늘 35% · 하늘 · 가운데 흰
//  12-04 사용자 "레이저가 점점 커지는데 커지는 비율이 너무 낮아": 가운데 줄 반폭 단계 수 = _P.w (Tuning satlaser_px_core_max 8 → 굵기 1 → 17칸 · 0 이면 예전 3 → 7칸)
//   맞는 자리 빛도 같이: 반지름 4 + (6 + 1.2 × (단계 − 3)) × 세기
Shader "Remaster/PxSatBeam"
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
            float4 _Beam;    // xy = 렌즈 (월드) · zw = 맞는 자리 (월드)
            float4 _P;       // x = 세기 0~1 · y = 시간 (초) · z = 시작 가닥 폭 amp0 (단위) · w = 가운데 줄 반폭 단계 수 (0 = 예전 3)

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

            static const float3 CY0 = float3(150.0, 240.0, 255.0) / 255.0;
            static const float3 CY1 = float3(70.0, 200.0, 255.0) / 255.0;
            static const float3 CY2 = float3(40.0, 120.0, 230.0) / 255.0;
            static const float3 HOT = float3(255.0, 246.0, 220.0) / 255.0;

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;
                float2 a0 = _Beam.xy, a1 = _Beam.zw;
                float2 dv = a1 - a0;
                float L = length(dv) / un;
                float2 u = dv / max(length(dv), 1e-6);
                float2 n = float2(-u.y, u.x);
                float2 rel = (w - a0) / un;
                float s = dot(rel, u), side = dot(rel, n), aw = abs(side);
                float heat = _P.x, t = _P.y;
                float cmax = _P.w > 0.0 ? _P.w : 3.0;
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);
                if(s > 0.0 && s < L)
                {
                    float core = 0.5 + min(cmax, floor(heat * (cmax + 1.0)));   // 12-04 "점점 레이저를 두껍게": 반폭 0.5 → 1.5 → … → 0.5 + 단계 수 (한 단계 1칸씩)
                    if(aw < core + 1.0) acc = Over(acc, CY2, 0.5);
                    if(aw < core) acc = Over(acc, lerp(float3(1.0, 1.0, 1.0), HOT, heat), 1.0);
                    float amp = core + _P.z * (1.0 - heat) + 0.7;              // 가닥은 가운데 줄 바깥을 감아요 (시작 3.5 · 끝 4.2)
                    float ph = s / 9.0 - t * 7.0;
                    [unroll]
                    for(int k = 0; k < 2; k++)
                    {
                        float sg = k == 0 ? 1.0 : -1.0;
                        float off = sg * amp * sin(ph);
                        bool front = cos(ph) * sg > 0.0;
                        if(abs(side - off) < 0.9 && (front || aw > core)) acc = Over(acc, front ? CY0 : CY2, 1.0);   // 뒤쪽은 줄에 가려요
                    }
                }
                // 맞는 자리 빛
                float r = 4.0 + (6.0 + 1.2 * max(0.0, cmax - 3.0)) * heat + 1.0 * sin(t * 4.0);
                float dh = length((w - a1) / un);
                if(dh < r * 1.6) acc = Over(acc, CY1, 0.35);
                if(dh < r) acc = Over(acc, CY0, 0.9);
                if(dh < r * 0.5) acc = Over(acc, lerp(float3(1.0, 1.0, 1.0), HOT, heat), 1.0);
                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
