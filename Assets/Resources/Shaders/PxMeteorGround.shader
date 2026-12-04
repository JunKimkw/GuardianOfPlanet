// 운석 떨어진 자리 바닥 A (2026-12-04 사용자 "땅에 떨어지는 효과는 좋은데" — 미리보기 tools/art/meteor_gif.py ground_frame, V["A"])
//  지금 행성 픽셀 바닥(RemasterUI.GroundNow)을 바닥 칸(2단위) 그대로 다시 그려요. 숫자는 모두 단위 (1단위 = 바닥 칸의 반)
//  ① 바닥 물결 (0.42초): 고리 반지름 1.15 × 반경 × ease_out · 폭 16 · 바닥 칸을 바깥으로 7 × (1 − k)² 밀어요 · 밀린 곳 밝기 + 20% (임팩트 _MetWave: 밀림 · 밝기 · 거리에 배율)
//  ② 분화구 (0.6초부터 1.1초까지 사라져요): 반지름 0.36 × 반경 (가장자리 흔들림 16%) · 안은 어둡고 왼쪽 위 빛 → 오른쪽 아래 벽 밝게 · 바깥 둑은 반대
//     속은 처음에 달아올라요 (밝기 × (2.5, 1.05, 0.35) · 0.22초에 1/e 로 식어요)
//  여러 운석은 같이 계산해요 (밀림은 더하고 분화구는 차례로) — 운석마다 _MetImpA · _MetImpB (PxMeteorFx 가 매 프레임 넣어요)
//  미리보기는 그림 좌표(y 아래)라서 y 를 뒤집어 계산해요 (빛 = 화면 왼쪽 위)
//  쿵 B (12-04 사용자 "쿵 하고 떨어지는 느낌이 안 나" → 미리보기 tools/art/meteor_thud_gif.py V["B"] 고름):
//   ③ 충격파 (_MetShock · 0.24초): 얇고 밝은 고리가 반경 × 2.3 까지 1 − (1 − k)² 로 달려 나가요 · 폭 11 × sR · 땅을 13 × sR 밀고 밝기 + 100% · 세기 (1 − k)^1.5
//   ② 분화구 (_MetCrater): 반지름 0.36 → 0.52 × 반경 · 어둡기 0.3 → 0.58 · 파이는 시간 0.05 → 0.015초 (안 넣었으면 예전 그대로)
Shader "Remaster/PxMeteorGround"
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
            float4 _GroundSize;      // x = 1/가로 · y = 1/세로 · z = 가로 · w = 세로 (바닥 그림 칸 수)
            float4 _GroundST;        // 바닥 uv = 월드.xy × xy + zw
            float4 _GroundTint;      // 바닥 색조 (원정 차원 색)
            float4 _MetImpA[16];     // xy = 떨어진 자리 (월드) · z = 떨어진 뒤 시간 (초) · w = 피해 반경 (단위)
            float4 _MetImpB[16];     // x = 크기 배율 (반경 / 111) · y = 가장자리 흔들림 씨앗
            float _MetImpN;          // 운석 수
            float _MetUnit;          // 1단위 (월드)
            float4 _MetWave;         // 임팩트 (12-04 "운석 임팩트가 없어", PxMeteorBoom): x = 밀림 배율 · y = 밝기 배율 · z = 거리 배율 · w = 1 (안 넣었으면 0 → 예전 그대로)
            float4 _MetShock;        // 충격파 (쿵 B): x = 거리 (× 반경) · y = 시간 (초 · 0 = 없음) · z = 폭 (× sR) · w = 밝기
            float4 _MetCrater;       // 분화구 (쿵 B): x = 반지름 (× 반경 · 0 = 예전 0.36) · y = 어둡기 · z = 파이는 시간 (초) · w = 충격파 밀림 (× sR)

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

            float4 frag(v2f i) : SV_Target
            {
                // 바닥 칸 가운데에서 계산 (칸 하나는 한 색)
                float2 uvc = (floor(ToUV(i.world) * _GroundSize.zw) + 0.5) * _GroundSize.xy;
                float2 cw = ToWorld(uvc);
                float un = max(_MetUnit, 1e-6);
                int n = (int)(_MetImpN + 0.5);
                float hit = 0.0;   // 이 칸에 운석 효과가 있는지 (없으면 그리지 않아요)

                // ① 바닥 물결: 밀림은 더하고 밝기는 곱해요
                float2 disp = float2(0.0, 0.0);
                float bright = 1.0;
                float3 W = _MetWave.w > 0.5 ? _MetWave.xyz : float3(1.0, 1.0, 1.0);
                for(int k = 0; k < 16; k++)
                {
                    if(k >= n) break;
                    float4 A = _MetImpA[k];
                    float tau = A.z, RD = A.w, sR = _MetImpB[k].x;
                    float kq = tau / 0.42;
                    if(tau < 0.0 || (kq >= 1.0 && tau >= _MetShock.y)) continue;
                    float2 dd = (cw - A.xy) / un;
                    dd.y = -dd.y;
                    float dist = length(dd) + 1e-6;
                    // ③ 충격파 (쿵 B): 얇고 밝은 고리가 빨리 달려 나가며 땅을 밀어요
                    if(_MetShock.y > 0.0 && tau < _MetShock.y)
                    {
                        float ks = tau / _MetShock.y;
                        float rs = _MetShock.x * RD * (1.0 - (1.0 - ks) * (1.0 - ks));
                        float us = (dist - rs) / max(1e-3, _MetShock.z * sR);
                        if(abs(us) < 1.0)
                        {
                            float bs = 1.0 - us * us;
                            bs *= bs;
                            float fs = pow(1.0 - ks, 1.5);
                            disp += dd / dist * (_MetCrater.w * sR * fs) * bs;
                            bright *= 1.0 + _MetShock.w * bs * fs;
                            hit = 1.0;
                        }
                    }
                    float om = (1.0 - kq) * (1.0 - kq);
                    float rho = 1.15 * W.z * RD * (1.0 - om);
                    float uu = (dist - rho) / (16.0 * sR);
                    if(kq < 1.0 && abs(uu) < 1.0)
                    {
                        float b = 1.0 - uu * uu;
                        b *= b;
                        disp += dd / dist * (7.0 * W.x * sR * om) * b;
                        bright *= 1.0 + 0.2 * W.y * b * om;
                        hit = 1.0;
                    }
                }
                float2 src = cw - float2(disp.x, -disp.y) * un;
                float2 uvs = (floor(ToUV(src) * _GroundSize.zw) + 0.5) * _GroundSize.xy;
                float3 col = tex2Dlod(_GroundTex, float4(uvs, 0.0, 0.0)).rgb * _GroundTint.rgb * bright;

                // ② 분화구 (운석마다 차례로)
                for(int j = 0; j < 16; j++)
                {
                    if(j >= n) break;
                    float4 A = _MetImpA[j];
                    float tau = A.z, RD = A.w, seed = _MetImpB[j].y;
                    float F = 1.0 - Smooth01((tau - 0.6) / 0.5);
                    if(tau < 0.0 || F <= 0.0) continue;
                    float2 dd = (cw - A.xy) / un;
                    dd.y = -dd.y;
                    float dist = length(dd) + 1e-6;
                    float th = atan2(dd.y, dd.x);
                    float en = VNoise(float2(cos(th) * 2.2 + seed, sin(th) * 2.2), 4.0);
                    float lit = 0.70710678 * (dd.x + dd.y) / dist;     // 오른쪽 아래(+) 가 빛(왼쪽 위)을 봐요
                    float3 CR = _MetCrater.x > 0.0 ? _MetCrater.xyz : float3(0.36, 0.3, 0.05);   // 반지름 · 어둡기 · 파이는 시간
                    float rc = CR.x * RD * (1.0 + 0.16 * (en - 0.5)) * min(1.0, 0.4 + tau / max(1e-3, CR.z));
                    float x = dist / rc;
                    if(x >= 1.35) continue;
                    hit = 1.0;
                    float mm = 1.0;
                    if(x < 1.0)
                    {
                        float wall = Smooth01((x - 0.45) / 0.55);
                        mm = (1.0 - CR.y * pow(saturate(1.0 - x * x), 0.7)) * (1.0 + 0.45 * wall * max(0.0, lit) - 0.3 * wall * max(0.0, -lit));
                    }
                    else
                    {
                        float rb = sin(3.14159265 * (x - 1.0) / 0.35);
                        mm = 1.0 + 0.28 * rb * max(0.0, -lit) - 0.12 * rb * max(0.0, lit);
                    }
                    col *= 1.0 + (mm - 1.0) * F;
                    if(x < 1.0)
                    {
                        float gm = pow(saturate(1.0 - x * x), 1.2) * exp(-tau / 0.22) * 0.9;
                        float lum2 = dot(col, float3(0.3, 0.59, 0.11));
                        float3 hc = lum2 * float3(2.5, 1.05, 0.35) + float3(0.06, 0.0, 0.0);
                        col = col * (1.0 - gm) + hc * gm;
                    }
                }
                if(hit < 0.5) discard;
                return float4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
}
