Shader "HumanScenes/Laboratory Starfield"
{
 Properties
 {
  _Exposure ("Brightness", Range(0, 3)) = 1
  _Mist ("Nebula", Color) = (0.12,0.46,0.92,1)
  _Dust ("Violet dust", Color) = (0.38,0.14,0.68,1)
 }
 SubShader
 {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _Mist, _Dust;
    float _Exposure;
   CBUFFER_END
   struct Varyings { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
   Varyings vert(float3 p : POSITION)
   {
    Varyings o;
    o.pos = TransformObjectToHClip(p);
    o.ray = p;
    return o;
   }
   float hash3(float3 p)
   {
    p = frac(p * float3(.1031,.1030,.0973));
    p += dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
   }
   float cloud(float2 p)
   {
    float2 i=floor(p), f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(hash3(float3(i,2)),hash3(float3(i+float2(1,0),2)),f.x),
                lerp(hash3(float3(i+float2(0,1),2)),hash3(float3(i+1,2)),f.x),f.y);
   }
   float stars(float3 p,float radius)
   {
    float3 cell=floor(p);
    float h=hash3(cell);
    float3 offset=float3(hash3(cell+37),hash3(cell+72),hash3(cell+15));
    float3 delta=frac(p)-.2-.6*offset;
    float r2=dot(delta,delta)/(radius*radius);
    return step(.74,h)*(exp2(-r2*2)+.09*exp2(-r2*.18))*(.5+2*h);
   }
   half4 frag(Varyings i) : SV_Target
   {
    float3 d=normalize(i.ray);
    float2 uv=float2(d.z+.31*d.x,d.y-.32*d.z);
    float2 p=uv*5+9;
    float w=cloud(p);
    float n=.5*w+.28*cloud(p*2.2+w)+.15*cloud(p*5+w)+.07*cloud(p*13);
    float band=uv.y-.1+.34*(w-.5);
    float mist=exp2(-band*band*33)*smoothstep(.26,.86,n);
    float3 col=float3(.003,.007,.026)+lerp(_Mist.rgb,_Dust.rgb,smoothstep(-.5,.7,uv.x))*mist*.65;
    col+=stars(d*64,.105)*float3(.65,.84,1)+stars(d*133,.114)*.48;
    return half4(col*_Exposure,1);
   }
   ENDHLSL
  }
 }
}