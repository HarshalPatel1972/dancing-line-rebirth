Shader "Lantern Relay/Surface"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            half _Glow;

            struct VertexData
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
            };

            struct FragmentData
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
            };

            FragmentData vert(VertexData input)
            {
                FragmentData output;
                output.position = UnityObjectToClipPos(input.position);
                output.normal = UnityObjectToWorldNormal(input.normal);
                return output;
            }

            fixed4 frag(FragmentData input) : SV_Target
            {
                half light = 0.6h + 0.4h * saturate(dot(normalize(input.normal), half3(0.48h, 0.8h, -0.36h)));
                return fixed4(_Color.rgb * lerp(light, 1.0h, _Glow), _Color.a);
            }
            ENDCG
        }
    }
}
