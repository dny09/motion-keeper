Shader "MotionKeeper/BallTrail"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            Output vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Output o;
                o.position = UnityObjectToClipPos(vertex);
                o.uv = uv;
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                half edge = abs(i.uv.y * 2 - 1);
                half age = saturate(i.uv.x);
                half3 tint = lerp(half3(.84,1,.24),half3(.03,.91,.95),smoothstep(.05,.68,age));
                half core = 1 - smoothstep(.08,.36,edge);
                half alpha = (1 - smoothstep(.12,1,edge)) * (1 - age);
                return fixed4(lerp(tint,half3(1,1,1),core*(1-age)),alpha*(.62+.38*core));
            }
            ENDCG
        }
    }
}
