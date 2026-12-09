using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shade.Audio;
using UnityEditor;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>
    /// Builds the SoundBank asset from the clips in Assets/Shade/Audio (file-name prefix = sound), and applies
    /// import settings. Tuning done afterwards in the Inspector is overwritten on rebuild, so change the table below instead.
    /// Registered in <see cref="PrefabFactory.ExtraBuilders"/>, so Build Everything produces it.
    /// </summary>
    [InitializeOnLoad]
    public static class AudioBankBuilder
    {
        public const string AudioDir = "Assets/Shade/Audio/";
        public const string BankPath = AudioDir + "Resources/SoundBank.asset";

        static AudioBankBuilder() => PrefabFactory.ExtraBuilders.Add(Build);

        private struct Def
        {
            public SoundId id; public string folder, prefix; public float volume, pitch, variance;
            public bool spatial, loop; public float cooldown; public SoundCategory cat;
        }

        private static Def S(SoundId id, string prefix, float vol, float variance = 0.05f, bool spatial = false, float cooldown = 0f,
            float pitch = 1f, bool loop = false, string folder = "Sfx", SoundCategory cat = SoundCategory.Sfx) =>
            new Def { id = id, prefix = prefix, volume = vol, variance = variance, spatial = spatial, cooldown = cooldown, pitch = pitch,
                      loop = loop, folder = folder, cat = cat };

        private static readonly Def[] Table =
        {
            S(SoundId.Footstep, "step_", 0.8f, 0.12f),
            S(SoundId.Jump, "jump_", 0.5f, 0.1f),
            S(SoundId.DoubleJump, "doublejump_", 0.6f, 0.08f, pitch: 1.1f),
            S(SoundId.WallJump, "walljump_", 0.6f, 0.08f),
            S(SoundId.WallSlideLoop, "wall_slide_loop", 0.35f, 0.04f, loop: true),
            S(SoundId.Dash, "dash_", 0.7f, 0.05f),
            S(SoundId.LandSoft, "land_soft_", 0.6f, 0.1f),
            S(SoundId.LandHard, "land_hard_", 0.9f, 0.08f),
            S(SoundId.KatanaSwing, "katana_", 0.7f, 0.1f),
            S(SoundId.EnemyHit, "enemy_hit_", 0.8f, 0.08f, true, 0.05f),
            S(SoundId.EnemyDeath, "enemy_death_", 0.9f, 0.08f, true),
            S(SoundId.EnemyKill, "enemy_kill_", 0.9f, 0.06f, true),
            S(SoundId.PlayerHurt, "player_hurt_", 0.9f, 0.05f),
            S(SoundId.PlayerDeath, "player_death_", 1.0f, 0.03f),
            S(SoundId.HeartLost, "heart_lost_", 0.7f, 0.04f),
            S(SoundId.Block, "block_", 0.9f, 0.08f, true, 0.05f),
            S(SoundId.CheckpointIgnite, "checkpoint_", 0.7f, 0.02f, true),
            S(SoundId.GoalReached, "goal_", 0.9f, 0f),
            S(SoundId.TrapWarn, "trap_warn_", 0.4f, 0.05f, true, 0.2f),
            S(SoundId.TrapExtend, "trap_extend_", 0.6f, 0.06f, true),
            S(SoundId.TrapRetract, "trap_retract_", 0.35f, 0.05f, true),
            S(SoundId.CrumbleShake, "crumble_shake_", 0.5f, 0.08f, true, 0.25f),
            S(SoundId.CrumbleFall, "crumble_fall_", 0.8f, 0.06f, true),
            S(SoundId.SawLoop, "saw_loop", 0.4f, 0.03f, true, loop: true),
            S(SoundId.BoarSnort, "boar_snort_", 0.8f, 0.06f, true),
            S(SoundId.CrowCaw, "crow_caw_", 0.7f, 0.08f, true),
            S(SoundId.ToadJump, "toad_jump_", 0.6f, 0.1f, true),
            S(SoundId.ToadLand, "toad_land_", 0.5f, 0.08f, true),
            S(SoundId.UiSelect, "ui_select_", 0.6f, 0.04f),
            S(SoundId.UiConfirm, "ui_confirm_", 0.6f, 0.02f),
            S(SoundId.UiBack, "ui_back_", 0.6f, 0.02f),
            S(SoundId.UiOpen, "ui_open_", 0.6f, 0.02f),
            S(SoundId.UiClose, "ui_close_", 0.6f, 0.02f),
            S(SoundId.TitleStart, "title_start_", 0.8f, 0f),
            S(SoundId.MusicTheme, "hot_spring_town", 0.5f, 0f, loop: true, folder: "Music", cat: SoundCategory.Music),
            S(SoundId.AmbWind, "wind_loop", 0.35f, 0f, loop: true, folder: "Ambience", cat: SoundCategory.Ambience),
            S(SoundId.AmbCrickets, "crickets_loop", 0.3f, 0f, loop: true, folder: "Ambience", cat: SoundCategory.Ambience),
        };

        [MenuItem("Shade/Build Sound Bank")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            ConfigureImports();
            Directory.CreateDirectory(AudioDir + "Resources");
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }
            bank.entries = new List<SoundBank.Entry>();
            foreach (Def d in Table)
            {
                AudioClip[] clips = AssetDatabase.FindAssets("t:AudioClip " + d.prefix, new[] { AudioDir + d.folder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => Path.GetFileName(p).StartsWith(d.prefix))
                    .OrderBy(p => p)
                    .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                    .Where(c => c != null)
                    .ToArray();
                if (clips.Length == 0) Debug.LogWarning($"[Shade] No clips found for {d.id} ({d.folder}/{d.prefix}*).");
                bank.entries.Add(new SoundBank.Entry
                {
                    id = d.id, category = d.cat, clips = clips, volume = d.volume, pitch = d.pitch, pitchVariance = d.variance,
                    spatial = d.spatial, loop = d.loop, cooldown = d.cooldown,
                });
            }
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Shade] Sound bank built: {bank.entries.Count} sounds.");
        }

        /// <summary>Short SFX stay uncompressed in memory; long loops and music are compressed (Vorbis) and streamed.</summary>
        private static void ConfigureImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                bool longClip = path.Contains("/Music/") || path.Contains("/Ambience/");
                var s = new AudioImporterSampleSettings
                {
                    loadType = path.Contains("/Music/") ? AudioClipLoadType.Streaming : longClip ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
                    compressionFormat = longClip ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM,
                    quality = 0.5f,
                    sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                };
                AudioImporterSampleSettings cur = imp.defaultSampleSettings;
                if (cur.loadType == s.loadType && cur.compressionFormat == s.compressionFormat && Mathf.Approximately(cur.quality, s.quality) && imp.forceToMono) continue;
                imp.forceToMono = true;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
        }
    }
}
