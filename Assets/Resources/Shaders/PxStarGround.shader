// 종결 별똥별 폭풍 픽셀판 A 「별똥별」 — 땅 빛 · 거대 유성 땅 충격파 (2026-12-05 사용자 "a로 해줘")
//  미리보기 tools/art/star_shower_gif.py ground_light · shock_wave (A) — 운석 불빛 PxGroundLight 와 같은 식에 충격파 띠를 더했어요
//  바닥 칸(2단위) 가운데마다 아래 색 × (1 + (세기 × f + 띠 세기 × 띠) × 빛 색)  (Blend DstColor One)
//   f = (1 − (거리 / R)²)² · 띠 = 1 − |거리 − 띠 반지름| / 띠 폭 → 세 단 (0 · ⅓ · ⅔ · 1)
//  빛 색 (1, 0.85, 0.45) 노란 별빛
//  한방 P1 (12-05 "p1으로해줘"): 거대 유성 땅 별 자국 (미리보기 ground_star) — 네 갈래 별 모양 세 단 (q < 0.5 → 1 · < 0.75 → ⅔ · < 1 → ⅓) × 세기
//   q = (√|x| + √|y|) / √r (돌린 좌표 · PxStarFlare 와 같은 식)
Shader "Remaster/PxStarGround"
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
            float4 _Ring;         // x = 띠 반지름 (월드) · y = 띠 폭 (월드) · z = 띠 세기 (0 = 없음)
            float4 _Warm;         // rgb = 빛 색
            float4 _Star;         // x = 땅 별 r (월드) · y = 각도 · z = 세기 (0 = 없음)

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
                float d = length(c - _Light.xy);
                float x = d / max(_Light.z, 1e-5);
                float f = saturate(1.0 - x * x);
                f *= f;
                float b = 0.0;
                if(_Ring.z > 0.0)
                {
                    b = saturate(1.0 - abs(d - _Ring.x) / max(_Ring.y, 1e-5));
                    b = floor(b * 3.0) / 3.0;
                }
                float st = 0.0;
                if(_Star.z > 0.0)
                {
                    float2 p = c - _Light.xy;
                    float cs = cos(_Star.y), sn = sin(_Star.y);
                    float ax = abs(p.x * cs + p.y * sn), ay = abs(-p.x * sn + p.y * cs);
                    float q = (sqrt(ax) + sqrt(ay)) / sqrt(max(_Star.x, 1e-6));
                    st = q < 0.5 ? 1.0 : q < 0.75 ? 2.0 / 3.0 : q < 1.0 ? 1.0 / 3.0 : 0.0;
                }
                float I = _Light.w * f + _Ring.z * b + _Star.z * st;
                if(I <= 0.0005) discard;
                return float4(I * _Warm.rgb, 0.0);
            }
            ENDCG
        }
    }
}
