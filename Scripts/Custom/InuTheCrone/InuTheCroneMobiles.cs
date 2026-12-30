using System;
using Server;
using Server.Items;

namespace Server.Mobiles
{
	public class InuCrone : BaseCreature
	{
		public override bool IsInvulnerable { get { return true; } }
		public override bool BardImmune { get { return true; } }
		public override bool Commandable { get { return false; } }

		[Constructable]
		public InuCrone() : base( AIType.AI_Animal, FightMode.None, 10, 1, 0.2, 0.4 )
		{
			Name = "Inu the Crone";
			Title = "the Crone";
			Body = 0x191;
			Female = true;
			Hue = Utility.RandomSkinHue();
			SetStr( 35, 45 );
			SetDex( 35, 45 );
			SetInt( 180, 220 );
			SetHits( 5000 );
			SetStam( 100 );
			SetMana( 500 );
			Fame = 5000;
			Karma = 20000;
			CantWalk = true;
			RangeHome = 0;

			AddItem( new Robe( 0x455 ) );
			AddItem( new Sandals( 0x455 ) );
			Utility.AssignRandomHair( this );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from is PlayerMobile && from.Alive && InRange( from.Location, 5 ) )
			{
				Direction = GetDirectionTo( from );
				Server.Custom.InuTheCrone.InuTheCroneQuestSystem.InteractInu( from );
			}
			else
			{
				base.OnDoubleClick( from );
			}
		}

		public InuCrone( Serial serial ) : base( serial )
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

	public class KuraiKabuto : BaseCreature
	{
		public override bool IsInvulnerable { get { return true; } }
		public override bool BardImmune { get { return true; } }
		public override bool Commandable { get { return false; } }

		[Constructable]
		public KuraiKabuto() : base( AIType.AI_Animal, FightMode.None, 10, 1, 0.2, 0.4 )
		{
			Name = "Kurai Kabuto";
			Title = "the Rune Beetle";
			Body = 244;
			Female = false;
			SetStr( 80 );
			SetDex( 80 );
			SetInt( 200 );
			SetHits( 5000 );
			Fame = 0;
			Karma = 5000;
			CantWalk = true;
			RangeHome = 0;
			BaseSoundID = 0x4E7;
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from is PlayerMobile && from.Alive && InRange( from.Location, 5 ) )
			{
				Direction = GetDirectionTo( from );
				Server.Custom.InuTheCrone.InuTheCroneQuestSystem.InteractKurai( from );
			}
			else
			{
				base.OnDoubleClick( from );
			}
		}

		public KuraiKabuto( Serial serial ) : base( serial )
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

	public class OddaTheScribe : BaseCreature
	{
		public override bool IsInvulnerable { get { return true; } }
		public override bool BardImmune { get { return true; } }
		public override bool Commandable { get { return false; } }

		[Constructable]
		public OddaTheScribe() : base( AIType.AI_Animal, FightMode.None, 10, 1, 0.2, 0.4 )
		{
			Name = "Odda";
			Title = "the Scribe";
			Body = 0x191;
			Female = true;
			Hue = Utility.RandomSkinHue();
			SetStr( 45, 55 );
			SetDex( 45, 55 );
			SetInt( 120, 150 );
			SetHits( 5000 );
			Fame = 1000;
			Karma = 5000;
			CantWalk = true;
			RangeHome = 0;

			AddItem( new Robe( 0x4A9 ) );
			AddItem( new Shoes( 0x4A9 ) );
			Utility.AssignRandomHair( this );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from is PlayerMobile && from.Alive && InRange( from.Location, 5 ) )
			{
				Direction = GetDirectionTo( from );
				Server.Custom.InuTheCrone.InuTheCroneQuestSystem.InteractOdda( from );
			}
			else
			{
				base.OnDoubleClick( from );
			}
		}

		public OddaTheScribe( Serial serial ) : base( serial )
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
