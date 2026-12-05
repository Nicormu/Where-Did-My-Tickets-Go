Shader "NIMJ/UISpotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _GlowColor ("Glow Color", Color) = (1, 0.9, 0.4, 0.9)

        // Hole: center x, center y, half width, half height. All in canvas units from the lower left corner.
        _Hole ("Hole", Vector) = (-100000, -100000, 0, 0)
        _Size ("Size", Vector) = (1920, 1080, 0, 0)
        _Corner ("Corner Radius", Float) = 12
        _Soft ("Edge Softness", Float) = 2
        _GlowWidth ("Glow Width", Float) = 40
        _Pulse ("Pulse", Range(0, 1)) = 1
        _Fade ("Fade", Range(0, 1)) = 1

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
            fixed4 _GlowColor;
            float4 _Hole;
            float4 _Size;
            float _Corner;
            float _Soft;
            float _GlowWidth;
            float _Pulse;
            float _Fade;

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

                // Distance to a rounded box: negative inside the hole, positive outside.
                float2 q = abs(p - _Hole.xy) - (_Hole.zw - _Corner);
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - _Corner;

                float outside = smoothstep(0.0, max(_Soft, 0.0001), d);

                float glow = saturate(1.0 - max(d, 0.0) / max(_GlowWidth, 0.0001));
                glow = glow * glow * outside * _Pulse;

                fixed3 rgb = lerp(i.color.rgb, _GlowColor.rgb, glow);
                fixed a = lerp(i.color.a * outside, _GlowColor.a, glow);
                return fixed4(rgb, a * _Fade);
            }
            ENDCG
        }
    }
}