// 합체 레일건 상시 번개 ③ 빛 기둥 (2026-12-05 사용자 "번개는 좀 더 굵은 디자인" → "3번으로 해줘" · PxRailgun.cs PxRailBoltFx)
//  미리보기 previews/used/railgun_ABC3_번개빛기둥.gif — 식은 tools/art/railgun_gif.py thick_bolt (THICK["T3"]) 와 같아요
//  번개 모양은 2단위 칸 그림 _BoltTex (R8) 에 쏠 때 한 번 찍어요: 값 = 띠 번호 (0~4, 길에서 거리 d ≤ 4 · 3 · 2 · 1) + 8 × 가지 (0~2, d ≤ 1.5 · 0.5) + 32 × 흰 심
//  k = 시간 / 0.3초:
//   k < 0.3 : d ≤ 4 파랑 35% · d ≤ 3 하늘 85% · d ≤ 2 밝은 하늘 90% · 가지 (하늘 · 밝은 하늘) · 흰 지그재그 심
//   k < 0.6 : 바깥 띠 꺼지고 한 단계 식어요 (d ≤ 3 파랑 · d ≤ 2 하늘) · 가지 가운데 파랑 60% · 심 밝은 하늘
//   그 뒤   : d ≤ 1 파랑 · 심 하늘 (0.55 → 0.15 로 흐려져요)
//  맞은 자리 고리: 반지름 8 → 24 (k 0.5 까지) · 두께 3 · 1단위 칸
Shader "Remaster/PxRailBolt"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _BoltTex ("Bolt", 2D) = "black" {}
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

            sampler2D _BoltTex;
            float4 _BoltST;      // xy = 그림 왼쪽 아래 (월드) · z = 칸 크기 (월드, 2단위)
            float4 _BoltSize;    // xy = 그림 가로 · 세로 (칸) · zw = 쓰는 칸 수
            float4 _Grid;        // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _P;           // x = k (0~1) · yz = 맞는 적 (월드) · w = 맞은 자리 고리 (1 = 그려요)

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

            static const float3 CY0 = float3(150.0, 240.0, 255.0) / 255.0;
            static const float3 CY1 = float3(70.0, 200.0, 255.0) / 255.0;
            static const float3 CY2 = float3(40.0, 120.0, 230.0) / 255.0;

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;

                float v = 0.0;
                float2 c = (w - _BoltST.xy) / _BoltST.z;
                if(c.x >= 0.0 && c.y >= 0.0 && c.x < _BoltSize.z && c.y < _BoltSize.w)
                {
                    float2 uv = (floor(c) + 0.5) / _BoltSize.xy;
                    v = floor(tex2Dlod(_BoltTex, float4(uv, 0.0, 0.0)).r * 255.0 + 0.5);
                }
                float mainL = fmod(v, 8.0);
                float brL = fmod(floor(v / 8.0), 4.0);
                float zig = floor(v / 32.0);

                float k = _P.x;
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);
                if(k < 0.3)
                {
                    if(mainL >= 1.0) acc = Over(acc, CY2, 0.35);
                    if(mainL >= 2.0) acc = Over(acc, CY1, 0.85);
                    if(mainL >= 3.0) acc = Over(acc, CY0, 0.9);
                    if(brL >= 1.0) acc = Over(acc, CY1, 0.85);
                    if(brL >= 2.0) acc = Over(acc, CY0, 1.0);
                    if(zig >= 1.0) acc = Over(acc, float3(1.0, 1.0, 1.0), 1.0);
                }
                else if(k < 0.6)
                {
                    if(mainL >= 2.0) acc = Over(acc, CY2, 0.85 * 0.85);
                    if(mainL >= 3.0) acc = Over(acc, CY1, 0.9 * 0.85);
                    if(brL >= 2.0) acc = Over(acc, CY2, 0.6);
                    if(zig >= 1.0) acc = Over(acc, CY0, 1.0);
                }
                else
                {
                    float al = 0.4 * (1.0 - (k - 0.6) / 0.4) + 0.15;
                    if(mainL >= 4.0) acc = Over(acc, CY2, al);
                    if(zig >= 1.0) acc = Over(acc, CY1, al);
                }

                // 맞은 자리 고리 (_P.w 1 일 때만 · 천공 충전 · 마지막 번개는 없음)
                if(_P.w > 0.5)
                {
                    float d = length((w - _P.yz) / un);
                    float rr = 8.0 + 16.0 * min(1.0, k / 0.5);
                    if(d < rr && d >= rr - 3.0) acc = Over(acc, k < 0.5 ? CY0 : CY2, k < 0.5 ? 1.0 : 0.5);
                }

                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
