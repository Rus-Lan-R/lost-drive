Shader "LostDrive/Outline" {
    Properties {
        _Glow ("Colour",Color)=(1,1,1,1)
        _Pixels ("Width",Float)=2
    }
    SubShader {
        Tags { "Queue"="Geometry+30" "RenderType"="Opaque" "DisableBatching"="True" }
        Pass {
            Cull Front ZWrite Off ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Pixels, _CenterY;
            half _LDInLight, _LDDarkness;
            fixed4 _Glow;
            float4 vert(float4 vertex:POSITION):SV_POSITION {
                float4 pos=UnityObjectToClipPos(vertex);
                float4 center=UnityObjectToClipPos(float4(0,_CenterY,0,1));
                float2 v=(pos.xy-center.xy)*_ScreenParams.xy;
                pos.xy+=v*rsqrt(max(0.01,dot(v,v)))*_Pixels*2.0*pos.w/_ScreenParams.xy;
                return pos;
            }
            fixed4 frag():SV_Target {
                // Loose objects opt in only after the simulation's light test.
                // Conveyor cargo shares this pass but mustn't glow in the dark.
                clip(.85-_LDDarkness+_LDInLight);
                return _Glow;
            }
            ENDCG
        }
    }
}
