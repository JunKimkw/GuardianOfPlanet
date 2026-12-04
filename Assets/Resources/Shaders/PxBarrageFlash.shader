// 종결 전탄 발사 픽셀판 B 「레이더 · 빛 폭발」 — 꽂힘 빛 덩이 색 띠 (2026-12-05 사용자 "B좋다")
//  미리보기 tools/art/lockon_barrage_gif.py FLASH_T (B) 와 같아요 · PxStarTrail 과 같은 지도 읽기 (색만 달라요)
//  PxBarrageFx 지도(_FieldTex: g = 빛 덩이 큰 값 · PxStarSplat 두 번째 판)를 바닥 칸(2단위) 가운데에서 읽어 열 = max(r, g)
//   열 ≥ 0.86 흰 · 0.7 옅은 노랑 · 0.55 주황 · 0.41 짙은 주황 · 0.3 붉은 밤색 (0.95) · 0.2 검붉음 (0.8) · 0.11 짙은 검붉음 (0.5) · 그 밑은 없음 (디더 없음 · 연기 없음)
//  에디터 작은 게임 창(화면 한 픽셀 > 한 칸)에선 칸에 맞추지 않아요 (반 픽셀 떨림 막기)
Shader "Remaster/PxBarrageFlash"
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
                else if(H >= 0.41) c = float4(242.0, 112.0, 46.0, 255.0) / 255.0;
                else if(H >= 0.3) c = float4(178.0 / 255.0, 58.0 / 255.0, 46.0 / 255.0, 0.95);
                else if(H >= 0.2) c = float4(112.0 / 255.0, 46.0 / 255.0, 50.0 / 255.0, 0.8);
                else if(H >= 0.11) c = float4(70.0 / 255.0, 40.0 / 255.0, 48.0 / 255.0, 0.5);
                else discard;
                return c;
            }
            ENDCG
        }
    }
}
