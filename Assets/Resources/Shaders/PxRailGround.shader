// 합체 레일건 땅 ② (2026-12-05 사용자 "C의 땅지지기" · PxRailgun.cs PxRailShot) — 미리보기 previews/used/railgun_ABC3_번개빛기둥.gif
//  식은 tools/art/railgun_gif.py ground_c (bolt_flash=False) 와 같아요. 1단위 칸 · 숫자는 모두 단위 · 바닥 = 지금 행성 픽셀 바닥 (RemasterUI.GroundNow)
//  ① 달아오름 (빔 시간 + 0.1초): 반폭 × 1.55 · 1.2 (초전자포 1.2 · 1.05) 안 땅이 빔 색으로 — 땅 밝기 × 빔 색 × 2.4 × 세기 를 얹고 원래 땅은 세기 절반만큼 덜어요 (땅 무늬 그대로)
//  ② 그을음 (0.05 → 1.1초): 반폭 × (0.42 ± 0.12) 들쭉날쭉 (4단위마다) 땅이 0.5 배 → 1 로 식어요
//     불씨: 빔 길 35단위 (초전자포 15) 마다 하나 · 0.5 동안 빔 색 → 어두운 색으로 식으며 하나씩 꺼져요
//  색만 얹어요 (Blend One OneMinusSrcAlpha) → 운석 바닥 · 다른 빔과 겹쳐도 이어져요
Shader "Remaster/PxRailGround"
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
        Blend One OneMinusSrcAlpha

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
            float4 _GroundTint;      // 바닥 색조
            float4 _Grid;            // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _Beam;            // xy = 총구 (월드) · zw = 방향 (길이 1)
            float4 _P;               // x = 쏜 뒤 시간 (초) · y = 반폭 (단위) · z = 초전자포 (1 = 금색)   [둥근 땅 빛: x = 세기 · y = 반지름 (단위)]
            float4 _Q;               // x = 달아오르는 시간 (0 = 0.34 · 초전자포 0.42) · y = 들쭉날쭉 씨앗 · z = 불씨 씨앗 · w = 1 이면 둥근 땅 빛 (천공 충전, 가운데 = _Beam.xy)

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            // 차례로 얹기: 결과 = A + 아래 × (1 − a)
            float4 Op(float4 acc, float3 A, float a)
            {
                acc.rgb = A + acc.rgb * (1.0 - a);
                acc.a = a + acc.a * (1.0 - a);
                return acc;
            }

            float Hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            static const float3 CY0 = float3(150.0, 240.0, 255.0) / 255.0;
            static const float3 CY1 = float3(70.0, 200.0, 255.0) / 255.0;
            static const float3 CY2 = float3(40.0, 120.0, 230.0) / 255.0;
            static const float3 GD0 = float3(255.0, 240.0, 170.0) / 255.0;
            static const float3 GD1 = float3(255.0, 205.0, 80.0) / 255.0;
            static const float3 GD2 = float3(235.0, 140.0, 40.0) / 255.0;

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;
                float2 rel = (w - _Beam.xy) / un;
                float2 u = _Beam.zw;
                float2 n = float2(-u.y, u.x);
                float s = dot(rel, u), sw = dot(rel, n), aw = abs(sw);
                float2 uvc = (floor((w * _GroundST.xy + _GroundST.zw) * _GroundSize.zw) + 0.5) * _GroundSize.xy;
                float3 col = tex2Dlod(_GroundTex, float4(uvc, 0.0, 0.0)).rgb * _GroundTint.rgb;
                float lum = dot(col, float3(0.3, 0.59, 0.11));
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);

                // 둥근 땅 빛 (천공 충전): 반지름 안 · 0.6 배 안 두 단계로 하늘색 (세기 0.35 · 0.7 × _P.x)
                if(_Q.w > 0.5)
                {
                    float dd = length(rel), rr = _P.y;
                    if(dd < floor(rr) + 0.5) { float q = 0.35 * _P.x; acc = Op(acc, lum * CY1 * 2.4 * q, 0.5 * q); }
                    if(dd < floor(rr * 0.6) + 0.5) { float q = 0.7 * _P.x; acc = Op(acc, lum * CY1 * 2.4 * q, 0.5 * q); }
                    if(acc.a <= 0.002) discard;
                    return acc;
                }

                if(s <= 0.0) discard;
                float tau = _P.x, hw = _P.y;
                bool mega = _P.z > 0.5;
                float3 P0 = mega ? GD0 : CY0, P1 = mega ? GD1 : CY1, P2 = mega ? GD2 : CY2;
                float dur = _Q.x > 0.0 ? _Q.x : (mega ? 0.42 : 0.34);
                float tp = clamp(0.35 + 0.65 * s / (hw * 2.2 + 8.0), 0.35, 1.0);

                // ① 달아오름
                if(tau < dur + 0.1)
                {
                    float k = tau / (dur + 0.1);
                    float f0 = mega ? 1.2 : 1.55, s0 = mega ? 0.4 : 0.45;
                    float f1 = mega ? 1.05 : 1.2, s1 = mega ? 0.8 : 0.9;
                    if(aw < floor(hw * f0 * (1.0 - 0.3 * k) * tp) + 0.5) { float q = s0 * (1.0 - k); acc = Op(acc, lum * P1 * 2.4 * q, 0.5 * q); }
                    if(aw < floor(hw * f1 * (1.0 - 0.3 * k) * tp) + 0.5) { float q = s1 * (1.0 - k); acc = Op(acc, lum * P1 * 2.4 * q, 0.5 * q); }
                }

                // ② 그을음 + 불씨
                if(tau > 0.05 && tau < 1.1)
                {
                    float k2 = (tau - 0.05) / 1.05;
                    float seg = floor(s / 4.0);
                    float jag = sin(seg * 1.7 + _Q.y) * 0.5 + sin(seg * 0.63 + 2.0) * 0.5;
                    float h = floor(hw * (0.42 + 0.12 * jag) * tp) + 0.5;
                    if(aw < h) acc = Op(acc, float3(0.0, 0.0, 0.0), 1.0 - (0.5 + 0.5 * k2 * k2));
                    if(k2 < 0.5)
                    {
                        float kk = k2 / 0.5;
                        float3 c2 = lerp(P0, P2, kk);
                        float sl = mega ? 15.0 : 35.0, seed = _Q.z;
                        float2 m0 = (_Beam.xy - _Grid.xy) / un;          // 총구 (칸 좌표)
                        float2 gc = floor(g);
                        float jc = floor(s / sl);
                        [unroll]
                        for(int dj = -1; dj <= 1; dj++)
                        {
                            float j = jc + dj;
                            if(j < 0.0) continue;
                            float h0 = Hash12(float2(j, seed)), h1 = Hash12(float2(j, seed + 1.0));
                            float h2 = Hash12(float2(j, seed + 2.0)), h3 = Hash12(float2(j, seed + 3.0));
                            if(kk >= h2) continue;                          // 식으며 하나씩 꺼져요
                            float2 e = floor(m0 + u * ((j + h0) * sl) + n * ((h1 - 0.5) * 0.7 * hw));
                            float lo = h3 < 0.6 ? 0.0 : -1.0;
                            float2 dc = gc - e;
                            if(dc.x >= lo && dc.x < 2.0 && dc.y >= lo && dc.y < 2.0) acc = Op(acc, c2 * 0.95, 0.95);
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
