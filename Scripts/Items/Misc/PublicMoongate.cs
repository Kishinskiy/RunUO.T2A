using System;
using System.Collections.Generic;
using Server.Commands;
using Server.Mobiles;
using Server.Network;
using Server.Spells;

namespace Server.Items
{
	public class PublicMoongate : Item
	{
		public override bool ForceShowProperties { get { return ObjectPropertyList.Enabled; } }

		[Constructable]
		public PublicMoongate() : base( 0xF6C )
		{
			Movable = false;
			Light = LightType.Circle300;
		}

		public PublicMoongate( Serial serial ) : base( serial )
		{
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( !from.Player )
				return;

			if ( from.InRange( GetWorldLocation(), 1 ) )
				UseGate( from );
			else
				from.SendLocalizedMessage( 500446 ); // That is too far away.
		}

		public override void OnSingleClick( Mobile from )
		{
			int steps = GetStepCount();

			if ( steps == 0 )
			{
				from.Send( new AsciiMessage( Serial, ItemID, MessageType.Label, 0, 3, "", "Through the moongate you see nothing." ) );
				return;
			}

			PMEntry dest = GetDestination( steps );

			if ( dest == null )
			{
				base.OnSingleClick( from );
				return;
			}

			from.Send( new AsciiMessage( Serial, ItemID, MessageType.Label, 0, 3, "", String.Format( "Through the moongate you {0}", dest.Description ) ) );
		}

		public override bool OnMoveOver( Mobile m )
		{
			// Cancel the step onto the gate if it teleported the player.
			if ( m.Player && UseGate( m ) )
				return false;

			return true;
		}

		public bool UseGate( Mobile m )
		{
			if ( m.Criminal )
			{
				m.SendLocalizedMessage( 1005561, "", 0x22 ); // Thou'rt a criminal and cannot escape so easily.
				return false;
			}
			else if ( SpellHelper.CheckCombat( m ) )
			{
				m.SendLocalizedMessage( 1005564, "", 0x22 ); // Wouldst thou flee during the heat of battle??
				return false;
			}
			else if ( m.Spell != null )
			{
				m.SendLocalizedMessage( 1049616 ); // You are too busy to do that at the moment.
				return false;
			}

			int steps = GetStepCount();

			// Original T2A "Nowhere" phase: stepping through the gate does nothing.
			if ( steps == 0 )
				return false;

			PMEntry dest = GetDestination( steps );

			if ( dest == null )
				return false;

			PMList list = PMList.Felucca;

			BaseCreature.TeleportPets( m, dest.Location, list.Map );

			m.Combatant = null;
			m.Warmode = false;
			m.MoveToWorld( dest.Location, list.Map );

			Effects.PlaySound( dest.Location, list.Map, 0x1FE );

			return true;
		}

		private PMEntry GetDestination( int steps )
		{
			PMEntry[] entries = PMList.Felucca.Entries;

			if ( entries == null || entries.Length == 0 )
				return null;

			return entries[(FindGateIndex() + steps) % entries.Length];
		}

		private int FindGateIndex()
		{
			PMEntry[] entries = PMList.Felucca.Entries;
			int bestIndex = 0;
			int bestDistance = Int32.MaxValue;

			for ( int i = 0; i < entries.Length; ++i )
			{
				int dx = X - entries[i].Location.X;
				int dy = Y - entries[i].Location.Y;
				int distance = (dx * dx) + (dy * dy);

				if ( distance < bestDistance )
				{
					bestDistance = distance;
					bestIndex = i;
				}
			}

			return bestIndex;
		}

		private int GetStepCount()
		{
			// Number of clockwise town-ring steps from Felucca's moon phase
			// to Trammel's moon phase.
			int felucca = (int) Clock.GetFeluccaMoonPhase( X );
			int trammel = (int) Clock.GetTrammelMoonPhase( X );

			return (felucca - trammel + 8) % 8;
		}

		public static int GetStepCount( int hours, int minutes )
		{
			// Original T2A timetable (repeats every two UO hours), equivalent
			// to the two-moon phase difference above:
			// 0: 00-10, 1: 10-30, 2: 30-40, 3: 40-60,
			// 4: 60-70, 5: 70-90, 6: 90-100, 7: 100-120.
			int cycle = ((hours * 60) + minutes) % 120;

			if ( cycle < 10 )
				return 0;
			if ( cycle < 30 )
				return 1;
			if ( cycle < 40 )
				return 2;
			if ( cycle < 60 )
				return 3;
			if ( cycle < 70 )
				return 4;
			if ( cycle < 90 )
				return 5;
			if ( cycle < 100 )
				return 6;

			return 7;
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

		public static void Initialize()
		{
			CommandSystem.Register( "MoonGen", AccessLevel.Administrator, new CommandEventHandler( MoonGen_OnCommand ) );
			CommandSystem.Register( "MoonTime", AccessLevel.Administrator, new CommandEventHandler( MoonTime_OnCommand ) );
			CommandSystem.Register( "MoonStep", AccessLevel.Administrator, new CommandEventHandler( MoonStep_OnCommand ) );
		}

		[Usage( "MoonTime" )]
		[Description( "Shows current local UO time, moon phases and moongate steps." )]
		private static void MoonTime_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;
			int hours, minutes, totalMinutes;

			Clock.GetTime( null, from.X, out hours, out minutes, out totalMinutes );

			MoonPhase felucca = Clock.GetFeluccaMoonPhase( from.X );
			MoonPhase trammel = Clock.GetTrammelMoonPhase( from.X );
			int steps = ((int) felucca - (int) trammel + 8) % 8;

			from.SendMessage( "UO time: {0:D2}:{1:D2} | Felucca: {2} | Trammel: {3} | steps: {4}{5}",
				hours, minutes, felucca, trammel, steps, steps == 0 ? " (Nowhere)" : "" );

			if ( Clock.TestOffsetMinutes != 0 )
				from.SendMessage( "Moongate test offset: {0} UO minutes.", Clock.TestOffsetMinutes );
		}

		[Usage( "MoonStep <0-7|reset>" )]
		[Description( "Sets the test UO time offset so the local moongate uses the given number of steps (0 = Nowhere), or resets to normal time." )]
		private static void MoonStep_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( e.Arguments.Length == 0 )
			{
				from.SendMessage( "Usage: MoonStep <0-7|reset>" );
				return;
			}

			if ( Insensitive.Equals( e.Arguments[0], "reset" ) )
			{
				Clock.TestOffsetMinutes = 0;
				from.SendMessage( "Moongate test time offset reset." );
				MoonTime_OnCommand( e );
				return;
			}

			int steps;

			if ( !Int32.TryParse( e.Arguments[0], out steps ) || steps < 0 || steps > 7 )
			{
				from.SendMessage( "Usage: MoonStep <0-7|reset>" );
				return;
			}

			// Middle of each phase interval in the 120-minute T2A timetable:
			// 0: 0-10, 1: 10-30, 2: 30-40, 3: 40-60,
			// 4: 60-70, 5: 70-90, 6: 90-100, 7: 100-120.
			int[] cycleMiddle = new int[] { 5, 20, 35, 50, 65, 80, 95, 110 };

			Clock.TestOffsetMinutes = cycleMiddle[steps] - (Clock.GetRawTimeMinutes( from.X ) % 120);

			from.SendMessage( "Moongate test steps set to {0}{1}.", steps, steps == 0 ? " (Nowhere)" : "" );
			MoonTime_OnCommand( e );
		}

		[Usage( "MoonGen" )]
		[Description( "Generates public moongates. Removes all old moongates." )]
		public static void MoonGen_OnCommand( CommandEventArgs e )
		{
			DeleteAll();

			int count = 0;

			count += MoonGen( PMList.Felucca );

			World.Broadcast( 0x35, true, "{0} moongates generated.", count );
		}

		private static void DeleteAll()
		{
			List<Item> list = new List<Item>();

			foreach ( Item item in World.Items.Values )
			{
				if ( item is PublicMoongate )
					list.Add( item );
			}

			foreach ( Item item in list )
				item.Delete();

			if ( list.Count > 0 )
				World.Broadcast( 0x35, true, "{0} moongates removed.", list.Count );
		}

		private static int MoonGen( PMList list )
		{
			foreach ( PMEntry entry in list.Entries )
			{
				Item item = new PublicMoongate();

				item.MoveToWorld( entry.Location, list.Map );
			}

			return list.Entries.Length;
		}
	}

	public class PMEntry
	{
		private Point3D m_Location;
		private int m_Number;
		private string m_Description;

		public Point3D Location
		{
			get
			{
				return m_Location;
			}
		}

		public int Number
		{
			get
			{
				return m_Number;
			}
		}

		public string Description
		{
			get
			{
				return m_Description;
			}
		}

		public PMEntry( Point3D loc, int number ) : this( loc, number, "" )
		{
		}

		public PMEntry( Point3D loc, int number, string description )
		{
			m_Location = loc;
			m_Number = number;
			m_Description = description;
		}
	}

	public class PMList
	{
		private int m_Number, m_SelNumber;
		private Map m_Map;
		private PMEntry[] m_Entries;

		public int Number
		{
			get
			{
				return m_Number;
			}
		}

		public int SelNumber
		{
			get
			{
				return m_SelNumber;
			}
		}

		public Map Map
		{
			get
			{
				return m_Map;
			}
		}

		public PMEntry[] Entries
		{
			get
			{
				return m_Entries;
			}
		}

		public PMList( int number, int selNumber, Map map, PMEntry[] entries )
		{
			m_Number = number;
			m_SelNumber = selNumber;
			m_Map = map;
			m_Entries = entries;
		}

		// Original T2A town ring, in clockwise travel order.
		public static readonly PMList Felucca =
			new PMList( 1012001, 1012013, Map.Felucca, new PMEntry[]
				{
					new PMEntry( new Point3D( 1336, 1997, 5 ), 1012004, "see a road to the east and mountains in the distance to the west." ), // Britain
					new PMEntry( new Point3D( 4467, 1283, 5 ), 1012003, "see a small escarpment to the south and a large city to the north." ), // Moonglow
					new PMEntry( new Point3D( 3563, 2139, Map.Felucca.GetAverageZ( 3563, 2139 ) ), 1012010, "see what appears to be a small peninsula covered in lush foliage." ), // Magincia
					new PMEntry( new Point3D(  643, 2067, 5 ), 1012009, "see a small city to the south, while a vast ocean lies in all other directions." ), // Skara Brae
					new PMEntry( new Point3D( 1828, 2948,-20), 1012008, "see a large sandstone city standing on a far bank of the river to the north." ), // Trinsic
					new PMEntry( new Point3D( 2701,  692, 5 ), 1012007, "can just make out a road to the southwest and a river to the north." ), // Minoc
					new PMEntry( new Point3D(  771,  752, 5 ), 1012006, "see deep forest on all sides." ), // Yew
					new PMEntry( new Point3D( 1499, 3771, 5 ), 1012005, "see a vast body of water to the east while to the west a city can be seen nearby." ) // Jhelom
				} );

		public static readonly PMList[] UORLists		= new PMList[] { Felucca };
		public static readonly PMList[] UORListsYoung	= new PMList[] { Felucca };
		public static readonly PMList[] LBRLists		= new PMList[] { Felucca };
		public static readonly PMList[] LBRListsYoung	= new PMList[] { Felucca };
		public static readonly PMList[] AOSLists		= new PMList[] { Felucca };
		public static readonly PMList[] AOSListsYoung	= new PMList[] { Felucca };
		public static readonly PMList[] SELists			= new PMList[] { Felucca };
		public static readonly PMList[] SEListsYoung	= new PMList[] { Felucca };
		public static readonly PMList[] RedLists		= new PMList[] { Felucca };
		public static readonly PMList[] SigilLists		= new PMList[] { Felucca };
	}
}
