// 종결 역병의 비 픽셀판 — 독가스 폭발 (2026-12-05 사용자 "둘다 마음에 안들어 독 터지는 효과가 너무 디테일이 없어" → 2차 A · B · C 중 "B좋다")
//  미리보기 previews/used/고르기_역병의비_터짐.html (B) — 식은 tools/art/plague_burst_gif.py 의 GasB 와 같아요 (칸 = 게임 2단위 · 좌표는 미리보기처럼 y 아래)
//  u < 0.07초: 반짝이는 독 방울 (반지름 R × (0.2 + 0.14 ease) · 왼쪽 위 밝게 · 오른쪽 아래 짙게 · 테두리 · 반짝 점 · 반짝 호)
//  k = u − 0.07:
//   속도선 (k < 0.1): 12줄 · 6칸 · R × (0.35 + 0.7 ease(k/0.1)) 에서 바깥으로 · 끝 2칸 밝게
//   독가스 구름 (k < 0.7): 덩이 10개 (_L, 코드가 굴려 퍼뜨려요) · 덩이마다 왼쪽 위가 밝은 4단 (G3 · G2 · 검푸른 2단) + 가장 밝은 곳 G4
//     바깥 테두리 1칸 (검푸른) · 땅 그림자 (오른쪽 아래 4 · 6칸, 22% 어둡게) · 투명도 _P.y (0.82 → 0.55 → 0.28)
//     흩어짐 _P.z: 매끈한 노이즈 + 가운데 쪽 남김 → 들쭉날쭉한 구멍이 가장자리부터 번져요 (점무늬 없음)
//     가운데 노란 독빛 (k < 0.12)
//   포자 12 (_Sp: 머리 · 꼬리 칸 번호, _SpA 투명도) — 머리 흰 연두 + 오른쪽 · 아래 연두 + 꼬리 초록
Shader "Remaster/PxPlagueGas"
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

            float4 _Grid;     // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _C;        // xy = 가운데 (월드) · z = 반경 R (칸) · w = 씨앗
            float4 _P;        // x = 터진 뒤 시간 u (초) · y = 구름 투명도 · z = 흩어짐 (0~1)
            float4 _L[10];    // 덩이: xy = 가운데에서 칸 (y 아래) · z = 반지름 (칸)
            float4 _Sp[12];   // 포자: xy = 머리 칸 번호 · zw = 꼬리 칸 번호 (월드 칸, y 위)
            float _SpA[12];   // 포자 투명도 (0 = 없음)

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

            float Ease(float x) { x = saturate(x); return 1.0 - (1.0 - x) * (1.0 - x); }

            static const float3 G1 = float3(34.0, 92.0, 44.0) / 255.0;
            static const float3 G2 = float3(64.0, 150.0, 58.0) / 255.0;
            static const float3 G3 = float3(118.0, 206.0, 78.0) / 255.0;
            static const float3 G4 = float3(186.0, 244.0, 128.0) / 255.0;
            static const float3 G5 = float3(232.0, 255.0, 196.0) / 255.0;
            static const float3 TL1 = float3(28.0, 58.0, 50.0) / 255.0;
            static const float3 TL2 = float3(44.0, 86.0, 62.0) / 255.0;
            static const float3 YL0 = float3(255.0, 250.0, 214.0) / 255.0;
            static const float3 YL1 = float3(255.0, 226.0, 110.0) / 255.0;

            // 구름 안인지 (흩어짐 구멍까지) · sh = 덩이 명암 (왼쪽 위 +)
            float Body(float2 q, float R, float seed, float er, float k, out float sh)
            {
                sh = -9.0;
                float b = 0.0;
                for(int j = 0; j < 10; j++)
                {
                    float4 L = _L[j];
                    float2 v = q - L.xy;
                    float dl = length(v) / max(L.z, 1e-3);
                    if(L.z > 0.6 && dl < 1.0)
                    {
                        b = 1.0;
                        sh = max(sh, (v.x * -0.45 + v.y * -0.9) / L.z + (1.0 - dl) * 0.35);
                    }
                }
                if(b > 0.0 && er > 0.0)
                {
                    float nzf = VNoise(float2(q.x / 7.0 + seed, q.y / 7.0 - k * 6.0), 41.0) * 0.6 + VNoise(float2(q.x / 3.5, q.y / 3.5 + seed), 42.0) * 0.4;
                    float dd = length(float2(q.x, q.y + 8.0)) / (R * 0.95);
                    if(nzf + (1.0 - dd) * 0.5 <= 0.25 + er * 1.05) b = 0.0;
                }
                return b;
            }

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z * 2.0;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                float2 gi = floor(g);
                if(max(fw.x, fw.y) <= 1.0) g = gi + 0.5;
                float2 w = _Grid.xy + g * un;
                float2 p = (w - _C.xy) / un;
                p.y = -p.y;                                   // 미리보기 좌표 (y 아래)
                float R = _C.z, seed = _C.w, u = _P.x;
                float d = length(p);
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);

                if(u < 0.07)
                {
                    // 반짝이는 독 방울
                    float k0 = u / 0.07;
                    float r = R * (0.2 + 0.14 * Ease(k0));
                    float lit = (p.x * -0.5 + p.y * -0.85) / max(r, 1e-3);
                    if(d < r)
                    {
                        acc = Over(acc, G3, 0.9);
                        if(lit < -0.35) acc = Over(acc, G2, 0.9);
                        if(lit > 0.25 && d < r * 0.8) acc = Over(acc, G4, 1.0);
                        if(length(p + float2(1.0, 0.0)) >= r || length(p - float2(1.0, 0.0)) >= r || length(p + float2(0.0, 1.0)) >= r || length(p - float2(0.0, 1.0)) >= r)
                            acc = Over(acc, G1, 1.0);
                    }
                    if(abs(p.x + r * 0.4) < 1.2 && abs(p.y + r * 0.42) < 1.2) acc = Over(acc, G5, 1.0);
                    if(abs(d - r * 0.62) < 0.6 && lit > 0.6) acc = Over(acc, G5, 1.0);
                }
                else
                {
                    float k = u - 0.07;
                    // 속도선 (톡 터지는 순간)
                    if(k < 0.1)
                    {
                        float r0 = R * (0.35 + 0.7 * Ease(k / 0.1));
                        float la = 1.0 - k / 0.1 * 0.5;
                        for(int j = 0; j < 12; j++)
                        {
                            float a = j * 0.5235988 + 0.13;
                            float2 dir = float2(cos(a), -sin(a));
                            for(int q = 0; q < 6; q++)
                            {
                                float2 ci = floor((_C.xy + dir * (r0 + q) * un - _Grid.xy) / un);
                                if(all(ci == gi)) acc = Over(acc, q > 3 ? G5 : G4, la);
                            }
                        }
                    }
                    // 독가스 구름
                    if(k < 0.7 && d < R * 1.35 + 10.0)
                    {
                        float a = _P.y, er = _P.z, sh, sh2;
                        float b = Body(p, R, seed, er, k, sh);
                        if(b <= 0.0)
                        {
                            if(Body(p - float2(4.0, 6.0), R, seed, er, k, sh2) > 0.0) acc = Over(acc, float3(0.0, 0.0, 0.0), 0.22);   // 땅 그림자
                        }
                        else
                        {
                            float3 c = sh > 0.55 ? G3 : (sh > 0.0 ? G2 : (sh > -0.45 ? TL2 : TL1));
                            acc = Over(acc, c, a);
                            if(sh > 0.95) acc = Over(acc, G4, a);
                            float e = Body(p + float2(1.0, 0.0), R, seed, er, k, sh2) * Body(p - float2(1.0, 0.0), R, seed, er, k, sh2)
                                    * Body(p + float2(0.0, 1.0), R, seed, er, k, sh2) * Body(p - float2(0.0, 1.0), R, seed, er, k, sh2);
                            if(e <= 0.0) acc = Over(acc, TL1, a);                                     // 바깥 테두리
                            if(k < 0.12)
                            {
                                float cr = 1.0 - k / 0.12;
                                if(d < R * 0.22 * cr) acc = Over(acc, YL1, 0.9);
                                if(d < R * 0.12 * cr) acc = Over(acc, YL0, 1.0);
                            }
                        }
                    }
                    // 포자 알갱이
                    for(int s = 0; s < 12; s++)
                    {
                        float al = _SpA[s];
                        if(al <= 0.0) continue;
                        float4 sp = _Sp[s];
                        if(all(gi == sp.zw)) acc = Over(acc, G3, al);
                        if(all(gi == sp.xy)) acc = Over(acc, G5, al);
                        if(all(gi == sp.xy + float2(1.0, 0.0)) || all(gi == sp.xy + float2(0.0, -1.0))) acc = Over(acc, G4, al);
                    }
                }
                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
