using System;
using Server;
using Server.Items;

namespace Server.Custom.BritainSewer
{
    public static class BritainSewerSecret
    {
        private const string SecretWord = "charvory";

        private static readonly Point3D SignLocation = new Point3D( 6049, 1430, 20 );
        private static readonly Point3D OldReturnLocation = new Point3D( 6518, 466, -45 );

        public static void Initialize()
        {
            EventSink.ServerStarted += new ServerStartedEventHandler( OnServerStarted );
        }

        private static void OnServerStarted()
        {
            EnsureSignTeleporter();
            RemoveOldReturnTeleporter();
        }

        private static void EnsureSignTeleporter()
        {
            Map map = Map.Felucca;

            if ( map == null || map == Map.Internal )
                return;

            KeywordTeleporter existing = FindCharvoryTeleporter( map, SignLocation );

            if ( existing == null )
            {
                KeywordTeleporter teleporter = new KeywordTeleporter();
                teleporter.Substring = SecretWord;
                teleporter.Range = 3;
                teleporter.PointDest = DeepSewersSystem.EntryPoint;
                teleporter.MapDest = map;
                teleporter.SourceEffect = true;
                teleporter.DestEffect = true;
                teleporter.SoundID = 0x1FE;
                teleporter.MoveToWorld( SignLocation, map );
                return;
            }

            existing.Substring = SecretWord;
            existing.Range = 3;
            existing.PointDest = DeepSewersSystem.EntryPoint;
            existing.MapDest = map;
            existing.Active = true;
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
