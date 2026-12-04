// 블랙홀 A3 (2026-12-04 사용자 "주변 땅 색에 맞게 · 땅 픽셀도 딸려 오는 느낌" → "경계선이 딱 잘리지 않게 · 멀어질수록 덜 빨려 가게" · "색도 점점 보라색이 되게")
//  지금 행성의 픽셀 바닥(RemasterUI.GroundNow)을 소용돌이로 비틀어 그려요. 바닥 칸(2단위) 그대로 움직여서 픽셀 크기가 안 바뀌어요
//  식은 미리보기 tools/art/blackhole_gif.py (a3b) 와 같아요 — 숫자를 바꾸면 둘 다 바꿔요 (값은 CombatPx.PxBlackHole 이 Tuning bh_* 로 넣어요)
//   영향 반지름 Rin = 빨아들이는 반경 R × reach · f = (1 − (r/Rin)²)² (가장자리에서 0 · 기울기도 0 → 경계선이 없어요)
//   돎 = e × (tw0 + twr × 나이) × f² (반시계) · 끌림 = 반지름 × (1 + pull × e × f) (바깥 땅이 안으로)
//   팔 = 가운데 그림과 같은 나선 sin(3(−각 + rot − d × 0.075)) 로 밝게/어둡게 · 어둡게 = 1 − dark × e × f^1.5
//   보라 = 땅 밝기 × (1.3, 0.75, 2.1) 을 purple × e × f^1.2 만큼 · 가장자리 15% 는 원래 바닥으로 이어져요
Shader "Remaster/PxBlackHoleGround"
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
            float4 _GroundSize;    // x = 1/가로 · y = 1/세로 · z = 가로 · w = 세로 (바닥 그림 칸 수)
            float4 _GroundST;      // 바닥 uv = 월드.xy × xy + zw
            float4 _GroundTint;    // 바닥 색조 (원정 차원 색)
            float4 _Center;        // xy = 블랙홀 가운데 (월드)
            float4 _P0;            // x = R (빨아들이는 반경) · y = Rin (영향 반지름) · z = e (생김·꺼짐 0~1) · w = 나이 (초)
            float4 _P1;            // x = tw0 · y = twr · z = pull · w = dark
            float4 _P2;            // x = purple · y = arm · z = rot (가운데 그림 팔이 돈 각) · w = 0
            // 겹친 블랙홀 같이 계산 (12-04 "두 개 겹치면 배경이 이상해짐") — 전역 (CombatPx.PxBlackHole.PushHoles)
            //  원판마다 살아 있는 블랙홀 모두를 같은 식으로 계산 → 어느 원판이 그려도 같은 색 · 이음매 없음
            //  _Center · _P0.y 는 이 원판 밖을 버리는 데만 써요 · 가장자리 15% 는 e 가 0 으로 (예전 col0 섞기 대신)
            float4 _BHHoles[8];    // xy = 가운데 · z = R · w = Rin
            float4 _BHParams[8];   // x = e · y = 나이 · z = rot
            float _BHCount;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float2 ToUV(float2 w) { return w * _GroundST.xy + _GroundST.zw; }
            float2 ToWorld(float2 uv) { return (uv - _GroundST.zw) / _GroundST.xy; }

            fixed4 frag(v2f i) : SV_Target
            {
                // 바닥 칸 가운데에서 계산 (칸 하나는 한 색 → 바닥 픽셀 그대로 끌려가요)
                float2 uvc = (floor(ToUV(i.world) * _GroundSize.zw) + 0.5) * _GroundSize.xy;
                float2 p = ToWorld(uvc);
                if (length(p - _Center.xy) >= max(_P0.y, 1e-4)) discard;   // 이 원판 밖 (그 자리는 다른 원판이 그려요)
                int n = (int)(_BHCount + 0.5);

                // ① 비틀기: 블랙홀마다 차례로 (돎 · 끌림)
                float2 s = p;
                for (int h = 0; h < 8; h++) {
                    if (h < n) {
                        float4 A = _BHHoles[h];
                        float2 v = s - A.xy;
                        float r = length(v);
                        float x = r / max(A.w, 1e-4);
                        if (x < 1.0) {
                            float f = 1.0 - x * x; f *= f;
                            float e = _BHParams[h].x * (1.0 - smoothstep(0.85, 1.0, x));
                            float phi = e * (_P1.x + _P1.y * _BHParams[h].y) * f * f;
                            float ts = atan2(v.y, v.x) - phi;
                            s = A.xy + r * (1.0 + _P1.z * e * f) * float2(cos(ts), sin(ts));
                        }
                    }
                }
                float3 col = tex2Dlod(_GroundTex, float4(ToUV(s), 0, 0)).rgb * _GroundTint.rgb;

                // ② 팔 · 어둡게 · 보라: 블랙홀마다 (이 칸 자리 기준)
                for (int k = 0; k < 8; k++) {
                    if (k < n) {
                        float4 A = _BHHoles[k];
                        float2 v = p - A.xy;
                        float r = length(v);
                        float x = r / max(A.w, 1e-4);
                        if (x < 1.0) {
                            float f = 1.0 - x * x; f *= f;
                            float e = _BHParams[k].x * (1.0 - smoothstep(0.85, 1.0, x));
                            float d = r / max(A.z, 1e-4) * 65.0;
                            float arm01 = 0.5 + 0.5 * sin(3.0 * (-atan2(v.y, v.x) + _BHParams[k].z - d * 0.075));
                            col *= 1.0 + _P2.y * e * f * (arm01 * 2.0 - 1.0);
                            col *= 1.0 - _P1.w * e * pow(f, 1.5);
                            float lum = dot(col, float3(0.3, 0.59, 0.11));
                            float3 pc = lum * float3(1.3, 0.75, 2.1) + float3(0.04, 0.0, 0.10) * f;
                            col = lerp(col, pc, _P2.x * e * pow(f, 1.2));
                        }
                    }
                }
                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
}
