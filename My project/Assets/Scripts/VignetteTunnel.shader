Shader "UI/VignetteTunnel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (0, 0, 0, 1)
        _Radius ("Tunnel Radius", Range(0, 1.5)) = 0.8
        _Smoothness ("Tunnel Smoothness", Range(0.01, 1.5)) = 0.6
        _Darkness ("Overall Darkness", Range(0, 1)) = 0.0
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

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 screenPos : TEXCOORD1;
            };

            fixed4 _Color;
            float _Radius;
            float _Smoothness;
            float _Darkness;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                OUT.screenPos = v.texcoord - float2(0.5, 0.5);
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // Calculate distance from center (aspect-ratio corrected)
                float2 pos = IN.screenPos;
                pos.x *= (_ScreenParams.x / _ScreenParams.y);
                float dist = length(pos);

                // Smooth circular falloff from center outward
                float vignette = smoothstep(_Radius - _Smoothness * 0.5, _Radius + _Smoothness * 0.5, dist);
                
                // Combine with overall darkness
                float alpha = saturate(vignette * _Darkness);

                return fixed4(0.0, 0.0, 0.0, alpha);
            }
            ENDCG
        }
    }
}
