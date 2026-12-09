using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Shade.Animation;
using Shade.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>
    /// Generates AnimationClips (sprite keyframes from the frame PNGs) and one AnimatorController per character
    /// into Assets/Shade/Animations/&lt;Character&gt;/, and wires Animator + drivers into the character prefabs
    /// through <see cref="PrefabFactory.PrefabHooks"/>. Assets are updated in place so GUIDs (and prefab references) stay stable.
    /// Run from the menu (Shade ▸ Build Animations) or as part of Shade ▸ Build Everything.
    /// </summary>
    [InitializeOnLoad]
    public static class AnimatorBuilder
    {
        public const string AnimDir = "Assets/Shade/Animations/";
        private const string FramesDir = "Assets/Shade/Art/Characters/";

        /// <summary>Per-animation playback settings. Unlisted animations use 8 fps and loop.</summary>
        private struct ClipInfo
        {
            public float Fps;
            public bool Loop;
            public ClipInfo(float fps, bool loop) { Fps = fps; Loop = loop; }
        }

        private static readonly Dictionary<string, ClipInfo> ClipSettings = new Dictionary<string, ClipInfo>
        {
            { "idle", new ClipInfo(6, true) },
            { "run", new ClipInfo(16, true) },
            { "walk", new ClipInfo(8, true) },
            { "fly", new ClipInfo(10, true) },
            { "jump", new ClipInfo(10, false) },
            { "fall", new ClipInfo(10, true) },
            { "land", new ClipInfo(12, false) },
            { "dash", new ClipInfo(24, false) },
            { "wallslide", new ClipInfo(8, true) },
            { "doublejump", new ClipInfo(20, false) },
            { "hurt", new ClipInfo(12, false) },
            { "death", new ClipInfo(10, false) },
            { "attack", new ClipInfo(32, false) },
            { "charge", new ClipInfo(14, true) },
            { "windup", new ClipInfo(8, false) },
            { "crouch", new ClipInfo(8, false) },
            { "recover", new ClipInfo(6, false) },
            { "swoop", new ClipInfo(12, true) },
        };

        /// <summary>Overrides for slow death animations (frames x fps should stay under the 1.5 s enemy death time).</summary>
        private static readonly Dictionary<string, float> DeathFps = new Dictionary<string, float>
        {
            { "Player", 11 }, { "Ashigaru", 8 }, { "Boar", 6 }, { "Toad", 6 }, { "Crow", 6 },
        };

        public static readonly string[] Characters = { "Player", "Ashigaru", "Boar", "Toad", "Crow" };

        // Frame index (within attack) where the slash connects, and the action name sent to gameplay.
        private const int SlashFrame = 2;
        private const string SlashAction = "Katana Slash";
        // Dash is an attack: the strike frame of the dash clip raises "Dash Slash".
        private const int DashSlashFrame = 1;
        private const string DashSlashAction = "Dash Slash";

        static AnimatorBuilder()
        {
            PrefabFactory.PrefabHooks.Add(AttachToPrefab);
        }

        [MenuItem("Shade/Build Animations")]
        public static void BuildAll()
        {
            AssetDatabase.Refresh();
            foreach (string c in Characters) Build(c);
            AssetDatabase.SaveAssets();
            Debug.Log("[Shade] Animations rebuilt.");
        }

        // ---- clips ---------------------------------------------------------------------------

        private static Dictionary<string, AnimationClip> BuildClips(string character)
        {
            var clips = new Dictionary<string, AnimationClip>();
            var frames = new SortedDictionary<string, int>();
            foreach (string file in Directory.GetFiles(FramesDir + character, "*.png"))
            {
                Match m = Regex.Match(Path.GetFileName(file), @"^(.+)_(\d+)\.png$");
                if (!m.Success) continue;
                int count = int.Parse(m.Groups[2].Value) + 1;
                if (!frames.TryGetValue(m.Groups[1].Value, out int old) || count > old) frames[m.Groups[1].Value] = count;
            }

            EnsureFolder(AnimDir + character);
            foreach (var kv in frames)
            {
                string anim = kv.Key;
                ClipInfo info = ClipSettings.TryGetValue(anim, out ClipInfo i) ? i : new ClipInfo(8, true);
                if (anim == "death" && DeathFps.TryGetValue(character, out float df)) info.Fps = df;

                string path = $"{AnimDir}{character}/{character}_{anim}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, path);
                }
                clip.frameRate = info.Fps;

                // One key per frame, plus a final key so the last frame is shown for a full frame duration.
                var keys = new ObjectReferenceKeyframe[kv.Value + 1];
                for (int f = 0; f < kv.Value; f++)
                    keys[f] = new ObjectReferenceKeyframe { time = f / info.Fps, value = PrefabFactory.Sprite($"Characters/{character}/{anim}_{f}") };
                keys[kv.Value] = new ObjectReferenceKeyframe { time = kv.Value / info.Fps, value = keys[kv.Value - 1].value };
                AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);

                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = info.Loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                var events = new AnimationEvent[0];
                if (character == "Player" && anim == "attack")
                    events = new[]
                    {
                        new AnimationEvent { time = SlashFrame / info.Fps, functionName = "OnActionEvent", stringParameter = SlashAction }
                    };
                else if (character == "Player" && anim == "dash")
                    events = new[]
                    {
                        new AnimationEvent { time = DashSlashFrame / info.Fps, functionName = "OnActionEvent", stringParameter = DashSlashAction }
                    };
                AnimationUtility.SetAnimationEvents(clip, events);
                EditorUtility.SetDirty(clip);
                clips[anim] = clip;
            }
            return clips;
        }

        // ---- controllers ---------------------------------------------------------------------

        public static AnimatorController Build(string character)
        {
            Dictionary<string, AnimationClip> clips = BuildClips(character);
            string path = $"{AnimDir}{character}/{character}.controller";
            AnimatorController controller = LoadAndClear(path);
            if (character == "Player") BuildPlayerGraph(controller, clips);
            else BuildEnemyGraph(controller, clips);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void BuildPlayerGraph(AnimatorController c, Dictionary<string, AnimationClip> clips)
        {
            c.AddParameter(PlayerAnim.Speed, AnimatorControllerParameterType.Float);
            c.AddParameter(PlayerAnim.VerticalSpeed, AnimatorControllerParameterType.Float);
            c.AddParameter(PlayerAnim.Grounded, AnimatorControllerParameterType.Bool);
            c.AddParameter(PlayerAnim.Dashing, AnimatorControllerParameterType.Bool);
            c.AddParameter(PlayerAnim.WallSliding, AnimatorControllerParameterType.Bool);
            c.AddParameter(PlayerAnim.Hurt, AnimatorControllerParameterType.Trigger);
            c.AddParameter(PlayerAnim.Dead, AnimatorControllerParameterType.Bool);
            c.AddParameter(PlayerAnim.Attack, AnimatorControllerParameterType.Trigger);
            c.AddParameter(PlayerAnim.DoubleJump, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = c.layers[0].stateMachine;
            AnimatorState idle = AddState(sm, "Idle", clips["idle"], 0, 0);
            AnimatorState run = AddState(sm, "Run", clips["run"], 0, 1);
            AnimatorState jump = AddState(sm, "Jump", clips["jump"], 1, 0);
            AnimatorState fall = AddState(sm, "Fall", clips["fall"], 1, 1);
            AnimatorState land = AddState(sm, "Land", clips["land"], 2, 0);
            AnimatorState dash = AddState(sm, "Dash", clips["dash"], 2, 1);
            AnimatorState wall = AddState(sm, "WallSlide", clips["wallslide"], 3, 0);
            AnimatorState dj = AddState(sm, "DoubleJump", clips["doublejump"], 3, 1);
            AnimatorState hurt = AddState(sm, "Hurt", clips["hurt"], 4, 0);
            AnimatorState death = AddState(sm, "Death", clips["death"], 4, 1);
            AnimatorState attack = AddState(sm, "Attack", clips["attack"], 5, 0);
            sm.defaultState = idle;

            Cond grounded = Bool(PlayerAnim.Grounded, true), air = Bool(PlayerAnim.Grounded, false);
            Cond rising = Float(PlayerAnim.VerticalSpeed, AnimatorConditionMode.Greater, 0.05f);
            Cond notRising = Float(PlayerAnim.VerticalSpeed, AnimatorConditionMode.Less, 0.05f);
            Cond moving = Float(PlayerAnim.Speed, AnimatorConditionMode.Greater, 0.1f);
            Cond still = Float(PlayerAnim.Speed, AnimatorConditionMode.Less, 0.1f);
            Cond alive = Bool(PlayerAnim.Dead, false);

            // Any state → reactions and special moves (alive only; Death wins over everything).
            Any(sm, death, Bool(PlayerAnim.Dead, true));
            Any(sm, hurt, Trig(PlayerAnim.Hurt), alive);
            Any(sm, attack, Trig(PlayerAnim.Attack), alive);
            Any(sm, dj, Trig(PlayerAnim.DoubleJump), alive);
            Any(sm, dash, Bool(PlayerAnim.Dashing, true), alive);
            Any(sm, wall, Bool(PlayerAnim.WallSliding, true), alive);

            // Locomotion.
            Link(idle, jump, air, rising);
            Link(idle, fall, air, notRising);
            Link(idle, run, grounded, moving);
            Link(run, jump, air, rising);
            Link(run, fall, air, notRising);
            Link(run, idle, still);
            Link(jump, land, grounded);
            Link(jump, fall, notRising);
            Link(fall, land, grounded);
            Link(fall, jump, air, rising);

            // Land is short: leaves by time to idle, or at once into run / the air.
            Link(land, jump, air, rising);
            Link(land, fall, air);
            Link(land, run, moving);
            Link(land, idle, true);

            // Spin of the double jump, then fall.
            Link(dj, land, grounded);
            Link(dj, fall, true);

            Link(dash, idle, Bool(PlayerAnim.Dashing, false), grounded);
            Link(dash, fall, Bool(PlayerAnim.Dashing, false), air);
            Link(wall, idle, Bool(PlayerAnim.WallSliding, false), grounded);
            Link(wall, fall, Bool(PlayerAnim.WallSliding, false));

            // One-shots leave by time.
            Link(attack, idle, true, grounded);
            Link(attack, fall, true, air);
            Link(hurt, idle, true, grounded);
            Link(hurt, fall, true, air);

            // Respawn.
            Link(death, idle, alive);
        }

        private static void BuildEnemyGraph(AnimatorController c, Dictionary<string, AnimationClip> clips)
        {
            c.AddParameter(EnemyAnim.Mode, AnimatorControllerParameterType.Int);
            c.AddParameter(EnemyAnim.Speed, AnimatorControllerParameterType.Float);
            c.AddParameter(EnemyAnim.Hurt, AnimatorControllerParameterType.Trigger);
            c.AddParameter(EnemyAnim.Dead, AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = c.layers[0].stateMachine;
            var nodes = new Dictionary<string, AnimatorState>();
            int slot = 0;
            AnimatorState Node(string clipName)
            {
                if (!nodes.TryGetValue(clipName, out AnimatorState s))
                    nodes[clipName] = s = AddState(sm, clipName, clips[clipName], slot % 3, slot++ / 3);
                return s;
            }

            // Mode → first available clip. Modes without a clip reuse the idle node.
            string[][] modeClips =
            {
                /* Idle    */ new[] { "idle", "walk", "fly" },
                /* Move    */ new[] { "walk", "fly" },
                /* Windup  */ new[] { "windup", "crouch" },
                /* Attack  */ new[] { "charge", "swoop" },
                /* Rise    */ new[] { "jump" },
                /* Fall    */ new[] { "fall" },
                /* Land    */ new[] { "land" },
                /* Recover */ new[] { "recover" },
            };

            AnimatorState idle = null;
            var targets = new AnimatorState[modeClips.Length];
            for (int mode = 0; mode < modeClips.Length; mode++)
            {
                string found = null;
                foreach (string name in modeClips[mode])
                    if (clips.ContainsKey(name)) { found = name; break; }
                if (found != null) targets[mode] = Node(found);
                if (mode == 0) idle = targets[0];
            }

            AnimatorState hurt = AddState(sm, "Hurt", clips["hurt"], 3, 0);
            AnimatorState death = AddState(sm, "Death", clips["death"], 3, 1);
            sm.defaultState = idle;

            Cond alive = Bool(EnemyAnim.Dead, false);
            Any(sm, death, Bool(EnemyAnim.Dead, true));
            Any(sm, hurt, Trig(EnemyAnim.Hurt), alive);
            for (int mode = 0; mode < targets.Length; mode++)
                Any(sm, targets[mode] ?? idle, new Cond(EnemyAnim.Mode, AnimatorConditionMode.Equals, mode), alive);
            Link(hurt, idle, true);
        }

        // ---- graph helpers -------------------------------------------------------------------

        private readonly struct Cond
        {
            public readonly string Param;
            public readonly AnimatorConditionMode Mode;
            public readonly float Value;
            public Cond(string p, AnimatorConditionMode m, float v = 0f) { Param = p; Mode = m; Value = v; }
        }

        private static Cond Bool(string p, bool v) => new Cond(p, v ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot);
        private static Cond Trig(string p) => new Cond(p, AnimatorConditionMode.If);
        private static Cond Float(string p, AnimatorConditionMode m, float v) => new Cond(p, m, v);

        private static AnimatorState AddState(AnimatorStateMachine sm, string name, AnimationClip clip, int col, int row)
        {
            AnimatorState s = sm.AddState(name, new Vector3(250 + col * 220, 100 + row * 70, 0));
            s.motion = clip;
            s.writeDefaultValues = true;
            return s;
        }

        private static void Setup(AnimatorStateTransition t, bool exitTime, Cond[] conds)
        {
            t.hasExitTime = exitTime;
            t.exitTime = 1f;
            t.hasFixedDuration = true;
            t.duration = 0f;
            t.offset = 0f;
            t.canTransitionToSelf = false;
            foreach (Cond c in conds) t.AddCondition(c.Mode, c.Value, c.Param);
        }

        private static void Any(AnimatorStateMachine sm, AnimatorState to, params Cond[] conds) =>
            Setup(sm.AddAnyStateTransition(to), false, conds);

        private static void Link(AnimatorState from, AnimatorState to, params Cond[] conds) =>
            Setup(from.AddTransition(to), false, conds);

        /// <summary>Transition that leaves after the clip finished (exit time), optionally with extra conditions.</summary>
        private static void Link(AnimatorState from, AnimatorState to, bool exitTime, params Cond[] conds) =>
            Setup(from.AddTransition(to), exitTime, conds);

        private static AnimatorController LoadAndClear(string path)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (c == null) return AnimatorController.CreateAnimatorControllerAtPath(path);

            for (int i = c.parameters.Length - 1; i >= 0; i--) c.RemoveParameter(i);
            AnimatorStateMachine sm = c.layers[0].stateMachine;
            foreach (AnimatorStateTransition t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            foreach (ChildAnimatorState s in sm.states) sm.RemoveState(s.state);
            return c;
        }

        private static void EnsureFolder(string path)
        {
            path = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ---- prefab wiring -------------------------------------------------------------------

        /// <summary>PrefabHooks entry: adds Animator + controller, event relay and the matching driver.</summary>
        private static void AttachToPrefab(string prefabName, GameObject root)
        {
            if (System.Array.IndexOf(Characters, prefabName) < 0) return;
            // Visual may be nested (e.g. Player > Squash > Visual), so search the whole hierarchy.
            Transform visual = System.Array.Find(root.GetComponentsInChildren<Transform>(true), t => t.name == "Visual");
            if (visual == null) { Debug.LogWarning($"[Shade] {prefabName}: no Visual child, animation not attached."); return; }

            string path = $"{AnimDir}{prefabName}/{prefabName}.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path) ?? Build(prefabName);

            var animator = visual.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            visual.gameObject.AddComponent<AnimationEventRelay>();

            if (prefabName == "Player")
            {
                var driver = root.AddComponent<PlayerAnimationDriver>();
                driver.animator = animator;
                root.AddComponent<EnemyDebugKeys>(); // U / I debug keys live on the player
            }
            else
            {
                var driver = root.AddComponent<EnemyAnimationDriver>();
                driver.animator = animator;
            }
        }
    }
}
