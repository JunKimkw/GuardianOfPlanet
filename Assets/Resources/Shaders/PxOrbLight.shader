// 종결 궤도 포격 픽셀판 A — 땅 빛 (2026-12-04 사용자 "A로 해줘")
//  미리보기 tools/art/orbital_strike_gif.py 의 땅 빛 (바닥 × (1 + 0.55L) + 파랑 × 0.16L) 을 곱하기 빛으로: 아래 색 × (1 + L × 빛 색) (Blend DstColor One)
//  바닥 칸(2단위) 가운데마다 계산해요 (PxGroundLight 와 같은 칸 맞추기)
//  _L.x = 0 줄 (빔 밑): 렌즈 → 끝 사이 · 옆으로 반폭 안 = 1
//  _L.x = 1 원 두 단 (모으는 자리): 반지름 r 안 1 · 1.5r 안 0.5
//  _L.x = 2 원 세 단 (대폭발 자리): L = 내림(clamp((1 − 거리 / R) × 세기) × 3) / 3
Shader "Remaster/PxOrbLight"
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
            float4 _Seg;          // 줄: xy = 렌즈 · zw = 끝 (월드) · 원: xy = 가운데
            float4 _L;            // x = 모양 (0 줄 · 1 원 두 단 · 2 원 세 단) · y = 줄 반폭 / 원 반지름 (월드) · z = 세기 (모양 2)
            float4 _Warm;         // rgb = 빛 색 (L = 1 일 때 더하는 밝기)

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
                float L = 0.0;
                if(_L.x < 0.5)
                {
                    float2 dv = _Seg.zw - _Seg.xy;
                    float len = length(dv);
                    float2 u = dv / max(len, 1e-6);
                    float2 rel = c - _Seg.xy;
                    float s = dot(rel, u), side = abs(dot(rel, float2(-u.y, u.x)));
                    if(s > 0.0 && s < len && side < _L.y) L = 1.0;
                }
                else if(_L.x < 1.5)
                {
                    float d = length(c - _Seg.xy);
                    L = d < _L.y ? 1.0 : (d < _L.y * 1.5 ? 0.5 : 0.0);
                }
                else
                {
                    float d = length(c - _Seg.xy);
                    L = floor(clamp((1.0 - d / max(_L.y, 1e-5)) * _L.z, 0.0, 0.999) * 3.0) / 3.0;
                }
                if(L <= 0.0) discard;
                return float4(L * _Warm.rgb, 0.0);
            }
            ENDCG
        }
    }
}
