Shader "Pokemon/CardPack/Collector Face"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        [Toggle(COLLECTOR_BACKDROP)] _Backdrop ("Reveal Backdrop", Float) = 0
        [KeywordEnum(Pearl, Gold, Rainbow)] _Finish ("Card Foil", Float) = 0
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ COLLECTOR_BACKDROP
            #pragma shader_feature_local_fragment _ _FINISH_GOLD _FINISH_RAINBOW
            #include "UnityCG.cginc"
            sampler2D _MainTex;

            struct Vertex { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varying { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            // 将 UI 顶点、卡面坐标和透明度传给片元阶段。
            Varying vert(Vertex v)
            {
                Varying o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            // 按坐标、中心、半尺寸和半径计算圆角矩形的有符号距离。
            float rounded(float2 p, float2 center, float2 halfSize, float radius)
            {
                float2 d = abs(p - center) - halfSize + radius;
                return length(max(d, 0)) + min(max(d.x, d.y), 0) - radius;
            }

            // 将边界距离转换为抗锯齿覆盖率。
            float coverage(float distanceToEdge)
            {
                return saturate(0.5 - distanceToEdge / max(fwidth(distanceToEdge), 0.45));
            }

            // 以卡面坐标生成斜向流动的珠光带。
            float3 pearl(float2 p)
            {
                float phase = dot(p, float2(0.024, -0.014)) + 0.7 * sin(p.y * 0.018);
                #if defined(_FINISH_GOLD)
                float band = .5 + .5 * cos(phase * 1.7);
                float3 gold = lerp(float3(.63,.36,.09), float3(1,.79,.30), band);
                return lerp(gold, float3(1,.96,.73), pow(band, 7));
                #elif defined(_FINISH_RAINBOW)
                return .64 + .35 * cos(phase * 1.45 + float3(0, 2.1, 4.2));
                #else
                return 0.80 + 0.17 * cos(phase + float3(0, 2.1, 4.2));
                #endif
            }

            // 由星格坐标生成固定的星位与明暗。
            float hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(41.17, 113.21))) * 13758.54);
            }

            // 在插画底层绘制月牙、星点和远山湖面。
            float3 nightSky(float2 p)
            {
                float horizon = saturate(p.y / 205);
                float3 sky = lerp(float3(.075,.10,.25), float3(.56,.53,.78), horizon);
                float2 moon = p - float2(174,70);
                sky += float3(.19,.14,.19) * exp(-dot(moon, moon)/4000);
                float crescent = coverage(length(moon)-37) * (1-coverage(length(moon-float2(-9,-4))-34));
                sky = lerp(sky, float3(1,.91,.78), crescent);
                float2 cell = floor(p / 19);
                float2 star = frac(p / 19) * 19 - (3 + 13*float2(hash(cell), hash(cell+7.3)));
                float brightness = hash(cell+14.7);
                float flare = abs(star.x) + abs(star.y);
                sky += float3(.93,.86,.81) * coverage(flare - (.45 + 1.25 * brightness)) * (.35 + .65 * brightness);
                float farRidge = 164 + 13*sin(p.x*.026) + 4*sin(p.x*.094);
                float nearRidge = 178 + 15*cos(p.x*.019) + 3*sin(p.x*.083);
                sky = lerp(sky, float3(.43,.42,.61), coverage(farRidge - p.y));
                sky = lerp(sky, float3(.24,.29,.48), coverage(nearRidge - p.y));
                float3 lake = lerp(float3(.56,.62,.76), float3(.13,.23,.41), saturate((p.y-190)/24));
                lake += .08*sin(p.y*2.2 + sin(p.x*.08)) * exp(-abs(p.x-170)/29);
                return lerp(sky, lake, coverage(191-p.y));
            }

            // 按卡面坐标叠加外框、插画窗口、信息面板以及品质和词条底纹。
            fixed4 frag(Varying i) : SV_Target
            {
                #ifdef COLLECTOR_BACKDROP
                float2 uv = i.uv;
                float3 stage = lerp(float3(.33,.40,.59),float3(.64,.83,.83),uv.y);
                stage = lerp(stage,float3(.68,.56,.77),.68*smoothstep(.26,1,uv.x-.3*uv.y));
                stage += .14 * exp(-dot(uv-float2(.44,.65),uv-float2(.44,.65))*8);
                #ifndef UNITY_COLORSPACE_GAMMA
                stage = GammaToLinearSpace(stage);
                #endif
                return fixed4(stage,i.color.a);
                #else
                float2 p = float2(i.uv.x * 260, (1-i.uv.y)*510);
                float edge = rounded(p, float2(130,255), float2(129.5,254.5), 13);
                float3 foil = pearl(p);
                float3 edgeInk = float3(.45,.41,.58);
                float3 panelPaper = lerp(foil, float3(1,.975,.975),.73);
                float3 badgeInk = lerp(float3(.24,.27,.51),float3(.58,.31,.59),saturate((p.x-19)/40));
                #if defined(_FINISH_GOLD)
                edgeInk = float3(.46,.29,.09);
                panelPaper = lerp(foil, float3(1,.94,.76),.69);
                badgeInk = lerp(float3(.39,.22,.055),float3(.58,.38,.10),saturate((p.x-19)/40));
                #elif defined(_FINISH_RAINBOW)
                panelPaper = lerp(foil, 1, .62);
                badgeInk = .41 * pearl(float2(p.x*4,p.y));
                #endif
                float3 c = lerp(edgeInk, foil, coverage(edge+1));
                c = lerp(c, .96, .76 * coverage(abs(edge+3.2)-.65));

                float window = rounded(p, float2(130,117), float2(113,107), 7);
                c = lerp(c, edgeInk, coverage(window-2));
                c = lerp(c, float3(1,.95,.89), coverage(window-1));
                c = lerp(c, nightSky(p), coverage(window));

                float panel = rounded(p, float2(130,364), float2(123,139), 9);
                c = lerp(c, lerp(edgeInk,1,.30), coverage(panel-.8));
                c = lerp(c, panelPaper, coverage(panel));
                c = lerp(c, 1, .8*coverage(abs(panel+2)-.5));

                float badge = rounded(p,float2(39,248),float2(20,10),4);
                c = lerp(c, badgeInk,coverage(badge));
                float traits = rounded(p,float2(130,468),float2(111,24),5);
                c = lerp(c, lerp(foil,float3(.72,.69,.79),.55), coverage(traits));
                c = lerp(c, lerp(foil,1,.79), coverage(traits+1));
                float divider = abs(p.y-468)-.4;
                c = lerp(c, float3(.83,.77,.85), coverage(divider)*coverage(traits+5));
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return fixed4(c, coverage(edge) * i.color.a * tex2D(_MainTex, i.uv).a);
                #endif
            }
            ENDCG
        }
    }
}
