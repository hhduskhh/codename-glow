Shader "Glow/FacePull"
{
    Properties { _MainTex ("Screen", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float2 _Center;
            float _Pull;

            fixed4 frag(v2f_img i) : SV_Target
            {
                // 沿脸部中心到像素的射线向外取样，画面内容就会往脸部移动。
                float2 d = i.uv - _Center;
                float2 bounds = lerp(_Center, 1 - _Center, step(0, d));
                float2 ratio = abs(d) / max(bounds, 0.001);
                float2 squared = ratio * ratio;
                float radius = sqrt(saturate(squared.x + squared.y - squared.x * squared.y));
                // 四边保持固定，避免采样越界或露出黑边。
                float scale = 1 + _Pull * (1 - radius) / (0.42 + radius);
                fixed4 color = tex2D(_MainTex, _Center + d * scale);
                // 截屏已含显示器的颜色转换，线性项目中先还原，避免重复提亮。
                #ifndef UNITY_COLORSPACE_GAMMA
                    color.rgb = GammaToLinearSpace(color.rgb);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
