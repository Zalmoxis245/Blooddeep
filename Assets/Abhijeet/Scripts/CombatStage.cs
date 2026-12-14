using System;
using UnityEngine;

namespace Blooddeep.Combat
{
    // Scene objects own their sprites, components and transforms.
    [Serializable]
    public sealed class CombatStage
    {
        public SpriteRenderer Player;
        public SpriteRenderer Enemy;
        public Texture2D PlayerStride;
        public Texture2D PlayerSlash;
    }
}
