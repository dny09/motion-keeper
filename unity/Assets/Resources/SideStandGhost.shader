Shader "MotionKeeper/SideStandGhost"
{
    Properties { _Color ("Tint", Color) = (0.42, 0.70, 0.73, 0.025) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct VertexInput { float4 vertex : POSITION; };
            struct VertexOutput { float4 position : SV_POSITION; };
            fixed4 _Color;

            VertexOutput vert(VertexInput input)
            {
                VertexOutput output;
                output.position = UnityObjectToClipPos(input.vertex);
                return output;
            }

            fixed4 frag(VertexOutput input) : SV_Target
            {
                return _Color;
            }
            ENDCG
        }
    }
}
