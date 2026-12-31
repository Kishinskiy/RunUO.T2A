using System;
using System.Collections.Generic;
using Server.Commands;
using Server.Gumps;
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
			MoongateWorld world;

			if ( MoongateSettings.Mode != MoongateMode.T2A || !TryGetWorld( Map, out world ) || !MoongateSettings.IsWorldEnabled( world ) )
			{
				base.OnSingleClick( from );
				return;
			}

			PMList list = GetClassicList( world );

			if ( list == null || list.Entries == null || list.Entries.Length == 0 )
			{
				base.OnSingleClick( from );
				return;
			}

			int steps = GetStepCount();

			if ( steps == 0 )
			{
				from.Send( new AsciiMessage( Serial, ItemID, MessageType.Label, 0, 3, "", "Through the moongate you see nothing." ) );
				return;
			}

			PMEntry dest = GetDestination( steps, list.Entries );

			if ( dest == null )
			{
				base.OnSingleClick( from );
				return;
			}

			from.Send( new AsciiMessage( Serial, ItemID, MessageType.Label, 0, 3, "", String.Format( "Through the moongate you {0}", dest.Description ) ) );
		}

		public override bool HandlesOnMovement { get { return true; } }

		public override void OnMovement( Mobile m, Point3D oldLocation )
		{
			if ( m is PlayerMobile && MoongateSettings.Mode == MoongateMode.Modern )
			{
				if ( !Utility.InRange( m.Location, this.Location, 1 ) && Utility.InRange( oldLocation, this.Location, 1 ) )
					m.CloseGump( typeof( MoongateGump ) );
			}
		}

		public override bool OnMoveOver( Mobile m )
		{
			if ( m.Player )
			{
				if ( MoongateSettings.Mode == MoongateMode.T2A )
				{
					// Cancel the step onto the gate if it teleported the player.
					if ( UseGate( m ) )
						return false;
				}
				else
				{
					UseGate( m );
				}
			}

			return true;
		}

		public bool UseGate( Mobile m )
		{
			MoongateWorld sourceWorld;

			if ( !TryGetWorld( m.Map, out sourceWorld ) || !MoongateSettings.IsWorldEnabled( sourceWorld ) )
			{
				m.SendMessage( 0x22, "Публичные лунные врата в этом мире отключены настройками сервера." );
				return false;
			}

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

			if ( MoongateSettings.Mode == MoongateMode.T2A )
				return UseClassicGate( m, sourceWorld );

			return OpenModernGump( m );
		}

		private bool UseClassicGate( Mobile m, MoongateWorld world )
		{
			PMList list = GetClassicList( world );

			if ( list == null || list.Entries == null || list.Entries.Length == 0 )
				return false;

			int steps = GetStepCount();

			// Original T2A "Nowhere" phase: stepping through the gate does nothing.
			if ( steps == 0 )
				return false;

			PMEntry dest = GetDestination( steps, list.Entries );

			if ( dest == null )
				return false;

			BaseCreature.TeleportPets( m, dest.Location, m.Map );

			m.Combatant = null;
			m.Warmode = false;
			m.MoveToWorld( dest.Location, m.Map );

			Effects.PlaySound( dest.Location, m.Map, 0x1FE );

			return true;
		}

		private bool OpenModernGump( Mobile m )
		{
			if ( GetModernListsFor( m ).Length == 0 )
			{
				m.SendMessage( 0x22, "Для публичных лунных врат не настроен ни один доступный мир." );
				return false;
			}

			m.CloseGump( typeof( MoongateGump ) );
			m.SendGump( new MoongateGump( m, this ) );

			if ( !m.Hidden || m.AccessLevel == AccessLevel.Player )
				Effects.PlaySound( m.Location, m.Map, 0x20E );

			return true;
		}

		private PMEntry GetDestination( int steps, PMEntry[] entries )
		{
			if ( entries == null || entries.Length == 0 )
				return null;

			return entries[(FindGateIndex( entries ) + steps) % entries.Length];
		}

		private int FindGateIndex( PMEntry[] entries )
		{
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
		[Description( "Shows current local UO time, moon phases, moongate steps and moongate configuration." )]
		private static void MoonTime_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;
			int hours, minutes, totalMinutes;

			Clock.GetTime( null, from.X, out hours, out minutes, out totalMinutes );

			MoonPhase felucca = Clock.GetFeluccaMoonPhase( from.X );
			MoonPhase trammel = Clock.GetTrammelMoonPhase( from.X );
			int steps = ((int) felucca - (int) trammel + 8) % 8;

			from.SendMessage( "Moongates: mode={0} | worlds={1}", MoongateSettings.GetModeDisplayName(), MoongateSettings.GetWorldsDisplayName() );

			string stepsNote = MoongateSettings.Mode == MoongateMode.T2A
				? (steps == 0 ? " (Nowhere)" : "")
				: " (not used in Modern mode)";

			from.SendMessage( "UO time: {0:D2}:{1:D2} | Felucca: {2} | Trammel: {3} | steps: {4}{5}",
				hours, minutes, felucca, trammel, steps, stepsNote );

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
		[Description( "Generates public moongates for configured worlds and mode. Removes all old moongates." )]
		public static void MoonGen_OnCommand( CommandEventArgs e )
		{
			DeleteAll();

			int count = 0;
			MoongateWorld[] worlds = MoongateSettings.Worlds;

			for ( int i = 0; i < worlds.Length; ++i )
			{
				MoongateWorld world = worlds[i];
				Map map = MoongateSettings.GetMap( world );

				if ( map == null || map == Map.Internal )
				{
					Console.WriteLine( "Moongates: skipping unavailable world {0}.", MoongateSettings.GetWorldName( world ) );
					e.Mobile.SendMessage( 0x22, "Moongates: world {0} is unavailable in the current expansion or client files; skipped.", MoongateSettings.GetWorldName( world ) );
					continue;
				}

				PMList list;

				if ( MoongateSettings.Mode == MoongateMode.T2A )
				{
					list = GetClassicList( world );

					if ( list == null )
					{
						Console.WriteLine( "Moongates: skipping {0}: classic T2A ring is only supported on Felucca and Trammel.", MoongateSettings.GetWorldName( world ) );
						e.Mobile.SendMessage( 0x22, "Moongates: classic T2A mode is not supported on {0}; skipped.", MoongateSettings.GetWorldName( world ) );
						continue;
					}
				}
				else
				{
					list = GetModernList( world );

					if ( list == null )
						continue;
				}

				count += MoonGen( list );
			}

			World.Broadcast( 0x35, true, "{0} moongates generated ({1} mode, worlds: {2}).",
				count, MoongateSettings.GetModeConfigName(), MoongateSettings.GetWorldsDisplayName() );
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
			if ( list == null || list.Map == null || list.Map == Map.Internal || list.Entries == null )
				return 0;

			foreach ( PMEntry entry in list.Entries )
			{
				Item item = new PublicMoongate();

				item.MoveToWorld( entry.Location, list.Map );

				if ( entry.Number == 1060642 ) // Umbra
					item.Hue = 0x497;
			}

			return list.Entries.Length;
		}

		internal static bool TryGetWorld( Map map, out MoongateWorld world )
		{
			if ( map != null )
			{
				if ( map == Map.Felucca )
				{
					world = MoongateWorld.Felucca;
					return true;
				}

				if ( map == Map.Trammel )
				{
					world = MoongateWorld.Trammel;
					return true;
				}

				if ( map == Map.Ilshenar )
				{
					world = MoongateWorld.Ilshenar;
					return true;
				}
			}

			world = MoongateWorld.Felucca;
			return false;
		}

		internal static PMList GetClassicList( MoongateWorld world )
		{
			switch ( world )
			{
				case MoongateWorld.Felucca:
					return PMList.Felucca;
				case MoongateWorld.Trammel:
					return PMList.TrammelClassic;
				default:
					return null;
			}
		}

		internal static PMList GetModernList( MoongateWorld world )
		{
			switch ( world )
			{
				case MoongateWorld.Felucca:
					return PMList.FeluccaModern;
				case MoongateWorld.Trammel:
					return PMList.Trammel;
				case MoongateWorld.Ilshenar:
					return PMList.Ilshenar;
				default:
					return null;
			}
		}

		internal static PMList[] GetModernListsFor( Mobile mobile )
		{
			List<PMList> lists = new List<PMList>();
			MoongateWorld[] worlds = MoongateSettings.Worlds;

			for ( int i = 0; i < worlds.Length; ++i )
			{
				MoongateWorld world = worlds[i];

				if ( mobile != null && mobile.Player )
				{
					if ( mobile.Kills >= 5 && world != MoongateWorld.Felucca )
						continue;

					PlayerMobile pm = mobile as PlayerMobile;

					if ( pm != null && pm.Young && world == MoongateWorld.Felucca )
						continue;
				}

				Map map = MoongateSettings.GetMap( world );

				if ( map == null || map == Map.Internal )
					continue;

				PMList list = GetModernList( world );

				if ( list != null && !lists.Contains( list ) )
					lists.Add( list );
			}

			if ( mobile != null )
			{
				for ( int i = 0; i < lists.Count; ++i )
				{
					if ( lists[i].Map == mobile.Map )
					{
						PMList temp = lists[i];

						lists.RemoveAt( i );
						lists.Insert( 0, temp );
						break;
					}
				}
			}

			return lists.ToArray();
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

		private static int GetAverageZ( Map map, int x, int y )
		{
			if ( map == null || map == Map.Internal )
				return 0;

			return map.GetAverageZ( x, y );
		}

		// Original T2A town ring, in clockwise travel order (classic mode).
		public static readonly PMList Felucca =
			new PMList( 1012001, 1012013, Map.Felucca, new PMEntry[]
				{
					new PMEntry( new Point3D( 1336, 1997, 5 ), 1012004, "see a road to the east and mountains in the distance to the west." ), // Britain
					new PMEntry( new Point3D( 4467, 1283, 5 ), 1012003, "see a small escarpment to the south and a large city to the north." ), // Moonglow
					new PMEntry( new Point3D( 3563, 2139, GetAverageZ( Map.Felucca, 3563, 2139 ) ), 1012010, "see what appears to be a small peninsula covered in lush foliage." ), // Magincia
					new PMEntry( new Point3D(  643, 2067, 5 ), 1012009, "see a small city to the south, while a vast ocean lies in all other directions." ), // Skara Brae
					new PMEntry( new Point3D( 1828, 2948,-20), 1012008, "see a large sandstone city standing on a far bank of the river to the north." ), // Trinsic
					new PMEntry( new Point3D( 2701,  692, 5 ), 1012007, "can just make out a road to the southwest and a river to the north." ), // Minoc
					new PMEntry( new Point3D(  771,  752, 5 ), 1012006, "see deep forest on all sides." ), // Yew
					new PMEntry( new Point3D( 1499, 3771, 5 ), 1012005, "see a vast body of water to the east while to the west a city can be seen nearby." ) // Jhelom
				} );

		// The same classic ring on Trammel (used only when Trammel is enabled
		// in classic T2A mode).
		public static readonly PMList TrammelClassic =
			new PMList( 1012000, 1012012, Map.Trammel, new PMEntry[]
				{
					new PMEntry( new Point3D( 1336, 1997, 5 ), 1012004, "see a road to the east and mountains in the distance to the west." ), // Britain
					new PMEntry( new Point3D( 4467, 1283, 5 ), 1012003, "see a small escarpment to the south and a large city to the north." ), // Moonglow
					new PMEntry( new Point3D( 3563, 2139, GetAverageZ( Map.Trammel, 3563, 2139 ) ), 1012010, "see what appears to be a small peninsula covered in lush foliage." ), // Magincia
					new PMEntry( new Point3D(  643, 2067, 5 ), 1012009, "see a small city to the south, while a vast ocean lies in all other directions." ), // Skara Brae
					new PMEntry( new Point3D( 1828, 2948,-20), 1012008, "see a large sandstone city standing on a far bank of the river to the north." ), // Trinsic
					new PMEntry( new Point3D( 2701,  692, 5 ), 1012007, "can just make out a road to the southwest and a river to the north." ), // Minoc
					new PMEntry( new Point3D(  771,  752, 5 ), 1012006, "see deep forest on all sides." ), // Yew
					new PMEntry( new Point3D( 1499, 3771, 5 ), 1012005, "see a vast body of water to the east while to the west a city can be seen nearby." ) // Jhelom
				} );

		// Later-era destination lists used in modern (gump) mode.
		public static readonly PMList FeluccaModern =
			new PMList( 1012001, 1012013, Map.Felucca, new PMEntry[]
				{
					new PMEntry( new Point3D( 4467, 1283, 5 ), 1012003 ), // Moonglow
					new PMEntry( new Point3D( 1336, 1997, 5 ), 1012004 ), // Britain
					new PMEntry( new Point3D( 1499, 3771, 5 ), 1012005 ), // Jhelom
					new PMEntry( new Point3D(  771,  752, 5 ), 1012006 ), // Yew
					new PMEntry( new Point3D( 2701,  692, 5 ), 1012007 ), // Minoc
					new PMEntry( new Point3D( 1828, 2948,-20), 1012008 ), // Trinsic
					new PMEntry( new Point3D(  643, 2067, 5 ), 1012009 ), // Skara Brae
					new PMEntry( new Point3D( 3563, 2139, GetAverageZ( Map.Felucca, 3563, 2139 ) ), 1012010 ), // Magincia
					new PMEntry( new Point3D( 2711, 2234, 0 ), 1019001 )  // Buccaneer's Den
				} );

		public static readonly PMList Trammel =
			new PMList( 1012000, 1012012, Map.Trammel, new PMEntry[]
				{
					new PMEntry( new Point3D( 4467, 1283, 5 ), 1012003 ), // Moonglow
					new PMEntry( new Point3D( 1336, 1997, 5 ), 1012004 ), // Britain
					new PMEntry( new Point3D( 1499, 3771, 5 ), 1012005 ), // Jhelom
					new PMEntry( new Point3D(  771,  752, 5 ), 1012006 ), // Yew
					new PMEntry( new Point3D( 2701,  692, 5 ), 1012007 ), // Minoc
					new PMEntry( new Point3D( 1828, 2948,-20), 1012008 ), // Trinsic
					new PMEntry( new Point3D(  643, 2067, 5 ), 1012009 ), // Skara Brae
					new PMEntry( new Point3D( 3563, 2139, GetAverageZ( Map.Trammel, 3563, 2139 ) ), 1012010 ), // Magincia
					new PMEntry( new Point3D( 3450, 2677, 25), 1078098 )  // New Haven
				} );

		public static readonly PMList Ilshenar =
			new PMList( 1012002, 1012014, Map.Ilshenar, new PMEntry[]
				{
					new PMEntry( new Point3D( 1215,  467, -13 ), 1012015 ), // Compassion
					new PMEntry( new Point3D(  722, 1366, -60 ), 1012016 ), // Honesty
					new PMEntry( new Point3D(  744,  724, -28 ), 1012017 ), // Honor
					new PMEntry( new Point3D(  281, 1016,   0 ), 1012018 ), // Humility
					new PMEntry( new Point3D(  987, 1011, -32 ), 1012019 ), // Justice
					new PMEntry( new Point3D( 1174, 1286, -30 ), 1012020 ), // Sacrifice
					new PMEntry( new Point3D( 1532, 1340, - 3 ), 1012021 ), // Spirituality
					new PMEntry( new Point3D(  528,  216, -45 ), 1012022 ), // Valor
					new PMEntry( new Point3D( 1721,  218,  96 ), 1019000 )  // Chaos
				} );

		public static readonly PMList[] UORLists		= new PMList[] { Trammel, FeluccaModern };
		public static readonly PMList[] UORListsYoung	= new PMList[] { Trammel };
		public static readonly PMList[] LBRLists		= new PMList[] { Trammel, FeluccaModern, Ilshenar };
		public static readonly PMList[] LBRListsYoung	= new PMList[] { Trammel, Ilshenar };
		public static readonly PMList[] AOSLists		= new PMList[] { Trammel, FeluccaModern, Ilshenar };
		public static readonly PMList[] AOSListsYoung	= new PMList[] { Trammel, Ilshenar };
		public static readonly PMList[] SELists			= new PMList[] { Trammel, FeluccaModern, Ilshenar };
		public static readonly PMList[] SEListsYoung	= new PMList[] { Trammel, Ilshenar };
		public static readonly PMList[] RedLists		= new PMList[] { FeluccaModern };
		public static readonly PMList[] SigilLists		= new PMList[] { FeluccaModern };
	}

	internal enum MoongateMode
	{
		T2A,
		Modern
	}

	internal enum MoongateWorld
	{
		Felucca,
		Trammel,
		Ilshenar
	}

	internal static class MoongateSettings
	{
		private static bool m_Loaded;
		private static MoongateMode m_Mode;
		private static MoongateWorld[] m_Worlds;
		private static Dictionary<string, string> m_Values;

		public static MoongateMode Mode
		{
			get
			{
				EnsureLoaded();
				return m_Mode;
			}
		}

		public static MoongateWorld[] Worlds
		{
			get
			{
				EnsureLoaded();
				return m_Worlds;
			}
		}

		public static bool IsWorldEnabled( MoongateWorld world )
		{
			EnsureLoaded();
			return Array.IndexOf( m_Worlds, world ) >= 0;
		}

		public static Map GetMap( MoongateWorld world )
		{
			switch ( world )
			{
				case MoongateWorld.Felucca:
					return Map.Felucca;
				case MoongateWorld.Trammel:
					return Map.Trammel;
				case MoongateWorld.Ilshenar:
					return Map.Ilshenar;
				default:
					return null;
			}
		}

		public static string GetWorldName( MoongateWorld world )
		{
			switch ( world )
			{
				case MoongateWorld.Felucca:
					return "Felucca";
				case MoongateWorld.Trammel:
					return "Trammel";
				case MoongateWorld.Ilshenar:
					return "Ilshenar";
				default:
					return world.ToString();
			}
		}

		public static string GetModeConfigName()
		{
			return Mode == MoongateMode.Modern ? "Modern" : "T2A";
		}

		public static string GetModeDisplayName()
		{
			return Mode == MoongateMode.Modern ? "Modern (destination gump)" : "T2A (lunar phases)";
		}

		public static string GetWorldsDisplayName()
		{
			MoongateWorld[] worlds = Worlds;

			if ( worlds.Length == 0 )
				return "none";

			string[] names = new string[worlds.Length];

			for ( int i = 0; i < worlds.Length; ++i )
				names[i] = GetWorldName( worlds[i] );

			return String.Join( ", ", names );
		}

		private static void EnsureLoaded()
		{
			if ( m_Loaded )
				return;

			m_Loaded = true;
			m_Values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			try
			{
				string path = System.IO.Path.Combine( Core.BaseDirectory, "Config/Moongates.cfg" );

				if ( System.IO.File.Exists( path ) )
				{
					using ( System.IO.StreamReader reader = new System.IO.StreamReader( path ) )
					{
						string line;

						while ( ( line = reader.ReadLine() ) != null )
						{
							line = line.Trim();

							if ( line.Length == 0 || line.StartsWith( "#" ) )
								continue;

							int eq = line.IndexOf( '=' );

							if ( eq <= 0 )
								continue;

							string key = line.Substring( 0, eq ).Trim();
							string value = line.Substring( eq + 1 ).Trim();

							int comment = value.IndexOf( '#' );

							if ( comment >= 0 )
								value = value.Substring( 0, comment ).Trim();

							m_Values[key] = value;
						}
					}
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "Moongates: warning: unable to read Config/Moongates.cfg ({0}); using defaults.", ex.Message );
			}

			string modeValue = GetValue( "Moongates.Mode", "T2A" );
			m_Mode = ParseMode( modeValue );

			string worldsValue = GetValue( "Moongates.Worlds", "Felucca" );
			m_Worlds = ParseWorlds( worldsValue );
		}

		private static string GetValue( string key, string defaultValue )
		{
			string value;

			if ( m_Values.TryGetValue( key, out value ) )
				return value;

			int dot = key.LastIndexOf( '.' );

			if ( dot >= 0 && dot + 1 < key.Length )
			{
				string shortKey = key.Substring( dot + 1 );

				if ( m_Values.TryGetValue( shortKey, out value ) )
					return value;
			}

			return defaultValue;
		}

		private static MoongateMode ParseMode( string value )
		{
			switch ( ( value ?? String.Empty ).Trim().ToLowerInvariant() )
			{
				case "t2a":
				case "classic":
				case "classic t2a":
				case "classict2a":
				case "lunar":
				case "phases":
					return MoongateMode.T2A;
				case "modern":
				case "later":
				case "uor":
				case "uotd":
				case "uord":
				case "gump":
				case "destination":
					return MoongateMode.Modern;
				default:
					Console.WriteLine( "Moongates: warning: unknown mode '{0}' in Config/Moongates.cfg; using T2A.", value );
					return MoongateMode.T2A;
			}
		}

		private static MoongateWorld[] ParseWorlds( string value )
		{
			List<MoongateWorld> worlds = new List<MoongateWorld>();

			if ( !String.IsNullOrEmpty( value ) )
			{
				string[] parts = value.Split( new char[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries );

				for ( int i = 0; i < parts.Length; ++i )
				{
					string part = parts[i].Trim().ToLowerInvariant();
					MoongateWorld world;

					if ( part == "felucca" )
						world = MoongateWorld.Felucca;
					else if ( part == "trammel" )
						world = MoongateWorld.Trammel;
					else if ( part == "ilshenar" )
						world = MoongateWorld.Ilshenar;
					else
					{
						Console.WriteLine( "Moongates: warning: unknown world '{0}' in Config/Moongates.cfg; ignored.", parts[i] );
						continue;
					}

					if ( !worlds.Contains( world ) )
						worlds.Add( world );
				}
			}

			if ( worlds.Count == 0 )
			{
				Console.WriteLine( "Moongates: warning: no valid worlds configured in Config/Moongates.cfg; using Felucca." );
				worlds.Add( MoongateWorld.Felucca );
			}

			return worlds.ToArray();
		}
	}

	public class MoongateGump : Gump
	{
		private Mobile m_Mobile;
		private Item m_Moongate;
		private PMList[] m_Lists;

		public MoongateGump( Mobile mobile, Item moongate ) : base( 100, 100 )
		{
			m_Mobile = mobile;
			m_Moongate = moongate;

			PMList[] checkLists = PublicMoongate.GetModernListsFor( mobile );

			m_Lists = new PMList[checkLists.Length];

			for ( int i = 0; i < m_Lists.Length; ++i )
				m_Lists[i] = checkLists[i];

			AddPage( 0 );

			AddBackground( 0, 0, 380, 280, 5054 );

			AddButton( 10, 210, 4005, 4007, 1, GumpButtonType.Reply, 0 );
			AddHtmlLocalized( 45, 210, 140, 25, 1011036, false, false ); // OKAY

			AddButton( 10, 235, 4005, 4007, 0, GumpButtonType.Reply, 0 );
			AddHtmlLocalized( 45, 235, 140, 25, 1011012, false, false ); // CANCEL

			AddHtmlLocalized( 5, 5, 200, 20, 1012011, false, false ); // Pick your destination:

			for ( int i = 0; i < checkLists.Length; ++i )
			{
				AddButton( 10, 35 + (i * 25), 2117, 2118, 0, GumpButtonType.Page, Array.IndexOf( m_Lists, checkLists[i] ) + 1 );
				AddHtmlLocalized( 30, 35 + (i * 25), 150, 20, checkLists[i].Number, false, false );
			}

			for ( int i = 0; i < m_Lists.Length; ++i )
				RenderPage( i, Array.IndexOf( checkLists, m_Lists[i] ) );
		}

		private void RenderPage( int index, int offset )
		{
			PMList list = m_Lists[index];

			AddPage( index + 1 );

			AddButton( 10, 35 + (offset * 25), 2117, 2118, 0, GumpButtonType.Page, index + 1 );
			AddHtmlLocalized( 30, 35 + (offset * 25), 150, 20, list.SelNumber, false, false );

			PMEntry[] entries = list.Entries;

			for ( int i = 0; i < entries.Length; ++i )
			{
				AddRadio( 200, 35 + (i * 25), 210, 211, false, (index * 100) + i );
				AddHtmlLocalized( 225, 35 + (i * 25), 150, 20, entries[i].Number, false, false );
			}
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			if ( info.ButtonID == 0 ) // Cancel
				return;
			else if ( m_Mobile.Deleted || m_Moongate.Deleted || m_Mobile.Map == null )
				return;

			int[] switches = info.Switches;

			if ( switches.Length == 0 )
				return;

			int switchID = switches[0];
			int listIndex = switchID / 100;
			int listEntry = switchID % 100;

			if ( listIndex < 0 || listIndex >= m_Lists.Length )
				return;

			PMList list = m_Lists[listIndex];

			if ( listEntry < 0 || listEntry >= list.Entries.Length )
				return;

			PMEntry entry = list.Entries[listEntry];

			if ( !m_Mobile.InRange( m_Moongate.GetWorldLocation(), 1 ) || m_Mobile.Map != m_Moongate.Map )
			{
				m_Mobile.SendLocalizedMessage( 1019002 ); // You are too far away to use the gate.
			}
			else if ( m_Mobile.Player && m_Mobile.Kills >= 5 && list.Map != Map.Felucca )
			{
				m_Mobile.SendLocalizedMessage( 1019004 ); // You are not allowed to travel there.
			}
			else if ( m_Mobile.Criminal )
			{
				m_Mobile.SendLocalizedMessage( 1005561, "", 0x22 ); // Thou'rt a criminal and cannot escape so easily.
			}
			else if ( SpellHelper.CheckCombat( m_Mobile ) )
			{
				m_Mobile.SendLocalizedMessage( 1005564, "", 0x22 ); // Wouldst thou flee during the heat of battle??
			}
			else if ( m_Mobile.Spell != null )
			{
				m_Mobile.SendLocalizedMessage( 1049616 ); // You are too busy to do that at the moment.
			}
			else if ( m_Mobile.Map == list.Map && m_Mobile.InRange( entry.Location, 1 ) )
			{
				m_Mobile.SendLocalizedMessage( 1019003 ); // You are already there.
			}
			else
			{
				BaseCreature.TeleportPets( m_Mobile, entry.Location, list.Map );

				m_Mobile.Combatant = null;
				m_Mobile.Warmode = false;

				m_Mobile.MoveToWorld( entry.Location, list.Map );

				Effects.PlaySound( entry.Location, list.Map, 0x1FE );
			}
		}
	}
}
