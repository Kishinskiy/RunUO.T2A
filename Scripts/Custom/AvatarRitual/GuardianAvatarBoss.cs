using System;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.AvatarRitual
{
    [CorpseName("corpse of the Avatar of the Guardian")]
    public class GuardianAvatarBoss : BaseCreature
    {
        [Constructable]
        public GuardianAvatarBoss() : this(0)
        {
        }

        public GuardianAvatarBoss(int hpReductionPercent) : base(AIType.AI_Mage, FightMode.Closest, 10, 1, 0.2, 0.4)
        {
            Name = "Avatar of the Guardian";
            Body = 10;
            BaseSoundID = 357;
            Hue = 0x455;

            SetStr(850, 950);
            SetDex(150, 180);
            SetInt(500, 650);

            int baseHits = 2500;
            if (hpReductionPercent > 0)
            {
                baseHits = baseHits - (baseHits * hpReductionPercent / 100);
            }

            SetHits(baseHits);
            SetDamage(22, 32);

            SetSkill(SkillName.Anatomy, 100.0);
            SetSkill(SkillName.EvalInt, 100.0, 115.0);
            SetSkill(SkillName.Magery, 100.0, 115.0);
            SetSkill(SkillName.Meditation, 100.0);
            SetSkill(SkillName.MagicResist, 110.0, 125.0);
            SetSkill(SkillName.Tactics, 100.0, 110.0);
            SetSkill(SkillName.Wrestling, 100.0, 110.0);

            Fame = 25000;
            Karma = -25000;

            VirtualArmor = 75;

            AddLoot(LootPack.FilthyRich, 3);
            AddLoot(LootPack.HighScrolls, 2);

            for (int i = 0; i < 8; i++)
                PackGem();
        }

        public GuardianAvatarBoss(Serial serial) : base(serial)
        {
        }

        public override bool AlwaysMurderer { get { return true; } }
        public override bool BardImmune { get { return true; } }
        public override Poison PoisonImmune { get { return Poison.Lethal; } }

        public override bool OnBeforeDeath()
        {
            if (this.Map != null)
            {
                Effects.PlaySound(this.Location, this.Map, 0x2E6);

                for (int i = 0; i < 35; i++)
                {
                    int x = this.X + Utility.RandomMinMax(-6, 6);
                    int y = this.Y + Utility.RandomMinMax(-6, 6);
                    int z = this.Z;

                    if (this.Map.CanFit(x, y, z, 16, false, false))
                    {
                        Gold gold = new Gold(Utility.RandomMinMax(350, 750));
                        gold.MoveToWorld(new Point3D(x, y, z), this.Map);
                        Effects.SendLocationEffect(new Point3D(x, y, z), this.Map, 0x373A, 10, 10);
                    }
                }
            }

            return base.OnBeforeDeath();
        }

        public override void OnDeath(Container c)
        {
            base.OnDeath(c);

            BaseWeapon weapon = Loot.RandomWeapon();
            if (weapon != null)
            {
                weapon.DamageLevel = WeaponDamageLevel.Vanq;
                weapon.AccuracyLevel = (WeaponAccuracyLevel)Utility.RandomMinMax(3, 5);
                weapon.DurabilityLevel = WeaponDurabilityLevel.Indestructible;
                c.DropItem(weapon);
            }

            BaseArmor armor = Loot.RandomArmor();
            if (armor != null)
            {
                armor.ProtectionLevel = ArmorProtectionLevel.Invulnerability;
                armor.Durability = ArmorDurabilityLevel.Indestructible;
                c.DropItem(armor);
            }

            Item trophy = new BlackrockShard();
            trophy.Name = "heart of the Guardian's Black Gate";
            trophy.Hue = 0x485;
            c.DropItem(trophy);
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
        }
    }
}
