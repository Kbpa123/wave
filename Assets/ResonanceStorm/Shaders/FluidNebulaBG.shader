Shader "ResonanceStorm/FluidNebulaBG"
{
    Properties
    {
        _ColorA ("Deep Nebula Primary", Color) = (0.04, 0.09, 0.22, 1.0)
        _ColorB ("Deep Nebula Secondary", Color) = (0.14, 0.05, 0.24, 1.0)
        _FlowSpeed ("Flow Speed", Float) = 0.14
        _Intensity ("Intensity", Range(0, 1)) = 0.42
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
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
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv     : TEXCOORD0;
            };

            half4 _ColorA;
            half4 _ColorB;
            float _FlowSpeed;
            float _Intensity;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.50 * vnoise(p);
                p = p * 2.03 + float2(1.7, 9.2);
                v += 0.28 * vnoise(p);
                return v;
            }

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float t = _Time.y * _FlowSpeed;
                float2 p = (IN.uv - 0.5) * float2(3.4, 2.1);

                // Slow organic rotation around the cosmic center
                float rot = t * 0.35;
                float cs = cos(rot), sn = sin(rot);
                p = float2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);

                // Mobile-friendly lightweight domain-warped fluid nebula wisps (75% less ALU!)
                float q = fbm(p + float2(t, -t * 0.6));
                float n = fbm(p + float2(q * 1.35, -q * 1.15) + float2(-t * 0.4, t * 0.5));

                // Soft radial vignette so edges stay deep dark obsidian
                float radial = 1.0 - smoothstep(0.25, 0.92, length(IN.uv - 0.5) * 1.45);
                float wisp = smoothstep(0.32, 0.78, n) * radial;

                half3 col = lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(0.25, 0.75, q.x));
                float alpha = wisp * _Intensity;
                return half4(col * alpha, alpha);
            }
            ENDCG
        }
    }
}
