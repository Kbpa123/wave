using System;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Global decoupled event bus for waves, nodes, mods, bosses, consumables, and UI feedback.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<WaveInstance> OnWaveSpawned;
        public static event Action<Vector2, WaveInstance, WaveInstance> OnWaveIntersect;
        public static event Action<NodeController, WaveInstance> OnNodeHit;
        public static event Action<NodeController, double, float> OnNodeDestroyed;
        public static event Action<WaveInstance> OnWaveFaded;

        // UI & Progression events (double scores for Endless Mode scientific notation!)
        public static event Action<double, double> OnScoreChanged;              // currentScore, targetScore
        public static event Action<float> OnMultiplierChanged;                  // currentMultiplier
        public static event Action<int, int> OnClicksChanged;                   // clicksRemaining, maxClicks
        public static event Action<int> OnCoinsChanged;                         // totalCoins
        public static event Action<int> OnRoundStarted;                         // roundNumber
        public static event Action OnModsChanged;
        public static event Action<string> OnModTriggered;                      // modId
        public static event Action<string, Vector2, Color> OnModTriggeredAt;    // modId, worldPos, accentColor
        public static event Action<string> OnModHovered;                        // modId or null on exit
        public static event Action OnTargetCleared;                             // fired once per round when score >= target
        public static event Action<BossAnomalyType, bool> OnBossAnomalyUpdated; // anomaly, isActiveThisRound
        public static event Action<BossArchetype, bool, double> OnBossArchetypeUpdated; // actBoss, isBossRound, bossMaxShield
        public static event Action OnConsumablesChanged;

        public static void RaiseWaveSpawned(WaveInstance wave) => OnWaveSpawned?.Invoke(wave);
        public static void RaiseWaveIntersect(Vector2 point, WaveInstance a, WaveInstance b) => OnWaveIntersect?.Invoke(point, a, b);
        public static void RaiseNodeHit(NodeController node, WaveInstance wave) => OnNodeHit?.Invoke(node, wave);
        public static void RaiseNodeDestroyed(NodeController node, double scoreGained, float multiplier) => OnNodeDestroyed?.Invoke(node, scoreGained, multiplier);
        public static void RaiseWaveFaded(WaveInstance wave) => OnWaveFaded?.Invoke(wave);

        public static void RaiseScoreChanged(double current, double target) => OnScoreChanged?.Invoke(current, target);
        public static void RaiseMultiplierChanged(float mult) => OnMultiplierChanged?.Invoke(mult);
        public static void RaiseClicksChanged(int remaining, int max) => OnClicksChanged?.Invoke(remaining, max);
        public static void RaiseCoinsChanged(int coins) => OnCoinsChanged?.Invoke(coins);
        public static void RaiseRoundStarted(int round) => OnRoundStarted?.Invoke(round);
        public static void RaiseModsChanged() => OnModsChanged?.Invoke();
        public static void RaiseModTriggered(string modId) => OnModTriggered?.Invoke(modId);
        public static void RaiseModTriggeredAt(string modId, Vector2 worldPos, Color accentColor)
        {
            OnModTriggered?.Invoke(modId);
            OnModTriggeredAt?.Invoke(modId, worldPos, accentColor);
        }

        public static void RaiseModHovered(string modId) => OnModHovered?.Invoke(modId);
        public static void RaiseTargetCleared() => OnTargetCleared?.Invoke();
        public static void RaiseBossAnomalyUpdated(BossAnomalyType anomaly, bool isActiveThisRound) => OnBossAnomalyUpdated?.Invoke(anomaly, isActiveThisRound);
        public static void RaiseBossArchetypeUpdated(BossArchetype boss, bool isBossRound, double shieldHp) => OnBossArchetypeUpdated?.Invoke(boss, isBossRound, shieldHp);
        public static void RaiseConsumablesChanged() => OnConsumablesChanged?.Invoke();

        public static void ClearAll()
        {
            OnWaveSpawned = null;
            OnWaveIntersect = null;
            OnNodeHit = null;
            OnNodeDestroyed = null;
            OnWaveFaded = null;
            OnScoreChanged = null;
            OnMultiplierChanged = null;
            OnClicksChanged = null;
            OnCoinsChanged = null;
            OnRoundStarted = null;
            OnModsChanged = null;
            OnModTriggered = null;
            OnModTriggeredAt = null;
            OnModHovered = null;
            OnTargetCleared = null;
            OnBossAnomalyUpdated = null;
            OnBossArchetypeUpdated = null;
            OnConsumablesChanged = null;
        }
    }
}
