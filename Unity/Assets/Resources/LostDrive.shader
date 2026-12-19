Shader "LostDrive/Colored" {
 Properties {
    _Tint ("Tint",Color)=(1,1,1,1)
    _LDVisibility ("Night silhouette",Range(0,1))=0
 }
 SubShader {
   Tags { "RenderType"="Opaque" "Queue"="Geometry" }
   LOD 150
   Pass {
     Tags { "LightMode"="ForwardBase" }
     CGPROGRAM
     #pragma vertex vert
     #pragma fragment frag
     #pragma target 3.0
     #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
     #include "UnityCG.cginc"
     #include "Lighting.cginc"
     #include "AutoLight.cginc"
     struct appdata {
       float4 vertex:POSITION;
       fixed4 color:COLOR;
       float3 normal:NORMAL;
     };
     struct v2f {
       float4 pos:SV_POSITION;
       fixed3 tint:COLOR0;
       half3 normal:TEXCOORD0;
       SHADOW_COORDS(1)
       float3 world:TEXCOORD2;
     };
     fixed4 _Tint;
     fixed4 _Glow;
     float _Pixels;
     float4 _Placement, _BeltAxis;
     float _Flow;
     half _LDDarkness, _LDVisibility;
     float _LDLampCount;
     float4 _LDLamps[9], _LDTorch, _LDCone;
     v2f vert(appdata v) {
       v2f o;
       o.pos=UnityObjectToClipPos(v.vertex);
       o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
       o.tint=v.color.rgb*_Tint.rgb;
       // The transfer guides encode distance along the arc in vertex alpha.
       if (_Flow>0) {
           half pulse=saturate(1-4.5*abs(frac(_Time.y*1.3-v.color.a)-.5));
           o.tint=lerp(o.tint,half3(1.5,1.5,1.5),pulse*pulse);
       }
       o.normal=UnityObjectToWorldNormal(v.normal);
       TRANSFER_SHADOW(o);
       return o;
     }
     // Project onto the yard plane like the interaction checks. The light
     // stays on uneven heaps and objects as the player climbs or turns.
     half pool(float distanceSquared, float inverseRangeSquared) {
       half r2=saturate(distanceSquared*inverseRangeSquared);
       return (1-.45*r2)*(1-smoothstep(.72,1,r2));
     }
     half illumination(float2 worldXZ) {
       half intensity=0;
       for(int j=0;j<_LDLampCount;++j) {
           float4 lamp=_LDLamps[j];
           float2 d=worldXZ-lamp.xy;
           intensity=max(intensity,lamp.w*pool(dot(d,d),lamp.z));
       }
       if(_LDTorch.w>0) {
           float2 ray=worldXZ-_LDTorch.xy;
           float d2=dot(ray,ray);
           float cosine=dot(ray,_LDCone.xy)*rsqrt(max(.0001,d2));
           half cone=smoothstep(_LDCone.z,_LDCone.w,cosine);
           half feet=.74*(1-smoothstep(.03,1,d2*_LDTorch.w));
           intensity=max(intensity,1.24*max(feet,cone*pool(d2,_LDTorch.z)));
       }
       return intensity;
     }
     fixed4 frag(v2f i):SV_Target {
       // Yard models and procedural terrain carry their colours per vertex.
       fixed3 albedo=i.tint;
       if (_Pixels>0) albedo=lerp(albedo,_Glow.rgb,saturate(_Pixels*.045));
       half3 n=normalize(i.normal);
       half light=max(0,dot(n,_WorldSpaceLightPos0.xyz));
       half shadow=SHADOW_ATTENUATION(i);
       half sky=saturate(n.y*.5+.5);
       half3 ambient=lerp(half3(.46,.32,.30),half3(.68,.72,.83),sky);
       half3 sun=_LightColor0.rgb*(.12+.53*light)*lerp(.11,1,shadow);
       half3 rgb=albedo*(ambient+sun);
       if(_LDDarkness>0) {
           // The player silhouette is local to its material. It never reveals
           // the ground or any neighbouring scrap when the torch is off.
           half3 moon=half3(.011,.019,.041)*(.55+albedo)*(.45+.55*sky);
           half3 silhouette=(albedo*half3(.76,.87,1)+half3(.04,.08,.13))*_LDVisibility;
           half3 warm=albedo*half3(1,.82,.57)*illumination(i.world.xz);
           half3 night=moon+max(silhouette,warm)*(.51+.49*sky);
           rgb=lerp(rgb,night,_LDDarkness);
       }
       if(abs(_Placement.w)>.1){
           float2 d=i.world.xz-_Placement.xy;
           float2 offset=float2(dot(d,_BeltAxis.xy),dot(d,float2(-_BeltAxis.y,_BeltAxis.x)));
           float r=length(max(abs(offset)-_BeltAxis.zw,0));
           half3 ink=_Placement.w<0 ? half3(1,.25,.16) :
                     _Placement.w>1 ? half3(1,.62,.08) : half3(.04,.93,.7);
           float rim=1-smoothstep(.024,.07,abs(r-_Placement.z));
           rgb=lerp(rgb,ink,max(rim,.25*(1-step(_Placement.z,r)))*(1-.38*_LDDarkness));
       }
       return fixed4(rgb,1);
     }
     ENDCG
   }
   UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 FallBack "Diffuse"
}
