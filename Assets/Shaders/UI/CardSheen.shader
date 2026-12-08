// Vệt sáng quét của thẻ đang tới (bàn giao Màn chọn màn mục 4.2, lớp trên cùng — vẽ SAU nội dung thẻ).
// Mockup .cp-sheen: dải trắng rộng 38% thẻ, cao 160% (tâm giữa thẻ, nên chiều cao không nhìn thấy mép), skewX(-16°),
// gradient ngang trong suốt -> trắng alpha .28 (đỉnh giữa) -> trong suốt, blur 5px; translateX từ -130% sang 300% bề rộng vệt
// trong 6 s, chỉ chạy ở 38%–78% chu kỳ (ngoài đoạn đó nằm ngoài thẻ), ease-in-out.
//
// Mép dải đã mờ tuyến tính suốt bề rộng nên blur 5px không thấy được -> bỏ. Alpha trộn thường (SrcAlpha, OneMinusSrcAlpha).
// Dự án Linear: trộn trắng alpha .28 trong linear sáng hơn mockup một chút (nền trung bình ~ +0,05); nếu thấy gắt hạ _PeakAlpha.
//
// ĐỘ LỆCH BIÊN: skewX làm đầu dải lệch tới ~±42 đơn vị ở mép trên/dưới thẻ; ở vị trí nghỉ (-130%, 300%) dải vẫn thò 1 góc nhọn vào
// thẻ. Mockup cũng vậy nhưng ở đó vệt nhỏ, ở đây thêm đoạn ló-ra 4% đầu/cuối chu kỳ quét để tắt hẳn khi nghỉ.
//
// Vị trí trong thẻ lấy từ vertex cục bộ chia _Rect (script CardSheen đặt) — texcoord sprite là toạ độ atlas, không dùng được.
Shader "Coinpybara/UI/CardSheen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (alpha = vùng được quét)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _CardSize ("Cỡ thẻ (đơn vị khung) xy", Vector) = (244,290,0,0)
        _Rect ("rectTransform.rect của Image (x,y,w,h) — script đặt", Vector) = (-122,-145,244,290)
        _T ("Thời gian giây — script đặt", Float) = 0
        _Strength ("Cường độ chung (0 = ẩn)", Range(0,2)) = 1
        _PeakAlpha ("Alpha đỉnh", Range(0,1)) = 0.28
        _WidthFrac ("Bề rộng vệt / bề rộng thẻ", Range(0.05,1)) = 0.38

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [HideInInspector] _TextureSampleAdd ("Texture Sample Add", Vector) = (0,0,0,0)
        [HideInInspector] _ClipRect ("Clip Rect", Vector) = (-32767, -32767, 32767, 32767)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float2 uv01          : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            float4 _CardSize;
            float4 _Rect;
            float _T;
            float _Strength;
            float _PeakAlpha;
            float _WidthFrac;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, OUT);
                UNITY_TRANSFER_INSTANCE_ID(v, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                OUT.uv01 = (v.vertex.xy - _Rect.xy) / max(_Rect.zw, float2(0.0001, 0.0001));
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                // Vị trí trong thẻ, đơn vị khung, gốc góc trên-trái, y hướng xuống.
                float2 p = float2(IN.uv01.x, 1.0 - IN.uv01.y) * _CardSize.xy;

                // Chu kỳ 6 s: chỉ quét ở 38%..78%, ease-in-out; translateX = pct * bề rộng vệt.
                float ph = frac(_T / 6.0);
                float u = saturate((ph - 0.38) / 0.40);
                float ease = u * u * (3.0 - 2.0 * u);
                float pct = lerp(-1.3, 3.0, ease);
                float env = smoothstep(0.0, 0.04, u) * (1.0 - smoothstep(0.96, 1.0, u));

                float w = _CardSize.x * _WidthFrac;
                float cx = w * (pct + 0.5);                 // tâm vệt (gốc trái thẻ)
                float yrel = p.y - _CardSize.y * 0.5;
                // skewX(-16deg): x' = x + tan(-16°)*y  => x = x' + 0.28675*y
                float xrel = p.x - cx + 0.28675 * yrel;
                float prof = saturate(1.0 - abs(xrel / (w * 0.5)));   // tam giác: trong suốt -> đỉnh -> trong suốt

                half4 tex = tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd;
                float a = prof * env * _PeakAlpha * _Strength * tex.a * IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(a - 0.001);
                #endif

                return fixed4(IN.color.rgb, saturate(a));
            }
        ENDCG
        }
    }
}
