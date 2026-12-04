// 합체 레일건 빔 ① (2026-12-05 사용자 "A의 띠빔" · PxRailgun.cs PxRailShot) — 미리보기 previews/used/railgun_ABC3_번개빛기둥.gif
//  식은 tools/art/railgun_gif.py band_beam (rings=True) · muzzle · star 와 같아요. 1단위 칸 (화면 한 픽셀 > 1단위면 칸 안 맞춤) · 숫자는 모두 단위
//  띠 (바깥 → 안: 반폭 × 1.2 · 0.85 · 0.6 · 0.36 · 0.16): k = 시간 / (0.34 · 초전자포 0.42) 가 0.35 · 0.55 · 0.72 · 0.88 · 1 이 되면 하나씩 꺼지고
//   남은 띠도 반폭 × (1 − 0.45k) 로 가늘어져요 · 총구에서 퍼져요 (반폭 × clamp(0.35 + 0.65 s / (반폭 × 2.2 + 8)))
//  자기 고리 5개 (0.022초 간격 · 0.26초): s = 26 + 1300 t (1 − 0.9k) 로 날아가며 옆 반지름 반폭 × 1.25 → 1.85 · 빔 뒤쪽은 띠에 가려요
//  총구 번쩍 0.14초 · 맞은 적마다 작은 별 0.22초 (_Hits)
Shader "Remaster/PxRailBeam"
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
            float4 _Beam;        // xy = 총구 (월드) · zw = 방향 (길이 1)
            float4 _P;           // x = 쏜 뒤 시간 (초) · y = 반폭 (단위) · z = 초전자포 (1 = 금색)
            float4 _Hits[16];    // xy = 맞은 적 (월드 · 칸 가운데)
            float _HitN;
            float4 _Q;           // x = 별 크기 배율 (0 = 보통 1.6 · 초전자포 2.2 · 천공 연사 1.8)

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
            static const float3 CY3 = float3(30.0, 70.0, 170.0) / 255.0;
            static const float3 GD0 = float3(255.0, 240.0, 170.0) / 255.0;
            static const float3 GD1 = float3(255.0, 205.0, 80.0) / 255.0;
            static const float3 GD2 = float3(235.0, 140.0, 40.0) / 255.0;
            static const float3 GD3 = float3(215.0, 120.0, 45.0) / 255.0;
            static const float3 HOT = float3(255.0, 246.0, 220.0) / 255.0;

            float4 Band(float4 acc, float aw, float hw, float tp, float shrink, float k, float f, float endK, float3 c, float a)
            {
                if(k >= endK) return acc;
                float h = max(0.5, floor(hw * f * shrink) + 0.5);
                if(aw < floor(h * tp) + 0.5) acc = Over(acc, c, a);
                return acc;
            }

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;
                float2 rel = (w - _Beam.xy) / un;
                float2 u = _Beam.zw;
                float2 n = float2(-u.y, u.x);
                float s = dot(rel, u), sw = dot(rel, n), aw = abs(sw);
                float tau = _P.x, hw = _P.y;
                bool mega = _P.z > 0.5;
                float3 P0 = mega ? GD0 : CY0, P1 = mega ? GD1 : CY1, P2 = mega ? GD2 : CY2, P3 = mega ? GD3 : CY3;
                float3 CORE = mega ? HOT : float3(1.0, 1.0, 1.0);
                float dur = mega ? 0.42 : 0.34;
                float k = tau / dur;
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);

                // 띠
                if(k < 1.0 && s > 0.0)
                {
                    float tp = clamp(0.35 + 0.65 * s / (hw * 2.2 + 8.0), 0.35, 1.0);
                    float shrink = 1.0 - 0.45 * min(1.0, k);
                    acc = Band(acc, aw, hw, tp, shrink, k, 1.20, 0.35, P3, mega ? 0.27 : 0.45);
                    acc = Band(acc, aw, hw, tp, shrink, k, 0.85, 0.55, P2, 1.0);
                    acc = Band(acc, aw, hw, tp, shrink, k, 0.60, 0.72, P1, 1.0);
                    acc = Band(acc, aw, hw, tp, shrink, k, 0.36, 0.88, P0, 1.0);
                    acc = Band(acc, aw, hw, tp, shrink, k, 0.16, 1.00, CORE, 1.0);
                }

                // 자기 고리
                [unroll]
                for(int r = 0; r < 5; r++)
                {
                    float tr = tau - 0.022 * r;
                    if(tr < 0.0 || tr >= 0.26) continue;
                    float kr = tr / 0.26;
                    float sr = 26.0 + 1300.0 * tr * (1.0 - 0.9 * kr);
                    float Rw = hw * (1.25 + 0.6 * kr);
                    float Rs = max(3.0, hw * 0.16);
                    float ex = (s - sr) / Rs, ey = sw / Rw;
                    float e = sqrt(ex * ex + ey * ey);
                    float th = 1.6 / Rs;
                    bool ringm = (e < 1.0 && e > 1.0 - th) || (abs(e - 1.0) < 0.04 && aw > Rw * 0.9);
                    if(ringm && (s > sr || aw >= hw * 0.6))
                        acc = Over(acc, kr < 0.4 ? P0 : (kr < 0.75 ? P1 : P2), kr < 0.75 ? 1.0 : 0.6);
                }

                // 총구 번쩍
                if(tau < 0.14)
                {
                    float km = tau / 0.14;
                    float R = min(hw * 0.7 + 6.0, 34.0) * (1.0 - 0.5 * km);
                    float d = length(rel);
                    if(d < floor(R * 1.5) + 0.5) acc = Over(acc, P1, 0.45);
                    if(d < floor(R) + 0.5) acc = Over(acc, P0, 1.0);
                    if(d < floor(R * 0.55) + 0.5) acc = Over(acc, CORE, 1.0);
                    float L = min(hw * 1.6 + 14.0, 90.0) * (1.0 - km);
                    if(aw < 1.1 && abs(s) < L) acc = Over(acc, P0, 1.0);
                }

                // 맞은 자리 작은 별 (세 단계로 식어요)
                if(tau < 0.22)
                {
                    float kh = tau / 0.22;
                    float big = _Q.x > 0.0 ? _Q.x : (mega ? 2.2 : 1.6);
                    int hn = (int)(_HitN + 0.5);
                    for(int h = 0; h < 16; h++)
                    {
                        if(h >= hn) break;
                        float2 dd = abs((w - _Hits[h].xy) / un);
                        float ax = dd.x, ay = dd.y;
                        if(kh < 0.4)
                        {
                            float L1 = 9.0 * big;
                            if((ax < 0.6 && ay < L1) || (ay < 0.6 && ax < L1)) acc = Over(acc, P0, 1.0);
                            if(abs(ax - ay) < 0.6 && ax < L1 * 0.55) acc = Over(acc, P1, 1.0);
                            if(ax < 1.6 && ay < 1.6) acc = Over(acc, float3(1.0, 1.0, 1.0), 1.0);
                        }
                        else if(kh < 0.75)
                        {
                            float L2 = 12.0 * big;
                            if((ax < 0.6 && ay < L2 && ay > 3.0) || (ay < 0.6 && ax < L2 && ax > 3.0)) acc = Over(acc, P1, 1.0);
                            if(ax < 1.6 && ay < 1.6) acc = Over(acc, P0, 1.0);
                        }
                        else
                        {
                            float L3 = 13.0 * big;
                            if((ax < 0.6 && ay < L3 && ay > L3 - 3.0) || (ay < 0.6 && ax < L3 && ax > L3 - 3.0)) acc = Over(acc, P2, 0.7);
                        }
                    }
                }

                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
