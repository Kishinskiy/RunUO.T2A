using System;
using Server;
using Server.Items;

namespace Server.Items
{
	public class InuRuneTablet : Item
	{
		[Constructable]
		public InuRuneTablet() : base( 0x0FF2 )
		{
			Name = "каменная табличка «Studies: The Shattering»";
			Hue = 0x835;
			Movable = false;
			Weight = 1.0;
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from == null || !from.Alive )
				return;

			if ( !from.InRange( GetWorldLocation(), 3 ) )
			{
				from.SendLocalizedMessage( 500446 );
				return;
			}

			Server.Custom.InuTheCrone.InuTheCroneQuestSystem.ReadTablet( from );
		}

		public InuRuneTablet( Serial serial ) : base( serial )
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

	public class InuCharvoryNote : Item
	{
		[Constructable]
		public InuCharvoryNote() : base( 0x14EE )
		{
			Name = "записка с паролем Ину";
			Hue = 0x455;
			Weight = 1.0;
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from == null || !from.Alive )
				return;

			if ( !from.InRange( GetWorldLocation(), 3 ) )
			{
				from.SendLocalizedMessage( 500446 );
				return;
			}

			from.SendMessage( 0x35, "На записке рукой Ину выведено тайное слово: charvory." );
		}

		public InuCharvoryNote( Serial serial ) : base( serial )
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
