Shader "LostDrive/CheerHero" {
    SubShader {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float3 normal:NORMAL; };
            struct v2f {
                float4 pos:SV_POSITION;
                half3 tint:COLOR;
                float3 local:TEXCOORD0;
                half3 normal:TEXCOORD1;
            };
            float _PortraitPart, _CheerTime;
            v2f vert(appdata v) {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.local=v.vertex.xyz;
                o.tint=v.color.rgb;
                o.normal=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag(v2f i):SV_Target {
                half3 albedo=i.tint;
                // Open smile in local space on the original beard and teeth.
                if (_PortraitPart==1 && i.local.z < -.47 && i.local.y < -.138) {
                    float u=i.local.x/.166;
                    float down=-i.local.y-.14;
                    float open=smoothstep(.10,.35,_CheerTime);
                    float edge=(1-u*u)*(.063+.094*open);
                    if (down < edge) {
                        albedo=half3(.16,.06,.097);
                        if (down < .046-.024*u*u && abs(u)<.84) albedo=half3(1,.97,.86);
                        if (down > .118+.083*u*u) albedo=half3(1,.35,.29);
                    }
                }
                half3 n=normalize(i.normal);
                half key=saturate(dot(n,half3(-.42,.60,-.68)));
                half rim=pow(saturate(dot(n,half3(.85,.44,.29))),3);
                half3 rgb=albedo*(half3(.64,.63,.69)+.13*n.y+half3(.65,.60,.48)*key);
                rgb+=rim*half3(.19,.39,.38);
                if (_PortraitPart==2) {
                    float path=i.local.x+.55*i.local.z;
                    float sweep=abs(path-(_CheerTime-.54)*2.55);
                    rgb+=.47*(1-smoothstep(.025,.09,sweep));
                }
                return fixed4(rgb,1);
            }
            ENDCG
        }
    }
}
