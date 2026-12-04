// 종결 중력 대폭격 픽셀판 B2 「불꽃 대폭발」 — 칸 그림 (땅 조각 · 흙먼지 · 빨려 드는 조각 · 땅 금 · 불티 · 번쩍) (2026-12-05 사용자 "B2로해줘")
//  미리보기 tools/art/gravbomb2_gif.py 의 put 한 칸 = 사각형 하나 · 색 = 바닥 색 (uv0.xy 자리 · 바닥 칸) × uv1.rgb + 꼭짓점 색 rgb · 투명도 = 꼭짓점 색 a
//   uv1.w ≥ 0.5 면 바닥 색 대신 바닥 밝기 (0.3 r + 0.59 g + 0.11 b) 를 세 색에 (흙먼지) · 바닥이 없으면 회색 0.3
//  _SrcB · _DstB 로 섞는 법: 보통 (SrcAlpha OneMinusSrcAlpha) / 땅 금 어둡게 (DstColor Zero · 색 = 곱할 값)
Shader "Remaster/PxGravDots"
{
    Properties
    {
        _GroundTex ("Ground", 2D) = "gray" {}
        [HideInInspector] _SrcB ("Src", Float) = 5
        [HideInInspector] _DstB ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend [_SrcB] [_DstB], Zero One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _GroundTex;
            float4 _GroundSize;   // x = 1/가로 · y = 1/세로 · z = 가로 · w = 세로
            float4 _GroundST;     // 바닥 uv = 월드.xy × xy + zw
            float4 _GroundTint;
            float4 _HasGround;    // x = 1 바닥 있음

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv0 = v.uv0;
                o.uv1 = v.uv1;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 g = 0.3;
                if(_HasGround.x > 0.5 && max(i.uv1.r, max(i.uv1.g, i.uv1.b)) > 0.0)
                {
                    float2 uv = i.uv0.xy * _GroundST.xy + _GroundST.zw;
                    float2 tc = floor(uv * _GroundSize.zw);
                    g = tex2Dlod(_GroundTex, float4((tc + 0.5) * _GroundSize.xy, 0.0, 0.0)).rgb * _GroundTint.rgb;
                }
                if(i.uv1.w > 0.5) g = dot(g, float3(0.3, 0.59, 0.11));
                float3 c = saturate(g * i.uv1.rgb + i.color.rgb);
                return float4(c, i.color.a);
            }
            ENDCG
        }
    }
}
