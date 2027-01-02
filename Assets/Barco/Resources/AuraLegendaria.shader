Shader "Barco/AuraLegendaria"
{
    Properties
    {
        _Tiempo ("Segundos",Float)=0
        _Fuerza ("Intensidad",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-1" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Tiempo, _Fuerza;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(appdata_base v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            float hash(float x){ return frac(sin(39.71*x)*1945.71); }
            float linea(float d,float w){return 1-smoothstep(w,w+max(.002,fwidth(d)),abs(d));}
            half4 frag(V i):SV_Target
            {
                float2 p=(i.uv-.5)*6;
                float r=length(p);
                float a=atan2(p.y,p.x+.00001);
                float t=_Tiempo;
                float rayos=pow(.5+.5*cos(24*a+1.8*t),9)*.45+
                            pow(.5+.5*cos(39*a-2*t),18)*.33;
                float halo=exp2(-max(0,r-.55)*3.8);
                float pulso=linea(r-.45-1.72*t,.012)*saturate(1-t);
                // Rosa de los vientos con graduaciones giratorias.
                float arco=linea(r-.925,.003)+linea(r-.978,.0018);
                float marcas=step(.86,cos(72*a-3*t))*linea(r-.953,.012);
                float aguja=saturate(1-abs(r-.96)*4-abs(sin(a*4)) * 6);
                float2 borde=abs(p)-float2(.504,.766);
                float d=max(borde.x,borde.y);
                float filo=exp2(-abs(d)*35);
                float chispas=0;
                [unroll] for(int j=0;j<3;j++)
                {
                    float sector=(a/6.2831853+.5)*28+j*.333;
                    float semilla=floor(sector)+j*41;
                    float vida=frac(t*(.51+.26*hash(semilla))+hash(semilla+23));
                    float2 delta=float2((frac(sector)-.5)*.22*r,r-.52-vida*1.24);
                    float estrella=saturate(1-length(delta)*21-abs(delta.x*delta.y)*4300);
                    chispas+=estrella*sin(vida*3.14159);
                }
                float3 oro=float3(1,.44,.038);
                float3 luz=oro*(halo*(.38+rayos*3)+.32*arco+.8*marcas+pulso+.85*filo);
                luz+=float3(1,.86,.46)*(chispas*2.8+aguja+filo*.52);
                float intensidad=_Fuerza*(1-smoothstep(2.2,2.95,r));
                return half4((luz+float3(.012,.006,.002))*intensidad,.84*intensidad);
            }
            ENDCG
        }
    }
}
