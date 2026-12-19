Shader "MotionKeeper/StreetNight"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Sky { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            Sky vert(float4 v:POSITION)
            {
                Sky o;
                o.pos=UnityObjectToClipPos(v);
                o.ray=v.xyz;
                return o;
            }
            float hash(float2 p)
            {
                float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            fixed4 frag(Sky i):SV_Target
            {
                float3 d=normalize(i.ray);
                float2 uv=float2(atan2(d.z,d.x),d.y);
                float3 col=lerp(float3(.30,.19,.43),float3(.025,.045,.135),smoothstep(-.06,.38,d.y));
                float2 stars=uv*144;
                col+=step(.993,hash(floor(stars)))*saturate(1-4*length(frac(stars)-.5))*.7;
                for(int k=0;k<2;k++)
                {
                    float x=uv.x*(k==0?15:9)+k*13;
                    float seed=hash(float2(floor(x),k));
                    float roof=(k==0?.02:-.045)+.18*seed;
                    if(d.y<roof)
                    {
                        float2 panes=float2(x*7,(d.y-roof)*83);
                        float2 cell=abs(frac(panes)-.5);
                        float lit=step(.73,hash(floor(panes)))*step(cell.x,.23)*step(cell.y,.24);
                        col=k==0?float3(.105,.105,.235):float3(.038,.061,.137);
                        col+=lit*lerp(float3(.15,.52,.72),float3(.96,.55,.22),seed)*.68;
                    }
                }
                return fixed4(col,1);
            }
            ENDCG
        }
    }
}
