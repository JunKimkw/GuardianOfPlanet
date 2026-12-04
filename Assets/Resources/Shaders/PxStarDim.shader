// 종결 별똥별 폭풍 픽셀판 A 한방 (P1) — 거대 유성이 떨어지는 동안 화면을 살짝 어둡게 (2026-12-05 사용자 "p1으로해줘")
//  미리보기 tools/art/star_shower_gif.py (P1 g_dim) — 땅 · 적 · 우주선 위, 별빛 그림(Bullets 546~) 밑에 깔아요
//  아래 색 × _Mul (Blend DstColor Zero) · _Mul = 1 − 세기 × (1, 0.9, 0.5) → 살짝 푸르스름하게 어두워져서 별빛이 도드라져요
Shader "Remaster/PxStarDim"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Mul ("Mul", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend DstColor Zero, Zero One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Mul;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return float4(_Mul.rgb, 1.0);
            }
            ENDCG
        }
    }
}
