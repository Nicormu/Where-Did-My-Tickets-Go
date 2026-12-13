Shader "NIMJ/BallSphere"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _MapTex("Map", 2D) = "white" {}
        _ShadeStrength("Shade Strength", Range(0, 1)) = 0.5
        _Highlight("Highlight", Range(0, 1)) = 0.25
        _EdgeSmoothness("Edge Smoothness", Range(0, 0.2)) = 0.02

        [HideInInspector] _Rotation("Rotation", Vector) = (0,0,0,1)
        [HideInInspector] _Sphere("Sphere", Vector) = (0,0,0.5,0)
        [HideInInspector] _LightDir("Light Direction", Vector) = (-0.4,0.6,-0.7,0)

        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip("Flip", Vector) = (1,1,1,1)
        [HideInInspector] _AlphaTex("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha("Enable External Alpha", Float) = 0

        [HideInInspector] _StencilComp("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ColorMask [_ColorMask]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        struct Attributes
        {
            float3 positionOS : POSITION;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            float2 local : TEXCOORD1;
        };

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        TEXTURE2D(_MapTex);
        SAMPLER(sampler_MapTex);

        half _ShadeStrength;
        half _Highlight;
        half _EdgeSmoothness;
        float4 _Rotation;
        float4 _Sphere;
        float4 _LightDir;

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.uv = input.uv;
            output.color = input.color;
            output.local = input.positionOS.xy;
            return output;
        }

        half4 Frag(Varyings input) : SV_Target
        {
            float2 p = (_Sphere.w > 0.5)
                ? (input.uv - _Sphere.xy) / max(_Sphere.z, 0.0001)
                : (input.local - _Sphere.xy) / max(_Sphere.z, 0.0001);

            float dist = length(p);
            float aa = max(fwidth(dist), _EdgeSmoothness);
            half circleAlpha = 1.0 - smoothstep(1.0 - aa, 1.0, dist);

            float depth = sqrt(saturate(1.0 - dot(p, p)));
            float3 n = normalize(float3(p, -depth));

            float3 q = -_Rotation.xyz;
            float3 b = n + 2.0 * cross(q, cross(q, n) + _Rotation.w * n);

            float longitude = atan2(b.x, -b.z);
            float latitude = asin(clamp(b.y, -1.0, 1.0));
            float2 mapUV = float2(longitude / 6.2831853 + 0.5, latitude / 3.1415927 + 0.5);

            half3 map = SAMPLE_TEXTURE2D_LOD(_MapTex, sampler_MapTex, mapUV, 0).rgb;

            float3 light = normalize(_LightDir.xyz);
            float diffuse = saturate(dot(n, light));
            half shade = lerp(1.0, 0.3 + 0.7 * diffuse, _ShadeStrength);

            float3 halfway = normalize(light + float3(0, 0, -1));
            half spec = pow(saturate(dot(n, halfway)), 24.0) * _Highlight;

            half3 rgb = (map * shade + spec) * input.color.rgb;
            return half4(rgb, circleAlpha * input.color.a);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}