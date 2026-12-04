// 종결 궤도 포격 픽셀판 A — 대폭발 땅 충격파 (2026-12-04 사용자 "A로 해줘")
//  미리보기 tools/art/orbital_strike_gif.py 의 '바닥 (충격파로 밀려요)' 와 같아요 (운석 쿵 B 충격파와 같은 꼴 · 분화구 없음)
//  지금 행성 픽셀 바닥(RemasterUI.GroundNow)을 바닥 칸(2단위) 그대로 다시 그려요
//  고리 반지름 = 거리 × (1 − (1 − k)²) · k = 시간 / 걸리는 시간 · 폭 안에서 b = (1 − u²)² · 세기 (1 − k)^1.5
//  → 바닥 칸을 바깥으로 밀어요 (밀림 × b × 세기) · 밝기 × (1 + 밝기 × b × 세기) · 고리 밖은 그리지 않아요
Shader "Remaster/PxOrbGround"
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
            float4 _GroundTint;   // 바닥 색조
            float4 _Shock;        // xy = 가운데 (월드) · z = 폭발 뒤 시간 (초) · w = 걸리는 시간 (초)
            float4 _ShockP;       // x = 거리 (월드) · y = 폭 (월드) · z = 밀림 (월드) · w = 밝기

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

            float4 frag(v2f i) : SV_Target
            {
                float2 uvc = (floor(ToUV(i.world) * _GroundSize.zw) + 0.5) * _GroundSize.xy;
                float2 cw = ToWorld(uvc);
                float ts = _Shock.z, T = max(_Shock.w, 1e-3);
                if(ts < 0.0 || ts >= T) discard;
                float ks = ts / T;
                float rho = _ShockP.x * (1.0 - (1.0 - ks) * (1.0 - ks));
                float2 dd = cw - _Shock.xy;
                float dist = length(dd) + 1e-6;
                float us = (dist - rho) / max(_ShockP.y, 1e-5);
                if(abs(us) >= 1.0) discard;
                float b = 1.0 - us * us;
                b *= b;
                float fs = pow(1.0 - ks, 1.5);
                float2 src = cw - dd / dist * (_ShockP.z * fs * b);
                float2 uvs = (floor(ToUV(src) * _GroundSize.zw) + 0.5) * _GroundSize.xy;
                float3 col = tex2Dlod(_GroundTex, float4(uvs, 0.0, 0.0)).rgb * _GroundTint.rgb * (1.0 + _ShockP.w * b * fs);
                return float4(col, 1.0);
            }
            ENDCG
        }
    }
}
