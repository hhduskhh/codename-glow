Shader "Glow/CoverSelection"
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
                // 使用封面原始像素坐标，让高亮与字形在不同分辨率下同步缩放。
                float2 p = float2(i.uv.x, 1 - i.uv.y) * float2(2560,1440);
                float x = abs(p.x - 1280);
                float y = p.y;
                float3 col = tex2D(_MainTex, i.uv).rgb;
                float3 gold = float3(1,0.68,0.24);
                float3 grey = float3(0.43,0.38,0.35);

                // 金线和文字已印在同一张画上。沿用相邻底色覆盖旧线，只对亮笔画换色。
                if (y < 1110)
                {
                    if ((x > 110 && abs(y-1046)<5) || abs(y-1089)<6)
                        col = tex2D(_MainTex, i.uv + float2(0,0.009)).rgb;
                    float mask = smoothstep(0.075,0.92,col.r);
                    col = lerp(col, grey, mask);
                }
                else
                {
                    float mask = smoothstep(0.04,0.37,col.r);
                    col = lerp(col,gold,mask);
                    // 从第一行采样两侧短线和下划线，保留原画的笔触。
                    if ((x > 110 && abs(y-1178)<5) || abs(y-1221)<6)
                    {
                        float3 accent = tex2D(_MainTex,i.uv + float2(0,132.0/1440)).rgb;
                        col = max(col,accent * smoothstep(0.08,0.32,accent.r));
                    }
                }
                return fixed4(col,1);
            }
            ENDCG
        }
    }
}
