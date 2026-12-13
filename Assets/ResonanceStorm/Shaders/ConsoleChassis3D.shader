Shader "ResonanceStorm/ConsoleChassis3D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Activity ("Chain Activity", Range(0, 1)) = 0
        _MousePos ("Normalized Mouse", Vector) = (0.5, 0.5, 0, 0)
        _MoodColor ("Mood Accent", Color) = (0.2, 0.95, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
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
                half4  color    : COLOR;
                float2 uv       : TEXCOORD0;
            };

            sampler2D _MainTex;
            half4 _Color;
            float _Activity;
            float4 _MousePos;
            half4 _MoodColor;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 c = tex2D(_MainTex, IN.uv) * IN.color;
                if (c.a < 0.01) discard;

                float t = _Time.y;
                float2 uv = IN.uv;

                // Perceptual sRGB conversion for accurate built-in LED detection under Linear URP
                float3 srgb = pow(max(c.rgb, 0.0001), 1.0 / 2.2);

                float cyanLed = saturate((srgb.b - srgb.r) * 3.0) * smoothstep(0.32, 0.52, srgb.g);
                float amberLed = saturate((srgb.r - srgb.b) * 2.8) * smoothstep(0.25, 0.45, srgb.g) * smoothstep(0.35, 0.55, srgb.r);

                float zoneSeed = floor(uv.y * 10.0) * 1.9;
                float cyanBlink = 0.25 + 1.35 * pow(abs(sin(t * (2.4 + _Activity * 7.0) + zoneSeed)), 1.5);
                float amberBlink = 0.18 + 1.45 * step(0.42, frac(t * (0.85 + _Activity * 3.0) + uv.y * 2.7));

                c.rgb = lerp(c.rgb, c.rgb * 0.28 + _MoodColor.rgb * (cyanBlink * (0.55 + _Activity * 0.85)), cyanLed);
                c.rgb = lerp(c.rgb, c.rgb * 0.25 + half3(1.0, 0.55, 0.10) * (amberBlink * (0.65 + _Activity * 0.85)), amberLed);

                return c;
            }
            ENDCG
        }
    }
}
