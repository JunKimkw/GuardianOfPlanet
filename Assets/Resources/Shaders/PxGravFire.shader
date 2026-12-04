// 종결 중력 대폭격 픽셀판 B2 「불꽃 대폭발」 — 불 · 연기 색칠 (2026-12-05 사용자 "B2로해줘")
//  미리보기 tools/art/gravbomb2_gif.py B 의 swirl → paint (B) → smoke_shade 와 같은 식 (바닥 칸 2단위 가운데에서 지도를 읽어요)
//   ② 소용돌이: 열 × (1 + 0.45 × (노이즈 − 0.5)) (0.07 칸 · 아래로 흘러요) · 연기 × (1 + 0.5 × (노이즈 − 0.5)) (0.05 칸)
//   불 띠 (FIRE_T): 0.86 흰 · 0.7 옅은 노랑 · 0.53 주황 · 0.38 붉은 주황 · 0.26 빨강 · 0.17 짙은 빨강 (0.92)
//   연기: 불이 없고 연기 > 0.1 → 회보라 (96, 88, 104) × 결 (왼쪽 위 2칸이 옅으면 1.2 · 오른쪽 아래 2칸이 옅으면 0.75) · 투명도 0.72 · 0.46 · 0.24
//   그늘: 연기 > 0.18 에서 왼쪽 위 3칸보다 0.07 넘게 진하면 밝게 (× 1.22 + 14) · 옅으면 어둡게 (× 0.72) — 아래 바닥까지 같이 (미리 곱한 색으로 맞춰요)
//  미리보기 좌표는 y 가 아래라 칸 이웃을 위아래 뒤집어 읽어요
Shader "Remaster/PxGravFire"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _FieldTex ("Field", 2D) = "black" {}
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

            sampler2D _FieldTex;
            float4 _FieldRect;   // xy = 지도 왼쪽 아래 (월드) · zw = 1 / 지도 크기 (월드)
            float4 _Grid;        // xy = 칸 원점 (월드) · z = 1단위 (월드) · w = 1 이면 지도를 위아래 뒤집어 읽어요 (meteor_field_flip)
            float4 _T;           // x = 시간 (초)

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            // 미리보기 vnoise 와 같은 sin 해시 노이즈
            float VN(float2 x, float seed)
            {
                float2 i = floor(x), f = x - i;
                float2 u = f * f * (3.0 - 2.0 * f);
                float s = seed * 74.7;
                float a = frac(sin(i.x * 127.1 + i.y * 311.7 + s) * 43758.5453);
                float b = frac(sin((i.x + 1.0) * 127.1 + i.y * 311.7 + s) * 43758.5453);
                float c = frac(sin(i.x * 127.1 + (i.y + 1.0) * 311.7 + s) * 43758.5453);
                float d = frac(sin((i.x + 1.0) * 127.1 + (i.y + 1.0) * 311.7 + s) * 43758.5453);
                return a + (b - a) * u.x + (c - a) * u.y + (a - b - c + d) * u.x * u.y;
            }

            // 칸 g (칸 번호 + 0.5) 의 소용돌이 지난 열 · 연기
            float2 Field(float2 g)
            {
                float un = _Grid.z * 2.0;
                float2 w = _Grid.xy + g * un;
                float2 uv = (w - _FieldRect.xy) * _FieldRect.zw;
                if(_Grid.w > 0.5) uv.y = 1.0 - uv.y;
                float2 f = tex2Dlod(_FieldTex, float4(uv, 0.0, 0.0)).rg;
                float t = _T.x;
                float2 p = float2(g.x, -g.y);   // 미리보기 좌표 (y 아래)
                if(f.x > 0.02) f.x = clamp(f.x * (1.0 + 0.45 * (VN(float2(p.x * 0.07 + 3.1, p.y * 0.07 - t * 2.2), 7.0) - 0.5)), 0.0, 2.0);
                if(f.y > 0.02) f.y = saturate(f.y * (1.0 + 0.5 * (VN(float2(p.x * 0.05 - t * 0.6, p.y * 0.05 + t * 0.9), 9.0) - 0.5)));
                return f;
            }

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z * 2.0;
                float2 g = floor((i.world - _Grid.xy) / un) + 0.5;
                float2 f = Field(g);
                float Hc = saturate(f.x), Sc = f.y;
                float3 c = 0.0;
                float a = 0.0;
                if(Hc >= 0.86) { c = float3(255.0, 250.0, 226.0) / 255.0; a = 1.0; }
                else if(Hc >= 0.7) { c = float3(255.0, 226.0, 128.0) / 255.0; a = 1.0; }
                else if(Hc >= 0.53) { c = float3(255.0, 174.0, 66.0) / 255.0; a = 1.0; }
                else if(Hc >= 0.38) { c = float3(242.0, 112.0, 46.0) / 255.0; a = 1.0; }
                else if(Hc >= 0.26) { c = float3(178.0, 58.0, 46.0) / 255.0; a = 1.0; }
                else if(Hc >= 0.17) { c = float3(112.0, 46.0, 50.0) / 255.0; a = 0.92; }
                else if(Sc > 0.1)
                {
                    // 결: 미리보기 S3 = 왼쪽 위 2칸 · S2 = 오른쪽 아래 2칸 (게임 y 위)
                    float S3 = Field(g + float2(-2.0, 2.0)).y, S2 = Field(g + float2(2.0, -2.0)).y;
                    float tone = S3 < Sc - 0.05 ? 1.2 : (S2 < Sc - 0.05 ? 0.75 : 1.0);
                    c = saturate(float3(96.0, 88.0, 104.0) / 255.0 * tone);
                    a = Sc > 0.5 ? 0.72 : (Sc > 0.25 ? 0.46 : 0.24);
                }
                float3 P = c * a;
                float A = a;
                if(Sc > 0.18)
                {
                    float lit = Sc - Field(g + float2(-3.0, 3.0)).y;
                    if(lit < -0.07) { P = P * 1.22 + 14.0 / 255.0; A = 1.0 - (1.0 - A) * 1.22; }
                    else if(lit > 0.07) { P = P * 0.72; A = 1.0 - (1.0 - A) * 0.72; }
                }
                if(A <= 0.002 && max(P.r, max(P.g, P.b)) <= 0.002) discard;
                return float4(P, saturate(A));
            }
            ENDCG
        }
    }
}
