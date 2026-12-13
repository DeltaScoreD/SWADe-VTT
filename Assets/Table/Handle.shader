Shader "Swade/Handles"
{
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V { float4 pos:SV_POSITION; half4 tint:COLOR; };
   V vert(float4 p:POSITION, half4 c:COLOR) { V o; o.pos=TransformObjectToHClip(p.xyz);o.tint=c;return o; }
   half4 frag(V i):SV_Target { return i.tint; }
   ENDHLSL
  }
 }
}
