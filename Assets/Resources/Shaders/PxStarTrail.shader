// 종결 별똥별 폭풍 픽셀판 A 「별똥별」 — 꼬리 · 머리 · 빛 덩이 색 띠 (2026-12-05 사용자 "a로 해줘")
//  미리보기 tools/art/star_shower_gif.py paint (A) · STAR_T 와 같아요
//  PxStarFx 지도(_FieldTex: r = 꼬리 알갱이 더한 값 · g = 머리 · 빛 덩이 큰 값)를 바닥 칸(2단위) 가운데에서 읽어 열 = max(r, g)
//   열 ≥ 0.86 흰 · 0.7 옅은 노랑 · 0.55 주황 · 0.41 분홍 · 0.3 자주 (0.95) · 0.2 보라 (0.8) · 0.11 짙은 보라 (0.5) · 그 밑은 없음 (디더 없음)
//  에디터 작은 게임 창(화면 한 픽셀 > 한 칸)에선 칸에 맞추지 않아요 (반 픽셀 떨림 막기)
Shader "Remaster/PxStarTrail"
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
                float2 w = _Grid.xy + g * un;
                float2 uv = (w - _FieldRect.xy) * _FieldRect.zw;
                if(_Grid.w > 0.5) uv.y = 1.0 - uv.y;
                float2 f = tex2Dlod(_FieldTex, float4(uv, 0.0, 0.0)).rg;
                float H = max(f.x, f.y);
                float4 c;
                if(H >= 0.86) c = float4(255.0, 252.0, 236.0, 255.0) / 255.0;
                else if(H >= 0.7) c = float4(255.0, 232.0, 150.0, 255.0) / 255.0;
                else if(H >= 0.55) c = float4(255.0, 184.0, 90.0, 255.0) / 255.0;
                else if(H >= 0.41) c = float4(246.0, 112.0, 96.0, 255.0) / 255.0;
                else if(H >= 0.3) c = float4(196.0 / 255.0, 72.0 / 255.0, 132.0 / 255.0, 0.95);
                else if(H >= 0.2) c = float4(130.0 / 255.0, 62.0 / 255.0, 156.0 / 255.0, 0.8);
                else if(H >= 0.11) c = float4(86.0 / 255.0, 52.0 / 255.0, 128.0 / 255.0, 0.5);
                else discard;
                return c;
            }
            ENDCG
        }
    }
}
