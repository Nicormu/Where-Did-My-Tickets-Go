Shader "NIMJ/UIFire"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _FireIntensity ("Fire Intensity", Range(0, 1)) = 0
        _FireSpeed ("Fire Speed", Float) = 3.0
        _FireScale ("Fire Scale", Float) = 6.0
        _Distortion ("Heat Distortion", Float) = 0.02

        _CoreColor ("Fire Core Color", Color) = (1, 0.92, 0.35, 1)
        _TipColor ("Fire Tip Color", Color) = (1, 0.25, 0.02, 1)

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

            sampler2D _MainTex;
            fixed4 _Color;
            float _FireIntensity;
            float _FireSpeed;
            float _FireScale;
            float _Distortion;
            fixed4 _CoreColor;
            fixed4 _TipColor;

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
                for (int i = 0; i < 4; i++)
                {
                    v += a * noise(p);
                    p *= 2.02;
                    a *= 0.5;
                }
                return v;
            }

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
                float2 uv = i.texcoord;
                float t = _Time.y * _FireSpeed;

                float n1 = fbm(uv * _FireScale - float2(0.0, t));
                float n2 = fbm(uv * (_FireScale * 1.7) - float2(0.3, t * 1.35));
                float flame = (n1 * 0.65 + n2 * 0.35);

                float2 distortedUv = uv + float2((flame - 0.5) * _Distortion * _FireIntensity, 0.0);
                fixed4 baseCol = tex2D(_MainTex, distortedUv) * i.color;

                float mask = saturate(flame * 1.4 - (1.0 - _FireIntensity) * 1.15);
                fixed4 fireCol = lerp(_TipColor, _CoreColor, saturate(flame * 1.3 * _FireIntensity));

                baseCol.rgb = lerp(baseCol.rgb, fireCol.rgb * 1.35, mask * _FireIntensity);
                return baseCol;
            }
            ENDCG
        }
    }
}