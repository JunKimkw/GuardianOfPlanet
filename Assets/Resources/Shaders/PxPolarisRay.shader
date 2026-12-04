// 종결 북극성 픽셀판 A 「별빛 십자」 — 화면을 가로지르는 빛살 · 빛살 밑 땅 빛 (2026-12-05 사용자 "A로 가자")
//  미리보기 tools/art/polaris_gif.py A 의 px_ray · px_ray_ground 와 같은 식 (한 칸 = 2단위 · 칸 가운데에서 재요)
//  빛살 넷: 각도 a · a + 90° (하늘색) → 대각선 a + 45° · a + 135° (금색 · 굵기 × 0.85 · 대각선이 있을 때만) 순서로 덮어요
//   빛살마다 u = 가운데에서 거리 ÷ 길이 · 반폭 hw = ho × (1 − u)^0.8
//   _A.z = 0 색: 바깥 띠 (hw 안 · 0.4) · 가운데 띠 (hw × 0.5 · 0.9) · 심 (max(0.6, hw × 0.2) · 1, 끝까지 1칸) × fq · 미리 곱한 색 (Blend One OneMinusSrcAlpha)
//   _A.z = 1 땅 빛: hw × 0.45 → 1 · × 0.85 → ⅔ · × 1.3 → ⅓ × 세기 _A.w × 빛 색 (하늘 0.7, 0.88, 1 · 대각선 금 1, 0.85, 0.5) · 빛살끼리 곱해요 (Blend DstColor One)
//  _SrcB · _DstB 로 섞는 법을 고르면 같은 셰이더를 재료 둘로 써요
Shader "Remaster/PxPolarisRay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _SrcB ("Src", Float) = 1
        [HideInInspector] _DstB ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend [_SrcB] [_DstB], Zero One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Grid;     // xy = 칸 원점 (월드) · z = 1단위 (월드)
            float4 _O;        // xy = 북극성 (월드)
            float4 _R;        // x = 가로세로 길이 (칸) · y = 대각선 길이 (칸, 0 = 없음) · z = ho (칸) · w = fq (세 단)
            float4 _A;        // x = 각도 (라디안) · z = 0 색 / 1 땅 빛 · w = 땅 빛 세기

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            void Over(inout float3 P, inout float A, float3 c, float a)
            {
                P = c * a + P * (1.0 - a);
                A = a + A * (1.0 - a);
            }

            float4 frag(v2f i) : SV_Target
            {
                float cell = 2.0 * _Grid.z;
                float2 g = floor((i.world - _Grid.xy) / cell) + 0.5;
                float2 p = g - (_O.xy - _Grid.xy) / cell;
                float3 P = 0.0;
                float A = 0.0;
                float3 mul3 = 1.0;
                [unroll]
                for(int k = 0; k < 4; k++)
                {
                    bool diag = k >= 2;
                    float L = diag ? _R.y : _R.x;
                    if(L <= 0.0) continue;
                    float ang = _A.x + (k == 0 ? 0.0 : k == 1 ? 1.5707963 : k == 2 ? 0.7853982 : 2.3561945);
                    float2 d = float2(cos(ang), sin(ang));
                    float along = abs(dot(p, d));
                    float perp = abs(p.x * d.y - p.y * d.x);
                    float u = along / L;
                    if(u >= 1.0) continue;
                    float tp = pow(saturate(1.0 - u), 0.8);
                    if(_A.z < 0.5)
                    {
                        float hw = _R.z * (diag ? 0.85 : 1.0) * tp;
                        float3 c2 = diag ? float3(1.0, 0.769, 0.353) : float3(0.588, 0.745, 1.0);
                        float3 c1 = diag ? float3(1.0, 0.91, 0.588) : float3(0.839, 0.91, 1.0);
                        float3 c0 = diag ? float3(1.0, 0.988, 0.925) : float3(1.0, 1.0, 1.0);
                        if(perp < hw) Over(P, A, c2, 0.4 * _R.w);
                        if(perp < hw * 0.5) Over(P, A, c1, 0.9 * _R.w);
                        if(perp < max(0.6, hw * 0.2)) Over(P, A, c0, _R.w);
                    }
                    else
                    {
                        float hw = _R.z * tp;
                        float f = perp < hw * 0.45 ? 1.0 : perp < hw * 0.85 ? 2.0 / 3.0 : perp < hw * 1.3 ? 1.0 / 3.0 : 0.0;
                        float3 tint = diag ? float3(1.0, 0.85, 0.5) : float3(0.7, 0.88, 1.0);
                        mul3 *= 1.0 + _A.w * f * tint;
                    }
                }
                if(_A.z < 0.5)
                {
                    if(A <= 0.002) discard;
                    return float4(P, A);
                }
                float3 add = mul3 - 1.0;
                if(max(add.r, max(add.g, add.b)) <= 0.0005) discard;
                return float4(add, 0.0);
            }
            ENDCG
        }
    }
}
