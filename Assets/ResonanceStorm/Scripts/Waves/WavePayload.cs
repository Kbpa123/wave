using System;
using UnityEngine;

namespace ResonanceStorm
{
    [Flags]
    public enum WaveTag
    {
        None = 0,
        SplitOnIntersect = 1 << 0,
        GravityPull = 1 << 1,
        QuantumTunnel = 1 << 2,
        Secondary = 1 << 3,
        ResonanceShock = 1 << 4,
        SingularityBlast = 1 << 5,
        MicroWave = 1 << 6,           // Explicitly marks micro-waves (e.g. High-Freq Fragmenter) so Planck Shear still triggers even with Weave!
        DualWavefront = 1 << 7,       // Chain Singularity: detonates other black holes in a single hit!
        NonDestructivePhase = 1 << 8, // v5.1 Phase Interferometer: passes through nodes without detonating (only Resonance shocks detonate!)
        ArmorPiercing = 1 << 9,       // v5.1 Optic Multiplier / Phase Laser: ignores Threshold Shields!
        SquareWave = 1 << 10          // Advanced Main Weapon 【方波矩阵】: Chebyshev square-front expansion!
    }

    /// <summary>
    /// Modifiable physical data packet carried by every expanding wave.
    /// </summary>
    [Serializable]
    public struct WavePayload
    {
        public Vector2 origin;
        public float currentRadius;
        public float maxRadius;
        public float speed;
        public float powerMultiplier;
        public int remainingBounces;
        public WaveTag flags;
        public int recursionDepth;
        public float hitThickness;
        public Color color;

        public static WavePayload CreatePrimary(Vector2 origin)
        {
            return new WavePayload
            {
                origin = origin,
                currentRadius = 0.12f,
                maxRadius = 3.30f, // 0 Meta: humble 3.30u; Max Meta (+40%): glorious 4.62u!
                speed = 6.1f,
                powerMultiplier = 1f,
                remainingBounces = 0,
                flags = WaveTag.None,
                recursionDepth = 0,
                hitThickness = 0.34f,
                color = new Color(0.28f, 0.92f, 1.35f, 1f) // HDR cyan for Bloom
            };
        }

        public static WavePayload CreatePrismSecondary(Vector2 origin, float baseMaxRadius, int depth)
        {
            return new WavePayload
            {
                origin = origin,
                currentRadius = 0.12f,
                maxRadius = baseMaxRadius * 0.52f,
                speed = 6.6f,
                powerMultiplier = 1f,
                remainingBounces = 0,
                flags = WaveTag.Secondary,
                recursionDepth = depth,
                hitThickness = 0.30f,
                color = new Color(0.20f, 1.25f, 1.15f, 1f)
            };
        }

        public static WavePayload CreateResonanceShock(Vector2 origin, int depth)
        {
            return new WavePayload
            {
                origin = origin,
                currentRadius = 0.10f,
                maxRadius = 1.45f, // Modest base interference shock until upgraded!
                speed = 8.2f,
                powerMultiplier = 1.10f,
                remainingBounces = 0,
                flags = WaveTag.Secondary | WaveTag.ResonanceShock,
                recursionDepth = depth,
                hitThickness = 0.32f,
                color = new Color(1.45f, 1.15f, 0.25f, 1f) // HDR Gold
            };
        }

        public static WavePayload CreateSingularityBlast(Vector2 origin)
        {
            return new WavePayload
            {
                origin = origin,
                currentRadius = 0.20f,
                maxRadius = 6.8f,
                speed = 9.8f,
                powerMultiplier = 2.8f,
                remainingBounces = 0,
                flags = WaveTag.Secondary | WaveTag.SingularityBlast,
                recursionDepth = 1,
                hitThickness = 0.48f,
                color = new Color(1.45f, 0.25f, 1.45f, 1f) // HDR Magenta
            };
        }

        public static WavePayload CreateVaultBlast(Vector2 origin)
        {
            return new WavePayload
            {
                origin = origin,
                currentRadius = 0.16f,
                maxRadius = 4.8f,
                speed = 9.0f,
                powerMultiplier = 2.2f,
                remainingBounces = 0,
                flags = WaveTag.Secondary | WaveTag.ResonanceShock,
                recursionDepth = 1,
                hitThickness = 0.42f,
                color = new Color(1.45f, 0.72f, 0.20f, 1f) // Blazing Crimson-Gold
            };
        }

        /// <summary>Right-Click Gravity Beacon triggered overload shockwave (2.25u, 1.5x power).</summary>
        public static WavePayload CreateBeaconOverload(Vector2 origin)
        {
            return new WavePayload
            {
                origin = origin,
                currentRadius = 0.14f,
                maxRadius = 2.25f,
                speed = 7.8f,
                powerMultiplier = 1.5f,
                remainingBounces = 0,
                flags = WaveTag.Secondary | WaveTag.GravityPull,
                recursionDepth = 1,
                hitThickness = 0.34f,
                color = new Color(0.78f, 0.38f, 1.45f, 1f) // Vibrant Neon Violet-Cyan
            };
        }
    }
}
