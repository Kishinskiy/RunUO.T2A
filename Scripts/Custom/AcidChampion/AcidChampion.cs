using System;
using Server.Items;
using Server.Engines.CannedEvil;

namespace Server.Mobiles
{
    public class AcidChampion : BaseChampion
    {
        private DateTime m_NextSpill;

        public override ChampionSkullType SkullType { get { return ChampionSkullType.Venom; } }

        public override Type[] UniqueList { get { return new Type[] { typeof( AcidProofRobe ) }; } }

        public override Type[] SharedList
        {
            get
            {
                return new Type[]
                {
                    typeof( ANecromancerShroud ),
                    typeof( DetectiveBoots ),
                    typeof( DjinnisRing ),
                    typeof( GuantletsOfAnger )
                };
            }
        }

        public override Type[] DecorativeList { get { return new Type[] { typeof( SwampTile ), typeof( MonsterStatuette ) }; } }

        public override MonsterStatuetteType[] StatueTypes { get { return new MonsterStatuetteType[] { MonsterStatuetteType.Slime }; } }

        [Constructable]
        public AcidChampion() : base( AIType.AI_Mage, FightMode.Closest )
        {
            Name = "Vitriol";
            Title = "the Corrosive";
            Body = 158;
            BaseSoundID = 263;
            Hue = 0x3F;

            SetStr( 500, 620 );
            SetDex( 110, 180 );
            SetInt( 460, 580 );

            SetHits( 3500 );
            SetStam( 200, 300 );
            SetMana( 500, 650 );

            SetDamage( 25, 35 );

            SetSkill( SkillName.EvalInt, 95.1, 115.0 );
            SetSkill( SkillName.Magery, 95.1, 115.0 );
            SetSkill( SkillName.Meditation, 90.1, 110.0 );
            SetSkill( SkillName.MagicResist, 100.2, 130.0 );
            SetSkill( SkillName.Poisoning, 100.0 );
            SetSkill( SkillName.Tactics, 90.1, 100.0 );
            SetSkill( SkillName.Wrestling, 85.1, 100.0 );

            Fame = 22500;
            Karma = -22500;

            VirtualArmor = 60;
        }

        public override void GenerateLoot()
        {
            AddLoot( LootPack.UltraRich, 4 );
            AddLoot( LootPack.Rich );
        }

        public override bool AlwaysMurderer { get { return true; } }
        public override bool BardImmune { get { return true; } }
        public override bool Unprovokable { get { return true; } }
        public override bool Uncalmable { get { return true; } }
        public override bool BleedImmune { get { return true; } }
        public override Poison PoisonImmune { get { return Poison.Lethal; } }
        public override Poison HitPoison { get { return Poison.Lethal; } }
        public override double HitPoisonChance { get { return 0.75; } }

        public override bool ShowFameTitle { get { return false; } }
        public override bool ClickTitle { get { return false; } }

        public override Item NewHarmfulItem()
        {
            return new PoolOfAcid( TimeSpan.FromSeconds( 8.0 ), 10, 16 );
        }

        private void TrySpillAcid( Mobile target )
        {
            if ( target == null || target.Deleted || target.Map == null || Map == null || target.Map != Map )
                return;

            if ( !target.InRange( this, 12 ) || DateTime.Now < m_NextSpill )
                return;

            if ( Utility.RandomDouble() > 0.35 )
                return;

            m_NextSpill = DateTime.Now + TimeSpan.FromSeconds( 3.0 );

            SpillAcid( target, 1 );
            Effects.PlaySound( target.Location, target.Map, 0x231 );
        }

        public override void OnDamage( int amount, Mobile from, bool willKill )
        {
            if ( from != null && from != this && WillHurt( from ) )
                TrySpillAcid( from );

            base.OnDamage( amount, from, willKill );
        }

        public override void OnGaveMeleeAttack( Mobile defender )
        {
            base.OnGaveMeleeAttack( defender );

            TrySpillAcid( defender );
        }

        public override bool OnBeforeDeath()
        {
            SpillAcid( 3 );

            return base.OnBeforeDeath();
        }

        private static bool WillHurt( Mobile target )
        {
            if ( target == null || target.Deleted || !target.Alive )
                return false;

            if ( target.Player )
                return true;

            BaseCreature creature = target as BaseCreature;

            return creature != null && ( creature.Controlled || creature.Summoned );
        }

        public AcidChampion( Serial serial ) : base( serial )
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

            int version = reader.ReadInt();
        }
    }
}
