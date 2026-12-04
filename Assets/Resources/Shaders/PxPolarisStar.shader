// 종결 북극성 픽셀판 A 「별빛 십자」 — 네 갈래 별 · 고리 (2026-12-05 사용자 "A로 가자")
//  미리보기 tools/art/polaris_gif.py A 의 SS.astroid · star4 · px_ring 과 같은 식 (한 칸 = 2단위 · 칸 가운데에서 재요)
//  _S.y = 0 네 갈래 별: 돌린 좌표 ax · ay (반지름 r 로 나눔) → q = ax^pw + ay^pw (pw 0.5 = 북극성 · 적 별 · 연타 별 / 0.33 = 가는 번쩍)
//  _S.y = 1 고리: q = | 거리 − r | ÷ 반폭
//  q < 띠 문턱 f0 · f1 · f2 · f3 이면 그 띠 색을 차례로 덮어요 (바깥 → 안 · 미리보기 over 순서 그대로) · 미리 곱한 색 (Blend One OneMinusSrcAlpha)
Shader "Remaster/PxPolarisStar"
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
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Grid;     // xy = 칸 원점 (월드) · z = 1단위 (월드) — 한 칸 = 2z
            float4 _C;        // xy = 가운데 (월드) · z = r (칸) · w = 각도 (라디안)
            float4 _S;        // x = pw · y = 0 별 / 1 고리 · z = 고리 반폭 (칸)
            float4 _F;        // 띠 문턱 (바깥 → 안 · 안 쓰면 −1)
            float4 _C0, _C1, _C2, _C3;   // 띠 색 (rgb 0~1 · a 투명도)

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            void Over(inout float3 P, inout float A, float4 c)
            {
                P = c.rgb * c.a + P * (1.0 - c.a);
                A = c.a + A * (1.0 - c.a);
            }

            float4 frag(v2f i) : SV_Target
            {
                float cell = 2.0 * _Grid.z;
                float2 g = floor((i.world - _Grid.xy) / cell) + 0.5;
                float2 p = g - (_C.xy - _Grid.xy) / cell;
                float r = max(_C.z, 1e-3);
                float q;
                if(_S.y < 0.5)
                {
                    float cs = cos(_C.w), sn = sin(_C.w);
                    float ax = abs(p.x * cs + p.y * sn) / r, ay = abs(-p.x * sn + p.y * cs) / r;
                    q = pow(ax, _S.x) + pow(ay, _S.x);
                }
                else q = abs(length(p) - r) / max(_S.z, 1e-3);
                float3 P = 0.0;
                float A = 0.0;
                if(q < _F.x) Over(P, A, _C0);
                if(q < _F.y) Over(P, A, _C1);
                if(q < _F.z) Over(P, A, _C2);
                if(q < _F.w) Over(P, A, _C3);
                if(A <= 0.002) discard;
                return float4(P, A);
            }
            ENDCG
        }
    }
}
