using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Server.Commands;
using Server.Mobiles;

namespace Server
{
    public static class NerunSpawnRestorer
    {
        private const string MarkerFileName = "NerunsDistroSpawners.v1.initialized";

        private class SpawnDefinition
        {
            public Map Map;
            public int X, Y, Z;
            public int SpawnID;
            public int Count, CountA, CountB, CountC, CountD, CountE;
            public int HomeRange, SpawnRange;
            public TimeSpan MinDelay, MaxDelay;
            public ArrayList Creatures;
            public ArrayList SubA, SubB, SubC, SubD, SubE;
        }

        public static void Initialize()
        {
            CommandSystem.Register( "RestoreNerunSpawns", AccessLevel.Administrator, new CommandEventHandler( RestoreNerunSpawns_OnCommand ) );
            EventSink.ServerStarted += new ServerStartedEventHandler( OnServerStarted );
        }

        private static void OnServerStarted()
        {
            string marker = GetMarkerPath();

            if ( File.Exists( marker ) )
                return;

            if ( CountPremiumSpawners() == 0 )
                return;

            int created, updated, total;

            if ( RestoreMissingSpawners( out created, out updated, out total ) )
            {
                WriteMarker();
                Console.WriteLine( "[Nerun's Distro] Restored spawners: created {0}, updated {1}, total definitions {2}.", created, updated, total );
            }
        }

        private static void RestoreNerunSpawns_OnCommand( CommandEventArgs e )
        {
            int created, updated, total;

            if ( RestoreMissingSpawners( out created, out updated, out total ) )
            {
                WriteMarker();
                e.Mobile.SendMessage( "Nerun's Distro spawners restored: created {0}, updated {1}, total definitions {2}.", created, updated, total );
            }
            else
            {
                e.Mobile.SendMessage( "Nerun's Distro spawners restore failed; see server console." );
            }
        }

        private static bool RestoreMissingSpawners( out int created, out int updated, out int total )
        {
            created = 0;
            updated = 0;
            total = 0;

            try
            {
                List<SpawnDefinition> definitions = ReadDefinitions();
                total = definitions.Count;

                List<PremiumSpawner> existing = new List<PremiumSpawner>();

                foreach ( Item item in World.Items.Values )
                {
                    PremiumSpawner spawner = item as PremiumSpawner;

                    if ( spawner != null && !spawner.Deleted )
                        existing.Add( spawner );
                }

                HashSet<PremiumSpawner> used = new HashSet<PremiumSpawner>();

                for ( int i = 0; i < definitions.Count; ++i )
                {
                    SpawnDefinition def = definitions[i];
                    PremiumSpawner match = FindMatch( def, existing, used );

                    if ( match != null )
                    {
                        used.Add( match );

                        if ( UpdateLists( match, def ) )
                            updated++;
                    }
                    else
                    {
                        PremiumSpawner spawner = new PremiumSpawner( def.Count, def.MinDelay, def.MaxDelay, 0, def.HomeRange, def.SpawnRange, def.SpawnID,
                            new ArrayList( def.Creatures ), new ArrayList( def.SubA ), new ArrayList( def.SubB ), new ArrayList( def.SubC ),
                            new ArrayList( def.SubD ), new ArrayList( def.SubE ), def.CountA, def.CountB, def.CountC, def.CountD, def.CountE );

                        spawner.MoveToWorld( new Point3D( def.X, def.Y, def.Z ), def.Map );
                        spawner.Respawn();
                        created++;
                    }
                }

                return true;
            }
            catch ( Exception ex )
            {
                Console.WriteLine( "[Nerun's Distro] Failed to restore spawners: {0}", ex );
                return false;
            }
        }

        private static PremiumSpawner FindMatch( SpawnDefinition def, List<PremiumSpawner> existing, HashSet<PremiumSpawner> used )
        {
            for ( int i = 0; i < existing.Count; ++i )
            {
                PremiumSpawner spawner = existing[i];

                if ( used.Contains( spawner ) || !MatchesBase( spawner, def ) )
                    continue;

                if ( IsSubset( spawner.CreaturesName, def.Creatures )
                    && IsSubset( spawner.SubSpawnerA, def.SubA )
                    && IsSubset( spawner.SubSpawnerB, def.SubB )
                    && IsSubset( spawner.SubSpawnerC, def.SubC )
                    && IsSubset( spawner.SubSpawnerD, def.SubD )
                    && IsSubset( spawner.SubSpawnerE, def.SubE ) )
                {
                    return spawner;
                }
            }

            return null;
        }

        private static bool MatchesBase( PremiumSpawner spawner, SpawnDefinition def )
        {
            return spawner.Map == def.Map
                && spawner.X == def.X && spawner.Y == def.Y && spawner.Z == def.Z
                && spawner.SpawnID == def.SpawnID
                && spawner.Count == def.Count
                && spawner.CountA == def.CountA && spawner.CountB == def.CountB
                && spawner.CountC == def.CountC && spawner.CountD == def.CountD && spawner.CountE == def.CountE
                && spawner.HomeRange == def.HomeRange && spawner.SpawnRange == def.SpawnRange
                && spawner.MinDelay == def.MinDelay && spawner.MaxDelay == def.MaxDelay;
        }

        private static bool UpdateLists( PremiumSpawner spawner, SpawnDefinition def )
        {
            bool changed = false;

            changed |= SetList( spawner.CreaturesName, def.Creatures, delegate( ArrayList value ) { spawner.CreaturesName = value; } );
            changed |= SetList( spawner.SubSpawnerA, def.SubA, delegate( ArrayList value ) { spawner.SubSpawnerA = value; } );
            changed |= SetList( spawner.SubSpawnerB, def.SubB, delegate( ArrayList value ) { spawner.SubSpawnerB = value; } );
            changed |= SetList( spawner.SubSpawnerC, def.SubC, delegate( ArrayList value ) { spawner.SubSpawnerC = value; } );
            changed |= SetList( spawner.SubSpawnerD, def.SubD, delegate( ArrayList value ) { spawner.SubSpawnerD = value; } );
            changed |= SetList( spawner.SubSpawnerE, def.SubE, delegate( ArrayList value ) { spawner.SubSpawnerE = value; } );

            if ( changed )
                spawner.InvalidateProperties();

            return changed;
        }

        private static bool SetList( ArrayList current, ArrayList expected, SetListDelegate setter )
        {
            if ( ListsEqual( current, expected ) )
                return false;

            setter( new ArrayList( expected ) );
            return true;
        }

        private delegate void SetListDelegate( ArrayList value );

        private static bool ListsEqual( ArrayList a, ArrayList b )
        {
            if ( a == null || b == null )
                return a == b;

            if ( a.Count != b.Count )
                return false;

            for ( int i = 0; i < a.Count; ++i )
            {
                string left = Convert.ToString( a[i] );
                string right = Convert.ToString( b[i] );

                if ( !String.Equals( left, right, StringComparison.OrdinalIgnoreCase ) )
                    return false;
            }

            return true;
        }

        private static bool IsSubset( ArrayList current, ArrayList expected )
        {
            if ( current == null || current.Count == 0 )
                return true;

            for ( int i = 0; i < current.Count; ++i )
            {
                string name = Convert.ToString( current[i] );

                if ( String.IsNullOrEmpty( name ) )
                    continue;

                bool found = false;

                for ( int j = 0; j < expected.Count; ++j )
                {
                    if ( String.Equals( name, Convert.ToString( expected[j] ), StringComparison.OrdinalIgnoreCase ) )
                    {
                        found = true;
                        break;
                    }
                }

                if ( !found )
                    return false;
            }

            return true;
        }

        private static List<SpawnDefinition> ReadDefinitions()
        {
            List<SpawnDefinition> definitions = new List<SpawnDefinition>();
            Server.Commands.SpawnMapFacet[] facets = Server.Commands.SpawnMapCatalog.GetAvailableFacets();

            for ( int i = 0; i < facets.Length; ++i )
            {
                Server.Commands.SpawnMapFacet facet = facets[i];

                for ( int j = 0; j < facet.Entries.Length; ++j )
                {
                    Server.Commands.SpawnMapEntry entry = facet.Entries[j];

                    if ( String.IsNullOrEmpty( entry.FileName ) )
                        continue;

                    string path = Path.Combine( Core.BaseDirectory, Path.Combine( "Data", Path.Combine( "Monsters", Path.Combine( facet.Directory, entry.FileName ) ) ) );

                    if ( File.Exists( path ) )
                        ReadDefinitionsFile( path, definitions );
                }
            }

            return definitions;
        }

        private static void ReadDefinitionsFile( string path, List<SpawnDefinition> definitions )
        {
            int mapOverride = -1;
            int idOverride = -1;
            double minTimeOverride = -1;
            double maxTimeOverride = -1;

            using ( StreamReader reader = new StreamReader( path ) )
            {
                string line;

                while ( ( line = reader.ReadLine() ) != null )
                {
                    string[] split = line.Split( '|' );
                    string[] splitA = line.Split( ' ' );

                    if ( splitA.Length == 2 )
                    {
                        if ( splitA[0].ToLower() == "overridemap" )
                            mapOverride = Utility.ToInt32( splitA[1] );
                        if ( splitA[0].ToLower() == "overrideid" )
                            idOverride = Utility.ToInt32( splitA[1] );
                        if ( splitA[0].ToLower() == "overridemintime" )
                            minTimeOverride = Utility.ToDouble( splitA[1] );
                        if ( splitA[0].ToLower() == "overridemaxtime" )
                            maxTimeOverride = Utility.ToDouble( splitA[1] );
                    }

                    if ( split.Length < 22 || split[0].Trim() != "*" )
                        continue;

                    int mapNumber = Utility.ToInt32( split[10] );

                    if ( mapOverride != -1 )
                        mapNumber = mapOverride;

                    Map map = ResolveMap( mapNumber );

                    if ( map == null )
                        continue;

                    int spawnId = Utility.ToInt32( split[15] );

                    if ( idOverride != -1 )
                        spawnId = idOverride;

                    double minTime = Utility.ToDouble( split[11] );

                    if ( minTimeOverride != -1 )
                        minTime = minTimeOverride;

                    double maxTime = Utility.ToDouble( split[12] );

                    if ( maxTimeOverride != -1 )
                    {
                        if ( maxTimeOverride < minTime )
                            maxTime = minTime;
                        else
                            maxTime = maxTimeOverride;
                    }

                    int homeRange = Utility.ToInt32( split[13] );
                    int spawnRange = Utility.ToInt32( split[14] );

                    if ( spawnRange > homeRange )
                        spawnRange = homeRange;

                    SpawnDefinition def = new SpawnDefinition();
                    def.Map = map;
                    def.X = Utility.ToInt32( split[7] );
                    def.Y = Utility.ToInt32( split[8] );
                    def.Z = Utility.ToInt32( split[9] );
                    def.MinDelay = TimeSpan.FromMinutes( minTime );
                    def.MaxDelay = TimeSpan.FromMinutes( maxTime );
                    def.HomeRange = homeRange;
                    def.SpawnRange = spawnRange;
                    def.SpawnID = spawnId;
                    def.Count = Utility.ToInt32( split[16] );
                    def.CountA = Utility.ToInt32( split[17] );
                    def.CountB = Utility.ToInt32( split[18] );
                    def.CountC = Utility.ToInt32( split[19] );
                    def.CountD = Utility.ToInt32( split[20] );
                    def.CountE = Utility.ToInt32( split[21] );
                    def.Creatures = NormalizeList( split[1].Split( ':' ) );
                    def.SubA = NormalizeList( split[2].Split( ':' ) );
                    def.SubB = NormalizeList( split[3].Split( ':' ) );
                    def.SubC = NormalizeList( split[4].Split( ':' ) );
                    def.SubD = NormalizeList( split[5].Split( ':' ) );
                    def.SubE = NormalizeList( split[6].Split( ':' ) );

                    if ( def.Creatures.Count == 0 && def.SubA.Count == 0 && def.SubB.Count == 0 && def.SubC.Count == 0 && def.SubD.Count == 0 && def.SubE.Count == 0 )
                        continue;

                    definitions.Add( def );
                }
            }
        }

        private static Map ResolveMap( int mapNumber )
        {
            switch ( mapNumber )
            {
                case 0:
                case 1: return Map.Felucca;
                case 2: return Map.Trammel;
                case 3: return Map.Ilshenar;
                case 4: return Map.Malas;
                case 5: return Map.Tokuno;
                case 6: return Map.TerMur;
                default: return null;
            }
        }

        private static ArrayList NormalizeList( string[] parts )
        {
            ArrayList list = new ArrayList();

            for ( int i = 0; i < parts.Length; ++i )
            {
                string name = parts[i] == null ? "" : parts[i].Trim();

                if ( name.Length > 0 && !list.Contains( name ) )
                    list.Add( name );
            }

            return list;
        }

        private static int CountPremiumSpawners()
        {
            int count = 0;

            foreach ( Item item in World.Items.Values )
            {
                if ( item is PremiumSpawner && !item.Deleted )
                    count++;
            }

            return count;
        }

        private static string GetMarkerPath()
        {
            return Path.Combine( Core.BaseDirectory, Path.Combine( "Saves", Path.Combine( "Custom", MarkerFileName ) ) );
        }

        private static void WriteMarker()
        {
            try
            {
                string path = GetMarkerPath();
                string directory = Path.GetDirectoryName( path );

                if ( !String.IsNullOrEmpty( directory ) && !Directory.Exists( directory ) )
                    Directory.CreateDirectory( directory );

                File.WriteAllText( path, DateTime.UtcNow.ToString( "o" ) );
            }
            catch
            {
            }
        }
    }
}
