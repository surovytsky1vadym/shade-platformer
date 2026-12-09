using System;
using System.Collections.Generic;
using Shade.Core;
using Shade.Enemies;
using Shade.Level;
using Shade.Player;
using UnityEditor;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>
    /// Builds config assets and prefabs from code so the whole setup is reproducible.
    /// Config assets are created once and then left alone (tuning done in the Inspector is kept).
    /// </summary>
    public static class PrefabFactory
    {
        public const string ArtDir = "Assets/Shade/Art/";
        public const string PrefabDir = "Assets/Shade/Prefabs/";
        public const string ConfigDir = "Assets/Shade/Config/";

        /// <summary>
        /// Extension point: other editor modules register here (from an [InitializeOnLoad] class)
        /// to add components/children to a prefab before it is saved. Arguments: prefab name, root.
        /// </summary>
        public static readonly List<Action<string, GameObject>> PrefabHooks = new List<Action<string, GameObject>>();

        /// <summary>Extension point for modules that build extra prefabs (hazards, FX, UI).</summary>
        public static readonly List<Action> ExtraBuilders = new List<Action>();

        [MenuItem("Shade/Rebuild Prefabs")]
        public static void BuildAll()
        {
            AssetDatabase.Refresh();
            BuildPlayer();
            BuildEnemy<PatrolEnemy>("Ashigaru", "EnemyConfig_Ashigaru", c => { c.patrolSpeed = 2.0f; c.frontArmored = true; },
                col: Box(new Vector2(0.7f, 1.3f), new Vector2(0f, 0.66f)));
            BuildEnemy<ChargerEnemy>("Boar", "EnemyConfig_Boar", c => { c.patrolSpeed = 2.4f; c.detectRange = 8f; c.detectHeight = 1.4f; c.frontArmored = true; },
                col: Box(new Vector2(1.3f, 0.75f), new Vector2(0f, 0.42f)));
            BuildEnemy<JumperEnemy>("Toad", "EnemyConfig_Toad", c => { c.patrolSpeed = 1.6f; c.detectRange = 6f; c.detectHeight = 1.2f; },
                col: Box(new Vector2(0.9f, 0.6f), new Vector2(0f, 0.34f)));
            BuildEnemy<FlyerEnemy>("Crow", "EnemyConfig_Crow", c => { c.detectRange = 6.5f; c.acceleration = 18f; },
                col: go =>
                {
                    var cc = go.AddComponent<CircleCollider2D>();
                    cc.radius = 0.35f;
                    cc.offset = new Vector2(0f, 0.7f);
                });
            BuildProps();
            foreach (Action build in ExtraBuilders) build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Shade] Prefabs rebuilt.");
        }

        // ---- helpers -------------------------------------------------------------------------

        public static Sprite Sprite(string relPath)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + relPath + ".png");
            if (s == null) throw new Exception("Missing sprite: " + relPath);
            return s;
        }

        public static T Config<T>(string name, Action<T> init = null) where T : ScriptableObject
        {
            string path = ConfigDir + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static PhysicsMaterial2D NoFriction()
        {
            string path = ConfigDir + "NoFriction.physicsMaterial2D";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (m != null) return m;
            m = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static void SetField(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static GameObject Save(GameObject go, string name)
        {
            foreach (Action<string, GameObject> hook in PrefabHooks) hook(name, go);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        public static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + name + ".prefab");

        private static Action<GameObject> Box(Vector2 size, Vector2 offset) => go =>
        {
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = size;
            bc.offset = offset;
        };

        public static SpriteRenderer AddVisual(GameObject root, Sprite sprite, int order, string name = "Visual")
        {
            var v = new GameObject(name);
            v.transform.SetParent(root.transform, false);
            var sr = v.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        // ---- player --------------------------------------------------------------------------

        private static void BuildPlayer()
        {
            var config = Config<PlayerMovementConfig>("PlayerMovementConfig");

            var go = new GameObject("Player") { layer = LayerMask.NameToLayer(Layers.Player), tag = "Player" };
            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.6f, 1.2f);
            col.offset = new Vector2(0f, 0.62f);
            col.sharedMaterial = NoFriction();

            go.AddComponent<KeyboardInputSource>();
            var pc = go.AddComponent<PlayerController>();
            SetField(pc, "config", config);
            var so = new SerializedObject(pc);
            so.FindProperty("solidMask").intValue = Layers.SolidMask;
            so.ApplyModifiedPropertiesWithoutUndo();

            go.AddComponent<PlayerContactSensor>();
            go.AddComponent<PlayerReactions>();
            go.AddComponent<PlayerCombat>();
            go.AddComponent<Shade.Presentation.CombatFx>();

            SpriteRenderer sr = AddVisual(go, Sprite("Characters/Player/idle_0"), 10);
            var visual = go.AddComponent<PlayerVisual>();
            visual.player = pc;
            visual.visual = sr.transform;

            Save(go, "Player");
        }

        // ---- enemies -------------------------------------------------------------------------

        private static void BuildEnemy<T>(string name, string configName, Action<EnemyConfig> init, Action<GameObject> col)
            where T : BaseEnemy
        {
            var config = Config(configName, init);
            var go = new GameObject(name) { layer = LayerMask.NameToLayer(Layers.Enemy) };
            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            col(go);
            go.GetComponent<Collider2D>().sharedMaterial = NoFriction();
            var enemy = go.AddComponent<T>();
            SetField(enemy, "config", config);

            SpriteRenderer sr = AddVisual(go, Sprite($"Characters/{name}/" + (name == "Crow" ? "fly_0" : name == "Boar" || name == "Ashigaru" ? "walk_0" : "idle_0")), 5);
            var visual = go.AddComponent<EnemyVisual>();
            visual.enemy = enemy;
            visual.visual = sr.transform;
            Save(go, name);
        }

        // ---- level props ---------------------------------------------------------------------

        private static void BuildProps()
        {
            // Checkpoint lantern
            var cp = new GameObject("Checkpoint");
            var cpCol = cp.AddComponent<BoxCollider2D>();
            cpCol.isTrigger = true;
            cpCol.size = new Vector2(1.2f, 2.5f);
            cpCol.offset = new Vector2(0f, 1.25f);
            cp.AddComponent<Checkpoint>();
            AddVisual(cp, Sprite("World/lantern_0"), -2);
            Save(cp, "Checkpoint");

            // Goal gate
            var goal = new GameObject("Goal");
            var gCol = goal.AddComponent<BoxCollider2D>();
            gCol.isTrigger = true;
            gCol.size = new Vector2(1.6f, 3f);
            gCol.offset = new Vector2(0f, 1.5f);
            goal.AddComponent<LevelGoal>();
            AddVisual(goal, Sprite("World/torii"), -3);
            Save(goal, "Goal");

            // Sign with hint text
            var sign = new GameObject("Sign");
            AddVisual(sign, Sprite("World/sign"), -2);
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(sign.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            var tm = textGo.AddComponent<TextMesh>();
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontSize = 48;
            tm.characterSize = 0.06f;
            tm.lineSpacing = 1.3f;
            tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.92f, 0.9f, 0.86f, 1f);
            textGo.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            textGo.GetComponent<MeshRenderer>().sortingOrder = 30;
            var hint = sign.AddComponent<SignHint>();
            hint.text = tm;
            Save(sign, "Sign");

            // Moving platform
            var mp = new GameObject("MovingPlatform") { layer = LayerMask.NameToLayer(Layers.Solid) };
            var mpRb = mp.AddComponent<Rigidbody2D>();
            mpRb.bodyType = RigidbodyType2D.Kinematic;
            var mpCol = mp.AddComponent<BoxCollider2D>();
            mpCol.size = new Vector2(3f, 0.4f);
            mpCol.offset = new Vector2(0f, 0.05f);
            mp.AddComponent<MovingPlatform>();
            SpriteRenderer mpSr = AddVisual(mp, Sprite("World/platform"), 1);
            mpSr.drawMode = SpriteDrawMode.Tiled;
            mpSr.size = new Vector2(3f, 0.5f);
            Save(mp, "MovingPlatform");

            // Hanging paper lantern (decoration)
            var pl = new GameObject("PaperLantern");
            AddVisual(pl, Sprite("World/paper_lantern"), -4);
            Save(pl, "PaperLantern");
        }
    }
}
