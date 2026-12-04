// 종결 별똥별 폭풍 픽셀판 A 「별똥별」 — 닿을 때 네 갈래 빛 별 (2026-12-05 사용자 "a로 해줘")
//  미리보기 tools/art/star_shower_gif.py astroid · star_burst (A): √|x| + √|y| < √r 꼴 (가는 네 갈래 · 돌지 않아요)
//   q < 1 주황 (0.85) · q < 0.8 옅은 노랑 · q < 0.5 흰 · 두 번째 별 (45° 돌린 작은 별, 유성 · 거대 유성만) 을 그 위에
//  칸 = 게임 2단위 (바닥 칸) · 에디터 작은 게임 창에선 칸에 맞추지 않아요
Shader "Remaster/PxStarFlare"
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

            float4 _Grid;   // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _C;      // xy = 가운데 (월드) · z = 큰 별 r (월드) · w = 각도 (라디안)
            float4 _C2;     // x = 작은 별 r (월드, 0 = 없음) · y = 각도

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

            float Q(float2 p, float r, float rot)
            {
                float cs = cos(rot), sn = sin(rot);
                float ax = abs(p.x * cs + p.y * sn), ay = abs(-p.x * sn + p.y * cs);
                return (sqrt(ax) + sqrt(ay)) / sqrt(max(r, 1e-6));
            }

            float4 Star(float4 acc, float q)
            {
                if(q < 1.0) acc = Over(acc, float3(255.0, 184.0, 90.0) / 255.0, 0.85);
                if(q < 0.8) acc = Over(acc, float3(255.0, 232.0, 150.0) / 255.0, 1.0);
                if(q < 0.5) acc = Over(acc, float3(255.0, 252.0, 236.0) / 255.0, 1.0);
                return acc;
            }

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z * 2.0;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 p = _Grid.xy + g * un - _C.xy;
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);
                if(_C.z > 0.0) acc = Star(acc, Q(p, _C.z, _C.w));
                if(_C2.x > 0.0) acc = Star(acc, Q(p, _C2.x, _C2.y));
                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
