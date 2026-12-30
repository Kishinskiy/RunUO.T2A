using System;
using System.Collections.Generic;
using Server;
using Server.Engines.CannedEvil;
using Server.Items;

namespace Server.Custom.AcidChampion
{
    public static class AcidChampionSystem
    {
        public const int AltarX = 6284;
        public const int AltarY = 434;
        public const int AltarZ = -5;
        public const string AltarName = "Acid Cavern";

        private static bool m_Initialized;

        public static void Initialize()
        {
            if ( m_Initialized )
                return;

            m_Initialized = true;
            EventSink.ServerStarted += new ServerStartedEventHandler( OnServerStarted );
        }

        private static void OnServerStarted()
        {
            EnsureAltar();
        }

        public static void EnsureAltar()
        {
            Map map = Map.Felucca;

            if ( map == null || map == Map.Internal )
                return;

            List<ChampionSpawn> nearby = new List<ChampionSpawn>();

            foreach ( ChampionSpawn spawn in ChampionSpawn.AllSpawns )
            {
                if ( spawn == null || spawn.Deleted || spawn.Map != map )
                    continue;

                if ( Math.Abs( spawn.X - AltarX ) <= 3 && Math.Abs( spawn.Y - AltarY ) <= 3 )
                    nearby.Add( spawn );
            }

            ChampionSpawn altar = null;

            for ( int i = 0; i < nearby.Count; ++i )
            {
                if ( nearby[i].Type == ChampionSpawnType.Acid )
                {
                    altar = nearby[i];
                    break;
                }
            }

            if ( altar == null && nearby.Count > 0 )
                altar = nearby[0];

            for ( int i = 0; i < nearby.Count; ++i )
            {
                if ( nearby[i] != altar )
                    nearby[i].Delete();
            }

            bool created = false;

            if ( altar == null )
            {
                altar = new ChampionSpawn();
                created = true;
            }

            altar.Type = ChampionSpawnType.Acid;
            altar.RandomizeType = false;
            altar.AutoRestart = false;
            altar.SpawnName = AltarName;

            if ( created || altar.X != AltarX || altar.Y != AltarY || altar.Z != AltarZ )
                altar.MoveToWorld( new Point3D( AltarX, AltarY, AltarZ ), map );

            ChampionSpawnController controller = FindController();

            if ( controller != null )
                controller.RegisterAltar( altar );

            if ( created )
                Console.WriteLine( "[AcidChampion] Acid champion altar ensured at {0}, {1}, {2}.", AltarX, AltarY, AltarZ );
        }

        private static ChampionSpawnController FindController()
        {
            foreach ( Item item in World.Items.Values )
            {
                ChampionSpawnController controller = item as ChampionSpawnController;

                if ( controller != null && !controller.Deleted )
                    return controller;
            }

            return null;
        }
    }
}
