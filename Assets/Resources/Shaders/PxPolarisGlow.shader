// 종결 북극성 픽셀판 A 「별빛 십자」 — 북극성 빛무리 · 마지막 빛 덩이 (2026-12-05 사용자 "A로 가자")
//  미리보기 tools/art/polaris_gif.py A 의 screen_disc 와 같은 식: 세 단 원 (반지름 R × s0 · s1 · s2, 안쪽일수록 진하게) 을 밝히기로 얹어요
//  밝히기 = 1 − (1 − 아래) × (1 − 세기 × 색)  (Blend OneMinusDstColor One · 어두운 밤하늘 위에서 탁해지지 않게)
//  한 칸 = 2단위 · 칸 가운데에서 재요
Shader "Remaster/PxPolarisGlow"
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
        Blend OneMinusDstColor One, Zero One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Grid;     // xy = 칸 원점 (월드) · z = 1단위 (월드)
            float4 _C;        // xy = 가운데 (월드) · z = R (칸)
            float4 _St;       // 단 반지름 비 (바깥 → 안)
            float4 _Al;       // 단 세기 (바깥 → 안 · 이미 × 전체 세기)
            float4 _Col;      // rgb = 색 (0~1)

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
                float cell = 2.0 * _Grid.z;
                float2 g = floor((i.world - _Grid.xy) / cell) + 0.5;
                float d = length(g - (_C.xy - _Grid.xy) / cell);
                float R = _C.z;
                float k = d < R * _St.z ? _Al.z : d < R * _St.y ? _Al.y : d < R * _St.x ? _Al.x : 0.0;
                if(k <= 0.002) discard;
                return float4(saturate(k * _Col.rgb), 0.0);
            }
            ENDCG
        }
    }
}
