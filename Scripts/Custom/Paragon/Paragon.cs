using System;
using Server;
using Server.Custom.KarmaVirtueSystem;
using Server.Items;

namespace Server.Mobiles
{
    public static class Paragon
    {
        public static bool Enabled
        {
            get { return ParagonConfig.Get("Paragon.Enabled", true); }
        }

        public static double SpawnChanceMultiplier
        {
            get { return ParagonConfig.Get("Paragon.SpawnChanceMultiplier", 1.0); }
        }

        public static double ChestChance
        {
            get { return ParagonConfig.Get("Paragon.ChestChance", 0.10); }
        }

        // В T2A-мире доступна только Felucca.
        public static Map[] Maps = new Map[]
        {
            Map.Felucca
        };

        public const int Hue = 0x501;

        // Бонусы парагона (как в ServUO)
        public const double HitsBuff = 5.0;
        public const double StrBuff = 1.05;
        public const double IntBuff = 1.20;
        public const double DexBuff = 1.20;
        public const double SkillsBuff = 1.20;
        public const double SpeedBuff = 1.20;
        public const double FameBuff = 1.40;
        public const double KarmaBuff = 1.40;
        public const int DamageBuff = 5;

        public static bool CanConvert(BaseCreature bc)
        {
            if (bc == null || bc.Deleted || bc.IsParagon || bc.IsChampionSpawn || !bc.CanBeParagon)
                return false;

            if (bc is BaseVendor || bc is BaseEscortable)
                return false;

            return true;
        }

        public static bool Convert(BaseCreature bc)
        {
            if (!CanConvert(bc))
                return false;

            bc.Hue = Hue;

            if (bc.HitsMaxSeed >= 0)
                bc.HitsMaxSeed = (int)(bc.HitsMaxSeed * HitsBuff);

            // В T2A максимумы HP/маны/стамины хранятся в seed-полях, поэтому масштабируем и их.
            if (bc.ManaMaxSeed > 0)
                bc.ManaMaxSeed = (int)(bc.ManaMaxSeed * IntBuff);

            if (bc.StamMaxSeed > 0)
                bc.StamMaxSeed = (int)(bc.StamMaxSeed * DexBuff);

            bc.RawStr = (int)(bc.RawStr * StrBuff);
            bc.RawInt = (int)(bc.RawInt * IntBuff);
            bc.RawDex = (int)(bc.RawDex * DexBuff);

            bc.Hits = bc.HitsMax;
            bc.Mana = bc.ManaMax;
            bc.Stam = bc.StamMax;

            for (int i = 0; i < bc.Skills.Length; i++)
            {
                Skill skill = bc.Skills[i];

                if (skill != null && skill.Base > 0.0)
                    skill.Base *= SkillsBuff;
            }

            bc.PassiveSpeed /= SpeedBuff;
            bc.ActiveSpeed /= SpeedBuff;
            bc.CurrentSpeed = bc.PassiveSpeed;

            bc.DamageMin += DamageBuff;
            bc.DamageMax += DamageBuff;

            if (bc.Fame > 0)
                bc.Fame = (int)(bc.Fame * FameBuff);

            if (bc.Fame > 32000)
                bc.Fame = 32000;

            if (bc.Karma != 0)
            {
                bc.Karma = (int)(bc.Karma * KarmaBuff);

                if (Math.Abs(bc.Karma) > 32000)
                    bc.Karma = 32000 * Math.Sign(bc.Karma);
            }

            bc.InvalidateProperties();
            return true;
        }

        public static void UnConvert(BaseCreature bc)
        {
            if (bc == null || !bc.IsParagon)
                return;

            bc.Hue = 0;

            if (bc.HitsMaxSeed >= 0)
                bc.HitsMaxSeed = (int)(bc.HitsMaxSeed / HitsBuff);

            if (bc.ManaMaxSeed > 0)
                bc.ManaMaxSeed = (int)(bc.ManaMaxSeed / IntBuff);

            if (bc.StamMaxSeed > 0)
                bc.StamMaxSeed = (int)(bc.StamMaxSeed / DexBuff);

            bc.RawStr = (int)(bc.RawStr / StrBuff);
            bc.RawInt = (int)(bc.RawInt / IntBuff);
            bc.RawDex = (int)(bc.RawDex / DexBuff);

            bc.Hits = bc.HitsMax;
            bc.Mana = bc.ManaMax;
            bc.Stam = bc.StamMax;

            for (int i = 0; i < bc.Skills.Length; i++)
            {
                Skill skill = bc.Skills[i];

                if (skill != null && skill.Base > 0.0)
                    skill.Base /= SkillsBuff;
            }

            bc.PassiveSpeed *= SpeedBuff;
            bc.ActiveSpeed *= SpeedBuff;
            bc.CurrentSpeed = bc.PassiveSpeed;

            bc.DamageMin -= DamageBuff;
            bc.DamageMax -= DamageBuff;

            if (bc.Fame > 0)
                bc.Fame = (int)(bc.Fame / FameBuff);

            if (bc.Karma != 0)
                bc.Karma = (int)(bc.Karma / KarmaBuff);

            bc.InvalidateProperties();
        }

        public static bool CheckConvert(BaseCreature bc)
        {
            if (bc == null)
                return false;

            return CheckConvert(bc, bc.Location, bc.Map);
        }

        public static bool CheckConvert(BaseCreature bc, Point3D location, Map m)
        {
            if (!Enabled || bc == null || !CanConvert(bc))
                return false;

            if (m == null || Array.IndexOf(Maps, m) == -1)
                return false;

            // В T2A не превращаем животных, торговцев, эскортных и мирных NPC в парагонов.
            if (bc.Body.IsAnimal || bc.FightMode == FightMode.Aggressor || bc.Controlled || bc.Summoned)
                return false;

            int fame = bc.Fame;

            if (fame > 32000)
                fame = 32000;

            double baseChance = 1.0 / Math.Round(20.0 - (fame / 3200.0));
            double chance = baseChance * SpawnChanceMultiplier;

            return chance > Utility.RandomDouble();
        }

        public static bool CheckArtifactChance(Mobile m, BaseCreature bc)
        {
            if (m == null || bc == null)
                return false;

            double fame = bc.Fame;

            if (fame > 32000)
                fame = 32000;

            int luck = m.Luck + KarmaVirtueManager.GetLuckBonus(m);

            if (luck < 0)
                luck = 0;
            else if (luck > 2500)
                luck = 2500;

            double chance = 1.0 / (Math.Max(10.0, 100.0 * (0.83 - Math.Round(Math.Log(Math.Round(fame / 6000.0, 3) + 0.001, 10.0), 3))) * (100.0 - Math.Sqrt(luck)) / 100.0);

            return chance > Utility.RandomDouble();
        }

        public static void GiveArtifactTo(Mobile m)
        {
            if (m == null || m.Deleted)
                return;

            // В T2A нет AOS-артефактов, поэтому редкой наградой служит карта сокровищ высокого уровня.
            Item reward = new TreasureMap(Utility.RandomMinMax(5, 6), Map.Felucca);

            if (m.AddToBackpack(reward))
                m.SendMessage(0x35, "В награду за победу над могучим парагоном вам досталась древняя карта сокровищ!");
            else
            {
                reward.MoveToWorld(m.Location, m.Map);
                m.SendMessage(0x35, "Ваш рюкзак полон — награда за победу над парагоном лежит у ваших ног.");
            }
        }
    }
}
