using System;
using Server;
using Server.Items;

namespace Server.Custom.BritainSewer
{
    public static class BritainSewerSecret
    {
        private const string SecretWord = "charvory";

        private static readonly Point3D SignLocation = new Point3D( 6049, 1430, 20 );
        private static readonly Point3D DeepSewersLanding = new Point3D( 6519, 479, -40 );
        private static readonly Point3D SewersReturn = new Point3D( 6050, 1430, 5 );
        private static readonly Point3D OldReturnLocation = new Point3D( 6518, 466, -45 );

        public static void Initialize()
        {
            EventSink.ServerStarted += new ServerStartedEventHandler( OnServerStarted );
        }

        private static void OnServerStarted()
        {
            RemoveOldReturnTeleporter();

            EnsureTeleporter( SignLocation, DeepSewersLanding, 3 );
            EnsureTeleporter( DeepSewersLanding, SewersReturn, 2 );
        }

        private static void EnsureTeleporter( Point3D location, Point3D destination, int range )
        {
            Map map = Map.Felucca;

            if ( map == null || map == Map.Internal )
                return;

            KeywordTeleporter teleporter = FindCharvoryTeleporter( map, location );

            if ( teleporter == null )
            {
                teleporter = new KeywordTeleporter();
                teleporter.SourceEffect = true;
                teleporter.DestEffect = true;
                teleporter.SoundID = 0x1FE;
                teleporter.MoveToWorld( location, map );
            }

            teleporter.Substring = SecretWord;
            teleporter.Range = range;
            teleporter.PointDest = destination;
            teleporter.MapDest = map;
            teleporter.Active = true;
        }

        private static void RemoveOldReturnTeleporter()
        {
            Map map = Map.Felucca;

            if ( map == null || map == Map.Internal )
                return;

            KeywordTeleporter old = FindCharvoryTeleporter( map, OldReturnLocation );

            if ( old != null )
                old.Delete();
        }

        private static KeywordTeleporter FindCharvoryTeleporter( Map map, Point3D location )
        {
            foreach ( Item item in map.GetItemsInRange( location, 2 ) )
            {
                KeywordTeleporter teleporter = item as KeywordTeleporter;

                if ( teleporter != null && !teleporter.Deleted && teleporter.Map == map
                    && !String.IsNullOrEmpty( teleporter.Substring )
                    && teleporter.Substring.Equals( SecretWord, StringComparison.OrdinalIgnoreCase ) )
                {
                    return teleporter;
                }
            }

            return null;
        }
    }
}
