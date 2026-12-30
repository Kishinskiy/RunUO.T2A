using System;
using Server.Items;
using Server.Misc;

namespace Server.Mobiles
{
    [CorpseName( "an acid elementals corpse" )]
    public class AcidElemental : BaseCreature
    {
        [Constructable]
        public AcidElemental() : base( AIType.AI_Mage, FightMode.Closest, 10, 1, 0.2, 0.4 )
        {
            Name = "an acid elemental";
            Body = 158;
            BaseSoundID = 263;

            SetStr( 326, 355 );
            SetDex( 66, 85 );
            SetInt( 271, 295 );

            SetHits( 196, 213 );
            SetDamage( 9, 15 );

            SetSkill( SkillName.Anatomy, 30.3, 60.0 );
            SetSkill( SkillName.EvalInt, 80.1, 95.0 );
            SetSkill( SkillName.Magery, 70.1, 85.0 );
            SetSkill( SkillName.MagicResist, 60.1, 85.0 );
            SetSkill( SkillName.Tactics, 80.1, 90.0 );
            SetSkill( SkillName.Wrestling, 70.1, 90.0 );

            Fame = 10000;
            Karma = -10000;
            VirtualArmor = 70;

            PackItem( new Nightshade( 4 ) );
        }

        public override bool BleedImmune { get { return true; } }
        public override Poison PoisonImmune { get { return Poison.Lethal; } }
        public override Poison HitPoison { get { return Poison.Lethal; } }
        public override double HitPoisonChance { get { return 0.75; } }
        public override int TreasureMapLevel { get { return 2; } }

        public override void GenerateLoot()
        {
            AddLoot( LootPack.Rich );
        }

        public AcidElemental( Serial serial ) : base( serial )
        {
        }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            reader.ReadInt();
        }
    }

    [CorpseName( "a crystal elemental corpse" )]
    public class CrystalElemental : BaseCreature
    {
        [Constructable]
        public CrystalElemental() : base( AIType.AI_Mage, FightMode.Closest, 10, 1, 0.2, 0.4 )
        {
            Name = "a crystal elemental";
            Body = 300;
            BaseSoundID = 278;

            SetStr( 136, 160 );
            SetDex( 51, 65 );
            SetInt( 86, 110 );

            SetHits( 150 );
            SetDamage( 10, 15 );

            SetSkill( SkillName.EvalInt, 70.1, 75.0 );
            SetSkill( SkillName.Magery, 70.1, 75.0 );
            SetSkill( SkillName.Meditation, 65.1, 75.0 );
            SetSkill( SkillName.MagicResist, 80.1, 90.0 );
            SetSkill( SkillName.Tactics, 75.1, 85.0 );
            SetSkill( SkillName.Wrestling, 65.1, 75.0 );

            Fame = 6500;
            Karma = -6500;
            VirtualArmor = 54;
        }

        public override bool BleedImmune { get { return true; } }
        public override Poison PoisonImmune { get { return Poison.Lethal; } }
        public override int TreasureMapLevel { get { return 1; } }

        public override void GenerateLoot()
        {
            AddLoot( LootPack.Rich );
            AddLoot( LootPack.Average );
        }

        public CrystalElemental( Serial serial ) : base( serial )
        {
        }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            reader.ReadInt();
        }
    }

    [CorpseName( "a quagmire corpse" )]
    public class Quagmire : BaseCreature
    {
        [Constructable]
        public Quagmire() : base( AIType.AI_Melee, FightMode.Closest, 10, 1, 0.4, 0.8 )
        {
            Name = "a quagmire";
            Body = 789;
            BaseSoundID = 352;

            SetStr( 101, 130 );
            SetDex( 66, 85 );
            SetInt( 31, 55 );

            SetHits( 91, 105 );
            SetDamage( 10, 14 );

            SetSkill( SkillName.MagicResist, 65.1, 75.0 );
            SetSkill( SkillName.Tactics, 50.1, 60.0 );
            SetSkill( SkillName.Wrestling, 60.1, 80.0 );

            Fame = 1500;
            Karma = -1500;
            VirtualArmor = 32;
        }

        public override Poison PoisonImmune { get { return Poison.Lethal; } }
        public override Poison HitPoison { get { return Poison.Lethal; } }
        public override double HitPoisonChance { get { return 0.1; } }

        public override void GenerateLoot()
        {
            AddLoot( LootPack.Average );
        }

        public Quagmire( Serial serial ) : base( serial )
        {
        }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            reader.ReadInt();
        }
    }

    [CorpseName( "an orcish corpse" )]
    public class OrcBrute : BaseCreature
    {
        public override InhumanSpeech SpeechType { get { return InhumanSpeech.Orc; } }
        public override bool CanRummageCorpses { get { return true; } }
        public override Poison PoisonImmune { get { return Poison.Lethal; } }
        public override int Meat { get { return 2; } }

        [Constructable]
        public OrcBrute() : base( AIType.AI_Melee, FightMode.Closest, 10, 1, 0.2, 0.4 )
        {
            Name = "an orc brute";
            Body = 189;
            BaseSoundID = 0x45A;

            SetStr( 767, 945 );
            SetDex( 66, 75 );
            SetInt( 46, 70 );

            SetHits( 476, 552 );
            SetDamage( 20, 25 );

            SetSkill( SkillName.Macing, 90.1, 100.0 );
            SetSkill( SkillName.MagicResist, 125.1, 140.0 );
            SetSkill( SkillName.Tactics, 90.1, 100.0 );
            SetSkill( SkillName.Wrestling, 90.1, 100.0 );

            Fame = 15000;
            Karma = -15000;
            VirtualArmor = 50;

            PackItem( new IronIngot( 10 ) );

            if ( Utility.RandomDouble() < 0.05 )
                PackItem( new OrcishKinMask() );
        }

        public override void GenerateLoot()
        {
            AddLoot( LootPack.FilthyRich );
            AddLoot( LootPack.Rich );
        }

        public override bool IsEnemy( Mobile m )
        {
            if ( m.Player && m.FindItemOnLayer( Layer.Helm ) is OrcishKinMask )
                return false;

            return base.IsEnemy( m );
        }

        public override void AggressiveAction( Mobile aggressor, bool criminal )
        {
            base.AggressiveAction( aggressor, criminal );

            Item item = aggressor.FindItemOnLayer( Layer.Helm );

            if ( item is OrcishKinMask )
            {
                aggressor.Damage( 50 );
                item.Delete();
                aggressor.FixedParticles( 0x36BD, 20, 10, 5044, EffectLayer.Head );
                aggressor.PlaySound( 0x307 );
            }
        }

        public OrcBrute( Serial serial ) : base( serial )
        {
        }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            reader.ReadInt();
        }
    }
}
