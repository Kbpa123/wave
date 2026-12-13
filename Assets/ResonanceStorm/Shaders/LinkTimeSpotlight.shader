Shader "ResonanceStorm/LinkTimeSpotlight"
{
    Properties
    {
        _FocusUV ("Focus Viewport UV", Vector) = (0.5, 0.5, 0, 0)
        _Aspect ("Viewport Aspect", Float) = 1.77778
        _Intensity ("Spotlight Intensity", Range(0, 1)) = 0
        _SnapProgress ("Reticle Snap (0..1)", Range(0, 1)) = 0
        _AccentColor ("Accent Color", Color) = (0.35, 0.96, 1.0, 1.0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" }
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
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv     : TEXCOORD0;
            };

            float4 _FocusUV;
            float _Aspect;
            float _Intensity;
            float _SnapProgress;
            half4 _AccentColor;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                if (_Intensity <= 0.004) discard;

                // Aspect-corrected vector from focal trigger point
                float2 delta = IN.uv - _FocusUV.xy;
                delta.x *= _Aspect;
                float d = length(delta);
                float ang = atan2(delta.y, delta.x);

                // 1. Peripheral dramatic dimming with a crystal-clear spotlight cutout around the trigger point
                float spotlightMask = smoothstep(0.16, 0.46, d);
                float dimAlpha = spotlightMask * 0.60 * _Intensity;
                half3 dimCol = half3(0.01, 0.015, 0.045);

                // 2. Slamming inward focus ring (contracts rapidly from 0.44 -> 0.165)
                float easeSnap = 1.0 - pow(1.0 - saturate(_SnapProgress), 3.0);
                float ringR = lerp(0.44, 0.165, easeSnap);
                float ringLine = smoothstep(0.0085, 0.0022, abs(d - ringR));

                // Secondary subtle outer echo ring
                float outerR = ringR + 0.036;
                float outerLine = smoothstep(0.0055, 0.0015, abs(d - outerR)) * 0.45;

                // 3. 4 sharp inward-pointing diagonal lock-on ticks at 45, 135, 225, 315 deg
                float diagFold = abs(abs(delta.x) - abs(delta.y));
                float tickLine = smoothstep(0.0065, 0.0018, diagFold);
                float tickRadial = step(ringR - 0.042, d) * step(d, ringR + 0.022);
                float ticks = tickLine * tickRadial;

                // 4. Subtle radial Zelda-style speed-lines / focus rays outside the spotlight
                float rayFreq = sin(ang * 24.0 + _Time.y * 2.5) * sin(ang * 16.0 - _Time.y * 1.8);
                float rays = pow(max(0.0, rayFreq), 5.0) * smoothstep(0.20, 0.55, d) * 0.34;

                // 5. Initial high-contrast flash right on the focus ring at entry
                float entryFlash = pow(saturate(1.0 - _SnapProgress * 1.6), 2.0) * smoothstep(0.28, 0.02, d) * 0.45;

                float accentAlpha = saturate((ringLine * 0.95 + outerLine + ticks * 0.95 + rays + entryFlash) * _Intensity);
                half3 accentCol = lerp(_AccentColor.rgb, half3(1.0, 1.0, 1.0), saturate(ringLine * 0.45 + entryFlash));

                // Composite dark peripheral veil + bright focal lock-on graphics
                float outAlpha = saturate(dimAlpha + accentAlpha * (1.0 - dimAlpha * 0.5));
                half3 outCol = lerp(dimCol, accentCol, saturate(accentAlpha / max(0.001, outAlpha)));

                return half4(outCol, outAlpha);
            }
            ENDCG
        }
    }
}
