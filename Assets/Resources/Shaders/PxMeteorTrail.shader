// 운석 꼬리 그리기 (2026-12-04 사용자 "2번 좋다" — 숯돌 운석, 미리보기 tools/art/meteor_gif2.py paint_fields)
//  PxMeteorFx 가 모든 운석 알갱이를 더한 열 · 연기 지도(_FieldTex, 한 칸 = 게임 2단위)를 1단위 칸 가운데에서 읽어 색 띠로 (디더 없음)
//   열 ≥ 0.86 / 0.7 / 0.53 / 0.38 / 0.26 / 0.17 → 흰 노랑 · 노랑 · 주황 · 진주황 · 빨강 · 검붉은 (마지막만 0.92 불투명) — 미리보기 FIRE_T
//   열 < 0.17 이고 연기 > 0.1 → 연기 색 (58, 52, 64) · 왼쪽 위 2칸이 옅으면 × 1.2 (밝은 테) · 아니고 오른쪽 아래 2칸이 옅으면 × 0.75
//     진하기 = 연기 > 0.5 → 0.72 · > 0.25 → 0.46 · 그 밖 0.24
//  에디터 작은 게임 창(화면 한 픽셀 > 1단위)에선 칸에 맞추지 않아요 (반 픽셀 떨림 막기)
Shader "Remaster/PxMeteorTrail"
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
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _FieldTex;
            float4 _FieldRect;   // xy = 지도 왼쪽 아래 (월드) · zw = 1 / 지도 크기 (월드)
            float4 _Grid;        // xy = 1단위 칸 원점 (월드, 바닥 칸과 맞춰요) · z = 1단위 (월드) · w = 1 이면 지도를 위아래 뒤집어 읽어요 (meteor_field_flip)
            float4 _Smoke;       // rgb = 연기 색

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float2 Field(float2 w)
            {
                float2 uv = (w - _FieldRect.xy) * _FieldRect.zw;
                if(_Grid.w > 0.5) uv.y = 1.0 - uv.y;
                return saturate(tex2Dlod(_FieldTex, float4(uv, 0.0, 0.0)).rg);
            }

            float4 frag(v2f i) : SV_Target
            {
                float un = _Grid.z;
                float2 g = (i.world - _Grid.xy) / un;
                float2 fw = fwidth(g);
                if(max(fw.x, fw.y) <= 1.0) g = floor(g) + 0.5;
                float2 w = _Grid.xy + g * un;
                float2 hs = Field(w);
                float H = hs.x, S = hs.y;
                float4 c = float4(0.0, 0.0, 0.0, 0.0);
                if(H >= 0.86) c = float4(255.0, 250.0, 226.0, 255.0) / 255.0;
                else if(H >= 0.7) c = float4(255.0, 226.0, 128.0, 255.0) / 255.0;
                else if(H >= 0.53) c = float4(255.0, 174.0, 66.0, 255.0) / 255.0;
                else if(H >= 0.38) c = float4(242.0, 112.0, 46.0, 255.0) / 255.0;
                else if(H >= 0.26) c = float4(178.0, 58.0, 46.0, 255.0) / 255.0;
                else if(H >= 0.17) c = float4(112.0 / 255.0, 46.0 / 255.0, 50.0 / 255.0, 0.92);
                else if(S > 0.1)
                {
                    float s3 = Field(w + float2(-2.0, 2.0) * un).y;   // 왼쪽 위
                    float s2 = Field(w + float2(2.0, -2.0) * un).y;   // 오른쪽 아래
                    float tone = s3 < S - 0.05 ? 1.2 : (s2 < S - 0.05 ? 0.75 : 1.0);
                    c.rgb = saturate(_Smoke.rgb * tone);
                    c.a = S > 0.5 ? 0.72 : (S > 0.25 ? 0.46 : 0.24);
                }
                else discard;
                return c;
            }
            ENDCG
        }
    }
}
