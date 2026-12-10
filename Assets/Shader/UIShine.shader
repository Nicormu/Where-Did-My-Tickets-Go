Shader "NIMJ/UIShine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        // Icon size divided by the size of this image. An icon 1.5 times smaller than the shine is 0.667.
        _IconHalf ("Icon Half Size", Range(0.2, 0.95)) = 0.667
        _IconCorner ("Icon Corner", Range(0, 0.3)) = 0.04

        _CoreColor ("Fire Core Color", Color) = (1, 0.85, 0.4, 1)
        _TipColor ("Fire Tip Color", Color) = (1, 0.3, 0.05, 1)
        _Strength ("Strength", Range(0, 3)) = 0.7

        _FlameReach ("Flame Reach", Range(0.05, 0.45)) = 0.28
        _FlameSharp ("Flame Sharpness", Float) = 1.8
        _FireScale ("Fire Scale", Float) = 5
        _FireSpeed ("Fire Speed", Float) = 2.6
        _RiseBias ("Rise Bias", Range(0, 1)) = 0.5

        _Sway ("Sway", Range(0, 1)) = 0.35
        _Flicker ("Flicker", Range(0, 1)) = 0.5
        _FlickerSpeed ("Flicker Speed", Float) = 1.2

        _HaloStrength ("Halo Strength", Range(0, 2)) = 0.25
        _HaloFalloff ("Halo Falloff", Float) = 9

        _EmberDensity ("Ember Density", Range(0, 1)) = 0.1
        _EmberSpeed ("Ember Speed", Float) = 0.6

        _ShineTime ("Time", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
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

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            fixed4 _Color;
            float _IconHalf;
            float _IconCorner;
            fixed4 _CoreColor;
            fixed4 _TipColor;
            float _Strength;
            float _FlameReach;
            float _FlameSharp;
            float _FireScale;
            float _FireSpeed;
            float _RiseBias;
            float _Sway;
            float _Flicker;
            float _FlickerSpeed;
            float _HaloStrength;
            float _HaloFalloff;
            float _EmberDensity;
            float _EmberSpeed;
            float _ShineTime;
            float4 _ClipRect;

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = hash(i);
                float b = hash(i + float2(1.0, 0.0));
                float c = hash(i + float2(0.0, 1.0));
                float d = hash(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 3; i++)
                {
                    v += a * noise(p);
                    p *= 2.03;
                    a *= 0.5;
                }
                return v;
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // The image has no sprite, so the uv goes from 0 to 1 over the whole square.
                float2 p = (i.texcoord - 0.5) * 2.0;
                float t = _ShineTime;

                // Distance to the icon square: zero on its edge, growing outward.
                float2 q = abs(p) - (_IconHalf - _IconCorner);
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - _IconCorner;

                // Behind the icon it keeps the strength of the edge, so a see-through icon shows no hole.
                d = max(d, 0.0);

                // The space itself wobbles slowly, so the tongues sway from side to side.
                float2 warp = float2(
                    fbm(p * 2.0 + float2(t * 0.55, 0.0)),
                    fbm(p * 2.0 + float2(9.1, -t * 0.5))) - 0.5;
                float2 pw = p + warp * _Sway;

                // The fire moves outward from the icon and rises a little, so it looks alive.
                float2 outward = p / max(length(p), 0.001);
                float2 move = lerp(outward, float2(0.0, 1.0), _RiseBias) * t * _FireSpeed;

                float n1 = fbm(pw * _FireScale - move);
                float n2 = fbm(pw * _FireScale * 1.9 + float2(5.2, 1.3) - move * 1.4);
                float n = n1 * 0.65 + n2 * 0.35;

                // Every spot flickers on its own, so the tongues grow and shrink at different times.
                float flick = noise(p * 2.5 + float2(t * _FlickerSpeed, t * _FlickerSpeed * 0.7));
                float flickerFactor = 1.0 - _Flicker + _Flicker * (0.3 + flick * 1.4);
                float breathe = 0.9 + 0.1 * sin(t * 2.6);

                float reach = _FlameReach * saturate(0.2 + n * 1.25) * breathe * flickerFactor;

                float flame = saturate(1.0 - d / max(reach, 0.001));
                flame = pow(flame, _FlameSharp);

                // A soft light hugging the edge, so there is always a glow even between tongues.
                float halo = exp(-d * _HaloFalloff) * _HaloStrength;

                float intensity = (flame + halo) * _Strength;

                // Hot near the icon, red at the tips.
                float heat = saturate(flame * 1.1 + halo * 0.4);
                float3 rgb = lerp(_TipColor.rgb, _CoreColor.rgb, smoothstep(0.1, 0.85, heat));

                // Little embers rising near the edge.
                float2 ep = p * 14.0 - float2(0.0, t * _EmberSpeed * 14.0);
                float2 cell = floor(ep);
                float2 f = frac(ep) - 0.5;
                float h = hash(cell);
                f -= (float2(hash(cell + 7.1), hash(cell + 13.7)) - 0.5) * 0.5;
                float on = step(1.0 - _EmberDensity, h);
                float twinkle = pow(saturate(sin(t * 4.0 + h * 40.0)), 3.0);
                float ember = on * twinkle * saturate(1.0 - length(f) * 6.0);
                float emberZone = smoothstep(0.0, 0.04, d) * (1.0 - smoothstep(0.12, 0.35, d));
                ember *= emberZone * 0.8;

                rgb = lerp(rgb, _CoreColor.rgb, saturate(ember));

                // Fades before the edge of the image, so nothing is cut in a straight line.
                float outer = max(abs(p.x), abs(p.y));
                float edge = 1.0 - smoothstep(0.82, 1.0, outer);

                fixed4 col = fixed4(rgb, saturate(intensity + ember) * edge * i.color.a);

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                return col;
            }
            ENDCG
        }
    }
}