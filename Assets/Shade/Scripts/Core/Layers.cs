using UnityEngine;

namespace Shade.Core
{
    /// <summary>Project-wide layer names. Created by the editor setup (Shade ▸ Setup Project).</summary>
    public static class Layers
    {
        public const string Solid = "Solid";
        public const string Player = "Player";
        public const string Enemy = "Enemy";
        public const string Hazard = "Hazard";

        public static int SolidMask => LayerMask.GetMask(Solid);
        public static int EnemyMask => LayerMask.GetMask(Enemy);
        public static int HazardMask => LayerMask.GetMask(Hazard);
    }
}
