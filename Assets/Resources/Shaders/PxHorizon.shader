// 종결 사건의 지평선 픽셀판 B 「보라 중력선」 — 레이저 · 조준 · 저격 · 빔 밑 땅 (2026-12-05 사용자 "B로해줘")
//  미리보기 tools/art/event_horizon_gif.py B 의 violet_beam · knot · 빛 고리 · dashed · aim_ring · band_beam · star4 · ground_beam_light · scorch_line 과 같은 식
//  한 칸 = 2단위 · 칸 가운데에서 재요 · S = 우주선에서 블랙홀 쪽 거리 · W = 옆 거리 · RC = 블랙홀에서 거리 (모두 칸)
//  _M.x = 0 색 (미리 곱한 색 · Blend One OneMinusSrcAlpha) — 레이저 → 빛 고리 → 빛 매듭 → 조준 → 저격 띠 빔 · 자기 고리 · 총구 → 블랙홀 별 차례로 덮어요
//  _M.x = 1 땅 (2배 곱하기 · Blend DstColor SrcColor: 아래 색 × 출력 × 2) — 레이저 밑 땅 빛 · 저격 자리 달아오름 → 그을음
//  _SrcB · _DstB 로 섞는 법을 고르면 같은 셰이더를 재료 둘로 써요
Shader "Remaster/PxHorizon"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _SrcB ("Src", Float) = 1
        [HideInInspector] _DstB ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend [_SrcB] [_DstB], Zero One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Grid;     // xy = 칸 원점 (월드) · z = 1단위 (월드)
            float4 _O;        // xy = 우주선 (월드) · zw = 블랙홀 쪽 방향 (길이 1)
            float4 _C;        // xy = 블랙홀 (월드) · z = 블랙홀 반지름 RB (칸) · w = 우주선 → 블랙홀 거리 (칸)
            float4 _L;        // 레이저: x = 굵기 (칸) · y = k (0~1) · z = 시간 (초) · w = 1 켬
            float4 _A;        // 조준: x = k (0~1) · y = 1 켬
            float4 _S;        // 저격: x = tau (초) · y = 반폭 hw (칸) · z = 1 켬
            float4 _M;        // x = 0 색 / 1 땅

            static const float3 V0 = float3(1.0, 0.925, 0.98);     // (255, 236, 250)
            static const float3 V1 = float3(1.0, 0.588, 0.882);    // (255, 150, 225)
            static const float3 V2 = float3(0.769, 0.471, 0.941);  // (196, 120, 240)
            static const float3 V3 = float3(0.478, 0.329, 0.769);  // (122, 84, 196)
            static const float3 V4 = float3(0.275, 0.157, 0.549);  // (70, 40, 140)
            static const float3 TINT = float3(0.9, 0.6, 1.0);      // 저격 땅
            static const float3 TINT_L = float3(0.85, 0.6, 1.0);   // 레이저 땅

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            void Over(inout float3 P, inout float A, bool m, float3 c, float a)
            {
                if(!m) return;
                P = c * a + P * (1.0 - a);
                A = a + A * (1.0 - a);
            }

            float Ease(float x) { x = saturate(x); return 1.0 - (1.0 - x) * (1.0 - x); }
            float Mod(float x, float m) { return x - m * floor(x / m); }

            // 네 갈래 별 (√|x| + √|y| < √r · 띠 1 · 0.78 · 0.5)
            void Star(inout float3 P, inout float A, float2 q, float r)
            {
                if(r < 1.0) return;
                float s = (sqrt(abs(q.x)) + sqrt(abs(q.y))) / sqrt(r);
                Over(P, A, s < 1.0, V2, 0.85);
                Over(P, A, s < 0.78, V1, 1.0);
                Over(P, A, s < 0.5, V0, 1.0);
            }

            float4 frag(v2f i) : SV_Target
            {
                float cell = 2.0 * _Grid.z;
                float2 g = floor((i.world - _Grid.xy) / cell) + 0.5;
                float2 ship = (_O.xy - _Grid.xy) / cell;
                float2 dir = _O.zw, nrm = float2(-dir.y, dir.x);
                float2 d0 = g - ship;
                float S = dot(d0, dir), W = dot(d0, nrm), AW = abs(W);
                float2 q = g - (_C.xy - _Grid.xy) / cell;
                float RC = length(q);
                float RB = _C.z;

                if(_M.x > 0.5)
                {
                    // ---- 땅 (2배 곱하기: 출력 = 곱할 값 ÷ 2) ----
                    float3 m3 = 1.0;
                    if(_L.w > 0.5 && S > 8.0)   // 레이저 밑 땅 빛 (세 단 · 0.3 + 0.3k)
                    {
                        float hw = max(3.0, _L.x * 0.7);
                        float f = AW < hw * 0.45 ? 1.0 : AW < hw * 0.85 ? 2.0 / 3.0 : AW < hw * 1.3 ? 1.0 / 3.0 : 0.0;
                        m3 *= 1.0 + (0.3 + 0.3 * _L.y) * f * TINT_L;
                    }
                    if(_S.z > 0.5 && S > 0.0 && _S.x <= 1.1)   // 저격 자리: 0.15초 달아오름 → 그을음 세 단 (1.1초)
                    {
                        float tau = _S.x, hw = _S.y;
                        float jag = hw * (0.9 + 0.25 * sin(S * 0.21) + 0.15 * sin(S * 0.53 + 1.3));
                        if(AW < jag)
                        {
                            if(tau < 0.15) m3 *= 1.0 + 0.8 * (1.0 - tau / 0.15) * TINT;
                            m3 *= 1.0 - 0.4 * (ceil((1.0 - tau / 1.1) * 3.0 - 1e-4) / 3.0);
                        }
                    }
                    if(abs(m3.r - 1.0) + abs(m3.g - 1.0) + abs(m3.b - 1.0) < 0.002) discard;
                    return float4(saturate(m3 * 0.5), 1.0);
                }

                // ---- 색 ----
                float3 P = 0.0;
                float A = 0.0;
                // 레이저: 보라 띠 빔 + 빛 알갱이 (앞 · 뒤 모두 블랙홀 쪽으로) → 빛 고리 → 빛 매듭
                if(_L.w > 0.5)
                {
                    bool on = S > 8.0;
                    float half_ = _L.x * 0.5, k = _L.y;
                    float core = max(0.6, half_ * (0.16 + 0.08 * k));
                    if(half_ > 2.5)
                    {
                        Over(P, A, on && AW < half_, V4, 0.3);
                        Over(P, A, on && AW < half_ * 0.7, V3, 0.8);
                    }
                    Over(P, A, on && AW < max(1.2, half_ * 0.42), V2, 1.0);
                    Over(P, A, on && AW < core + 1.0, V1, 1.0);
                    Over(P, A, on && AW < core, V0, 1.0);
                    float rel = S - _C.w;
                    float flow = rel < 0.0 ? Mod(S - _L.z * 320.0, 48.0) : Mod(rel + _L.z * 320.0, 48.0);
                    Over(P, A, on && flow < 4.0 && AW < max(1.5, half_ * 0.55) && abs(rel) > 6.0, V0, 0.9);
                    float rr = RB * 0.52;
                    float qk = ceil(k * 3.0 - 1e-4) / 3.0;
                    Over(P, A, abs(RC - rr) < 1.2, V1, 0.35 + 0.5 * qk);
                    Over(P, A, abs(RC - rr) < 0.6, V0, 0.3 + 0.6 * qk);
                    float r = 4.0 + 8.0 * k;
                    Over(P, A, RC < r * 1.6, V2, 0.45);
                    Over(P, A, RC < r, V1, 1.0);
                    Over(P, A, RC < r * 0.5, V0, 1.0);
                }
                // 조준: 보라 점선 (4칸 그림 · 3칸 빔) + 조이는 고리 · 네 눈금
                if(_A.y > 0.5)
                {
                    Over(P, A, S > 34.0 && AW < 0.7 && Mod(floor(S), 7.0) < 4.0, V1, 0.55);
                    float r = RB * (1.2 - 0.65 * Ease(_A.x));
                    Over(P, A, abs(RC - r) < 1.0, V1, 0.9);
                    bool tick = (abs(q.y) < 1.0 && abs(q.x) > r - 2.0 && abs(q.x) < r + 9.0) || (abs(q.x) < 1.0 && abs(q.y) > r - 2.0 && abs(q.y) < r + 9.0);
                    Over(P, A, tick, V1, 0.9);
                }
                // 저격: 띠 빔 (바깥부터 한 겹씩 꺼지며 가늘어져요 · 0.42초) + 자기 고리 5 + 총구 번쩍 → 블랙홀 자리 별 → 한 점으로 오그라든 뒤 번쩍
                if(_S.z > 0.5)
                {
                    float tau = _S.x, hw = _S.y;
                    float k = tau / 0.42;
                    bool on = S > 0.0;
                    if(k < 1.0)
                    {
                        float tp = clamp(0.35 + 0.65 * S / (hw * 2.2 + 4.0), 0.35, 1.0);
                        float sh = 1.0 - 0.45 * min(1.0, k);
                        if(k < 0.35) Over(P, A, on && AW < floor(max(0.5, floor(hw * 1.2 * sh) + 0.5) * tp) + 0.5, V4, 0.45 * 0.6);
                        if(k < 0.55) Over(P, A, on && AW < floor(max(0.5, floor(hw * 0.85 * sh) + 0.5) * tp) + 0.5, V3, 1.0);
                        if(k < 0.72) Over(P, A, on && AW < floor(max(0.5, floor(hw * 0.6 * sh) + 0.5) * tp) + 0.5, V2, 1.0);
                        if(k < 0.88) Over(P, A, on && AW < floor(max(0.5, floor(hw * 0.36 * sh) + 0.5) * tp) + 0.5, V1, 1.0);
                        Over(P, A, on && AW < floor(max(0.5, floor(hw * 0.16 * sh) + 0.5) * tp) + 0.5, V0, 1.0);
                    }
                    [unroll]
                    for(int j = 0; j < 5; j++)
                    {
                        float tr = tau - 0.022 * j;
                        if(tr < 0.0 || tr >= 0.26) continue;
                        float kr = tr / 0.26;
                        float sr = 13.0 + 650.0 * tr * (1.0 - 0.9 * kr);
                        float Rw = hw * (1.25 + 0.6 * kr);
                        float Rs = max(2.0, hw * 0.16);
                        float e = sqrt(((S - sr) / Rs) * ((S - sr) / Rs) + (W / Rw) * (W / Rw));
                        bool ringm = e < 1.0 && e > 1.0 - 1.0 / Rs;
                        bool show = S > sr || AW >= hw * 0.6;
                        float3 col = kr < 0.4 ? V1 : kr < 0.75 ? V2 : V3;
                        Over(P, A, ringm && show, col, kr < 0.75 ? 1.0 : 0.6);
                    }
                    if(tau < 0.14)
                    {
                        float kk = tau / 0.14;
                        float d = length(d0);
                        float R = min(hw * 0.7 + 3.0, 17.0) * (1.0 - 0.5 * kk);
                        Over(P, A, d < floor(R * 1.5) + 0.5, V2, 0.45);
                        Over(P, A, d < floor(R) + 0.5, V1, 1.0);
                        Over(P, A, d < floor(R * 0.55) + 0.5, V0, 1.0);
                    }
                    if(tau < 0.22) Star(P, A, q, (10.0 + 10.0 * Ease(tau / 0.05)) * pow(saturate(1.0 - tau / 0.22), 0.6));
                    if(tau >= 0.08 && tau < 0.2) Star(P, A, q, 26.0 * (1.0 - (tau - 0.08) / 0.12));
                }
                if(A <= 0.002) discard;
                return float4(P, A);
            }
            ENDCG
        }
    }
}
