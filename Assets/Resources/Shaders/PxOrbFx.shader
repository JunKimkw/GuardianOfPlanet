// 종결 궤도 포격 픽셀판 A — 모으는 빛 구슬 · 빛 고리 대폭발 (2026-12-04 사용자 "A로 해줘")
//  미리보기 previews/used/고르기_궤도포격.html — 식은 tools/art/orbital_strike_gif.py (A 의 '모으는 빛 구슬' · '폭발') 와 같아요
//  칸 = 게임 2단위 (미리보기 1px)
//  빛 구슬 (_C.z = 0): 반지름 r = 6 + 22k 칸 · 남색 35% (1.7r) · 하늘 (1.25r) · 밝은 하늘 (r) · 흰 → 뜨거운 흰 (0.62r)
//  빛 고리 (_C.z = 1): 폭발 뒤 시간 tb (초) · 반경 R (칸)
//   r = R × (0.25 + 0.75 × ease(tb / 0.26)) · 가장자리 흔들림 ± 7% (노이즈) · 빈 가운데 = (tb − 0.04) × 2.4 (최대 0.93) · 0.3초부터 0.45초 동안 옅어져요
//   고리 안쪽 → 바깥: 흰(처음 0.3초 동안 하늘로 식어요) · 밝은 하늘 · 파랑 80% / 빈 가운데 남색 22%
//   바깥 고리: 0.4초 동안 1.25R 까지 · 두께 4칸 · 밝은 하늘 (1 − t/0.4)
Shader "Remaster/PxOrbFx"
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

            float4 _Grid;    // xy = 1단위 칸 원점 (월드) · z = 1단위 (월드)
            float4 _C;       // xy = 가운데 (월드) · z = 0 빛 구슬 / 1 빛 고리 · w = 노이즈 씨앗
            float4 _P;       // 빛 구슬: x = 모으기 0~1 · 빛 고리: x = 폭발 뒤 시간 (초) · y = 반경 R (칸)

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

            static const float3 CY0 = float3(190.0, 248.0, 255.0) / 255.0;
            static const float3 CY1 = float3(110.0, 226.0, 255.0) / 255.0;
            static const float3 CY2 = float3(60.0, 170.0, 255.0) / 255.0;
            static const float3 CY3 = float3(40.0, 110.0, 225.0) / 255.0;
            static const float3 HOT = float3(255.0, 246.0, 220.0) / 255.0;

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z * 2.0;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;
                float2 rel = (w - _C.xy) / un;
                float dd = length(rel);
                float4 acc = float4(0.0, 0.0, 0.0, 0.0);
                if(_C.z < 0.5)
                {
                    float k = _P.x;
                    float r = 6.0 + 22.0 * k;
                    if(dd < r * 1.7) acc = Over(acc, CY3, 0.35);
                    if(dd < r * 1.25) acc = Over(acc, CY1, 1.0);
                    if(dd < r) acc = Over(acc, CY0, 1.0);
                    if(dd < r * 0.62) acc = Over(acc, lerp(float3(1.0, 1.0, 1.0), HOT, k), 1.0);
                }
                else
                {
                    float tb = _P.x, R = _P.y;
                    float nz = (VNoise(g / 10.0, _C.w) - 0.5) * 0.14;
                    float r = R * (0.25 + 0.75 * Ease(tb / 0.26));
                    float dn = dd / r + nz;
                    float hole = clamp((tb - 0.04) * 2.4, 0.0, 0.93);
                    float fade = saturate((tb - 0.3) / 0.45);
                    float aAll = 1.0 - fade;
                    float hot = saturate(1.0 - tb / 0.3);
                    if(dn < 1.0)
                    {
                        if(dn >= hole)
                        {
                            float v = saturate((dn - hole) / max(1e-3, 1.0 - hole));
                            if(v >= 0.82) acc = Over(acc, CY2, 0.8 * aAll);
                            else if(v >= 0.45) acc = Over(acc, CY0, aAll);
                            else acc = Over(acc, lerp(CY1, float3(1.0, 1.0, 1.0), hot), aAll);
                        }
                        else acc = Over(acc, CY3, 0.22 * aAll);
                    }
                    float kr = tb / 0.4;
                    if(kr < 1.0)
                    {
                        float rr = R * 1.25 * Ease(kr);
                        if(abs(dd - rr) < 2.0) acc = Over(acc, CY0, 1.0 - kr);
                    }
                }
                if(acc.a <= 0.002) discard;
                return acc;
            }
            ENDCG
        }
    }
}
