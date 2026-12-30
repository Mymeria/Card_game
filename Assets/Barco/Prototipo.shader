Shader "Barco/Prototipo"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        [Toggle] _Deck ("Tablones", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float _Deck;
            struct Varyings { float4 pos : SV_POSITION; float2 planks : TEXCOORD0; float light : TEXCOORD1; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // Coordenadas locales de la cubierta de 10 x 26, estables al cambiar de cámara.
                o.planks = v.vertex.xz * float2(1, 2.6);
                o.light = .55 + .45 * dot(UnityObjectToWorldNormal(v.normal), normalize(float3(-.4, 1, -.3)));
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 color = _Color.rgb * i.light;
                if (_Deck > .5)
                {
                    float2 board = i.planks * float2(2, .33);
                    board.y += floor(board.x) * .5;
                    float2 edge = abs(frac(board) - .5);
                    float2 seam = smoothstep(.5 - fwidth(board) - float2(.02,.004), .5, edge);
                    color *= 1 - .48 * max(seam.x, seam.y);
                    color *= .9 + .1 * frac(floor(board.x) * .73 + floor(board.y) * .31);
                }
                return half4(color, 1);
            }
            ENDCG
        }
    }
}
