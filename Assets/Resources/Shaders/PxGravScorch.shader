// 종결 중력 대폭격 픽셀판 B2 「불꽃 대폭발」 — 땅 그을음 (2026-12-05 사용자 "B2로해줘")
//  미리보기 star_shower_gif.py scorch 와 같은 식 (바닥 칸 2단위 가운데에서): 들쭉날쭉한 검은 자국 (흔들림 18% · 10% · 세로 0.85)
//   반경 r0 × 퍼짐 (0.4 → 1, 0.08초) 안: 안쪽 60% 는 × 0.5 · 바깥은 × 0.68 (× 1, 0.95, 0.92) · 0.8초부터 터짐 끝까지 세 단으로 옅어져요
//   처음 0.5초는 테 (x > 0.72) 가 달아올라요 (주황 → 붉은 주황 → 빨강 · 0.75 × min(1, 뜨거움 × 1.5))
//  판 둘: ① 곱하기 (Blend DstColor Zero: 아래 × 곱 × (1 − 덮기)) ② 더하기 (Blend One One: + 색 × 덮기) = 미리보기 '곱한 뒤 덮기' 그대로
Shader "Remaster/PxGravScorch"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    float4 _Grid;     // xy = 칸 원점 (월드) · z = 1단위 (월드)
    float4 _C;        // xy = 가운데 (월드) · z = r0 (칸) · w = 씨앗
    float4 _P;        // x = tau (초) · y = 터짐 끝 T (초)

    struct appdata { float4 vertex : POSITION; };
    struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

    v2f vert(appdata v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.world = mul(unity_ObjectToWorld, v.vertex).xy;
        return o;
    }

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

    // 곱 (rgb) · 덮는 색 (rgb) · 덮기 (a) — 자국 밖이면 false
    bool Scorch(float2 world, out float3 m, out float3 col, out float al)
    {
        m = 1.0; col = 0.0; al = 0.0;
        float cell = 2.0 * _Grid.z;
        float2 g = floor((world - _Grid.xy) / cell) + 0.5;
        float2 p = g - (_C.xy - _Grid.xy) / cell;
        p.y = -p.y;                                   // 미리보기 좌표 (y 아래)
        float tau = _P.x, T = _P.y;
        float d = length(float2(p.x, p.y / 0.85));
        float th = atan2(p.y, p.x);
        float wob = 1.0 + 0.18 * (VN(float2(cos(th) * 2.0 + _C.w, sin(th) * 2.0), 5.0) - 0.5) + 0.1 * (VN(float2(cos(th) * 5.0 + _C.w, sin(th) * 5.0), 6.0) - 0.5);
        float te = saturate(tau / 0.08);
        float x = d / (_C.z * wob * min(1.0, 0.4 + 0.6 * (1.0 - (1.0 - te) * (1.0 - te))));
        float fade = 1.0 - floor(saturate((tau - 0.8) / max(T - 0.8, 1e-3)) * 3.0) / 3.0;
        if(x >= 1.0 || fade <= 0.0) return false;
        float dark = x < 0.6 ? 0.5 : 0.68;
        m = (1.0 - (1.0 - dark) * fade) * float3(1.0, 0.95, 0.92);
        float hot = 1.0 - tau / 0.5;
        if(hot > 0.0 && x > 0.72)
        {
            col = hot > 0.6 ? float3(255.0, 174.0, 66.0) / 255.0 : (hot > 0.3 ? float3(242.0, 112.0, 46.0) / 255.0 : float3(178.0, 58.0, 46.0) / 255.0);
            al = 0.75 * min(1.0, hot * 1.5);
        }
        return true;
    }
    ENDCG

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off

        Pass   // ① 곱하기
        {
            Blend DstColor Zero, Zero One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target
            {
                float3 m, col; float al;
                if(!Scorch(i.world, m, col, al)) discard;
                return float4(m * (1.0 - al), 1.0);
            }
            ENDCG
        }
        Pass   // ② 달아오른 테 더하기
        {
            Blend One One, Zero One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target
            {
                float3 m, col; float al;
                if(!Scorch(i.world, m, col, al) || al <= 0.0) discard;
                return float4(col * al, 0.0);
            }
            ENDCG
        }
    }
}
