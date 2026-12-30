Shader "Barco/Foil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Base", 2D) = "white" {}
        _Tinta ("Tinta", Color) = (1,.7,.2,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            float4 _Tinta, _ClipRect;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; float alpha:COLOR; };
            V vert(appdata_full v)
            {
                V o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.local = v.vertex.xy;
                o.alpha = v.color.a;
                return o;
            }
            float estrella(float2 p)
            {
                p = abs(p);
                return saturate(1 - length(p) * 11 - p.x * p.y * 2300);
            }
            half4 frag(V i):SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y;
                float2 p = (uv - .5) * float2(1,1.48);
                float2 q = abs(p) - float2(.444,.684);
                float d = .04 - length(max(q,0)) - min(max(q.x,q.y),0);
                float edge = exp2(-abs(d-.012)*108);
                float u = p.x - p.y*.49;
                float wave = u - 1.34*sin(t*1.48 + _Tinta.g);
                float3 iris = .55 + .45*cos(12*u + t*2 + float3(0,2.09,4.19));
                float glint = exp2(-abs(wave)*9) + .42*exp2(-abs(wave-.16)*52);
                float facet = abs(frac((u+.04*sin(p.y*22))*17)-.5);
                float shine = estrella(p-float2(.41,.58))*pow(saturate(sin(t*4)),4)
                            + estrella(p+float2(.41,.53))*pow(saturate(cos(t*3)),6);
                float3 c = _Tinta.rgb * (edge*.85 + .075) +
                   iris * (.1 + glint*(.67+facet)) + shine*1.9 + glint*.17;
                float a = _Tinta.a*smoothstep(-.008,.003,d)*i.alpha;
                #ifdef UNITY_UI_CLIP_RECT
                a *= UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return half4(c,a);
            }
            ENDCG
        }
    }
}
