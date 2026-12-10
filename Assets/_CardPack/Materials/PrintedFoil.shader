Shader "Pokemon/CardPack/Printed Foil"
{
    Properties
    {
        [HideInInspector] _Finish ("Finish", Float) = 2
        [HideInInspector] _Tilt ("View direction on card", Vector) = (0,0,0,0)
        [HideInInspector] _CardSize ("Card dimensions", Vector) = (365,510,0,0)
        [HideInInspector] _ArtRect ("Art center and half size", Vector) = (0,138,158.6,107)
        [HideInInspector] _FullArt ("Full art", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Finish, _FullArt;
            float4 _Tilt, _ArtRect, _CardSize;
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varying { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed alpha : COLOR0; };

            // 将卡面顶点、整卡 UV 和透明度传给反射层。
            Varying vert(Input v)
            {
                Varying o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.alpha = v.color.a;
                return o;
            }

            // 由卡面位置、中心、半尺寸和圆角半径计算印刷区域的边界距离。
            float rounded(float2 p, float2 center, float2 extent, float radius)
            {
                float2 q = abs(p - center) - extent + radius;
                return length(max(q, 0)) + min(max(q.x, q.y), 0) - radius;
            }

            // 把以卡面单位表示的有符号距离变成抗锯齿覆盖率。
            float coverage(float distanceToEdge)
            {
                float aa = max(fwidth(distanceToEdge), .45);
                return saturate(.5 - distanceToEdge / aa);
            }

            // 根据沟槽相位计算连续的衍射色。
            float3 spectrum(float phase)
            {
                return .59 + .39 * cos(phase + float3(0, 2.094, 4.189));
            }

            // 在错行排列的局部网格中绘制球环、横缝和大师球的顶纹。
            float ballStamp(float2 p, bool master)
            {
                float2 tile = p / 29;
                tile.x += .5 * fmod(floor(tile.y) + 20, 2);
                float2 q = (frac(tile) - .5) * 29;
                float r = length(q);
                float mark = min(abs(r - 8.5) - .72, abs(r - 2.1) - .65);
                mark = min(mark, max(abs(q.y) - .63, max(2.1 - r, r - 8.5)));
                if (master)
                {
                    float x = abs(q.x);
                    float letter = min(max(abs(x - 2.4) - .55, abs(q.y - 4.6) - 1.65),
                        max(abs(q.y - (3.7 + x)) * .707 - .55, x - 2.4));
                    mark = min(mark, min(letter, abs(length(float2(x - 6.7, q.y - 5.1)) - 2.1) - .65));
                }
                return coverage(mark);
            }

            // 根据印刷区域、箔纹和当前观察方向合成局部反射。
            fixed4 frag(Varying i) : SV_Target
            {
                float2 p = (i.uv - .5) * _CardSize.xy;
                float edge = rounded(p, 0, .5 * (_CardSize.xy - 1), 13);
                float paper = coverage(edge);
                float art = coverage(rounded(p, _ArtRect.xy, _ArtRect.zw, 7));
                float border = 1 - coverage(edge + 7);
                float sweep = dot(p, float2(.0075, .0038)) + dot(_Tilt.xy, float2(2.9, 1.8));
                float band = exp2(-5 * sweep * sweep);
                float3 tint;
                float alpha;
                if (_Finish < 3.5)
                {
                    float phase = p.y * .69 + 4 * sin(p.x * .053 + sin(p.y * .027)) + .024 * p.x;
                    float groove = .5 + .5 * cos(phase + 5 * _Tilt.x);
                    groove = lerp(.5, groove, 1 - smoothstep(.85, 3.14, fwidth(phase)));
                    float ridge = saturate((groove - .58) * 2.4);
                    tint = _Finish < 2.5 ? lerp(float3(.56,.31,.065), float3(1,.89,.51), ridge) :
                        spectrum(5 * sweep + .62 * groove + p.y * .009);
                    tint = lerp(tint, 1, .38 * ridge * band);
                    alpha = (.08 + .48 * band) * (.36 + .64 * ridge);
                    alpha *= lerp(.48, 1, max(art, border));
                }
                else if (_Finish < 4.5)
                {
                    float2 cell = floor(p / 14);
                    float seed = frac(sin(dot(cell, float2(37.13, 17.71))) * 14378.32);
                    float2 q = (frac(p / 14) - .5) * 14 - (float2(seed, frac(seed * 31)) - .5) * 7;
                    float fleck = coverage(length(q) - (.65 + 1.7 * seed));
                    float sparkle = pow(saturate(.5 + .5 * cos(28 * seed + 5 * sweep)), 5);
                    tint = lerp(spectrum(6 * sweep), lerp(spectrum(6 * sweep + seed * 4), 1, .65), fleck);
                    alpha = art * (.19 * band + .78 * fleck * sparkle);
                }
                else
                {
                    float stamp = ballStamp(p, _Finish > 5.5);
                    float stock = lerp(1 - art, max(border, 1 - smoothstep(-32, 26, p.y)), _FullArt);
                    tint = lerp(float3(.62,.70,.80), spectrum(4 * sweep + .015 * p.x), .63);
                    tint = lerp(tint, 1, .48 * stamp * band);
                    alpha = stock * (.055 * band + stamp * (.16 + .56 * band));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                tint = GammaToLinearSpace(tint);
                #endif
                return fixed4(tint, saturate(alpha * paper * i.alpha));
            }
            ENDCG
        }
    }
}
