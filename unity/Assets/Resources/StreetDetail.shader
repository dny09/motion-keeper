Shader "MotionKeeper/StreetDetail"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Style ("Style", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(float4 v:POSITION,float2 uv:TEXCOORD0)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v);
                o.uv=uv;
                return o;
            }
            float _Style;
            fixed4 _Color;
            fixed4 frag(Output i):SV_Target
            {
                float2 uv=i.uv;
                if(_Style<.5)
                {
                    // Antialiased chain link and uprights.
                    float2 p=uv*float2(96,13);
                    float2 grid=float2(p.x+p.y,p.x-p.y);
                    float2 wire=abs(frac(grid)-.5)/max(fwidth(grid),.001);
                    float post=step(.982,frac(uv.x*8));
                    float mesh=1-smoothstep(.05,.75,min(wire.x,wire.y));
                    return fixed4(_Color.rgb,max(post*.95,mesh*.38));
                }
                if(_Style<1.5)
                {
                    float2 p=(uv-.5)*float2(4,6);
                    float glow=exp(-dot(p,p)*1.35);
                    float2 bank=p*float2(1,2);
                    float2 bulbs=abs(frac(bank*float2(5,3))-.5);
                    float lamp=step(max(abs(bank.x),abs(bank.y)),1)*step(max(bulbs.x,bulbs.y),.39);
                    return fixed4(lerp(_Color.rgb,float3(1,1,1),lamp),saturate(glow*.85+lamp));
                }
                float stripe=frac(uv.x*38+uv.y*.84);
                float band=step(.4,frac(uv.x*5));
                float edge=step(.39,abs(uv.y-.5));
                float paint=max(edge,band*step(.52,stripe)*.72);
                return fixed4(lerp(float3(.035,.05,.12),_Color.rgb,paint),1);
            }
            ENDCG
        }
    }
}
