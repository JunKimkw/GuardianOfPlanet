// 독 지대 A 「스며듦」 (2026-12-04 사용자 "블랙홀처럼 배경이랑 이어서 독판 깔리는 것처럼" → "끝부분이 점점 배경색처럼" → (E 를 넣어 봤다가) "그냥 A로 해주라")
//  지금 행성 픽셀 바닥(RemasterUI.GroundNow)이 바닥 칸(2단위) 그대로 독에 물들어요 — 식은 미리보기 tools/art/poison_pool_gif.py (A) 와 같아요
//  모양: 타원 (반지름 = 충돌 캡슐 × fx_pool_vis) · 가장자리 흔들림 12% + 6% · 0.35초에 번지고 · 사라지기 0.6초 전부터 바닥으로 돌아가요
//   f = smooth((1 − x) / 0.45)^1.3 (바깥 45% 동안 아주 서서히 바닥색으로) · 경계 안쪽은 젖은 듯 살짝 어둡게 (최대 16%)
//  가운데: 바닥 밝기 × (0.62, 1.5, 0.55) 초록 독빛 (블랙홀 보라처럼) + 바닥 작은 결 × 2.2 · 천천히 퍼지는 물결 (밝기 +12%) · 가운데 18% 짙게
//  거품: PxPool 이 6개까지 (_Bub: xy = 가운데에서 칸 · z = 진행 0~1 (음수 = 없음) · w = 최대 반지름 칸) — 연두 고리가 커지다 톡 → 점 4개
//  겹침 (12-04 "독장판이 겹치면 이상한 그래픽 오류"): 바닥을 다시 그리지 않고 독 색만 반투명으로 얹어요 (아래 = 바닥 또는 먼저 깔린 독)
//   미리보기 색 = 바닥 × (1 − 젖음)(1 − a) + 독 × a 를 그대로 → 알파 A = 1 − (1 − 젖음)(1 − a) · 색 = 독 × a / A
Shader "Remaster/PxPoisonPool"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _GroundTex ("Ground", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _GroundTex;
            float4 _GroundSize;   // x = 1/가로 · y = 1/세로 · z = 가로 · w = 세로 (바닥 그림 칸 수)
            float4 _GroundST;     // 바닥 uv = 월드.xy × xy + zw
            float4 _GroundTint;
            float4 _Pool;         // xy = 가운데 (월드) · z = 가로 반지름 · w = 세로 반지름 (바닥 칸)
            float4 _P;            // x = 생긴 뒤 시간 (초) · y = 남은 정도 (1 → 0, 사라질 때) · z = 무늬 씨앗
            float4 _Bub[6];

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float Smooth01(float x) { x = saturate(x); return x * x * (3.0 - 2.0 * x); }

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

            // 천천히 흐르며 휘감기는 무늬 (미리보기 warp)
            float Warp(float2 p, float t, float sc, float sp, float seed)
            {
                float qx = VNoise(float2(p.x / (sc * 1.6) + t * sp, p.y / (sc * 1.6)), seed);
                float qy = VNoise(float2(p.x / (sc * 1.6), p.y / (sc * 1.6) - t * sp * 0.8), seed + 1.0);
                return VNoise(float2(p.x / sc + 2.2 * qx, p.y / sc + 2.2 * qy), seed + 2.0);
            }

            static const float3 RING = float3(186.0, 244.0, 128.0) / 255.0;
            static const float3 POP = float3(232.0, 255.0, 196.0) / 255.0;

            float Lum(float2 tcc)
            {
                float3 c = tex2Dlod(_GroundTex, float4((tcc + 0.5) * _GroundSize.xy, 0.0, 0.0)).rgb * _GroundTint.rgb;
                return dot(c, float3(0.3, 0.59, 0.11));
            }

            float4 frag(v2f i) : SV_Target
            {
                // 바닥 칸 (정수) · 가운데 기준 칸 좌표 (미리보기 X + 0.5 − CX)
                float2 uv = i.world * _GroundST.xy + _GroundST.zw;
                float2 tc = floor(uv * _GroundSize.zw);
                float2 cc = _Pool.xy * _GroundST.xy + _GroundST.zw;
                float2 p = (tc + 0.5) - cc * _GroundSize.zw;
                p.y = -p.y;                                    // 미리보기 그림 좌표 (y 아래)
                float age = _P.x, life = _P.y, seed = _P.z;

                // 모양 (가장자리 흔들림 · 번짐 · 사라짐)
                float2 q = p / max(_Pool.zw, 1e-3);
                float th = atan2(q.y, q.x);
                float wob = 1.0 + 0.12 * (VNoise(float2(cos(th) * 2.4 + 3.0 + seed, sin(th) * 2.4), 5.0) - 0.5)
                                + 0.06 * (VNoise(float2(cos(th) * 5.0 + 9.0 + seed, sin(th) * 5.0), 6.0) - 0.5);
                float gk = 1.0 - min(1.0, age / 0.35);
                float grow = max(1.0 - gk * gk, 0.02);
                float x = length(q) / (wob * grow);
                float f = pow(Smooth01((1.0 - x) / 0.45), 1.3) * life;
                if(f <= 0.002) discard;

                // 바닥 밝기 · 작은 결 (5칸 십자 두 번 = 13칸 평균과의 차이)
                float l0 = Lum(tc);
                float l1 = Lum(tc + float2(1, 0)) + Lum(tc + float2(-1, 0)) + Lum(tc + float2(0, 1)) + Lum(tc + float2(0, -1));
                float l2 = Lum(tc + float2(2, 0)) + Lum(tc + float2(-2, 0)) + Lum(tc + float2(0, 2)) + Lum(tc + float2(0, -2));
                float l3 = Lum(tc + float2(1, 1)) + Lum(tc + float2(-1, 1)) + Lum(tc + float2(1, -1)) + Lum(tc + float2(-1, -1));
                float detail = l0 - (5.0 * l0 + 2.0 * l1 + l2 + 2.0 * l3) / 25.0;

                // 독빛 (미리보기 A)
                float3 pc = l0 * float3(0.62, 1.5, 0.55) + float3(0.02, 0.07, 0.03) * f + detail * 2.2 * float3(0.8, 1.3, 0.8);
                if(sin(length(q) * 14.0 - age * 3.2) > 0.82 && x < 0.85) pc *= 1.12;     // 천천히 퍼지는 물결
                pc *= 1.0 - 0.18 * Smooth01((0.7 - x) / 0.7);                              // 가운데가 조금 짙게
                pc = saturate(pc);

                // 바닥 위에 얹기 (겹쳐도 이음매 없이)
                float a = f * 0.9;
                float wet = saturate(f * 2.5) * (1.0 - saturate(f * 1.6)) * 0.16;
                float A = 1.0 - (1.0 - wet) * (1.0 - a);
                float3 rgb = pc * a / max(A, 1e-4);

                // 거품 (미리보기 A: 연두 고리가 커지다 → 톡 점 4개)
                if(f >= 0.5)
                {
                    [unroll]
                    for(int k = 0; k < 6; k++)
                    {
                        float4 b = _Bub[k];
                        if(b.z < 0.0) continue;
                        float2 v = p - b.xy;                      // 거품 가운데에서 이 칸 가운데까지
                        float2 cr = floor(v + 0.5);                // 거품이 든 칸에서 몇 칸 (미리보기 xx − ix, yy − iy)
                        if(b.z < 0.75)
                        {
                            float r = 0.6 + b.w * b.z / 0.75;
                            float d = length(v);
                            if(abs(d - r) < 0.55) { rgb = RING; A = 1.0; }
                            else if(d < r - 0.55) { float A2 = 1.0 - (1.0 - A) * 0.85; rgb = (rgb * A * 0.85 + RING * 0.15) / A2; A = A2; }
                            if(all(cr == float2(-floor(r * 0.5), -floor(r + 0.5)))) { rgb = POP; A = 1.0; }   // 반짝 점
                        }
                        else
                        {
                            float kk = 1.0 + floor((b.z - 0.75) / 0.25 * 2.0) + b.w;
                            if(all(cr == float2(-kk, 0.0)) || all(cr == float2(kk, 0.0)) || all(cr == float2(0.0, -kk)) || all(cr == float2(0.0, kk)))
                            { rgb = POP; A = 1.0; }
                        }
                    }
                }
                return float4(saturate(rgb), saturate(A));
            }
            ENDCG
        }
    }
}
