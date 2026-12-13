Shader "ResonanceStorm/PixelLightningArc"
{
    Properties
    {
        _MoodColor ("Arc Color", Color) = (0.22, 0.96, 1.0, 1.0)
        _Activity ("Chain Activity", Range(0, 1)) = 0
        _PixelCols ("Pixel Columns", Float) = 64
        _PixelRows ("Pixel Rows", Float) = 14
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

            half4 _MoodColor;
            float _Activity;
            float _PixelCols;
            float _PixelRows;

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            float noise1D(float x)
            {
                float i = floor(x);
                float f = frac(x);
                float u = f * f * (3.0 - 2.0 * f);
                return lerp(hash11(i), hash11(i + 1.0), u) * 2.0 - 1.0;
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
                float2 grid = float2(_PixelCols, _PixelRows);
                float2 cell = floor(IN.uv * grid);
                float2 p = (cell + 0.5) / grid;

                // 24Hz stepped animation time for crisp energetic pixel-art lightning feel
                float t = floor(_Time.y * (18.0 + _Activity * 14.0)) * 0.08;
                float env = sin(p.x * 3.14159265);

                // Two jagged intertwining electric pixel arcs
                float amp = (0.18 + _Activity * 0.28) * env;
                float n1 = noise1D(p.x * 9.0 + t * 4.5) * 0.65 + noise1D(p.x * 22.0 - t * 9.0) * 0.35;
                float n2 = noise1D(p.x * 11.0 - t * 5.2 + 13.7) * 0.6 + noise1D(p.x * 26.0 + t * 8.1) * 0.4;

                float arc1Y = 0.5 + n1 * amp;
                float arc2Y = 0.5 + n2 * (amp * 0.78);

                float pxY = 1.0 / _PixelRows;
                float d1 = abs(p.y - arc1Y);
                float d2 = abs(p.y - arc2Y);

                float core1 = step(d1, pxY * 0.85);
                float halo1 = step(d1, pxY * 1.9) * (1.0 - core1) * 0.42;
                float core2 = step(d2, pxY * 0.80) * 0.65;

                // Bright electrode caps at left & right ends
                float endCap = (step(p.x, 0.05) + step(0.95, p.x)) * step(abs(p.y - 0.5), 0.18) * 0.85;

                float intensity = saturate(core1 + halo1 + core2 + endCap);
                if (intensity < 0.01) discard;

                half3 col = lerp(_MoodColor.rgb, half3(1.0, 1.0, 1.0), saturate(core1 * 0.65 + endCap * 0.4));
                float alpha = intensity * (0.58 + _Activity * 0.42);
                return half4(col * alpha, alpha);
            }
            ENDCG
        }
    }
}
