using System;
using Server;
using Server.Items;

namespace Server.Items
{
	public enum ItemPower
	{
		None,
		Minor,
		Lesser,
		Greater,
		Major,
		LesserArtifact,
		GreaterArtifact,
		MajorArtifact,
		LegendaryArtifact,
		ReforgedMinor,
		ReforgedLesser,
		ReforgedGreater,
		ReforgedMajor,
		ReforgedLegendary
	}

	public sealed class AnkhPendantAttributes
	{
		public int WeaponDamage;
		public int SpellDamage;
		public int RegenMana;
		public int AttackChance;
		public int DefendChance;
		public int BonusHits;
		public int RegenHits;
		public int RegenStam;
		public int Luck;
		public int LowerManaCost;
		public int CastRecovery;
		public int CastSpeed;
		public int BonusStr;
		public int BonusDex;
		public int BonusInt;

		public void Reset()
		{
			WeaponDamage = SpellDamage = RegenMana = AttackChance = DefendChance = 0;
			BonusHits = RegenHits = RegenStam = Luck = LowerManaCost = 0;
			CastRecovery = CastSpeed = BonusStr = BonusDex = BonusInt = 0;
		}
	}

	public sealed class AnkhPendantResistances
	{
		public int Physical;
		public int Fire;
		public int Cold;
		public int Poison;
		public int Energy;

		public void Reset()
		{
			Physical = Fire = Cold = Poison = Energy = 0;
		}
	}

	public class AnkhPendant : BaseNecklace
	{
		private ItemPower m_ItemPower;
		private AnkhPendantAttributes m_Attributes;
		private AnkhPendantResistances m_Resistances;

		public AnkhPendantAttributes Attributes
		{
			get
			{
				if ( m_Attributes == null )
					m_Attributes = new AnkhPendantAttributes();

				return m_Attributes;
			}
		}

		public AnkhPendantResistances Resistances
		{
			get
			{
				if ( m_Resistances == null )
					m_Resistances = new AnkhPendantResistances();

				return m_Resistances;
			}
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public ItemPower ItemPower
		{
			get { return m_ItemPower; }
			set { m_ItemPower = value; InvalidateProperties(); }
		}

		public override int LabelNumber { get { return 1079525; } } // Ankh Pendant

		[Constructable]
		public AnkhPendant() : base( 0x3BB5 )
		{
			Hue = Utility.RandomBool() ? 2213 : 0;
			m_Attributes = new AnkhPendantAttributes();
			m_Resistances = new AnkhPendantResistances();
			Weight = 0.1;
		}

		public AnkhPendant( Serial serial ) : base( serial )
		{
		}

		public override void OnAdded( object parent )
		{
			base.OnAdded( parent );
			RefreshEquipmentMods();
		}

		public override void OnRemoved( object parent )
		{
			base.OnRemoved( parent );
			RemoveEquipmentMods( parent as Mobile );
		}

		public void RefreshEquipmentMods()
		{
			Mobile m = Parent as Mobile;

			if ( m == null )
				return;

			RemoveEquipmentMods( m );

			if ( Attributes.BonusStr != 0 )
				m.AddStatMod( new StatMod( StatType.Str, "AnkhPendantStr", Attributes.BonusStr, TimeSpan.Zero ) );

			if ( Attributes.BonusDex != 0 )
				m.AddStatMod( new StatMod( StatType.Dex, "AnkhPendantDex", Attributes.BonusDex, TimeSpan.Zero ) );

			if ( Attributes.BonusInt != 0 )
				m.AddStatMod( new StatMod( StatType.Int, "AnkhPendantInt", Attributes.BonusInt, TimeSpan.Zero ) );
		}

		private static void RemoveEquipmentMods( Mobile m )
		{
			if ( m == null )
				return;

			m.RemoveStatMod( "AnkhPendantStr" );
			m.RemoveStatMod( "AnkhPendantDex" );
			m.RemoveStatMod( "AnkhPendantInt" );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 1 ); // version

			writer.Write( (int) m_ItemPower );

			AnkhPendantAttributes a = Attributes;
			writer.Write( a.WeaponDamage );
			writer.Write( a.SpellDamage );
			writer.Write( a.RegenMana );
			writer.Write( a.AttackChance );
			writer.Write( a.DefendChance );
			writer.Write( a.BonusHits );
			writer.Write( a.RegenHits );
			writer.Write( a.RegenStam );
			writer.Write( a.Luck );
			writer.Write( a.LowerManaCost );
			writer.Write( a.CastRecovery );
			writer.Write( a.CastSpeed );
			writer.Write( a.BonusStr );
			writer.Write( a.BonusDex );
			writer.Write( a.BonusInt );

			AnkhPendantResistances r = Resistances;
			writer.Write( r.Physical );
			writer.Write( r.Fire );
			writer.Write( r.Cold );
			writer.Write( r.Poison );
			writer.Write( r.Energy );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_Attributes = new AnkhPendantAttributes();
			m_Resistances = new AnkhPendantResistances();

			switch ( version )
			{
				case 1:
				{
					m_ItemPower = (ItemPower) reader.ReadInt();

					m_Attributes.WeaponDamage = reader.ReadInt();
					m_Attributes.SpellDamage = reader.ReadInt();
					m_Attributes.RegenMana = reader.ReadInt();
					m_Attributes.AttackChance = reader.ReadInt();
					m_Attributes.DefendChance = reader.ReadInt();
					m_Attributes.BonusHits = reader.ReadInt();
					m_Attributes.RegenHits = reader.ReadInt();
					m_Attributes.RegenStam = reader.ReadInt();
					m_Attributes.Luck = reader.ReadInt();
					m_Attributes.LowerManaCost = reader.ReadInt();
					m_Attributes.CastRecovery = reader.ReadInt();
					m_Attributes.CastSpeed = reader.ReadInt();
					m_Attributes.BonusStr = reader.ReadInt();
					m_Attributes.BonusDex = reader.ReadInt();
					m_Attributes.BonusInt = reader.ReadInt();

					m_Resistances.Physical = reader.ReadInt();
					m_Resistances.Fire = reader.ReadInt();
					m_Resistances.Cold = reader.ReadInt();
					m_Resistances.Poison = reader.ReadInt();
					m_Resistances.Energy = reader.ReadInt();
					break;
				}
				case 0:
				{
					break;
				}
			}
		}
	}
}
