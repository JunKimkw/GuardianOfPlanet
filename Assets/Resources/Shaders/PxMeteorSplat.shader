// 운석 꼬리 알갱이 → 열 · 연기 지도 (2026-12-04 사용자 "2번 좋다" — 숯돌 운석, 미리보기 tools/art/meteor_gif2.py D["2"])
//  PxMeteorFx 가 그 프레임 살아 있는 모든 운석 알갱이를 사각형 하나씩으로 지도(RenderTexture, 한 칸 = 게임 2단위)에 그려요 (꼭짓점 = 월드 좌표, _SplatRect 로 지도 안 자리)
//  0번: 알갱이 = (1 − d²)² × 무게를 더해요 (r = 열 · g = 연기) — 미리보기 field_puffs 와 같아요 (여러 개를 더해서 한 덩이 → 색 띠는 PxMeteorTrail 이 한 번만)
//       uv.xy = 알갱이 가운데에서 (반지름 = 1) · uv.z = 열 무게 · uv.w = 연기 무게
//  1번: 돌 앞 불 테 = 큰 값으로 (미리보기 field_head 의 rock · np.maximum)
//       h = (1 − (r − 0.92 Rh) / 두께) × (앞쪽 × 0.9 + 0.35) · 돌 반지름 0.6 안은 0 (돌 그림이 덮어요)
//       uv.xy = 돌 가운데에서 (월드) · uv.zw = 날아가는 방향 · uv2.x = 돌 반지름 Rh · uv2.y = 테 두께 (월드)
Shader "Hidden/Remaster/PxMeteorSplat"
{
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Lighting Off

        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            // 지도 안 자리 → 화면 좌표를 직접 (Unity 행렬에 기대지 않아요 · 12-04 꼬리가 큰 네모로 보인 버그)
            //  D3D · Metal · Vulkan 은 텍스처를 읽을 때 위아래가 반대라서 뒤집어 그려요 (Unity 가 RenderTexture 에 하는 것과 같게)
            float4 _SplatRect;   // xy = 지도 왼쪽 아래 (월드) · zw = 1 / 지도 크기 (월드)
            float4 SplatPos(float4 v)
            {
                float2 n = (v.xy - _SplatRect.xy) * _SplatRect.zw * 2.0 - 1.0;
                #if UNITY_UV_STARTS_AT_TOP
                n.y = -n.y;
                #endif
                return float4(n, 0.5, 1.0);
            }

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = SplatPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float kk = saturate(1.0 - dot(i.uv.xy, i.uv.xy));
                kk *= kk;
                return float4(i.uv.z * kk, i.uv.w * kk, 0.0, 0.0);
            }
            ENDCG
        }

        Pass
        {
            BlendOp Max
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            // 지도 안 자리 → 화면 좌표를 직접 (Unity 행렬에 기대지 않아요 · 12-04 꼬리가 큰 네모로 보인 버그)
            //  D3D · Metal · Vulkan 은 텍스처를 읽을 때 위아래가 반대라서 뒤집어 그려요 (Unity 가 RenderTexture 에 하는 것과 같게)
            float4 _SplatRect;   // xy = 지도 왼쪽 아래 (월드) · zw = 1 / 지도 크기 (월드)
            float4 SplatPos(float4 v)
            {
                float2 n = (v.xy - _SplatRect.xy) * _SplatRect.zw * 2.0 - 1.0;
                #if UNITY_UV_STARTS_AT_TOP
                n.y = -n.y;
                #endif
                return float4(n, 0.5, 1.0);
            }

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 uv2 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 uv2 : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = SplatPos(v.vertex);
                o.uv = v.uv;
                o.uv2 = v.uv2;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 v = i.uv.xy;
                float rr = length(v);
                float lead = dot(v, i.uv.zw) / max(rr, 1e-6);
                float Rh = i.uv2.x, th = max(i.uv2.y, 1e-6);
                float h = saturate(1.0 - (rr - Rh * 0.92) / th) * saturate(lead * 0.9 + 0.35) * step(Rh * 0.6, rr);
                return float4(h, 0.0, 0.0, 0.0);
            }
            ENDCG
        }
    }
}
