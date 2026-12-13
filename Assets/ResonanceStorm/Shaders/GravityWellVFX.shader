Shader "ResonanceStorm/GravityWellVFX"
{
    Properties
    {
        _Progress ("Collapse Progress (0..1)", Range(0, 1)) = 0
        _Tint ("Gravity Tint", Color) = (0.78, 0.26, 1.0, 1.0)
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

            float _Progress;
            half4 _Tint;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float2 p = (IN.uv - 0.5) * 2.0; // -1..1
                float d = length(p);
                if (d > 1.0) discard;

                float t = _Time.y;
                float ang = atan2(p.y, p.x);

                // Contracting outer gravity boundary ring (shrinks smoothly from 0.96 -> 0.22)
                float boundR = lerp(0.96, 0.22, _Progress * _Progress);
                float ringDelta = abs(d - boundR);
                float outerRing = smoothstep(0.032, 0.005, ringDelta);

                // Secondary subtle inner harmonic contraction ring
                float innerR = boundR * 0.62;
                float innerRing = smoothstep(0.024, 0.004, abs(d - innerR)) * 0.45;

                // Translucent dark-violet gravitational lens field (leaves center clear so nodes are never obscured!)
                float insideField = smoothstep(boundR + 0.02, boundR - 0.08, d);
                float hollowCenter = smoothstep(0.08, 0.35, d);
                float spiral = pow(max(0.0, sin(ang * 4.0 + d * 10.0 - t * 9.0)), 3.0);
                float fieldGlow = insideField * hollowCenter * (0.14 + spiral * 0.22);

                // Bright pinpoint singularity focus at the very center near end of charge
                float centerPin = smoothstep(0.14, 0.02, d) * (0.35 + _Progress * 0.65);

                float alpha = saturate(outerRing * 0.92 + innerRing + fieldGlow + centerPin * 0.65);
                if (alpha < 0.01) discard;

                half3 col = lerp(_Tint.rgb, half3(1.0, 0.88, 1.0), saturate(outerRing * 0.55 + centerPin * 0.7));
                return half4(col * alpha, alpha);
            }
            ENDCG
        }
    }
}
