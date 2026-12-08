// Ánh lấp lánh cầu vồng của thẻ đang tới (Màn chọn màn, bàn giao mục 4): quầng xoay + dải chính + dải chéo, MỘT pass.
// Số liệu lấy từ mockup Sel_B7_QuangXoayRo (.cp-halo / .cp-foil / .cp-foil2). Thẻ 244x290 đơn vị khung; ánh tính như nới ra ngoài
// mép thẻ 24 đơn vị rồi bị cắt (góc thẻ không nhạt đi).
//
// CÁCH TRỘN (vì sao chọn):
//   Mockup dùng color-dodge (quầng, dải chính) + screen (dải chéo) lên nền thẻ có màu. Shader UI không đọc được màu nền,
//   nên dùng blend SCREEN của phần cứng: kết quả = nền + (1 - nền) * ánh  (Blend OneMinusDstColor One).
//   - Dải chéo: screen thật => khớp mockup.
//   - Quầng + dải chính: với alpha trộn a và độ đục lớp o, color-dodge lên nền sáng (nền thẻ pastel, 1-nền ~0,3) cho
//     nền + a*o*(1 - nền) ở kênh nào màu nguồn đủ lớn (d/(1-c) >= 1) — tức là screen với màu nguồn bị đẩy lên bão hoà.
//     Nên màu của hai lớp này được nhân _Dodge (mặc định 1,6) rồi kẹp 0..1 để bắt chước "kênh đủ lớn thì bật hết".
//     Chỉnh _Dodge trong Inspector nếu ánh quá nhạt (tăng) / quá loè (giảm).
//   - Không dùng additive thuần vì cộng thẳng sẽ cháy trắng trên nền sáng (xanh lá / vàng); screen tự nhẹ tay ở nơi nền đã sáng.
//
// LINEAR: màu trong shader là linear, nền thẻ là sRGB đã đổi sang linear. Tính ra: screen trong linear của giá trị sRGB y nguyên
// cho kết quả ~0,65–1,0 lần mockup trên nền thẻ (sáng -> gần 1, tối hơn -> ~0,65). Vì vậy KHÔNG đổi màu ánh sang linear
// (đổi sẽ thành ~0,25 lần, ánh mất hẳn) mà dùng thẳng số sRGB của mockup; _Strength để chỉnh tay phần chênh còn lại.
//
// TOẠ ĐỘ: texcoord của sprite là toạ độ atlas nên KHÔNG dùng được làm toạ độ thẻ. Vị trí trong thẻ lấy từ vertex cục bộ của Graphic
// chia cho _Rect (script CardFoil đặt _Rect = rectTransform.rect: x,y,w,h). Mẫu ánh luôn tính trong đơn vị thẻ _CardSize
// (244x290) bất kể Image to nhỏ bao nhiêu.
Shader "Coinpybara/UI/CardFoil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (alpha = vùng được lấp lánh)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _CardSize ("Cỡ thẻ (đơn vị khung) xy", Vector) = (244,290,0,0)
        _Rect ("rectTransform.rect của Image (x,y,w,h) — script đặt", Vector) = (-122,-145,244,290)
        _T ("Thời gian giây — script đặt", Float) = 0
        _Tilt ("Nghiêng chuẩn hoá (x: góc Y/9°, y: góc X/3°) — script đặt", Vector) = (0,0,0,0)

        _Strength ("Cường độ chung", Range(0,2)) = 1
        _HaloOpacity ("Quầng xoay: độ đục", Range(0,1)) = 0.26
        _FoilOpacity ("Dải chính: độ đục", Range(0,1)) = 0.44
        _Foil2Opacity ("Dải chéo: độ đục", Range(0,1)) = 0.34
        _Dodge ("Bù color-dodge (quầng + dải chính)", Range(1,3)) = 1.6
        _TiltShift ("Ánh trượt theo nghiêng (đơn vị khung)", Float) = 60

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
        // Screen: kết quả = nguồn*(1-nền) + nền. Alpha đích giữ nguyên.
        Blend OneMinusDstColor One, Zero One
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
                float2 uv01          : TEXCOORD2;   // 0..1 trên khung Image (v tăng lên trên)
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
            float4 _Tilt;
            float _Strength;
            float _HaloOpacity;
            float _FoilOpacity;
            float _Foil2Opacity;
            float _Dodge;
            float _TiltShift;

            static const float BLEED = 24.0;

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

            // Bão hoà kiểu CSS saturate(k), kẹp 0..1.
            float3 Sat(float3 c, float k)
            {
                float l = dot(c, float3(0.299, 0.587, 0.114));
                return saturate(l + (c - l) * k);
            }

            // Màu nguồn đã premultiplied (rgb*a, a).
            float4 PM(float3 c, float a) { return float4(c * a, a); }

            // Easing ease-in-out cho một vòng đi-về: pha 0..1 -> 0 -> 1 -> 0 (smoothstep ~ cubic-bezier(.42,0,.58,1)).
            float PingPong(float phase)
            {
                float tri = 1.0 - abs(2.0 * frac(phase) - 1.0);
                return tri * tri * (3.0 - 2.0 * tri);
            }

            // Dải chính: linear 118deg, 7 chặng cầu vồng alpha .62, bão hoà x1.5 (+ bù dodge).
            float3 FoilMain(float2 q, float2 E, float ease, float2 shift)
            {
                float2 S = E * 2.2;
                float2 org = (E - S) * ease;                // background-position ease% ease%
                float2 ctr = org + S * 0.5;
                float2 dir = float2(0.88295, 0.46947);      // (sin118°, -cos118°) với y hướng xuống
                float L = S.x * dir.x + S.y * dir.y;
                float s = dot(q - shift - ctr, dir) / L + 0.5;

                float3 pink   = saturate(Sat(float3(1.0, 0.0, 0.502), 1.5) * _Dodge);
                float3 gold   = saturate(Sat(float3(1.0, 0.769, 0.0), 1.5) * _Dodge);
                float3 green  = saturate(Sat(float3(0.0, 1.0, 0.588), 1.5) * _Dodge);
                float3 blue   = saturate(Sat(float3(0.0, 0.667, 1.0), 1.5) * _Dodge);
                float3 purple = saturate(Sat(float3(0.588, 0.0, 1.0), 1.5) * _Dodge);
                const float A = 0.62;

                float4 c = float4(0, 0, 0, 0);
                c = lerp(c, PM(pink,   A), saturate((s - 0.02) / 0.14));
                c = lerp(c, PM(gold,   A), saturate((s - 0.16) / 0.14));
                c = lerp(c, PM(green,  A), saturate((s - 0.30) / 0.14));
                c = lerp(c, PM(blue,   A), saturate((s - 0.44) / 0.14));
                c = lerp(c, PM(purple, A), saturate((s - 0.58) / 0.14));
                c = lerp(c, float4(0, 0, 0, 0), saturate((s - 0.72) / 0.16));
                return c.rgb;
            }

            // Dải chéo: linear -54deg, 6 chặng lục->lam->hồng->vàng alpha .45, bão hoà x1.4, screen thật (không bù dodge).
            float3 FoilCross(float2 q, float2 E, float ease, float2 shift)
            {
                float2 S = E * 2.6;
                float2 org = (E - S) * float2(1.0 - ease, ease);   // 100% 0% -> 0% 100%
                float2 ctr = org + S * 0.5;
                float2 dir = float2(-0.80902, -0.58779);           // (sin-54°, -cos-54°)
                float L = S.x * abs(dir.x) + S.y * abs(dir.y);
                float s = dot(q - shift - ctr, dir) / L + 0.5;

                float3 teal  = Sat(float3(0.0, 1.0, 0.784), 1.4);
                float3 peri  = Sat(float3(0.471, 0.471, 1.0), 1.4);
                float3 rose  = Sat(float3(1.0, 0.353, 0.784), 1.4);
                float3 sun   = Sat(float3(1.0, 0.863, 0.353), 1.4);
                const float A = 0.45;

                float4 c = float4(0, 0, 0, 0);
                c = lerp(c, PM(teal, A), saturate((s - 0.04) / 0.16));
                c = lerp(c, PM(peri, A), saturate((s - 0.20) / 0.18));
                c = lerp(c, PM(rose, A), saturate((s - 0.38) / 0.18));
                c = lerp(c, PM(sun,  A), saturate((s - 0.56) / 0.18));
                c = lerp(c, float4(0, 0, 0, 0), saturate((s - 0.74) / 0.18));
                return c.rgb;
            }

            // Quầng xoay: conic 6 chặng đều nhau (hồng, vàng, lục, lam, tím, hồng) alpha .5, vòng tròn 420 (bán kính 210),
            // blur 30px: mép tròn mờ ~ ±60, tâm conic bị blur nên về màu trung bình.
            float3 Halo(float2 p, float2 C, float rot, float2 shift)
            {
                float2 d = p - (C * 0.5 + shift);
                float r = length(d);
                float f = atan2(d.x, -d.y) * 0.15915494 - rot;     // theo chiều kim đồng hồ từ đỉnh, vòng 0..1
                float x = frac(f) * 5.0;

                float3 pink   = saturate(float3(1.0, 0.0, 0.502) * _Dodge);
                float3 gold   = saturate(float3(1.0, 0.784, 0.0) * _Dodge);
                float3 green  = saturate(float3(0.0, 1.0, 0.588) * _Dodge);
                float3 blue   = saturate(float3(0.0, 0.667, 1.0) * _Dodge);
                float3 purple = saturate(float3(0.588, 0.0, 1.0) * _Dodge);
                float3 mean   = saturate(float3(0.52, 0.49, 0.62) * _Dodge);

                float3 c = pink;
                c = lerp(c, gold,   saturate(x));
                c = lerp(c, green,  saturate(x - 1.0));
                c = lerp(c, blue,   saturate(x - 2.0));
                c = lerp(c, purple, saturate(x - 3.0));
                c = lerp(c, pink,   saturate(x - 4.0));
                c = lerp(mean, c, smoothstep(0.0, 80.0, r));

                float disk = 1.0 - smoothstep(150.0, 270.0, r);
                return c * (0.5 * disk);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                // Vị trí trong thẻ, đơn vị khung, gốc góc trên-trái, y hướng xuống.
                float2 p = float2(IN.uv01.x, 1.0 - IN.uv01.y) * _CardSize.xy;
                float2 E = _CardSize.xy + BLEED * 2.0;
                float2 q = p + BLEED;                       // toạ độ trong hộp đã nới 24

                float2 tilt = float2(_Tilt.x, -_Tilt.y) * _TiltShift;   // y đảo vì y màn hình hướng xuống

                float easeMain  = PingPong(_T / 6.0);
                float easeCross = PingPong(_T / 9.0);       // 9 s lệch 6 s — CỐ Ý

                float3 e1 = saturate(Halo(p, _CardSize.xy, _T / 14.0 + _Tilt.x * 0.06, tilt * 0.5) * _HaloOpacity);
                float3 e2 = saturate(FoilMain(q, E, easeMain, tilt) * _FoilOpacity);
                float3 e3 = saturate(FoilCross(q, E, easeCross, -tilt * 0.6) * _Foil2Opacity);

                // Ba lớp screen liên tiếp = một screen với e = 1-(1-e1)(1-e2)(1-e3).
                float3 e = 1.0 - (1.0 - e1) * (1.0 - e2) * (1.0 - e3);

                half4 tex = tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd;
                float mask = tex.a * IN.color.a;
                e *= IN.color.rgb * (mask * _Strength);

                #ifdef UNITY_UI_CLIP_RECT
                e *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(mask - 0.001);
                #endif

                return fixed4(saturate(e), 1.0);
            }
        ENDCG
        }
    }
}
