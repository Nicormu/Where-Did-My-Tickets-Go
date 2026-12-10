Shader "NIMJ/UITvScreen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BezelColor ("Bezel Color", Color) = (0, 0, 0, 1)

        // Size of the layer in canvas units, and the time. Both come from TvOverlay.
        _Size ("Size", Vector) = (1920, 1080, 0, 0)
        _TvTime ("Time", Float) = 0

        _Inset ("Frame Inset", Float) = 0
        _Corner ("Corner Radius", Float) = 60
        _Soft ("Edge Softness", Float) = 1.5
        _EdgeWidth ("Edge Shadow Width", Float) = 120
        _EdgeStrength ("Edge Shadow Strength", Range(0, 1)) = 0.6

        _LineSpacing ("Line Spacing", Float) = 4
        _LineStrength ("Line Strength", Range(0, 1)) = 0.15
        _LineScroll ("Line Scroll Speed", Float) = 20

        _BandHeight ("Band Height", Float) = 250
        _BandStrength ("Band Strength", Range(0, 1)) = 0.06
        _BandSpeed ("Band Speed", Float) = 120

        _Flicker ("Flicker", Range(0, 1)) = 0.03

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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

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
            };

            fixed4 _Color;
            fixed4 _BezelColor;
            float4 _Size;
            float _TvTime;
            float _Inset;
            float _Corner;
            float _Soft;
            float _EdgeWidth;
            float _EdgeStrength;
            float _LineSpacing;
            float _LineStrength;
            float _LineScroll;
            float _BandHeight;
            float _BandStrength;
            float _BandSpeed;
            float _Flicker;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // The image has no sprite, so the uv goes from 0 to 1 over the whole layer.
                float2 p = i.texcoord * _Size.xy;

                // Distance to the rounded screen: negative inside, positive in the frame around it.
                float2 center = _Size.xy * 0.5;
                float2 halfSize = center - _Inset;
                float2 q = abs(p - center) - (halfSize - _Corner);
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - _Corner;

                // Dark lines that slowly crawl upward.
                float scan = 0.5 + 0.5 * sin((p.y + _TvTime * _LineScroll) / max(_LineSpacing, 0.01) * 6.2831853);
                float dark = scan * _LineStrength;

                dark += _Flicker * (0.5 + 0.5 * sin(_TvTime * 40.0));

                // The screen gets darker toward its edges.
                float inner = saturate(1.0 - max(-d, 0.0) / max(_EdgeWidth, 0.0001));
                dark += inner * inner * _EdgeStrength;
                dark = saturate(dark);

                // A soft bright band that rolls over the screen.
                float travel = _Size.y + _BandHeight;
                float bandY = fmod(_TvTime * _BandSpeed, travel) - _BandHeight * 0.5;
                float dy = (p.y - bandY) / max(_BandHeight, 0.0001);
                float light = exp(-dy * dy * 4.0) * _BandStrength;

                // White light over black lines, already multiplied by alpha.
                float screenA = light + dark * (1.0 - light);
                float3 screenPremul = float3(light, light, light);

                // The frame covers everything outside the rounded screen.
                float bezel = smoothstep(0.0, max(_Soft, 0.0001), d);
                float a = bezel + screenA * (1.0 - bezel);
                float3 premul = _BezelColor.rgb * bezel + screenPremul * (1.0 - bezel);

                float3 rgb = a > 0.0001 ? premul / a : float3(0, 0, 0);
                return fixed4(rgb, a * i.color.a);
            }
            ENDCG
        }
    }
}