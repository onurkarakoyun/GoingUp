using System.Collections.Generic;
using Elevator.Core.Events;
using Elevator.Input;
using Elevator.Items;
using Elevator.Skills;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Abilities from the design list. Active ones are skill cards (reward after mini-bosses and
    /// challenges); passive ones are items (upgrade rooms, secrets). Ice Nova is strong, so it is
    /// only offered from floor 2. Dash already exists (Mirror Dash), speed already exists (Oiled Boots).
    /// </summary>
    public static partial class ProjectSetup
    {
        private static void CreateAbilityAssets()
        {
            int enemies = LayerMask.GetMask(EnemyLayer);
            int obstacles = LayerMask.GetMask(ObstaclesLayer);
            var shake = Load<CameraShakeChannelSO>(DataEvents + "/CameraShake.asset");
            Sprite ring = GetRingSprite();

            var ice = GetOrCreate<IceNovaSkill>(DataSkills, "Skill_IceNova");
            ice.SkillName = "Ice Nova";
            ice.Icon = PaintIcon("Skill_IceNova", PaintSnowflake);
            ice.Description = "Frost burst around you. The first hit freezes enemies solid; hit a frozen enemy again to shatter it for heavy damage.";
            ice.Slot = SkillSlot.Control;
            ice.Cooldown = 7f;
            ice.MinFloor = 2;
            ice.TargetMask = enemies;
            ice.RingSprite = ring;
            ice.CameraShake = shake;
            EditorUtility.SetDirty(ice);

            var shield = GetOrCreate<ReflectShieldSkill>(DataSkills, "Skill_ReflectShield");
            shield.SkillName = "Mirror Shield";
            shield.Icon = PaintIcon("Skill_ReflectShield", PaintShield);
            shield.Description = "For 2.5s, enemy bullets that reach you are sent straight back at their shooters.";
            shield.Slot = SkillSlot.Utility;
            shield.Cooldown = 8f;
            shield.RingSprite = ring;
            EditorUtility.SetDirty(shield);

            var slow = GetOrCreate<SlowTimeSkill>(DataSkills, "Skill_SlowTime");
            slow.SkillName = "Stopwatch";
            slow.Icon = PaintIcon("Skill_SlowTime", PaintStopwatch);
            slow.Description = "The world slows to a crawl for 3s. You keep moving at full speed.";
            slow.Slot = SkillSlot.Control;
            slow.Cooldown = 14f;
            EditorUtility.SetDirty(slow);

            var trap = GetOrCreate<SnapTrapSkill>(DataSkills, "Skill_SnapTrap");
            trap.SkillName = "Snap Trap";
            trap.Icon = PaintIcon("Skill_SnapTrap", PaintTrap);
            trap.Description = "Drop a trap at your feet (up to 2). The first enemy to step on it is caught: stunned for 2.5s and hurt.";
            trap.Slot = SkillSlot.Utility;
            trap.Cooldown = 5f;
            trap.TargetMask = enemies;
            trap.TrapSprite = trap.Icon;
            EditorUtility.SetDirty(trap);

            var bell = GetOrCreate<BellLureSkill>(DataSkills, "Skill_BellLure");
            bell.SkillName = "Brass Bell";
            bell.Icon = PaintIcon("Skill_BellLure", PaintBell);
            bell.Description = "Toss a ringing bell ahead. Enemies chase the noise instead of you for 3.5s.";
            bell.Slot = SkillSlot.Control;
            bell.Cooldown = 9f;
            bell.TargetRegistry = Load<Core.Targeting.TargetRegistrySO>(DataRun + "/TargetRegistry.asset");
            bell.ObstacleMask = obstacles;
            bell.BellSprite = bell.Icon;
            bell.RingSprite = ring;
            EditorUtility.SetDirty(bell);

            // Hand-drawn items (design sheet): their actives reuse the skills above with new tuning.
            var banana = GetOrCreate<SnapTrapSkill>(DataSkills, "Skill_BananaPeel");
            banana.SkillName = "Banana Peel";
            banana.Icon = DrawnIcon("Item_BananaPeel");
            banana.Description = "Drop a banana peel (up to 3). The first enemy to step on it slips and is stunned for 2.5s.";
            banana.Slot = SkillSlot.Utility; // E
            banana.Cooldown = 6f;
            banana.MaxTraps = 3;
            banana.Damage = 0f;
            banana.StunSeconds = 2.5f;
            banana.TargetMask = enemies;
            banana.TrapSprite = banana.Icon;
            EditorUtility.SetDirty(banana);

            var gauntlet = GetOrCreate<SlowTimeSkill>(DataSkills, "Skill_WorldGauntlet");
            gauntlet.SkillName = "World Gauntlet";
            gauntlet.Icon = DrawnIcon("Item_WorldGauntlet");
            gauntlet.Description = "Time all but stops for 5s. You keep moving.";
            gauntlet.Slot = SkillSlot.Control; // Q
            gauntlet.Cooldown = 30f;
            gauntlet.TimeScale = 0.3f;
            gauntlet.Seconds = 5f;
            EditorUtility.SetDirty(gauntlet);

            var dummy = GetOrCreate<BellLureSkill>(DataSkills, "Skill_TrainingDummy");
            dummy.SkillName = "Training Dummy";
            dummy.Icon = DrawnIcon("Item_TrainingDummy");
            dummy.Description = "Set up a training dummy. Enemies attack it instead of you for 6s.";
            dummy.Slot = SkillSlot.Trick; // C
            dummy.Cooldown = 14f;
            dummy.LureSeconds = 6f;
            dummy.ThrowDistance = 2f;
            dummy.BellSize = 1f;
            dummy.TargetRegistry = bell.TargetRegistry;
            dummy.ObstacleMask = obstacles;
            dummy.BellSprite = dummy.Icon;
            dummy.RingSprite = ring;
            EditorUtility.SetDirty(dummy);

            var bomb = GetOrCreate<NoiseBombSkill>(DataSkills, "Skill_NoiseBomb");
            bomb.SkillName = "Noisebomb";
            bomb.Icon = DrawnIcon("Item_Noisebomb");
            bomb.Description = "Single use: a blast that hurts every enemy in the room.";
            bomb.Slot = SkillSlot.Gadget; // X
            bomb.Cooldown = 1f;
            bomb.SingleUse = true;
            bomb.TargetMask = enemies;
            bomb.RingSprite = ring;
            bomb.CameraShake = shake;
            EditorUtility.SetDirty(bomb);

            var rewind = GetOrCreate<RewindSkill>(DataSkills, "Skill_Rewind");
            rewind.SkillName = "Rewinderfly";
            rewind.Icon = DrawnIcon("Item_Rewinderfly");
            rewind.Description = "Fly back to the previous room. Only when no enemy is near.";
            rewind.Slot = SkillSlot.Mobility; // R
            rewind.Cooldown = 4f;
            rewind.EnemyMask = enemies;
            EditorUtility.SetDirty(rewind);

            var pool = Load<SkillPoolSO>(DataSkills + "/SkillPool.asset");
            foreach (SkillData s in new SkillData[] { ice, shield, slow, trap, bell, banana, gauntlet, dummy, bomb, rewind })
            {
                if (!pool.Skills.Contains(s)) pool.Skills.Add(s);
            }
            EditorUtility.SetDirty(pool);

            // Passive items.
            ItemData gloves = DefineEffectItem("Item_JugglersGloves", "jugglers_gloves", "Juggler's Gloves", PaintGloves,
                "Ranged weapons fire two extra side shots.", ItemEffect.ExtraProjectiles);
            ItemData hat = DefineEffectItem("Item_VanishingAct", "vanishing_act", "Vanishing Act", PaintTopHat,
                "When you get hit, you vanish for 3s and enemies lose track of you. Recharges in 12s.", ItemEffect.VanishOnHit);
            var db = Load<ItemDatabaseSO>(DataItems + "/ItemDatabase.asset");
            foreach (ItemData i in new[] { gloves, hat })
            {
                if (!db.Items.Contains(i)) db.Items.Add(i);
            }
            db.Items.RemoveAll(i => i == null || i.Id == "golden_ticket"); // it only doubled scrap, which is gone
            EditorUtility.SetDirty(db);
        }

        /// <summary>Batch entry: rebuilds skills, items and texts for the hand-drawn item sheet.</summary>
        public static void BuildDrawnItems()
        {
            CreateAbilityAssets();
            CreateCompendiumAssets();
            LocalizationSetup.Ensure();
            AssetDatabase.SaveAssets();
            Debug.Log("[DrawnItems] done");
        }

        internal static Sprite DrawnIcon(string name) => LoadArtSprite(name, 1f, new Vector2(0.5f, 0.5f));

        private static ItemData DefineEffectItem(string asset, string id, string name, System.Action<IconCanvas> paint,
                                                 string description, ItemEffect effect)
        {
            var item = GetOrCreate<ItemData>(DataItems, asset);
            item.Id = id;
            item.ItemName = name;
            item.Icon = PaintIcon("Icon_" + asset, paint);
            item.Description = description;
            item.Modifiers = new StatModifier[0];
            item.Effects = effect;
            EditorUtility.SetDirty(item);
            return item;
        }

        // =============================================================== icons (128px, inked)

        private static void PaintSnowflake(IconCanvas c)
        {
            var ice = new Color(0.65f, 0.9f, 1f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3f;
                float dx = Mathf.Cos(a) * 46f, dy = Mathf.Sin(a) * 46f;
                c.Inked(IconCanvas.LineSdf(64 - dx, 64 - dy, 64 + dx, 64 + dy, 9), ice, 3f, ItemInk);
            }
            c.Inked(IconCanvas.CircleSdf(64, 64, 12), Color.white, 3f, ItemInk);
        }

        private static void PaintShield(IconCanvas c)
        {
            c.Inked((x, y) => Mathf.Abs(Mathf.Sqrt((x - 64) * (x - 64) + (y - 64) * (y - 64)) - 40f) - 7f, new Color(0.5f, 0.95f, 1f), 3f, ItemInk);
            c.Inked(IconCanvas.LineSdf(44, 64, 84, 64, 8), new Color(0.95f, 0.85f, 0.4f), 3f, ItemInk);
            c.Inked(IconCanvas.LineSdf(76, 54, 86, 64, 8), new Color(0.95f, 0.85f, 0.4f), 3f, ItemInk);
            c.Inked(IconCanvas.LineSdf(76, 74, 86, 64, 8), new Color(0.95f, 0.85f, 0.4f), 3f, ItemInk);
        }

        private static void PaintStopwatch(IconCanvas c)
        {
            var brass = new Color(0.85f, 0.65f, 0.3f);
            c.Inked(IconCanvas.BoxSdf(56, 100, 72, 116, 3), brass, 3f, ItemInk);
            c.Inked(IconCanvas.CircleSdf(64, 58, 40), brass, 4f, ItemInk);
            c.Inked(IconCanvas.CircleSdf(64, 58, 31), new Color(0.95f, 0.92f, 0.82f), 2f, ItemInk);
            c.Fill(IconCanvas.LineSdf(64, 58, 64, 80, 5), ItemInk);
            c.Fill(IconCanvas.LineSdf(64, 58, 80, 50, 5), ItemInk);
        }

        private static void PaintTrap(IconCanvas c)
        {
            var steel = new Color(0.62f, 0.64f, 0.66f);
            c.Inked(IconCanvas.CircleSdf(64, 64, 44), new Color(0.3f, 0.3f, 0.32f), 4f, ItemInk);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                float x0 = 64 + Mathf.Cos(a) * 42f, y0 = 64 + Mathf.Sin(a) * 42f;
                float x1 = 64 + Mathf.Cos(a) * 22f, y1 = 64 + Mathf.Sin(a) * 22f;
                c.Inked(IconCanvas.LineSdf(x0, y0, x1, y1, 7), steel, 2f, ItemInk);
            }
            c.Inked(IconCanvas.CircleSdf(64, 64, 11), new Color(0.85f, 0.25f, 0.2f), 3f, ItemInk);
        }

        private static void PaintBell(IconCanvas c)
        {
            var gold = new Color(0.95f, 0.75f, 0.25f);
            c.Inked(IconCanvas.CircleSdf(64, 74, 30), gold, 4f, ItemInk);
            c.Inked(IconCanvas.BoxSdf(30, 34, 98, 66, 8), gold, 4f, ItemInk);
            c.Inked(IconCanvas.CircleSdf(64, 28, 9), gold * 0.85f, 3f, ItemInk);
            c.Inked(IconCanvas.CircleSdf(64, 110, 8), new Color(0.4f, 0.3f, 0.2f), 3f, ItemInk);
        }

        private static void PaintGloves(IconCanvas c)
        {
            c.Inked(IconCanvas.CircleSdf(40, 56, 20), new Color(0.9f, 0.2f, 0.2f), 4f, ItemInk);
            c.Inked(IconCanvas.CircleSdf(64, 86, 20), Color.white, 4f, ItemInk);
            c.Inked(IconCanvas.CircleSdf(88, 56, 20), new Color(0.25f, 0.45f, 0.95f), 4f, ItemInk);
        }

        private static void PaintTicket(IconCanvas c)
        {
            var gold = new Color(0.98f, 0.8f, 0.3f);
            c.Inked(IconCanvas.BoxSdf(16, 36, 112, 92, 8), gold, 4f, ItemInk);
            c.Fill(IconCanvas.CircleSdf(16, 64, 10), Color.clear);
            c.Inked(IconCanvas.BoxSdf(34, 50, 94, 78, 4), gold * 0.8f, 2f, ItemInk);
            c.Fill(IconCanvas.LineSdf(46, 64, 82, 64, 6), ItemInk);
        }

        private static void PaintTopHat(IconCanvas c)
        {
            var felt = new Color(0.16f, 0.14f, 0.16f);
            c.Inked(IconCanvas.BoxSdf(20, 22, 108, 38, 6), felt, 4f, ItemInk);
            c.Inked(IconCanvas.BoxSdf(36, 34, 92, 100, 6), felt, 4f, ItemInk);
            c.Fill(IconCanvas.BoxSdf(36, 44, 92, 54, 2), new Color(0.75f, 0.15f, 0.2f));
            c.Fill(IconCanvas.CircleSdf(100, 104, 6), new Color(1f, 1f, 1f, 0.9f));
            c.Fill(IconCanvas.CircleSdf(22, 96, 4), new Color(1f, 1f, 1f, 0.8f));
        }
    }
}
