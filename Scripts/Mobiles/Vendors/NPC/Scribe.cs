using System;
using System.Collections.Generic;
using Server.Engines.BulkOrders;
using Server.Items;

namespace Server.Mobiles
{
    public class Scribe : BaseVendor
	{
		private List<SBInfo> m_SBInfos = new List<SBInfo>();
		protected override List<SBInfo> SBInfos{ get { return m_SBInfos; } }

		public override NpcGuild NpcGuild{ get{ return NpcGuild.MagesGuild; } }

		private DateTime m_NextShush;
		public static readonly TimeSpan ShushDelay = TimeSpan.FromMinutes( 1 );

		[Constructable]
		public Scribe() : base( "the scribe" )
		{
			SetSkill( SkillName.EvalInt, 60.0, 83.0 );
			SetSkill( SkillName.Inscribe, 90.0, 100.0 );
		}

		public override void InitSBInfo()
		{
			m_SBInfos.Add( new SBScribe() );
		}

		public override VendorShoeType ShoeType
		{
			get{ return Utility.RandomBool() ? VendorShoeType.Shoes : VendorShoeType.Sandals; }
		}

		public override void InitOutfit()
		{
			base.InitOutfit();

			AddItem( new Server.Items.Robe( Utility.RandomNeutralHue() ) );
		}

		public override bool HandlesOnSpeech( Mobile from )
		{
			return from.Player;
		}

		public override void OnSpeech( SpeechEventArgs e )
		{
			base.OnSpeech( e );

			if ( !e.Handled && m_NextShush <= DateTime.Now && InLOS( e.Mobile ) )
			{
				Direction = GetDirectionTo( e.Mobile );

				PlaySound( Female ? 0x32F : 0x441 );
				PublicOverheadMessage( Network.MessageType.Regular, 0x3B2, 1073990 ); // Shhhh!

				m_NextShush = DateTime.Now + ShushDelay;
				e.Handled = true;
			}
		}


		#region Bulk Orders
		public override Item CreateBulkOrder( Mobile from, bool fromContextMenu )
		{
			PlayerMobile pm = from as PlayerMobile;

			if ( pm != null && pm.NextInscriptionBulkOrder == TimeSpan.Zero && ( fromContextMenu || 0.2 > Utility.RandomDouble() ) )
			{
				double theirSkill = pm.Skills[SkillName.Inscribe].Base;

				if ( theirSkill >= 70.1 )
					pm.NextInscriptionBulkOrder = TimeSpan.FromHours( 6.0 );
				else if ( theirSkill >= 50.1 )
					pm.NextInscriptionBulkOrder = TimeSpan.FromHours( 2.0 );
				else
					pm.NextInscriptionBulkOrder = TimeSpan.FromHours( 1.0 );

				if ( theirSkill >= 70.1 && ( ( theirSkill - 40.0 ) / 300.0 ) > Utility.RandomDouble() )
					return new LargeInscriptionBOD();

				return SmallInscriptionBOD.CreateRandomFor( from );
			}

			return null;
		}

		public override bool IsValidBulkOrder( Item item )
		{
			return ( item is SmallInscriptionBOD || item is LargeInscriptionBOD );
		}

		public override bool SupportsBulkOrders( Mobile from )
		{
			return ( from is PlayerMobile && from.Skills[SkillName.Inscribe].Base > 0 );
		}

		public override TimeSpan GetNextBulkOrder( Mobile from )
		{
			if ( from is PlayerMobile )
				return ( (PlayerMobile)from ).NextInscriptionBulkOrder;

			return TimeSpan.Zero;
		}
		#endregion

		public Scribe( Serial serial ) : base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();
		}
	}
}