Shader "Glow/Infrared"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _SpriteUV ("Sprite UV", Vector) = (0,0,1,1)
        _TopFraction ("Visible top fraction", Float) = 1
        _IsPortrait ("Portrait", Float) = 0
        _IsImpostor ("Impostor", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _SpriteUV;
            float _IsPortrait, _IsImpostor, _TopFraction;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };

            Varyings vert(appdata_full input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                output.alpha = input.color.a;
                return output;
            }

            // 用柔边椭圆控制扩散范围，边缘逐渐透出原画的冷色。
            float Heat(float2 uv, float2 center, float2 radius)
            {
                float2 delta = (uv - center) / radius;
                return exp2(-2.6 * dot(delta, delta));
            }

            float3 BodyColor(float2 uv, float value, float3 baseColor)
            {
                // 背影视角下，胸口在图像下半段。头颈只有较弱的余温。
                float head = Heat(uv, float2(0.5, 0.69), float2(0.21, 0.31));
                float neck = Heat(uv, float2(0.5, 0.43), float2(0.17, 0.22));
                float chest = Heat(uv, float2(0.43, 0.22), float2(0.25, 0.26));
                float core = Heat(uv, float2(0.43, 0.22), float2(0.093, 0.115));
                float warmth = max(chest, max(head * 0.44, neck * 0.54));
                float abnormal = 0.0;
                if (_IsImpostor > 0.5)
                {
                    float spread = Heat(uv, float2(0.5, 0.24), float2(0.51, 0.48));
                    core = max(core, Heat(uv, float2(0.61, 0.25), float2(0.093, 0.115)));
                    warmth = max(spread, max(head * 0.76, neck));
                    abnormal = smoothstep(0.39, 0.91, warmth) * 0.9;
                }

                // 让明暗参与热区边界和内部亮度，保留发丝、衣褶与阴影。
                warmth = saturate(warmth * (0.85 + value * 0.36));
                float3 red = float3(0.76, 0.415, 0.345);
                float3 wine = float3(0.665, 0.325, 0.465);
                float3 hot = lerp(red, wine, abnormal) * (0.59 + value * 0.68);
                hot += core * float3(0.22, 0.205, 0.145);
                return lerp(baseColor, hot, smoothstep(0.035, 0.84, warmth));
            }

            float4 frag(Varyings input) : SV_Target
            {
                // 仅改变剪影取样范围。热源仍按完整的半身显示框定位。
                float2 sampleUV = input.uv;
                if (_IsPortrait > 0.5)
                    sampleUV.y = lerp(_SpriteUV.w, input.uv.y, _TopFraction);
                float4 pixel = tex2D(_MainTex, sampleUV);
                // 项目使用线性空间。先按显示色调色，输出时再转回线性空间。
                float value = dot(LinearToGammaSpace(pixel.rgb), float3(0.299, 0.587, 0.114));
                // 暗部保留冷绿，中间调增加黄绿，亮部逐渐靠近窗口外的雾色。
                float3 shadow = float3(0.078, 0.18, 0.18);
                float3 light = float3(0.48, 0.67, 0.61);
                float3 color = lerp(shadow, light, value);
                color = lerp(color, float3(0.85, 0.81, 0.58), smoothstep(0.58, 1.0, value) * 0.66);
                if (_IsPortrait > 0.5)
                {
                    // 图集中的每张背影都要单独换算到 0～1，否则热源会随切片偏移。
                    float2 uv = (input.uv - _SpriteUV.xy) / (_SpriteUV.zw - _SpriteUV.xy);
                    color = BodyColor(uv, value, color);
                }
                else
                {
                    // 玻璃颗粒与暗角会叠加暖色，单独压暗窗口，避免人物和背景混在一起。
                    color *= float3(0.767, 0.86, 0.824);
                }
                return float4(GammaToLinearSpace(saturate(color)), pixel.a * input.alpha);
            }
            ENDCG
        }
    }
}
