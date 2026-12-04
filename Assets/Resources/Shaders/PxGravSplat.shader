// 종결 중력 대폭격 픽셀판 B2 「불꽃 대폭발」 — 불 · 연기 지도 그리기 (2026-12-05 사용자 "B2로해줘")
//  미리보기 tools/art/gravbomb2_gif.py B (star_shower_gif.py bloom B) 의 덩이: 지도(RenderTexture, 한 칸 = 게임 2단위)에 큰 값으로 (BlendOp Max)
//   r = 열 × kk^0.8 · g = 연기 × 0.85 × kk · kk = 1 − (d / 흔들림)² · 흔들림 = 1 + 0.16 × (노이즈 − 0.5) (덩이 각도 · 터짐 씨앗)
//  uv.xy = 덩이 가운데에서 (반지름 = 1) · uv.z = 열 · uv.w = 연기 · uv2.x = 덩이 각도 · uv2.y = 씨앗
Shader "Hidden/Remaster/PxGravSplat"
{
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Lighting Off
        Pass
        {
            BlendOp Max
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _SplatRect;   // xy = 지도 왼쪽 아래 (월드) · zw = 1 / 지도 크기 (월드)
            float4 SplatPos(float4 v)
            {
                float2 n = (v.xy - _SplatRect.xy) * _SplatRect.zw * 2.0 - 1.0;
                #if UNITY_UV_STARTS_AT_TOP
                n.y = -n.y;
                #endif
                return float4(n, 0.5, 1.0);
            }

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 uv2 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 uv2 : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = SplatPos(v.vertex);
                o.uv = v.uv;
                o.uv2 = v.uv2;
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

            float4 frag(v2f i) : SV_Target
            {
                float2 v = i.uv.xy;
                float d = length(v);
                float th = atan2(v.y, v.x);
                float wob = 1.0 + 0.16 * (VNoise(float2(cos(th) * 1.8 + i.uv2.x * 3.0, sin(th) * 1.8 + i.uv2.y), 9.0) - 0.5);
                float dd = d / wob;
                float kk = saturate(1.0 - dd * dd);
                if(kk <= 0.0) discard;
                return float4(i.uv.z * pow(kk, 0.8), i.uv.w * 0.85 * kk, 0.0, 0.0);
            }
            ENDCG
        }
    }
}
