Shader "ResonanceStorm/PixelWaveDisplay"
{
    Properties
    {
        _MoodColor ("Wave Color", Color) = (0.20, 0.95, 1.0, 1.0)
        _Activity ("Chain Activity", Range(0, 1)) = 0
        _PixelCols ("Pixel Columns", Float) = 48
        _PixelRows ("Pixel Rows", Float) = 24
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

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                // Snap UV to chunky retro pixel grid matching the Zpix pixel font
                float2 grid = float2(_PixelCols, _PixelRows);
                float2 cell = floor(IN.uv * grid);
                float2 p = (cell + 0.5) / grid;

                float t = _Time.y;
                float speed = 2.6 + _Activity * 6.5;
                float env = sin(p.x * 3.14159265); // Smooth taper at left/right edges

                // Dual colliding harmonic waves for organic standing-wave interference
                float amp1 = (0.17 + _Activity * 0.22) * env;
                float amp2 = (0.11 + _Activity * 0.16) * env;
                float y1 = 0.50 + sin(p.x * 11.0 + t * speed) * amp1 + sin(p.x * 19.0 - t * speed * 1.45) * (amp1 * 0.35);
                float y2 = 0.50 + sin(p.x * 15.0 - t * speed * 1.25 + 1.8) * amp2;

                float pxStep = 1.0 / _PixelRows;
                float d1 = abs(p.y - y1);
                float d2 = abs(p.y - y2);

                float crest1 = step(d1, pxStep * 0.95);
                float glow1  = step(d1, pxStep * 2.1) * (1.0 - crest1) * 0.42;
                float crest2 = step(d2, pxStep * 0.85) * 0.55;

                // Subtle checkerboard pixel dither fill between wave1 and center line
                float checker = fmod(cell.x + cell.y, 2.0);
                float between = step(min(0.5, y1), p.y) * step(p.y, max(0.5, y1));
                float ditherFill = between * checker * 0.14;

                float intensity = saturate(crest1 + glow1 + crest2 + ditherFill);
                if (intensity < 0.01) discard;

                half3 col = lerp(_MoodColor.rgb, half3(1.0, 1.0, 1.0), crest1 * 0.45);
                float alpha = intensity * (0.36 + _Activity * 0.38);
                return half4(col * alpha, alpha);
            }
            ENDCG
        }
    }
}
