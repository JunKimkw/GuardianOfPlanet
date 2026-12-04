// 운석 불빛 (2026-12-04 사용자 "2번 좋다" — 미리보기 meteor_gif2.py ground_light · meteor_gif.py ground_frame 의 떨어질 자리 빛)
//  바닥 칸(2단위) 가운데마다 f = (1 − (거리 / R)²)² → 아래 색 × (1 + 세기 × f × 빛 색)  (Blend DstColor One)
//  돌 밑 땅: R = 80단위 × 돌 크기 · 세기 0.45 × 진행² · 빛 (1, 0.55, 0.2)
//  떨어질 자리: R = 0.85 × 피해 반경 · 세기 0.55 × 진행³ · 빛 (0.95, 0.5, 0.16)
Shader "Remaster/PxGroundLight"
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
        Blend DstColor One, Zero One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _GroundSize;   // x = 1/가로 · y = 1/세로 · z = 가로 · w = 세로 (바닥 그림 칸 수 · 바닥이 없으면 1)
            float4 _GroundST;     // 바닥 uv = 월드.xy × xy + zw
            float4 _Light;        // xy = 가운데 (월드) · z = 반지름 (월드) · w = 세기
            float4 _Warm;         // rgb = 빛 색

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.world * _GroundST.xy + _GroundST.zw;
                float2 uvc = (floor(uv * _GroundSize.zw) + 0.5) * _GroundSize.xy;
                float2 c = (uvc - _GroundST.zw) / _GroundST.xy;   // 바닥 칸 가운데 (월드)
                float x = length(c - _Light.xy) / max(_Light.z, 1e-5);
                if(x >= 1.0) discard;
                float f = 1.0 - x * x;
                f *= f;
                return float4(_Light.w * f * _Warm.rgb, 0.0);
            }
            ENDCG
        }
    }
}
