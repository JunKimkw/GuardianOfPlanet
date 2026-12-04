// 종결 전탄 발사 픽셀판 B 「레이더 · 빛 폭발」 — 록온 레이더 고리 (2026-12-05 사용자 "B좋다")
//  미리보기 tools/art/lockon_barrage_gif.py radar (B): 우주선에서 0.6초 동안 퍼지는 빨간 고리 (바닥 위 · 적 아래, Mine 3)
//   바닥 칸(2단위) 가운데마다 거리 d (칸) · 고리 반지름 rr (칸):
//   |d − rr| < 0.8 → 빨강 (255, 64, 76) 0.75 · rr − 12 < d ≤ rr − 1 → 같은 빨강 0.14 (안쪽 옅은 띠) · 둘 다 × 사라짐 (_C.w)
//  에디터 작은 게임 창(화면 한 픽셀 > 한 칸)에선 칸에 맞추지 않아요 (반 픽셀 떨림 막기)
Shader "Remaster/PxBarrageRadar"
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
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Grid;   // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _C;      // xy = 가운데 (월드) · z = 고리 반지름 (월드) · w = 세기 (사라짐 1 → 0)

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
                float un = _Grid.z * 2.0;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 p = _Grid.xy + g * un - _C.xy;
                float d = length(p) / un;
                float rr = _C.z / un;
                float a = 0.0;
                if(abs(d - rr) < 0.8) a = 0.75;
                else if(d > rr - 12.0 && d <= rr - 1.0) a = 0.14;
                a *= _C.w;
                if(a <= 0.002) discard;
                return float4(255.0 / 255.0, 64.0 / 255.0, 76.0 / 255.0, a);
            }
            ENDCG
        }
    }
}
