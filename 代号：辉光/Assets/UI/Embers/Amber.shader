Shader "Glow/AmberMenu"
{
    Properties
    {
        [PerRendererData] _MainTex ("Menu atlas", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                // 只显示图集中发亮的字形和日轮，暗底透明，保留柔和的边缘。
                fixed3 ink = tex2D(_MainTex, i.uv).rgb;
                float strength = ink.r;
                #ifndef UNITY_COLORSPACE_GAMMA
                    strength = LinearToGammaSpace(ink).r;
                #endif
                float alpha = saturate((strength - 0.15) * 1.25);
                return fixed4(i.color.rgb, alpha * i.color.a);
            }
            ENDCG
        }
    }
}
