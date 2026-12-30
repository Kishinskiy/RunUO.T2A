using System;
using System.IO;
using Server;
using Server.Commands;

namespace Server
{
    public static class MondainsLegacy
    {
        private static readonly string m_MigrationMarker = Path.Combine(
            Core.BaseDirectory,
            Path.Combine( "Saves", Path.Combine( "Custom", "MondainsLegacyFelucca.v3.initialized" ) ) );

        public static void Initialize()
        {
            CommandSystem.Register( "DecorateML", AccessLevel.Administrator, new CommandEventHandler( DecorateML_OnCommand ) );
            EventSink.ServerStarted += new ServerStartedEventHandler( OnServerStarted );
        }

        private static void OnServerStarted()
        {
            if ( File.Exists( m_MigrationMarker ) )
                return;

            if ( Map.Felucca == null || Map.Felucca == Map.Internal )
                return;

            string[] folders = new string[]
            {
                "Data/Decoration/Britannia",
                "Data/Decoration/Felucca",
                "Data/Decoration/Mondain's Legacy/Felucca"
            };

            bool generated = false;

            try
            {
                for ( int i = 0; i < folders.Length; ++i )
                {
                    if ( !Directory.Exists( folders[i] ) )
                        continue;

                    Decorate.Generate( folders[i], Map.Felucca );
                    generated = true;
                }

                if ( !generated )
                    return;

                WriteMarker();

                Console.WriteLine( "[Nerun's Distro] Felucca decoration ensured (vanilla, Khaldun, champion teleporters, Mondain's Legacy)." );
            }
            catch ( Exception ex )
            {
                Console.WriteLine( "[Nerun's Distro] Failed to generate Felucca decoration: {0}", ex.Message );
            }
        }

        [Usage( "DecorateML" )]
        [Description( "Generates Mondain's Legacy world decoration for available maps." )]
        private static void DecorateML_OnCommand( CommandEventArgs e )
        {
            e.Mobile.SendMessage( "Generating Mondain's Legacy world decoration, please wait." );

            int count = GenerateForAvailableMaps();

            e.Mobile.SendMessage( "Mondain's Legacy world generation complete. {0} items were generated.", count );
        }

        private static int GenerateForAvailableMaps()
        {
            int before = World.Items.Count;

            Generate( "Data/Decoration/Mondain's Legacy/Felucca", Map.Felucca );
            Generate( "Data/Decoration/Mondain's Legacy/Trammel", Map.Trammel );
            Generate( "Data/Decoration/Mondain's Legacy/Ilshenar", Map.Ilshenar );
            Generate( "Data/Decoration/Mondain's Legacy/Malas", Map.Malas );
            Generate( "Data/Decoration/Mondain's Legacy/Tokuno", Map.Tokuno );

            if ( !File.Exists( m_MigrationMarker ) )
                WriteMarker();

            return World.Items.Count - before;
        }

        private static void Generate( string folder, Map map )
        {
            if ( map == null || map == Map.Internal || !Directory.Exists( folder ) )
                return;

            Decorate.Generate( folder, map );
        }

        private static void WriteMarker()
        {
            try
            {
                string directory = Path.GetDirectoryName( m_MigrationMarker );

                if ( !string.IsNullOrEmpty( directory ) && !Directory.Exists( directory ) )
                    Directory.CreateDirectory( directory );

                File.WriteAllText( m_MigrationMarker, DateTime.UtcNow.ToString( "o" ) );
            }
            catch
            {
            }
        }
    }
}
