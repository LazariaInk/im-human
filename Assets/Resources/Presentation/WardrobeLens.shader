Shader "Hidden/ImHuman/WardrobeLens"
{
    Properties { _MainTex ("Wardrobe", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float2 edge = (uv - float2(.70, .53)) * float2(1.4, .9);
                float amount = smoothstep(.29, .77, length(edge));
                float2 offset = abs(_MainTex_TexelSize.xy) * amount * 8.0;
                float3 color = tex2D(_MainTex, uv).rgb * .28;
                color += .18 * tex2D(_MainTex, uv + float2(offset.x, 0)).rgb;
                color += .18 * tex2D(_MainTex, uv - float2(offset.x, 0)).rgb;
                color += .18 * tex2D(_MainTex, uv + float2(0, offset.y)).rgb;
                color += .18 * tex2D(_MainTex, uv - float2(0, offset.y)).rgb;
                return fixed4(color * (1.0 - .40 * amount), 1);
            }
            ENDCG
        }
    }
}
