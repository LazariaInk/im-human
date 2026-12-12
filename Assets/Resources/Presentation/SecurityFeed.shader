Shader "Hidden/ImHuman/SecurityFeed"
{
    Properties { _MainTex ("Feed", 2D) = "black" {} }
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
            float _FeedTime;
            float _CanvasOutput;

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 pixel = input.pos.xy;
                float2 uv = input.uv;
                float tick = floor(_FeedTime * 18.0);
                float row = floor(uv.y * 180.0);
                float disturbance = step(0.994, frac(sin(row * 19.73 + tick) * 43758.54));
                uv.x += disturbance * 0.003;
                float3 rgb = tex2D(_MainTex, uv).rgb;
                float gray = dot(rgb, float3(0.2126, 0.7152, 0.0722));
                gray = saturate(pow(max(gray, 0.0), 0.82) * 1.14 + 0.014);
                float scan = 0.94 + 0.06 * cos(pixel.y * 2.0944);
                float grain = frac(sin(dot(floor(pixel.xy * 0.75), float2(12.9898, 78.233)) + tick) * 43758.5453) - 0.5;
                float2 edge = input.uv - 0.5;
                float vignette = saturate(1.0 - 0.92 * dot(edge, edge));
                gray = saturate(gray * scan * vignette + grain * 0.055);
                // Overlay Canvas receives linear color; keep the authored CCTV contrast.
                #ifndef UNITY_COLORSPACE_GAMMA
                if (_CanvasOutput > .5) gray = GammaToLinearSpace(gray);
                #endif
                return fixed4(gray, gray, gray, 1);
            }
            ENDCG
        }
    }
}
