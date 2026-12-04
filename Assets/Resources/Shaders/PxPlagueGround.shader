// 종결 역병의 비 픽셀판 — 땅 독 자국 (2026-12-05 사용자 하늘 "A로하자" · 터짐 "B좋다")
//  바닥 칸(2단위) 그대로 독빛으로 물들어요 (독 장판 A 스며듦과 같은 색: 바닥 밝기 × (0.62, 1.5, 0.55))
//  _C.z = 0 빗방울 젖은 자국 (미리보기 plague_rain_gif.py A 의 stain): 반지름 3 + 1.4 × 노이즈 칸 (세로 0.7) · 세기 q (세 단, 코드가 맞춰 줘요)
//          색 = 바닥 밝기 × (0.62, 1.5, 0.55) + 작은 결 × 2.2 · 투명도 0.75 q
//  _C.z = 1 독가스 땅 자국 (미리보기 plague_burst_gif.py 의 stain_f · poison_ground): 가장자리 흔들림 (22% · 12%) · 세로 0.85
//          반경 R0 × 퍼짐 k 안쪽 72% = 1 · 바깥 = 0.5 · × 남은 정도 → 세 단 · 색 = 바닥 밝기 × (0.62, 1.5, 0.55) + (5, 18, 8) · 투명도 0.85
//  색만 반투명으로 얹어요 (Blend SrcAlpha OneMinusSrcAlpha) · 바닥이 없으면 코드가 안 켜요
Shader "Remaster/PxPlagueGround"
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
            float4 _C;            // xy = 가운데 (월드) · z = 0 빗방울 자국 / 1 독가스 땅 자국 · w = 씨앗
            float4 _P;            // 빗방울: x = 세기 q · 독가스: x = 퍼짐 k (0~1) · y = 남은 정도 (1 → 0) · z = 반경 R0 (칸)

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

            float Lum(float2 tcc)
            {
                float3 c = tex2Dlod(_GroundTex, float4((tcc + 0.5) * _GroundSize.xy, 0.0, 0.0)).rgb * _GroundTint.rgb;
                return dot(c, float3(0.3, 0.59, 0.11));
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.world * _GroundST.xy + _GroundST.zw;
                float2 tc = floor(uv * _GroundSize.zw);
                float2 cc = _C.xy * _GroundST.xy + _GroundST.zw;
                float2 p = (tc + 0.5) - cc * _GroundSize.zw;
                p.y = -p.y;                                    // 미리보기 그림 좌표 (y 아래)
                float l0 = Lum(tc);
                if(_C.z < 0.5)
                {
                    // 빗방울 젖은 자국
                    float r = 3.0 + 1.4 * VNoise(p / 2.0 + float2(_C.w, 0.0), 17.0);
                    if(length(float2(p.x, p.y / 0.7)) >= r || _P.x <= 0.0) discard;
                    float l1 = Lum(tc + float2(1, 0)) + Lum(tc + float2(-1, 0)) + Lum(tc + float2(0, 1)) + Lum(tc + float2(0, -1));
                    float l2 = Lum(tc + float2(2, 0)) + Lum(tc + float2(-2, 0)) + Lum(tc + float2(0, 2)) + Lum(tc + float2(0, -2));
                    float l3 = Lum(tc + float2(1, 1)) + Lum(tc + float2(-1, 1)) + Lum(tc + float2(1, -1)) + Lum(tc + float2(-1, -1));
                    float detail = l0 - (5.0 * l0 + 2.0 * l1 + l2 + 2.0 * l3) / 25.0;
                    float3 pc = l0 * float3(0.62, 1.5, 0.55) + detail * 2.2 * float3(0.8, 1.3, 0.8);
                    return float4(saturate(pc), 0.75 * _P.x);
                }
                // 독가스 땅 자국
                float d = length(float2(p.x, p.y / 0.85));
                float th = atan2(p.y, p.x);
                float wob = 1.0 + 0.22 * (VNoise(float2(cos(th) * 2.2 + _C.w, sin(th) * 2.2), 31.0) - 0.5)
                                + 0.12 * (VNoise(float2(cos(th) * 5.0 + _C.w, sin(th) * 5.0), 32.0) - 0.5);
                float x = d / (_P.z * max(0.05, _P.x) * wob);
                float f = (x < 0.72 ? 1.0 : (x < 1.0 ? 0.5 : 0.0)) * _P.y;
                float q = floor(clamp(f, 0.0, 0.999) * 3.0) / 3.0;
                if(q <= 0.0) discard;
                float3 pc2 = l0 * float3(0.62, 1.5, 0.55) + float3(5.0, 18.0, 8.0) / 255.0;
                return float4(saturate(pc2), 0.85 * q);
            }
            ENDCG
        }
    }
}
