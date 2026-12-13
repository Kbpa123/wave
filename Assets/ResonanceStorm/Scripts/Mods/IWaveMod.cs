using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Interface for all Base Physics Cards (Mk.I -> Mk.II -> Mk.III)
    /// and Legendary Evolution Artifacts (synthesized from 2 max-level Mk.III base cards).
    /// </summary>
    public interface IWaveMod
    {
        string Id { get; }
        string DisplayName { get; }
        string ShortTag { get; }
        string Description { get; }
        string RecipeHint { get; }
        int Cost { get; }
        Color AccentColor { get; }

        /// <summary>Upgrade tier: 1 = Mk.I, 2 = Mk.II, 3 = Mk.III (or 4 = Legendary Evolution Artifact).</summary>
        int Tier { get; set; }
        bool IsEvolution { get; }
        bool IsMainWeapon { get; }
        bool IsAdvancedWeapon { get; }
        bool HasAntimatterCoating { get; set; }
        bool IsDecohered { get; set; }
        string RecipeModA { get; }
        string RecipeModB { get; }

        void Attach();
        void Detach();
    }

    public abstract class WaveModBase : IWaveMod
    {
        public abstract string Id { get; }
        public abstract string DisplayName { get; }
        public abstract string ShortTag { get; }
        public abstract int Cost { get; }
        public abstract Color AccentColor { get; }
        public abstract string Description { get; }

        public virtual string RecipeHint => "";
        public virtual bool IsEvolution => false;
        public virtual bool IsMainWeapon => false;
        public virtual bool IsAdvancedWeapon => false;
        public virtual string RecipeModA => null;
        public virtual string RecipeModB => null;

        public int Tier { get; set; } = 1;
        public bool HasAntimatterCoating { get; set; }
        public bool IsDecohered { get; set; }

        public virtual void Attach() { }
        public virtual void Detach() { }

        public static string GetTierLabel(int tier, bool isEvolution = false)
        {
            if (isEvolution) return "★神器";
            int lv = Mathf.Clamp(tier, 1, ModManager.MaxBaseTier);
            return lv >= ModManager.MaxBaseTier ? "Lv.10★" : $"Lv.{lv}";
        }
    }
}
