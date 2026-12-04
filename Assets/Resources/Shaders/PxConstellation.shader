// 별자리 선 (2026-12-04 사용자 "혜성탄으로 생기는 별자리도 바꿔주라") — 혜성탄 별자리 · 종결 "운명의 별자리" 가 같이 써요 (UltimateFx.DrawAndStrike)
//  1단위 칸 (디더 없음 · 깜빡임 없음):
//   그리는 중: 흰 줄 (반폭 const_line_w, 12-04 "조금만 더 굵게" 0.5 → 1 = 굵기 2칸) + 양옆 하늘 빛 1.5칸 (반투명) · 뻗어 가는 끝에 흰 펜 끝 (반지름 2.5) + 하늘 빛
//   완성 (k 0 → 1): 반폭 + const_line_grow (1 → 굵기 4칸) · 흰 → 흰 금 · 빛 하늘 → 금 · 사라질 때 진하기 _C.z
Shader "Remaster/PxConstellation"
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

            float4 _Grid;      // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _Seg[24];   // xy = 시작 · zw = 끝 (월드)
            float4 _C;         // x = 선 수 · y = 완성 정도 k · z = 진하기 · w = 펜 끝 (1 = 있음)
            float4 _Tip;       // xy = 펜 끝 (월드)
            float4 _W;         // x = 줄 반폭 (그릴 때) · y = 완성하면 더하는 반폭 (12-04 "조금만 더 굵게" → 1 · 1 = 굵기 2 → 4칸)

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float4 Over(float4 acc, float3 c, float a)
            {
                acc.rgb = c * a + acc.rgb * (1.0 - a);
                acc.a = a + acc.a * (1.0 - a);
                return acc;
            }

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;
                int n = (int)(_C.x + 0.5);
                float k = saturate(_C.y);
                float best = 1e9;
                for(int s = 0; s < 24; s++)
                {
                    if(s >= n) break;
                    float2 a = _Seg[s].xy, b = _Seg[s].zw;
                    float2 ab = b - a;
                    float h = saturate(dot(w - a, ab) / max(dot(ab, ab), 1e-10));
                    best = min(best, length(w - (a + ab * h)) / un);
                }
                float core = _W.x + _W.y * k;
                float3 sky = float3(120.0, 190.0, 255.0) / 255.0, gold = float3(255.0, 200.0, 80.0) / 255.0;
                float3 white = float3(1.0, 1.0, 1.0), wgold = float3(255.0, 244.0, 190.0) / 255.0;
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);
                if(best < core + 1.5) acc = Over(acc, lerp(sky, gold, k), lerp(0.45, 0.6, k));
                if(best < core) acc = Over(acc, lerp(white, wgold, k), 1.0);
                if(_C.w > 0.5)
                {
                    float dt = length(w - _Tip.xy) / un;
                    if(dt < 4.0) acc = Over(acc, sky, 0.5);
                    if(dt < 2.5) acc = Over(acc, white, 1.0);
                }
                acc *= saturate(_C.z);
                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
