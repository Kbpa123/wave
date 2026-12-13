Shader "ResonanceStorm/PolarRadarPulse"
{
    Properties
    {
        [PerRendererData] _MainTex ("Radar Texture", 2D) = "white" {}
        _Color ("Base Tint", Color) = (0.28, 0.85, 1.0, 0.14)
        _MoodColor ("Mood Highlight", Color) = (0.25, 0.96, 1.0, 1.0)
        _SweepSpeed ("Sonar Sweep Speed", Float) = 0.45
        _Wave0 ("Wave 0 (xy=pos, z=r, w=str)", Vector) = (0,0,0,0)
        _Wave1 ("Wave 1 (xy=pos, z=r, w=str)", Vector) = (0,0,0,0)
        _Wave2 ("Wave 2 (xy=pos, z=r, w=str)", Vector) = (0,0,0,0)
        _Wave3 ("Wave 3 (xy=pos, z=r, w=str)", Vector) = (0,0,0,0)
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
        Blend SrcAlpha One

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
                float2 worldXY  : TEXCOORD1;
            };

            sampler2D _MainTex;
            half4 _Color;
            half4 _MoodColor;
            float _SweepSpeed;
            float4 _Wave0;
            float4 _Wave1;
            float4 _Wave2;
            float4 _Wave3;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.texcoord;
                OUT.color = IN.color * _Color;
                OUT.worldXY = mul(unity_ObjectToWorld, IN.vertex).xy;
                return OUT;
            }

            void AccumulateWave(float2 worldXY, float4 w, inout float2 uvPush, inout float ignite)
            {
                if (w.w <= 0.001) return;
                float2 d = worldXY - w.xy;
                float dist = length(d);
                float delta = abs(dist - w.z);
                float band = 1.05;
                if (delta < band && dist > 0.05)
                {
                    float falloff = 1.0 - (delta / band);
                    falloff = falloff * falloff;
                    float2 dir = d / dist;
                    uvPush -= dir * (falloff * w.w * 0.016);
                    ignite = max(ignite, falloff * w.w);
                }
            }

            half4 frag(v2f IN) : SV_Target
            {
                float2 uvPush = float2(0, 0);
                float ignite = 0.0;

                AccumulateWave(IN.worldXY, _Wave0, uvPush, ignite);
                AccumulateWave(IN.worldXY, _Wave1, uvPush, ignite);
                AccumulateWave(IN.worldXY, _Wave2, uvPush, ignite);
                AccumulateWave(IN.worldXY, _Wave3, uvPush, ignite);

                float2 warpedUV = IN.uv + uvPush;
                half4 tex = tex2D(_MainTex, warpedUV);
                if (tex.a < 0.01) discard;

                // Subtle rotating sonar sweep highlight wedge
                float2 centered = IN.uv - 0.5;
                float ang = atan2(centered.y, centered.x); // -pi..pi
                float sweepAngle = frac(_Time.y * _SweepSpeed) * 6.2831853 - 3.1415926;
                float angDiff = frac((sweepAngle - ang) / 6.2831853);
                float sweepGlow = pow(saturate(1.0 - angDiff * 3.8), 2.5) * 0.16;

                float baseAlpha = IN.color.a + sweepGlow;
                float finalAlpha = saturate(baseAlpha + ignite * 0.78) * tex.a;

                half3 baseRgb = tex.rgb * IN.color.rgb;
                half3 litRgb = tex.rgb * _MoodColor.rgb * 1.65;
                half3 col = lerp(baseRgb, litRgb, saturate(ignite + sweepGlow * 2.2));

                return half4(col * finalAlpha, finalAlpha);
            }
            ENDCG
        }
    }
}
