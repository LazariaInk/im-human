Shader "HumanScenes/Specimen Fluid"
{
 Properties
 {
  _Fluid ("Liquid tint", Color) = (.025,.49,.55,1)
  _Scan ("Scan beam", Color) = (.18,.94,1,1)
  _Period ("Scan cycle (seconds)", Range(2,15)) = 5
  _Rise ("Bubble speed", Range(0,2)) = 1
 }
 SubShader
 {
  Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Back
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _Fluid, _Scan;
    float _Period, _Rise;
   CBUFFER_END
   struct Varyings { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; };
   Varyings vert(float3 p : POSITION)
   {
    Varyings o;
    o.positionCS = TransformObjectToHClip(p);
    o.p = p;
    return o;
   }
   float hash(float x) { return frac(sin(x*53.17+2.7)*4375.87); }
   float bubbles(float2 uv, float count, float seed, float time)
   {
    float lane = floor(uv.x*count);
    float h = hash(lane+seed);
    float y = frac(time*(.14+.22*h)+hash(lane+seed+8.1));
    float x = lane+.5+.19*sin(9*y+seed+h*29);
    float2 q = float2((uv.x*count-x)*2.84/count, uv.y-y);
    float radius = .008+.011*hash(lane+seed+3);
    float d = length(q);
    float aa = max(fwidth(uv.y),.0015);
    float edge = 1-smoothstep(.001, .003+aa, abs(d-radius));
    float glint = 1-smoothstep(.001,.004+aa,length(q-radius*float2(-.35,.45)));
    return (.53*edge+glint)*smoothstep(0,.09,min(y,1-y));
   }
   half4 frag(Varyings i) : SV_Target
   {
    float2 uv = float2(atan2(i.p.z,i.p.x+.00001)*.15915494+.5,i.p.y*.5+.5);
    float t = _Time.y;
    float surface = .972+.004*sin(uv.x*25.13274+t*1.6);
    clip(surface-uv.y);
    float meniscus = smoothstep(surface-.009,surface,uv.y);
    float center = .5-.437*cos(t*6.2831853/max(2,_Period));
    float dy = abs(uv.y-center);
    float beam = 1-smoothstep(.002,.006+fwidth(uv.y),dy);
    float halo = exp2(-dy*38);
    float foam = bubbles(uv,17,1,t*_Rise)+bubbles(uv,12,23,t*_Rise*.68);
    float alpha = saturate(.12+.1*(1-uv.y)+foam+.56*beam+.22*halo+.35*meniscus);
    return half4(_Fluid.rgb*.55+_Scan.rgb*(beam*1.4+halo*.55+meniscus*.7)+foam*1.8,alpha);
   }
   ENDHLSL
  }
 }
}