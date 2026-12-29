using System;
using System.Collections;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Network;

namespace Server.Commands
{
	public class Unload
	{
		public Unload()
		{
		}

		public static void Initialize()
		{
			CommandSystem.Register( "UnloadTrammel", AccessLevel.Administrator, new CommandEventHandler( UnloadTrammel_OnCommand ) );
			CommandSystem.Register( "UnloadMalas", AccessLevel.Administrator, new CommandEventHandler( UnloadMalas_OnCommand ) );
			CommandSystem.Register( "UnloadIlshenar", AccessLevel.Administrator, new CommandEventHandler( UnloadIlshenar_OnCommand ) );
			CommandSystem.Register( "UnloadTokuno", AccessLevel.Administrator, new CommandEventHandler( UnloadTokuno_OnCommand ) );
			CommandSystem.Register( "UnloadFelucca", AccessLevel.Administrator, new CommandEventHandler( UnloadFelucca_OnCommand ) );
		}

		[Usage( "UnloadTrammel" )]
		[Description( "Unload Trammel spawns with a menu (requires Renaissance era and Trammel map files)." )]
		private static void UnloadTrammel_OnCommand( CommandEventArgs e )
		{
			UnloadFacet( e, SpawnMapCatalog.Trammel );
		}

		[Usage( "UnloadFelucca" )]
		[Description( "Unload Felucca spawns with a menu." )]
		private static void UnloadFelucca_OnCommand( CommandEventArgs e )
		{
			UnloadFacet( e, SpawnMapCatalog.Felucca );
		}

		[Usage( "UnloadMalas" )]
		[Description( "Unload Malas spawns with a menu (requires Malas/Age of Shadows map)." )]
		private static void UnloadMalas_OnCommand( CommandEventArgs e )
		{
			UnloadFacet( e, SpawnMapCatalog.Malas );
		}

		[Usage( "UnloadIlshenar" )]
		[Description( "Unload Ilshenar spawns with a menu (requires Third Dawn era and Ilshenar map files)." )]
		private static void UnloadIlshenar_OnCommand( CommandEventArgs e )
		{
			UnloadFacet( e, SpawnMapCatalog.Ilshenar );
		}

		[Usage( "UnloadTokuno" )]
		[Description( "Unload Tokuno spawns with a menu (requires Samurai Empire map)." )]
		private static void UnloadTokuno_OnCommand( CommandEventArgs e )
		{
			UnloadFacet( e, SpawnMapCatalog.Tokuno );
		}

		private static void UnloadFacet( CommandEventArgs e, SpawnMapFacet facet )
		{
			if ( !SpawnMapCatalog.CheckFacetAvailable( e.Mobile, facet ) )
				return;

			e.Mobile.SendGump( new FacetUnloadGump( e, facet ) );
		}
	}
}

namespace Server.Gumps
{
	public class FacetUnloadGump : Gump
	{
		private readonly SpawnMapFacet m_Facet;
		private readonly SpawnMapEntry[] m_Entries;

		public FacetUnloadGump( CommandEventArgs e, SpawnMapFacet facet ) : base( 50, 50 )
		{
			m_Facet = facet;
			m_Entries = GetUnloadEntries( facet );
			Closable = true;
			Dragable = true;

			int pages = ( m_Entries.Length + 7 ) / 8;

			for( int page = 0; page < pages; ++page )
			{
				AddPage( page + 1 );

				AddBackground( 0, 0, 240, 310, 5054 );
				AddLabel( 45, 2, 200, String.Format( "UNLOAD {0} ({1})", facet.Name.ToUpperInvariant(), ExpansionInfo.CurrentExpansion.Name.ToUpperInvariant() ) );
				AddImageTiled( 10, 20, 220, 232, 3004 );

				AddLabel( 30, 27, 200, "Map name" );
				AddLabel( 167, 27, 200, "Unload" );

				AddImageTiled( 20, 25, 2, 222, 10003 );
				AddImageTiled( 163, 25, 2, 222, 10003 );
				AddImageTiled( 218, 25, 2, 222, 10003 );

				for( int row = 0; row <= 8; ++row )
					AddImageTiled( 20, 25 + ( row * 25 ), 200, 2, 10001 );

				for( int row = 0; row < 8; ++row )
				{
					int index = ( page * 8 ) + row;

					if( index >= m_Entries.Length )
						break;

					int y = 51 + ( row * 25 );

					AddLabel( 35, y, 200, m_Entries[index].Name );
					AddCheck( 182, y - 3, 210, 211, false, 101 + index );
				}

				AddLabel( 110, 255, 200, String.Format( "{0}/{1}", page + 1, pages ) );

				if( page > 0 )
					AddButton( 10, 255, 0xFAE, 0xFB0, 0, GumpButtonType.Page, page );

				if( page < pages - 1 )
					AddButton( 200, 255, 0xFA5, 0xFA7, 0, GumpButtonType.Page, page + 2 );

				AddButton( 55, 280, 247, 249, 1, GumpButtonType.Reply, 0 );
				AddButton( 125, 280, 241, 243, 0, GumpButtonType.Reply, 0 );
			}
		}

		private static SpawnMapEntry[] GetUnloadEntries( SpawnMapFacet facet )
		{
			ArrayList entries = new ArrayList();

			for( int i = 0; i < facet.Entries.Length; ++i )
			{
				if( facet.Entries[i].SpawnId != null )
					entries.Add( facet.Entries[i] );
			}

			return (SpawnMapEntry[])entries.ToArray( typeof( SpawnMapEntry ) );
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			Mobile from = state.Mobile;

			if( info.ButtonID != 1 )
				return;

			ArrayList selections = new ArrayList( info.Switches );
			string prefix = Server.Commands.CommandSystem.Prefix;

			from.Say( String.Format( "UNLOADING {0} SPAWNS...", m_Facet.Name.ToUpperInvariant() ) );

			for( int i = 0; i < m_Entries.Length; ++i )
			{
				if( selections.Contains( 101 + i ) )
					CommandSystem.Handle( from, String.Format( "{0}Spawngen unload {1}", prefix, m_Entries[i].SpawnId ) );
			}

			from.Say( "Spawn unload completed!" );
		}
	}
}
