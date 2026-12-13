namespace ResonanceStorm
{
    public enum NodeType
    {
        Normal = 0,         // White cross-star mote, 10 pts
        Prism = 1,          // Binary Cross-Orbit body, 25 pts, spawns secondary wave
        Amplifier = 2,      // Acoustic Resonance Ring, 15 pts, Multiplier +2x
        Singularity = 3,    // Purple spiral Black Hole, dual-wave clamp -> x2.5 Mult, +1 PULSE recharge, +2$, huge blast
        AegisCore = 4,      // Emerald Phase-Shield Core: 1st hit breaks shield (1.4s window), 2nd hit -> twin waves +4x +2$
        HarmonicVault = 5,  // Crimson-Gold 3-Hit Charge Vault: 3rd hit -> x2 Mult, +1 PULSE refund, +3$, 4.8u blast
        GravityBeacon = 6,  // Player Right-Click planted beacon: pulls nodes on deploy, waits for next wave -> 3.2u 1.8x blast

        // --- Tactical Obstacles & Quantum Gambling Nodes ---
        Nullifier = 7,      // Legacy anti-phase mine
        VolatileMine = 8,   // Legacy recoil mine
        EntropyParasite = 9,// Legacy parasite
        SchrodingerBox = 10 // v5.0 Dual-State Flickering Box (0.45s Gold x2+4 waves <-> Red absorb+4$)
    }
}
