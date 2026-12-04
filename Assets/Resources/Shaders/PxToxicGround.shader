// 종결 독의 그물 픽셀판 A 「독거미줄」 — 옮은 적 밑 땅 독 자국 (2026-12-05 사용자 "A로해줘")
//  미리보기 tools/art/toxic_web_gif.py A 의 stain_blob · poison_ground (역병의 비 독가스 땅 자국 PxPlagueGround _C.z = 1 과 같은 식)
//  가장자리 흔들림 (22% · 12%) · 세로 0.85 · 반경 R0 × 퍼짐 k 안쪽 72% = 1 · 바깥 = 0.5 · × 세기 (0.7 × 남은 정도) → 세 단
//  색 = 바닥 밝기 × (0.62, 1.5, 0.55) + (5, 18, 8) · 투명도 0.85 q
//  자국끼리 겹치면 미리보기처럼 진한 쪽 하나만 칠해요 (둘레 자국 12개까지 같이 재서, 더 진하거나 같은데 먼저 생긴 자국이 있으면 이 자국은 그 칸을 안 칠해요)
//  색만 반투명으로 얹어요 (Blend SrcAlpha OneMinusSrcAlpha) · 바닥이 없으면 코드가 안 켜요
Shader "Remaster/PxToxicGround"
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
            float4 _C;            // xy = 가운데 (월드) · z = 퍼짐 k (0~1) · w = 씨앗
            float4 _P;            // x = 세기 (0.7 × 남은 정도) · y = 반경 R0 (칸) · z = 이 자국 번호 · w = 둘레 자국 수
            float4 _N[12];        // 둘레 자국: xy = 가운데 (월드) · z = 퍼짐 k · w = 씨앗
            float _NI[12];        // 둘레 자국 번호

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

            // 자국 하나의 세기 (세 단: 0 · 1/3 · 2/3)
            float Stain(float2 tc, float2 cw, float k, float seed)
            {
                if(k <= 0.0) return 0.0;
                float2 cc = cw * _GroundST.xy + _GroundST.zw;
                float2 p = (tc + 0.5) - cc * _GroundSize.zw;
                p.y = -p.y;                                    // 미리보기 그림 좌표 (y 아래)
                float d = length(float2(p.x, p.y / 0.85));
                float rk = _P.y * max(0.05, k);
                if(d >= rk * 1.18) return 0.0;                 // 흔들림 최대 1.17 밖
                float th = atan2(p.y, p.x);
                float wob = 1.0 + 0.22 * (VNoise(float2(cos(th) * 2.2 + seed, sin(th) * 2.2), 31.0) - 0.5)
                                + 0.12 * (VNoise(float2(cos(th) * 5.0 + seed, sin(th) * 5.0), 32.0) - 0.5);
                float x = d / (rk * wob);
                float f = (x < 0.72 ? 1.0 : (x < 1.0 ? 0.5 : 0.0)) * _P.x;
                return floor(clamp(f, 0.0, 0.999) * 3.0) / 3.0;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.world * _GroundST.xy + _GroundST.zw;
                float2 tc = floor(uv * _GroundSize.zw);
                float q = Stain(tc, _C.xy, _C.z, _C.w);
                if(q <= 0.0) discard;
                [loop]
                for(int j = 0; j < 12; j++)
                {
                    if(j >= (int)_P.w) break;
                    float qj = Stain(tc, _N[j].xy, _N[j].z, _N[j].w);
                    if(qj > q + 0.01 || (qj > q - 0.01 && _NI[j] < _P.z)) discard;
                }
                float3 c = tex2Dlod(_GroundTex, float4((tc + 0.5) * _GroundSize.xy, 0.0, 0.0)).rgb * _GroundTint.rgb;
                float l0 = dot(c, float3(0.3, 0.59, 0.11));
                float3 pc = l0 * float3(0.62, 1.5, 0.55) + float3(5.0, 18.0, 8.0) / 255.0;
                return float4(saturate(pc), 0.85 * q);
            }
            ENDCG
        }
    }
}
