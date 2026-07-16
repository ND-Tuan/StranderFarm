Shader "Custom/ClippingPlane"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}

        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0

        _CutColor ("Cut Color", Color) = (1,1,0,1)

        _PlanePosition ("Plane Position", Vector) = (0,0,0,0)
        _PlaneNormal ("Plane Normal", Vector) = (0,1,0,0)
        _Invert ("Invert", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        Cull Off

        CGPROGRAM

        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;

        fixed4 _Color;
        fixed4 _CutColor;

        half _Glossiness;
        half _Metallic;

        float3 _PlanePosition;
        float3 _PlaneNormal;
        float _Invert;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
            float3 viewDir;
            INTERNAL_DATA
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 normal = normalize(_PlaneNormal);

            if (_Invert > 0.5)
            {
                normal = -normal;
            }

            float distanceToPlane = dot(IN.worldPos - _PlanePosition, normal);

            clip(distanceToPlane);

            fixed4 texColor = tex2D(_MainTex, IN.uv_MainTex) * _Color;

            float facing = dot(normalize(IN.worldNormal), normalize(IN.viewDir));

            if (facing < 0)
            {
                o.Albedo = _CutColor.rgb;
            }
            else
            {
                o.Albedo = texColor.rgb;
            }

            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = texColor.a;
        }

        ENDCG
    }

    FallBack "Diffuse"
}