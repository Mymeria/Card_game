Shader "Barco/AbismoCofre"
{
    Properties
    {
        _Tinta ("Color",Color) = (1,.65,.15,1)
        _Modo ("Pozo, luz o chispa",Float) = 0
        _Brillo ("Intensidad",Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off
            Offset -1, -2
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Tinta;
            float _Modo, _Brillo;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float alpha:TEXCOORD1; float3 world:TEXCOORD2; };
            V vert(appdata_full v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.alpha=v.color.a;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                return o;
            }
            float hash(float n) {return frac(sin(n*15.74)*437.2);}
            half4 frag(V i):SV_Target
            {
                float2 p=i.uv*2-1;
                float t=_Time.y;
                float3 tint=_Tinta.rgb*_Brillo;
                if (_Modo>1.5)
                {
                    float r=length(p);
                    float star=saturate(1-r-abs(p.x*p.y)*35);
                    float halo=exp2(-r*6)*saturate(1-r);
                    return half4((tint*(star+halo*2)+.85*star*star*_Brillo)*i.alpha,0);
                }
                if (_Modo>.5)
                {
                    float h=i.uv.y;
                    float x=p.x/(.82+.2*h);
                    float stripe=.56+.23*sin(x*24+t*2)+.13*sin(x*57-t*3)+.08*sin(x*144+t);
                    float beam=pow(saturate(1-h),2.6)*smoothstep(0,.1,h)*saturate(1-x*x);
                    // Mantener oscura la garganta del pozo y concentrar los haces en los laterales.
                    beam*=smoothstep(.12,.55,abs(x)+h*.72);
                    return half4(tint*beam*(.31+stripe*.85),0);
                }
                // Proyección de un conducto con paredes que convergen en una boca oscura.
                float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
                float2 fuga=clamp(-eye.xz*.10/max(.5,eye.y-.37),-.23,.23);
                float altura=mul(unity_WorldToObject,float4(i.world,1)).y;
                float cobertura=(1-smoothstep(.54,.629,altura))*saturate(_Brillo*2.4);
                float radio=max(abs(p.x),abs(p.y));
                p-=fuga*(1-saturate(radio));
                float2 pq=p*p;
                float r=lerp(radio,pow(dot(pq,pq)+.0000001,.25),.24);
                float angle=atan2(p.y,p.x+.00001)/6.2831853;
                float z=max(0,1/max(.055,r)-1);
                float depth=4.2*log2(1+z*1.6);
                float row=floor(depth);
                float brick=angle*28+.5*row;
                float2 seam=abs(frac(float2(brick,depth))-.5);
                float piedra=1-smoothstep(.41,.49,max(seam.x,seam.y));
                float veta=.44+.56*hash(floor(brick)+row*37);
                float relieve=(1-frac(depth)*.78)*piedra*veta;
                float sombra=smoothstep(.24,.86,r);
                float borde=exp2(-abs(radio-.785)*45);
                float bandas=exp2(-abs(frac(depth/3.0+.06)-.5)*40);
                float pulso=pow(saturate(1-abs(frac(depth*.16-t*.44)-.5)*8),3);
                float3 pared=float3(.0005,.001,.003)+sombra*relieve*.125;
                pared+=tint*(sombra*(.018+.33*relieve)+borde*.83);
                pared+=tint*(bandas*(.35+pulso)+pulso*.13)*smoothstep(.21,.73,r);
                // Motas que caen hacia el punto de fuga, cada vez más pequeñas.
                float sector=floor(angle*64);
                float fase=frac(hash(sector)+t*(.15+.18*hash(sector+73)));
                float2 delta=float2((frac(angle*64)-.5)*.098, r/max(.04,1-fase)-1);
                float chispa=exp2(-length(delta*float2(1,.38))*117);
                pared+=tint*chispa*smoothstep(.14,.44,r)*1.6;
                return half4(pared*cobertura,cobertura);
            }
            ENDCG
        }
    }
}
