Shader "Custom/MonsterPulsingRimOutline"
{
    Properties
    {
        _GlowColor ("Glow Color", Color) = (1.0, 0.08, 0.08, 1.0)
        _GlowIntensity ("Glow Intensity", Range(0, 5)) = 1.2
        _RimPower ("Rim Sharpness", Range(0.5, 8.0)) = 2.8
        _InnerAlpha ("Inner Mesh Visibility", Range(0.0, 1.0)) = 0.05
    }

    SubShader
    {
        Tags 
        { 
            "Queue"="Transparent+100" 
            "RenderType"="Transparent" 
            "IgnoreProjector"="True"
        }

        LOD 100
        Cull Back
        ZWrite Off
        Blend One One // Additive glowing rim for eerie silhouette in pitch black

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            fixed4 _GlowColor;
            float _GlowIntensity;
            float _RimPower;
            float _InnerAlpha;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = normalize(_WorldSpaceCameraPos - worldPos);

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 normal = normalize(i.normal);
                float3 viewDir = normalize(i.viewDir);

                // Calculate Fresnel edge/rim
                float nDotV = saturate(dot(normal, viewDir));
                float rim = 1.0 - nDotV;
                float rimFactor = pow(rim, _RimPower);

                // Final color with inner subtle fill
                float finalFactor = saturate(rimFactor + _InnerAlpha);
                fixed4 col = _GlowColor * (finalFactor * _GlowIntensity);

                return col;
            }
            ENDCG
        }
    }
    FallBack "Transparent/VertexLit"
}
