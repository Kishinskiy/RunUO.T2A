using System;
using Server;
using Server.Items;

namespace Server.Custom.BritainSewer
{
    public static class BritainSewerSecret
    {
        private const string SecretWord = "charvory";

        private static readonly Point3D SignLocation = new Point3D( 6049, 1430, 20 );
        private static readonly Point3D DeepSewersLanding = new Point3D( 6518, 466, -45 );
        private static readonly Point3D SewersReturn = new Point3D( 6050, 1430, 5 );

        public static void Initialize()
        {
            EventSink.ServerStarted += new ServerStartedEventHandler( OnServerStarted );
        }

        private static void OnServerStarted()
        {
            EnsureKeywordTeleporter( SignLocation, DeepSewersLanding, 3 );
            EnsureKeywordTeleporter( DeepSewersLanding, SewersReturn, 2 );
        }

        private static void EnsureKeywordTeleporter( Point3D location, Point3D destination, int range )
        {
            Map map = Map.Felucca;

            if ( map == null || map == Map.Internal )
                return;

            foreach ( Item item in map.GetItemsInRange( location, 2 ) )
            {
                KeywordTeleporter existing = item as KeywordTeleporter;

                if ( existing != null && !existing.Deleted && existing.Map == map
                    && !String.IsNullOrEmpty( existing.Substring )
                    && existing.Substring.Equals( SecretWord, StringComparison.OrdinalIgnoreCase ) )
                {
                    return;
                }
            }

            KeywordTeleporter teleporter = new KeywordTeleporter();
            teleporter.Substring = SecretWord;
            teleporter.Range = range;
            teleporter.PointDest = destination;
            teleporter.MapDest = map;
            teleporter.SourceEffect = true;
            teleporter.DestEffect = true;
            teleporter.SoundID = 0x1FE;
            teleporter.MoveToWorld( location, map );
        }
    }
}
