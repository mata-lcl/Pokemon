Shader "Pokemon/CardPack/Mouth Light"
{
    Properties
    {
        _RareColor ("Rare light", Color) = (0.26, 0.69, 1, 1)
        _CollectorColor ("Collector light", Color) = (1, 0.61, 0.19, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _RareColor, _CollectorColor;
            float _Open, _Direction, _Collector, _Release;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float y = i.uv.y;
                float flare = smoothstep(0, 0.24, _Release);
                // 将向外散开的光逆推回袋口，只让已撕开的部分透光。
                float x = (i.uv.x - 0.5) / (0.88 + y * 0.27) + 0.5;
                float along = _Direction < 0 ? 1 - x : x;
                float feather = 0.022 + y * 0.23;
                float aperture = smoothstep(0, feather, along)
                               * smoothstep(0, feather, _Open - along);
                float reach = (0.20 + 0.22 * _Open + 0.40 * flare) * (1 + 0.12 * _Collector);
                // 几束宽窄不同的柔光共用一条袋口亮边，向上逐渐消散。
                float u = x - y * 0.065;
                float folds = 0.22 + 0.46 * pow(saturate(0.5 + 0.5 * cos(u * 17.0 - 0.8)), 3)
                                   + 0.32 * pow(saturate(0.5 + 0.5 * cos(u * 32.0 + 0.6)), 4);
                float lift = y / (reach * lerp(0.55, 1, folds));
                float veil = exp2(-4.3 * lift) * (1 - smoothstep(0.55, 1.0, lift));
                float outerEdge = min(i.uv.x, 1 - i.uv.x);
                veil *= smoothstep(0, 0.025 + 0.055 * y, outerEdge);
                float rim = exp2(-58 * y);
                float fade = 1 - smoothstep(0.36, 1.0, _Release);
                float strength = aperture * fade * saturate(rim + veil * folds * (0.45 + 0.50 * flare));
                fixed3 tint = lerp(_RareColor.rgb, _CollectorColor.rgb, _Collector);
                return fixed4(lerp(tint, 1.0, rim * 0.76), strength);
            }
            ENDCG
        }
    }
}
