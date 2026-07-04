Shader "Custom/DoubleSidedStandardSpecular"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1)
        _MainTex("Albedo (RGB)", 2D) = "white" {}
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        _Glossiness("Smoothness", Range(0.0, 1.0)) = 0.5
        _GlossMapScale("Smoothness Factor", Range(0.0, 1.0)) = 1.0
        [Enum(Specular Alpha,0,Albedo Alpha,1)] _SmoothnessTextureChannel("Smoothness texture channel", Float) = 0

        _SpecColor("Specular", Color) = (0.2,0.2,0.2,1)
        _SpecGlossMap("Specular", 2D) = "white" {}

        [ToggleOff] _SpecularHighlights("Specular Highlights", Float) = 1.0
        [ToggleOff] _GlossyReflections("Glossy Reflections", Float) = 1.0

        _BumpScale("Scale", Float) = 1.0
        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}

        _Parallax("Height Scale", Range (0.005, 0.08)) = 0.02
        _ParallaxMap("Height Map", 2D) = "black" {}

        _OcclusionStrength("Strength", Range (0.0, 1.0)) = 1.0
        _OcclusionMap("Occlusion", 2D) = "white" {}

        _EmissionColor("Color", Color) = (0,0,0)
        _EmissionMap("Emission", 2D) = "white" {}

        _DetailMask("Detail Mask", 2D) = "white" {}

        _DetailAlbedoMap("Detail Albedo x2", 2D) = "grey" {}
        _DetailNormalMapScale("Scale", Float) = 1.0
        [Normal] _DetailNormalMap("Normal Map", 2D) = "bump" {}

        [Enum(UV0,0,UV1,1)] _UVSec("UV Set for secondary textures", Float) = 0

        [Enum(None,0,Front,1,Back,2)] _MirrorMode("Mirror Mode", Float) = 0

        // Blending state
        [HideInInspector] _Mode ("__mode", Float) = 0.0
        [HideInInspector] _SrcBlend ("__src", Float) = 1.0
        [HideInInspector] _DstBlend ("__dst", Float) = 0.0
        [HideInInspector] _ZWrite ("__zw", Float) = 1.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "PerformanceRating"="High" }
        LOD 300
        Cull Off // Disables backface culling, rendering both sides!

        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf StandardSpecular keepalpha fullforwardshadows addshadow vertex:vert

        sampler2D _MainTex;
        sampler2D _SpecGlossMap;
        sampler2D _BumpMap;
        sampler2D _OcclusionMap;
        sampler2D _EmissionMap;
        
        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 customVec1;
            float3 viewDir;
            INTERNAL_DATA
        };

        half _Glossiness;
        half _GlossMapScale;
        half _BumpScale;
        half _OcclusionStrength;
        fixed4 _Color;
        fixed4 _EmissionColor;
        float _MirrorMode;

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.customVec1 = v.normal;
        }

        void surf (Input IN, inout SurfaceOutputStandardSpecular o)
        {
            float2 uv = IN.uv_MainTex;

            // Determine if this is the inside cover based on object-space normal Y component
            // For the inside cover, customVec1.y is negative.
            // For the outside cover, customVec1.y is positive.
            float facingVal = IN.customVec1.y;

            if (_MirrorMode == 1.0) // Front Cover
            {
                if (facingVal < 0.0)
                {
                    // Inside cover: Mirror the UV X coordinate to put the crease near the spine and hide the emblem (maps [0.5, 1.0] -> [0.0, 0.5] mirrored)
                    uv.x = 1.0 - uv.x;
                }
            }
            else if (_MirrorMode == 2.0) // Back Cover
            {
                // Always mirror the UV X coordinate to put the crease near the spine (maps [0.0, 0.5] -> [0.0, 0.5] mirrored)
                uv.x = 0.5 - uv.x;
            }
            else // None or default fallback
            {
                if (facingVal < 0.0)
                {
                    uv.x = uv.x > 0.5 ? uv.x - 0.5 : uv.x;
                }
            }

            // Albedo (Color)
            fixed4 c = tex2D (_MainTex, uv) * _Color;
            o.Albedo = c.rgb;

            // Specular & Smoothness
            fixed4 specGloss = tex2D (_SpecGlossMap, uv);
            o.Specular = specGloss.rgb * _SpecColor.rgb;
            o.Smoothness = specGloss.a * _Glossiness * _GlossMapScale;

            // Normal Map
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_BumpMap), _BumpScale);
            float3 worldNormal = WorldNormalVector(IN, o.Normal);
            if (dot(worldNormal, IN.viewDir) < 0.0)
            {
                o.Normal = -o.Normal;
            }

            // Occlusion Map
            half occ = tex2D(_OcclusionMap, uv).g;
            o.Occlusion = lerp(1.0, occ, _OcclusionStrength);

            // Emission Map
            o.Emission = tex2D(_EmissionMap, uv).rgb * _EmissionColor.rgb;

            o.Alpha = c.a;
        }
        ENDCG
    }

    FallBack "VertexLit"
}
