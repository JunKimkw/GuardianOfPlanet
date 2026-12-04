// 운석 떨어진 자리 A: 땅 조각 · 흙먼지 · 불꽃 (2026-12-04 사용자 "땅에 떨어지는 효과는 좋은데" — 미리보기 tools/art/meteor_gif.py render · fireball, V["A"])
//  PxMeteorBoom 이 매 프레임 위치 · 크기를 넣어요. 미리보기와 같은 그림 좌표 (1단위 칸 · y 아래 · 가운데 = 떨어진 자리를 1단위로 내린 곳)
//  차례 (아래 → 위): 땅 조각 12 (그림자 남색 0.5 → 그 자리 땅 색 조각, 2단위 칸) → 흙먼지 6 (왼쪽 위 테 × 0.78) → 불꽃 덩이 8개
//  불꽃: 덩이마다 (1 − d²) × 흔들림 → 1 − Π(1 − 0.85 √모양) 을 열로, 시간이 갈수록 식혀요 (cool) → 색 띠 FIRE 5단 · 식은 곳은 연기 (진하기 0.7 / 0.45 / 0.22)
//  0.05초 안은 가운데 번쩍 (반경 × 0.07)
//  쿵 B (12-04 미리보기 tools/art/meteor_thud_gif.py V["B"] 고름 · PxMeteorBoom 이 안 넣으면 예전 그대로):
//   불꽃: 가장자리 식음 (− 0.45 × (거리 ÷ 불 반지름)²) · 큰 얼룩 (− 0.5 × (흔들림 − 0.5) · 무늬 14 × sR) → 덩어리로 터져요 (_FB3)
//   흙먼지 벽 (_Wall · 흙먼지 6 대신): 땅을 쓸며 반경 × 0.3 → 1.9 로 밀려 나가는 끊긴 띠 · 2단위 칸 · 진하기 3단 (1 / 0.62 / 0.3) · 오른쪽 아래 그늘 × 0.72
//   큰 땅 조각 (_Imp.z 이상): 왼쪽 위 2단위 테 × 1.2 · 오른쪽 아래 2단위 × 0.65
Shader "Remaster/PxMeteorBoom"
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

            float4 _Grid;       // xy = 1단위 칸 원점 (월드, 바닥 칸과 맞춰요) · z = 1단위 (월드)
            float4 _C;          // xy = 가운데 (그림 좌표 · 정수)
            float4 _Deb[12];    // 땅 조각: x = 왼쪽 · y = 조각 위쪽 · z = 그림자 위쪽 (그림 좌표, 가운데 기준) · w = 크기 (0 = 없음)
            float4 _DebC[12];   // rgb = 조각 색 · a = 사라짐 (1 → 0)
            float4 _Dust[6];    // 흙먼지: xy = 가운데 (그림 좌표) · z = 반지름
            float4 _DustC;      // rgb = 흙먼지 색 · a = 진하기 (0 = 없음)
            float4 _Puf[8];     // 불꽃 덩이: xy = 가운데 (그림 좌표) · z = 반지름 · w = 열
            float4 _FB;         // x = 떨어진 뒤 시간 · y = 연기 남은 양 · z = 식음 · w = 번쩍 반지름 (0 = 없음)
            float4 _FB2;        // x = 올라간 만큼 (흔들림 무늬가 덩이를 따라가요) · z = 불꽃 있음
            float4 _SmokeC;     // rgb = 연기 색
            float4 _FB3;        // 쿵 B 불꽃: x = 가장자리 식음 · y = 얼룩 세기 · z = 불 가운데가 올라간 만큼 · w = 1 / 불 반지름 (0 = 없음)
            float4 _Wall;       // 쿵 B 흙먼지 벽: x = 반지름 · y = 폭 · z = 진하기 (0 = 없음) · w = 안쪽 흐림 거리 (반경 × 0.35)
            float4 _WallC;      // rgb = 흙먼지 벽 색 · a = 떨어진 뒤 시간
            float4 _Imp;        // x = sR (무늬 크기) · y = 씨앗 · z = 테를 넣는 땅 조각 크기 (0 = 없음) · w = 없음

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float Hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float VNoise(float2 x, float seed)
            {
                x += seed * float2(37.17, 11.93);
                float2 i = floor(x), f = x - i;
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash12(i), b = Hash12(i + float2(1.0, 0.0)), c = Hash12(i + float2(0.0, 1.0)), d = Hash12(i + float2(1.0, 1.0));
                return a + (b - a) * u.x + (c - a) * u.y + (a - b - c + d) * u.x * u.y;
            }

            // 미리 곱한 알파로 위에 덮기
            float4 Over(float4 acc, float3 c, float a)
            {
                acc.rgb = c * a + acc.rgb * (1.0 - a);
                acc.a = a + acc.a * (1.0 - a);
                return acc;
            }

            // 흙먼지 벽 진하기 (q = 떨어진 자리 기준 · 2단위 칸 가운데)
            float WallD(float2 q)
            {
                float2 v = float2(q.x, q.y / 0.85);
                float dist = length(v) + 1e-6;
                float th = atan2(v.y, v.x);
                float nz = VNoise(float2(cos(th) * 4.0 + _Imp.y, sin(th) * 4.0 + dist / (12.0 * _Imp.x) - _WallC.a * 2.0), 41.0);
                float u = (dist - _Wall.x) / _Wall.y;
                return saturate(1.0 - u * u) * clamp(1.5 * nz - 0.15, 0.0, 1.2) * saturate(dist / _Wall.w);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 g = (i.world - _Grid.xy) / _Grid.z;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 p = float2(g.x - _C.x, -g.y - _C.y);   // 그림 좌표 (y 아래) · 칸 가운데 = 정수 + 0.5
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);

                // 땅 조각 (그림자 → 조각)
                [unroll]
                for(int k = 0; k < 12; k++)
                {
                    float4 d = _Deb[k];
                    if(d.w > 0.0 && p.x >= d.x && p.x < d.x + d.w)
                    {
                        float a = _DebC[k].a;
                        if(p.y >= d.z && p.y < d.z + d.w) acc = Over(acc, float3(16.0, 21.0, 58.0) / 255.0, 0.5 * a);
                        if(p.y >= d.y && p.y < d.y + d.w)
                        {
                            float3 cc = _DebC[k].rgb;
                            if(_Imp.z > 0.0 && d.w >= _Imp.z)   // 큰 조각: 오른쪽 아래 그늘 → 왼쪽 위 밝은 테 (2단위)
                            {
                                float lx = p.x - d.x, ly = p.y - d.y;
                                if(lx >= d.w - 2.0 || ly >= d.w - 2.0) cc *= 0.65;
                                else if(lx < 2.0 || ly < 2.0) cc = saturate(cc * 1.2);
                            }
                            acc = Over(acc, cc, a);
                        }
                    }
                }

                // 흙먼지
                if(_DustC.a > 0.0)
                {
                    [unroll]
                    for(int m = 0; m < 6; m++)
                    {
                        float3 q = _Dust[m].xyz;
                        float2 v = p - q.xy;
                        float r2 = q.z * q.z;
                        if(dot(v, v) < r2)
                        {
                            float2 v2 = v - 2.0;
                            float3 c = dot(v2, v2) >= r2 ? _DustC.rgb * 0.78 : _DustC.rgb;
                            acc = Over(acc, c, _DustC.a);
                        }
                    }
                }

                // 흙먼지 벽 (쿵 B): 2단위 칸 가운데에서 재요 · 오른쪽 아래가 옅으면 그늘
                if(_Wall.z > 0.0)
                {
                    float2 qc = floor((p + _C.xy) * 0.5) * 2.0 + 1.0 - _C.xy - _C.zw;
                    float Dn = WallD(qc);
                    float wa = Dn > 0.62 ? 1.0 : (Dn > 0.36 ? 0.62 : (Dn > 0.16 ? 0.3 : 0.0));
                    if(wa > 0.0)
                    {
                        float tone = WallD(qc + 2.0) < Dn - 0.08 ? 0.72 : 1.0;
                        acc = Over(acc, saturate(_WallC.rgb * tone), wa * _Wall.z);
                    }
                }

                // 불꽃 · 연기
                if(_FB2.z > 0.5)
                {
                    float keep = 1.0, S = 0.0, S2 = 0.0, S3 = 0.0;
                    [unroll]
                    for(int j = 0; j < 8; j++)
                    {
                        float4 P = _Puf[j];
                        float rk = max(P.z, 1e-3);
                        float nz = 0.82 + 0.18 * VNoise(float2(p.x / 5.0 + j * 3.1, (p.y + _FB2.x) / 5.0), 11.0 + j);
                        float2 v = p - P.xy;
                        float dd = length(v) / rk;
                        float shape = saturate(1.0 - dd * dd) * nz;
                        keep *= 1.0 - P.w * sqrt(saturate(shape)) * 0.85;
                        S = max(S, pow(saturate(shape), 0.6) * _FB.y);
                        float d2 = length(v - 2.0) / rk;
                        S2 = max(S2, pow(saturate(1.0 - d2 * d2), 0.6) * _FB.y);
                        float d3 = length(v + 2.0) / rk;
                        S3 = max(S3, pow(saturate(1.0 - d3 * d3), 0.6) * _FB.y);
                    }
                    float Hf = min(1.0, (1.0 - keep) / 0.85) - _FB.z;
                    if(_FB3.w > 0.0)   // 쿵 B: 가장자리 식음 · 큰 얼룩
                    {
                        float2 rq = float2(p.x, p.y + _FB3.z) * _FB3.w;
                        float rag = VNoise(float2(p.x / (14.0 * _Imp.x) + _Imp.y, (p.y + _FB2.x) / (14.0 * _Imp.x)), 29.0) - 0.5;
                        Hf -= _FB3.x * dot(rq, rq) + _FB3.y * rag;
                    }
                    Hf = saturate(Hf);
                    if(_FB.w > 0.0 && length(p) < _FB.w) Hf = 1.0;
                    float4 c = float4(0.0, 0.0, 0.0, 0.0);
                    if(Hf >= 0.80) c = float4(255.0, 250.0, 224.0, 255.0) / 255.0;
                    else if(Hf >= 0.64) c = float4(255.0, 222.0, 116.0, 255.0) / 255.0;
                    else if(Hf >= 0.48) c = float4(255.0, 164.0, 62.0, 255.0) / 255.0;
                    else if(Hf >= 0.34) c = float4(236.0, 100.0, 46.0, 255.0) / 255.0;
                    else if(Hf >= 0.22) c = float4(160.0 / 255.0, 58.0 / 255.0, 50.0 / 255.0, 0.95);
                    else if(S > 0.12)
                    {
                        float tone = S3 < S - 0.06 ? 1.18 : (S2 < S - 0.06 ? 0.72 : 1.0);
                        c.rgb = saturate(_SmokeC.rgb * tone);
                        c.a = S > 0.5 ? 0.7 : (S > 0.27 ? 0.45 : 0.22);
                    }
                    if(c.a > 0.0) acc = Over(acc, c.rgb, c.a);
                }

                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
