using System;
using Server;

namespace Server.Items
{
	public interface IWarmClothing
	{
		int Warmth { get; }
	}

	public interface IRainClothing
	{
		bool ProtectsFromRain { get; }
	}

	public class WarmHat : BaseHat, IWarmClothing
	{
		public int Warmth { get { return 1; } }

		public override int InitMinHits { get { return 20; } }
		public override int InitMaxHits { get { return 30; } }

		[Constructable]
		public WarmHat() : base( 0x1715, 0x455 )
		{
			Name = "меховая шапка";
			Weight = 1.0;
		}

		public WarmHat( Serial serial ) : base( serial )
		{
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );
			list.Add( "Тепло: +{0}", Warmth );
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

	public class WarmJacket : BaseMiddleTorso, IWarmClothing
	{
		public int Warmth { get { return 2; } }

		[Constructable]
		public WarmJacket() : base( 0x1FA1, 0x455 )
		{
			Name = "тёплая меховая куртка";
			Weight = 4.0;
		}

		public WarmJacket( Serial serial ) : base( serial )
		{
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );
			list.Add( "Тепло: +{0}", Warmth );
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

	public class WarmLeggings : BasePants, IWarmClothing
	{
		public int Warmth { get { return 1; } }

		[Constructable]
		public WarmLeggings() : base( 0x1539, 0x455 )
		{
			Name = "тёплые меховые штаны";
			Weight = 3.0;
		}

		public WarmLeggings( Serial serial ) : base( serial )
		{
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );
			list.Add( "Тепло: +{0}", Warmth );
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

	public class WarmCloak : BaseCloak, IWarmClothing
	{
		public int Warmth { get { return 3; } }

		[Constructable]
		public WarmCloak() : base( 0x1515, 0x455 )
		{
			Name = "тёплый меховой плащ";
			Weight = 6.0;
		}

		public WarmCloak( Serial serial ) : base( serial )
		{
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );
			list.Add( "Тепло: +{0}", Warmth );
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

	public class WarmBoots : BaseShoes, IWarmClothing
	{
		public int Warmth { get { return 1; } }

		public override CraftResource DefaultResource { get { return CraftResource.RegularLeather; } }

		[Constructable]
		public WarmBoots() : base( 0x170B, 0x455 )
		{
			Name = "тёплые меховые сапоги";
			Weight = 3.0;
		}

		public WarmBoots( Serial serial ) : base( serial )
		{
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );
			list.Add( "Тепло: +{0}", Warmth );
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

	public class WarmGloves : BaseClothing, IWarmClothing
	{
		public int Warmth { get { return 1; } }

		public override CraftResource DefaultResource { get { return CraftResource.RegularLeather; } }

		[Constructable]
		public WarmGloves() : base( 0x13C6, Layer.Gloves, 0x455 )
		{
			Name = "тёплые меховые перчатки";
			Weight = 1.0;
		}

		public WarmGloves( Serial serial ) : base( serial )
		{
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );
			list.Add( "Тепло: +{0}", Warmth );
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

	public class RainCloak : BaseCloak, IRainClothing
	{
		public bool ProtectsFromRain { get { return true; } }

		[Constructable]
		public RainCloak() : base( 0x1515, 0x483 )
		{
			Name = "плащ от дождя";
			Weight = 5.0;
		}

		public RainCloak( Serial serial ) : base( serial )
		{
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );
			list.Add( "Защита от дождя" );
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
