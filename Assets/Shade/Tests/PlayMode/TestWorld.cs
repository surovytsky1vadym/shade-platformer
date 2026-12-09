using System.Collections.Generic;
using Shade.Core;
using Shade.Enemies;
using Shade.Player;
using UnityEngine;

namespace Shade.Tests
{
    /// <summary>Builds tiny physics worlds (boxes, a player, enemies) for tests and cleans them up.</summary>
    public class TestWorld
    {
        private readonly List<Object> _created = new List<Object>();

        public GameObject Box(Vector2 center, Vector2 size)
        {
            var go = new GameObject("Box") { layer = LayerMask.NameToLayer(Layers.Solid) };
            go.transform.position = center;
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = size;
            _created.Add(go);
            return go;
        }

        public (PlayerController player, ScriptedInput input) Player(Vector2 feet, PlayerMovementConfig config = null)
        {
            config ??= ScriptableObject.CreateInstance<PlayerMovementConfig>();
            var go = new GameObject("TestPlayer") { layer = LayerMask.NameToLayer(Layers.Player) };
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<Rigidbody2D>();
            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.6f, 1.2f);
            col.offset = new Vector2(0f, 0.62f);
            col.sharedMaterial = new PhysicsMaterial2D { friction = 0f };
            var input = go.AddComponent<ScriptedInput>();
            var pc = go.AddComponent<PlayerController>();
            typeof(PlayerController).GetField("config", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(pc, config);
            go.SetActive(true);
            _created.Add(go);
            return (pc, input);
        }

        public T Enemy<T>(Vector2 feet, Vector2 colliderSize, EnemyConfig config = null) where T : BaseEnemy
        {
            config ??= ScriptableObject.CreateInstance<EnemyConfig>();
            var go = new GameObject(typeof(T).Name) { layer = LayerMask.NameToLayer(Layers.Enemy) };
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<Rigidbody2D>();
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = colliderSize;
            bc.offset = new Vector2(0f, colliderSize.y * 0.5f);
            var enemy = go.AddComponent<T>();
            typeof(BaseEnemy).GetField("config", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(enemy, config);
            go.SetActive(true);
            _created.Add(go);
            return enemy;
        }

        public void Dispose()
        {
            foreach (Object o in _created)
                if (o != null) Object.Destroy(o);
            _created.Clear();
        }
    }
}
