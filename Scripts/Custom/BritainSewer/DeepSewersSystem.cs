using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.BritainSewer
{
    public class DeepSewersSentinel : Item
    {
        private int m_BuildVersion;

        public int BuildVersion { get { return m_BuildVersion; } }

        public DeepSewersSentinel( int buildVersion ) : base( 0x1 )
        {
            m_BuildVersion = buildVersion;
            Name = "Deep Sewers Controller";
            Visible = false;
            Movable = false;
        }

        public DeepSewersSentinel( Serial serial ) : base( serial )
        {
        }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)1 );
            writer.Write( (int)m_BuildVersion );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            int version = reader.ReadInt();

            if ( version >= 1 )
                m_BuildVersion = reader.ReadInt();
            else
                m_BuildVersion = 0;
        }
    }

    public static class DeepSewersSystem
    {
        private const int MinX = 6770;
        private const int MaxX = 7030;
        private const int MinY = 2370;
        private const int MaxY = 2415;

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
            // The generated mini-dungeon has been removed at the request of the shard owner.
            // This cleanup removes its saved rooms/mobs from existing worlds and leaves the
            // original large map cave as the Charvory destination.
            CleanupGeneratedDungeon();
        }

        private static void CleanupGeneratedDungeon()
        {
            if ( Map.Felucca == null || Map.Felucca == Map.Internal )
                return;

            List<Item> items = new List<Item>();

            foreach ( Item item in World.Items.Values )
            {
                if ( item.Map == Map.Felucca && item.X >= MinX && item.X <= MaxX && item.Y >= MinY && item.Y <= MaxY
                    && ( item is Static || item is Teleporter || item is DeepSewersSentinel ) )
                {
                    items.Add( item );
                }
            }

            for ( int i = 0; i < items.Count; ++i )
                items[i].Delete();

            List<Mobile> mobiles = new List<Mobile>();

            foreach ( Mobile m in World.Mobiles.Values )
            {
                if ( m.Map == Map.Felucca && m.X >= MinX && m.X <= MaxX && m.Y >= MinY && m.Y <= MaxY
                    && ( m is AcidElemental || m is PoisonElemental || m is Orc || m is OrcishLord || m is OrcishMage || m is OrcCaptain || m is OrcBrute || m is CrystalElemental || m is Quagmire ) )
                {
                    mobiles.Add( m );
                }
            }

            for ( int i = 0; i < mobiles.Count; ++i )
                mobiles[i].Delete();

            if ( items.Count > 0 || mobiles.Count > 0 )
                Console.WriteLine( "[DeepSewers] Removed generated dungeon content: {0} items, {1} mobiles.", items.Count, mobiles.Count );
        }
    }
}
