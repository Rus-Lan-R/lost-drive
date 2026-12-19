Shader "LostDrive/ScanLight" {
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos:SV_POSITION; float3 local:TEXCOORD0; };
            float _Sweep, _Visibility;
            fixed4 _Lamp;
            v2f vert(float4 vertex:POSITION) {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.local = vertex.xyz;
                return o;
            }
            fixed4 frag(v2f i):SV_Target {
                float3 p = i.local;
                if (p.y > 1.6) {
                    // Three segments behind the dark bezel.
                    half led = smoothstep(.04,.1,frac((p.x+.4)*3.75));
                    return fixed4(_Lamp.rgb,led*_Visibility);
                }
                clip(_Sweep);
                float h = lerp(1.39,.045,_Sweep);
                float range = abs(p.y-h);
                if (p.y < .015) range = abs(p.z+(_Sweep-.5)*1.04);
                half core = 1-smoothstep(.014,.061,range);
                half glow = 1-smoothstep(.03,.33,range);
                half edge = 1-smoothstep(.39,.66,abs(p.z));
                half fade = saturate(9*min(_Sweep,1-_Sweep));
                half3 beam = lerp(half3(.02,1,.99),_Lamp.rgb,smoothstep(.42,.62,_Sweep));
                return fixed4(lerp(beam,half3(1,1,1),core*.81),
                    saturate(.18+.48*glow+.65*core)*edge*fade*_Visibility);
            }
            ENDCG
        }
    }
}
