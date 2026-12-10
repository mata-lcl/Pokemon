Shader "Pokemon/CardPack/Gem Print"
{
    Properties
    {
        _MainTex ("Base card / preview", 2D) = "white" {}
        [NoScaleOffset] _Marks ("Shared emblems and stamp", 2D) = "white" {}
        [NoScaleOffset] _Numbers ("Gem Vol.5 number strips", 2D) = "white" {}
        [Enum(Pokemon.CardPack.GemPrintProcess)] _Process ("Print process", Float) = 0
        _Strength ("Reflection", Range(0,1)) = .5
        [Enum(Pokemon.CardPack.GemEnergy)] _Energy ("Energy for preview", Float) = 0
        [Toggle] _StampLeft ("Stamp at left", Float) = 0
        [HideInInspector] _PrintNumber ("Print number", Float) = 0
        [HideInInspector] _Tilt ("View direction", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Marks, _Numbers;
            float _Process, _Strength, _Energy, _StampLeft, _PrintNumber;
            float4 _Tilt;

            // 按图集序号 tile 与格内坐标 local 采样纹章，格外像素全透明。
            float4 mark(float tile, float2 local)
            {
                float2 cell = float2(fmod(tile,4), floor(tile/4));
                float2 uv = (cell + clamp(local,.5/128,1-.5/128)) / float2(4,3);
                float4 sample = tex2D(_Marks, float2(uv.x,1-uv.y));
                sample.a *= step(0,min(local.x,local.y)) * step(max(local.x,local.y),1);
                return sample;
            }

            // 用版号 n 定位小条，用卡面像素 p 合成本版底部编号，默认沿用底图颜色 color。
            float3 numbered(float3 color, float2 p, float n)
            {
                float row = floor(n/100)-1, col = fmod(n,100)-2;
                float2 local = p-float2(48,393);
                if (row<0 || row>=17 || col<0 || col>=5 || any(local<0) || any(local>=float2(56,14))) return color;
                float2 uv = (float2(col*60,row*18)+2+local)/float2(300,306);
                float2 seam = min(local,float2(56,14)-local);
                return lerp(color,tex2D(_Numbers,float2(uv.x,1-uv.y)).rgb,saturate(min(seam.x,seam.y)*.6));
            }

            // 以网格坐标 cell 生成固定的闪片位置和朝向。
            float seed(float2 cell) { return frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453); }

            // i 提供卡面的纹理坐标，各工艺在同一底图上叠印并随观察角度反射。
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, p = float2(uv.x,1-uv.y)*float2(300,419);
                float4 ink = tex2D(_MainTex,uv);
                float3 base = numbered(ink.rgb,p,_PrintNumber);
                float luminance = dot(base,float3(.299,.587,.114));
                float readable = smoothstep(.045,.34,luminance);
                float phase = dot(uv-.5,float2(1,.63)) + dot(_Tilt.xy,float2(1.4,.92));
                float beam = exp2(-19*phase*phase);
                float3 rainbow = .60+.38*cos(10*phase+uv.y*4+float3(0,2.094,4.189));
                float3 tint = 1;
                float foil = 0;
                float inArt = step(23,p.x)*step(p.x,277)*step(40,p.y)*step(p.y,198);
                if (_Process==1 || _Process==2 || _Process==5)
                {
                    float tile = _Process==1 ? _Energy : (_Process==2 ? 8 : 9);
                    float alpha = mark(tile,(p-float2(114,242))/164).a*readable;
                    base=lerp(base,1,alpha*.36);
                    tint=lerp(rainbow,1,.65);
                    foil=alpha*(.2+.8*beam);
                }
                else if (_Process==3)
                {
                    float2 cell=floor(p/5.5); float s=seed(cell);
                    float2 q=frac(p/5.5)-.5+(float2(s,frac(s*13))-.5)*.48;
                    float spark=1-smoothstep(.06,.14+fwidth(q.x),abs(q.x)*(.6+1.5*s)+abs(q.y)*.9);
                    float glint=pow(saturate(.5+.5*cos(22*s+8*phase)),3);
                    foil=spark*(.24+1.05*glint)*lerp(1,.40,inArt)*readable;
                    tint=.65+.35*cos(7*s+5*phase+float3(0,2.094,4.189));
                }
                else if (_Process==4)
                {
                    float2 grid=float2(p.x*.052+p.y*.022,p.y*.044-p.x*.019);
                    float2 f=frac(grid);float side=step(f.x,f.y);
                    float s=seed(floor(grid)+side*13);float facet=pow(saturate(.5+.5*cos(8*phase+6.28*s)),2);
                    tint=lerp(rainbow,1,.64);foil=(.09+.56*facet)*(.34+.66*beam)*lerp(1,.19,inArt)*readable;
                }
                else if (_Process==6)
                {
                    float2 origin=float2(lerp(198,7,_StampLeft),130);
                    float4 logo=mark(10,((p-origin)/float2(96,69)*float2(120,86)+float2(4,21))/128);
                    base=lerp(base,logo.rgb,logo.a);
                    float band=pow(.5+.5*cos(26*phase),5);
                    tint=lerp(rainbow,1,.32);foil=(.11+.57*band)*lerp(1,.13,inArt)*readable+.34*logo.a*beam;
                }
                else if (_Process==7)
                {
                    foil=beam*(.12+.54*luminance)*readable;tint=lerp(rainbow,1,.28);
                }
                float2 q=abs(p-float2(150,209.5))-float2(141,200.5);
                float edge=length(max(q,0))+min(max(q.x,q.y),0)-9;
                float coverage=saturate(.5-edge/max(fwidth(edge),.5));
                return float4(lerp(base,tint,saturate(foil*_Strength)),ink.a*coverage);
            }
            ENDCG
        }
    }
}
