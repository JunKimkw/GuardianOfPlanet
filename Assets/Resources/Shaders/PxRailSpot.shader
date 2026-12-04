// 레일건 종결 「천공」 조각 (2026-12-05 사용자 "C로해줘" · PxRailgun.cs PxRailSpot · PxRailCharge)
//  미리보기 previews/used/piercing_ult_px.gif · piercing_fin_C_뇌전방사.gif — 식은 tools/art/piercing_ult_gif.py 의 disc · ring_band · star · 처형 X 와 같아요
//  가운데 _C 하나에: 원판 4개 (반지름 · 불투명 · 색, 차례로 얹어요) → 고리 4개 (반지름 · 두께) → 작은 별 (하늘 · 세 단계로 식어요) → X 칼날
//  1단위 칸 (화면 한 픽셀 > 1단위면 칸 안 맞춤) · 숫자는 모두 단위
Shader "Remaster/PxRailSpot"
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

            float4 _Grid;        // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _C;           // xy = 가운데 (월드 · 칸 가운데)
            float4 _Disc[4];     // x = 반지름 (단위 · 0 = 없음) · y = 불투명
            float4 _DiscCol[4];
            float4 _Ring[4];     // x = 반지름 (단위 · 0 = 없음) · y = 두께 · z = 불투명
            float4 _RingCol[4];
            float4 _Star;        // x = k (0~1) · y = 크기 배율 · z = 1 이면 그려요
            float4 _Slash;       // x = 시작 뒤 시간 (초) · y = 반 길이 (단위, 가로 · 세로) · z = 1 이면 그려요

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

            // 칼날 한 줄: a0 → b0 (단위 · 가운데 기준) · 0.06초에 그어지고 0.36초 동안 세 단계로 식어요 (가운데가 굵은 칼날)
            float4 Blade(float4 acc, float2 rel, float2 a0, float2 b0, float te)
            {
                float2 d = b0 - a0;
                float L = length(d);
                float2 uu = d / max(L, 1e-5);
                float2 q = rel - a0;
                float rs = dot(q, uu);
                float rw = abs(q.x * uu.y - q.y * uu.x);
                float grow = min(1.0, te / 0.06);
                if(rs <= 0.0 || rs >= L * grow) return acc;
                float blade = 1.0 - abs(rs / L * 2.0 - 1.0);
                float kf = max(0.0, (te - 0.06) / 0.36);
                if(kf < 0.5)
                {
                    if(rw < floor(6.0 * blade) + 0.5) acc = Over(acc, CY0, 1.0);
                    if(rw < floor(3.0 * blade) + 0.5) acc = Over(acc, float3(1.0, 1.0, 1.0), 1.0);
                }
                else if(kf < 0.8)
                {
                    if(rw < floor(4.0 * blade) + 0.5) acc = Over(acc, CY1, 0.8);
                    if(rw < floor(1.5 * blade) + 0.5) acc = Over(acc, CY0, 1.0);
                }
                else if(rw < floor(2.0 * blade) + 0.5) acc = Over(acc, CY2, 0.6);
                return acc;
            }

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;
                float2 rel = (w - _C.xy) / un;
                float d = length(rel);
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);

                [unroll]
                for(int k = 0; k < 4; k++)
                    if(_Disc[k].x > 0.0 && d < floor(_Disc[k].x) + 0.5) acc = Over(acc, _DiscCol[k].rgb, _Disc[k].y);
                [unroll]
                for(int r = 0; r < 4; r++)
                {
                    float rr = floor(_Ring[r].x) + 0.5;
                    if(_Ring[r].x > 0.0 && d < rr && d >= rr - _Ring[r].y) acc = Over(acc, _RingCol[r].rgb, _Ring[r].z);
                }

                if(_Star.z > 0.5)
                {
                    float kh = _Star.x, big = _Star.y;
                    float ax = abs(rel.x), ay = abs(rel.y);
                    if(kh < 0.4)
                    {
                        float L1 = 9.0 * big;
                        if((ax < 0.6 && ay < L1) || (ay < 0.6 && ax < L1)) acc = Over(acc, CY0, 1.0);
                        if(abs(ax - ay) < 0.6 && ax < L1 * 0.55) acc = Over(acc, CY1, 1.0);
                        if(ax < 1.6 && ay < 1.6) acc = Over(acc, float3(1.0, 1.0, 1.0), 1.0);
                    }
                    else if(kh < 0.75)
                    {
                        float L2 = 12.0 * big;
                        if((ax < 0.6 && ay < L2 && ay > 3.0) || (ay < 0.6 && ax < L2 && ax > 3.0)) acc = Over(acc, CY1, 1.0);
                        if(ax < 1.6 && ay < 1.6) acc = Over(acc, CY0, 1.0);
                    }
                    else
                    {
                        float L3 = 13.0 * big;
                        if((ax < 0.6 && ay < L3 && ay > L3 - 3.0) || (ay < 0.6 && ax < L3 && ax > L3 - 3.0)) acc = Over(acc, CY2, 0.7);
                    }
                }

                if(_Slash.z > 0.5)   // 지금 게임과 같은 방향: 왼쪽 위 → 오른쪽 아래 · 오른쪽 위 → 왼쪽 아래
                {
                    float h = _Slash.y;
                    acc = Blade(acc, rel, float2(-h, h), float2(h, -h), _Slash.x);
                    acc = Blade(acc, rel, float2(h, h), float2(-h, -h), _Slash.x);
                }

                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
