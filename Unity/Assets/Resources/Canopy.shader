Shader "LostDrive/Canopy" {
    SubShader {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "DisableBatching"="True" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; };
            struct v2f {
                float4 pos:SV_POSITION;
                half3 tint:COLOR;
                half3 normal:TEXCOORD1;
                half flash:TEXCOORD2;
            };
            half _LDDarkness;
            float _Clock;
            v2f vert(appdata v) {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.tint=v.color.rgb;
                // Model is a half ellipsoid. Smooth the reflections across facets
                // without using a normal texture or a screen grab in WebGL.
                float3 sphere=(v.vertex.xyz-float3(0,1.042,0))/float3(1.226,1.757,1.226);
                o.normal=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(sphere/float3(1.226,1.757,1.226)));
                float angle=atan2(v.vertex.x+.00001,-v.vertex.z);
                o.flash=pow(saturate(.5+.5*cos(angle*2+_Clock*3.1)),6.0);
                return o;
            }
            fixed4 frag(v2f i):SV_Target {
                // Only the dome is painted white. All other islands are LEDs.
                if (min(i.tint.r,min(i.tint.g,i.tint.b))<.94) {
                    half pulse=i.tint.r>.94 ? pow(saturate(.5+.5*sin(_Clock*4)),4) : i.flash;
                    return fixed4(lerp(i.tint*(.59+.41*pulse),half3(1,1,1),.44*pulse),.98);
                }
                half3 n=normalize(i.normal);
                half rim=pow(1-saturate(n.z),2);
                half shine=smoothstep(.86,.93,dot(n,normalize(half3(-.5,.57,.66))));
                half band=1-smoothstep(.045,.105,abs(n.y-.31*n.x-.77));
                half gleam=shine*(.45+.55*band);
                half3 water=lerp(half3(.07,.49,.84),half3(.22,1,1),saturate(.38+n.y+rim));
                half alpha=.12+.54*rim+.72*gleam+.15*saturate(-n.y);
                return fixed4(lerp(water*(1-.25*_LDDarkness),half3(.9,1,1),gleam),saturate(alpha));
            }
            ENDCG
        }
    }
}
