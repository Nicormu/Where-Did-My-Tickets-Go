Shader "NIMJ/UIPlatinum"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _LightColor ("Light Metal", Color) = (0.93, 0.96, 1, 1)
        _DarkColor ("Dark Metal", Color) = (0.52, 0.58, 0.68, 1)
        _BandWidth ("Band Width", Float) = 60
        _DetailKeep ("Sprite Detail", Range(0, 1)) = 0.35

        _SheenColor ("Sheen Color", Color) = (1, 1, 1, 1)
        _SheenStrength ("Sheen Strength", Range(0, 2)) = 0.9
        _SheenSpacing ("Sheen Spacing", Float) = 700
        _SheenWidth ("Sheen Width", Range(0.01, 0.5)) = 0.05
        _SheenSpeed ("Sheen Speed", Float) = 180

        _SparkleColor ("Sparkle Color", Color) = (0.85, 0.95, 1, 1)
        _SparkleSize ("Sparkle Cell Size", Float) = 26
        _SparkleDensity ("Sparkle Density", Range(0, 1)) = 0.08
        _SparkleSpeed ("Sparkle Speed", Float) = 3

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
        Blend SrcAlpha OneMinusSrcAlpha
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
                float2 local : TEXCOORD2;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _LightColor;
            fixed4 _DarkColor;
            float _BandWidth;
            float _DetailKeep;
            fixed4 _SheenColor;
            float _SheenStrength;
            float _SheenSpacing;
            float _SheenWidth;
            float _SheenSpeed;
            fixed4 _SparkleColor;
            float _SparkleSize;
            float _SparkleDensity;
            float _SparkleSpeed;
            float _ShineTime;
            float4 _ClipRect;

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.local = v.vertex.xy;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // The sprite only gives the shape and a bit of detail. The color of the Image is ignored.
                fixed4 sprite = tex2D(_MainTex, i.texcoord);
                float lum = dot(sprite.rgb, float3(0.299, 0.587, 0.114));
                float detail = lerp(1.0, saturate(lum * 1.4), _DetailKeep);

                // Everything works in canvas units, so it doesn't depend on the sprite uv.
                float2 p = i.local;
                float diag = dot(p, float2(0.8, 0.6));

                // Brushed metal: soft diagonal bands.
                float bands = 0.5 + 0.5 * sin(diag / max(_BandWidth, 1.0) * 6.2831853);
                float3 metal = lerp(_DarkColor.rgb, _LightColor.rgb, 0.3 + 0.7 * bands) * detail;

                // A bright stripe that sweeps across.
                float wave = frac((diag - _ShineTime * _SheenSpeed) / max(_SheenSpacing, 1.0));
                float d = (wave - 0.5) / _SheenWidth;
                float sheen = exp(-d * d);

                // Small stars that blink in random spots.
                float2 cell = floor(p / max(_SparkleSize, 1.0));
                float2 f = frac(p / max(_SparkleSize, 1.0)) - 0.5;
                float h = hash(cell);
                float on = step(1.0 - _SparkleDensity, h);
                float twinkle = pow(saturate(sin(_ShineTime * _SparkleSpeed + h * 40.0)), 8.0);
                float2 a = abs(f);
                float star = saturate(1.0 - (a.x + a.y) * 6.0)
                    + saturate(1.0 - a.x * 30.0) * saturate(1.0 - a.y * 3.5)
                    + saturate(1.0 - a.y * 30.0) * saturate(1.0 - a.x * 3.5);
                float sparkle = on * twinkle * saturate(star);

                float3 rgb = metal + sheen * _SheenStrength * _SheenColor.rgb + sparkle * _SparkleColor.rgb;
                fixed4 col = fixed4(saturate(rgb), sprite.a * i.color.a);

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                return col;
            }
            ENDCG
        }
    }
}