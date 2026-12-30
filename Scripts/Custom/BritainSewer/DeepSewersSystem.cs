using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;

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
        private const int CurrentBuildVersion = 2;
        private const int FloorZ = 5;
        private const int FloorItemZ = 0;
        private const int StoneFloorId = 0x7a3;

        private const int L1X = 6782;
        private const int L1Y = 2382;
        private const int L1W = 25;
        private const int L1H = 17;

        private const int L2X = 6835;
        private const int L2Y = 2382;
        private const int L2W = 21;
        private const int L2H = 21;

        private const int L3X = 6890;
        private const int L3Y = 2382;
        private const int L3W = 27;
        private const int L3H = 21;

        private const int L4X = 6950;
        private const int L4Y = 2382;
        private const int L4W = 23;
        private const int L4H = 19;

        private const int L5X = 7000;
        private const int L5Y = 2382;
        private const int L5W = 13;
        private const int L5H = 13;

        private const int WallId = 0x1b;          // stone wall
        private const int MazeWallId = 0x1b;    // stone wall
        private const int InvisibleWallId = 8611; // nodraw (impassable)
        private const int AcidHue = 0x3F;

        public static readonly Point3D EntryPoint = new Point3D( L1X + 1, L1Y + 1, FloorZ );
        public static readonly Point3D BritainSewersReturn = new Point3D( 6050, 1430, 5 );

        private enum HazardType
        {
            Gas,
            Acid
        }

        private class HazardZone
        {
            public readonly HazardType Type;
            public readonly Rectangle2D Bounds;

            public HazardZone( HazardType type, int x, int y, int width, int height )
            {
                Type = type;
                Bounds = new Rectangle2D( x, y, width, height );
            }

            public bool Contains( int x, int y )
            {
                return x >= Bounds.X && x < Bounds.X + Bounds.Width
                    && y >= Bounds.Y && y < Bounds.Y + Bounds.Height;
            }
        }

        private class SpawnGroup
        {
            public readonly Type CreatureType;
            public readonly Rectangle2D Bounds;
            public readonly Point3D[] Points;

            public SpawnGroup( Type creatureType, int x, int y, int width, int height, params int[] pointData )
            {
                CreatureType = creatureType;
                Bounds = new Rectangle2D( x, y, width, height );

                List<Point3D> points = new List<Point3D>();

                for ( int i = 0; i + 1 < pointData.Length; i += 2 )
                    points.Add( new Point3D( pointData[i], pointData[i + 1], FloorZ ) );

                Points = points.ToArray();
            }
        }

        private static readonly HazardZone[] Hazards = new HazardZone[]
        {
            new HazardZone( HazardType.Gas, L1X, L1Y, L1W, L1H ),
            new HazardZone( HazardType.Acid, L2X + 5, L2Y + 5, 11, 11 )
        };

        private static readonly SpawnGroup[] SpawnGroups = new SpawnGroup[]
        {
            new SpawnGroup( typeof( AcidElemental ), L2X - 2, L2Y - 2, L2W + 4, L2H + 4,
                L2X + 8, L2Y + 8, L2X + 12, L2Y + 12 ),
            new SpawnGroup( typeof( PoisonElemental ), L2X - 2, L2Y - 2, L2W + 4, L2H + 4,
                L2X + 8, L2Y + 12, L2X + 12, L2Y + 8 ),
            new SpawnGroup( typeof( Orc ), L3X - 2, L3Y - 2, L3W + 4, L3H + 4,
                L3X + 2, L3Y + 10, L3X + 8, L3Y + 3, L3X + 13, L3Y + 15, L3X + 19, L3Y + 4 ),
            new SpawnGroup( typeof( OrcishLord ), L3X - 2, L3Y - 2, L3W + 4, L3H + 4,
                L3X + 3, L3Y + 18 ),
            new SpawnGroup( typeof( OrcishMage ), L3X - 2, L3Y - 2, L3W + 4, L3H + 4,
                L3X + 14, L3Y + 4 ),
            new SpawnGroup( typeof( OrcCaptain ), L3X - 2, L3Y - 2, L3W + 4, L3H + 4,
                L3X + 20, L3Y + 15 ),
            new SpawnGroup( typeof( OrcBrute ), L3X - 2, L3Y - 2, L3W + 4, L3H + 4,
                L3X + 25, L3Y + 8 ),
            new SpawnGroup( typeof( CrystalElemental ), L4X - 2, L4Y - 2, L4W + 4, L4H + 4,
                L4X + 7, L4Y + 4, L4X + 16, L4Y + 4, L4X + 16, L4Y + 14 ),
            new SpawnGroup( typeof( Quagmire ), L4X - 2, L4Y - 2, L4W + 4, L4H + 4,
                L4X + 6, L4Y + 14, L4X + 11, L4Y + 15, L4X + 18, L4Y + 9 )
        };

        private static Timer m_HazardTimer;
        private static Timer m_SpawnTimer;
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
            EnsureDungeon();
            StartTimers();
        }

        private static void StartTimers()
        {
            if ( m_HazardTimer == null )
                m_HazardTimer = Timer.DelayCall( TimeSpan.FromSeconds( 2.0 ), TimeSpan.FromSeconds( 2.0 ), new TimerCallback( OnHazardTick ) );

            if ( m_SpawnTimer == null )
                m_SpawnTimer = Timer.DelayCall( TimeSpan.FromSeconds( 4.0 ), TimeSpan.FromSeconds( 20.0 ), new TimerCallback( OnSpawnTick ) );
        }

        private static void EnsureDungeon()
        {
            if ( Map.Felucca == null || Map.Felucca == Map.Internal )
                return;

            DeepSewersSentinel sentinel = null;

            foreach ( Item item in World.Items.Values )
            {
                DeepSewersSentinel candidate = item as DeepSewersSentinel;

                if ( candidate != null && !candidate.Deleted )
                {
                    sentinel = candidate;
                    break;
                }
            }

            if ( sentinel != null && sentinel.BuildVersion >= CurrentBuildVersion )
                return;

            if ( sentinel != null )
                RemoveOldDungeon();

            BuildLevel1();
            BuildLevel2();
            BuildLevel3();
            BuildLevel4();
            BuildLevel5();

            DeepSewersSentinel newSentinel = new DeepSewersSentinel( CurrentBuildVersion );
            newSentinel.MoveToWorld( new Point3D( L1X - 4, L1Y - 4, FloorZ ), Map.Felucca );

            Console.WriteLine( "[DeepSewers] Dungeon levels, hazards, spawns and transitions initialized (build {0}).", CurrentBuildVersion );
        }

        private static void RemoveOldDungeon()
        {
            const int minX = L1X - 10;
            const int maxX = L5X + L5W + 10;
            const int minY = L1Y - 10;
            const int maxY = L1Y + L1H + 10;

            List<Item> itemsToDelete = new List<Item>();

            foreach ( Item item in World.Items.Values )
            {
                if ( item.Map == Map.Felucca && item.X >= minX && item.X <= maxX && item.Y >= minY && item.Y <= maxY
                    && ( item is Static || item is Teleporter || item is DeepSewersSentinel ) )
                {
                    itemsToDelete.Add( item );
                }
            }

            for ( int i = 0; i < itemsToDelete.Count; ++i )
                itemsToDelete[i].Delete();

            List<Mobile> mobilesToDelete = new List<Mobile>();

            foreach ( Mobile m in World.Mobiles.Values )
            {
                if ( m.Map == Map.Felucca && m.X >= minX && m.X <= maxX && m.Y >= minY && m.Y <= maxY
                    && ( m is AcidElemental || m is PoisonElemental || m is Orc || m is OrcishLord || m is OrcishMage || m is OrcCaptain || m is OrcBrute || m is CrystalElemental || m is Quagmire ) )
                {
                    mobilesToDelete.Add( m );
                }
            }

            for ( int i = 0; i < mobilesToDelete.Count; ++i )
                mobilesToDelete[i].Delete();

            Console.WriteLine( "[DeepSewers] Old dungeon build removed ({0} items, {1} mobiles).", itemsToDelete.Count, mobilesToDelete.Count );
        }

        private static void BuildLevel1()
        {
            BuildRoom( L1X, L1Y, L1W, L1H, true, null );

            for ( int y = L1Y + 2; y <= L1Y + L1H - 1; ++y )
                PlaceStatic( L1X + 5, y, InvisibleWallId );

            for ( int y = L1Y; y <= L1Y + L1H - 3; ++y )
                PlaceStatic( L1X + 10, y, InvisibleWallId );

            for ( int y = L1Y + 2; y <= L1Y + L1H - 1; ++y )
                PlaceStatic( L1X + 15, y, InvisibleWallId );

            for ( int y = L1Y; y <= L1Y + L1H - 3; ++y )
                PlaceStatic( L1X + 20, y, InvisibleWallId );

            int exitX = L1X + L1W - 2;
            int exitY = L1Y + L1H - 2;
            AddTeleporter( exitX, exitY, L2X + 1, L2Y + 1 );
        }

        private static void BuildLevel2()
        {
            Rectangle2D acid = new Rectangle2D( L2X + 5, L2Y + 5, 11, 11 );
            BuildRoom( L2X, L2Y, L2W, L2H, false, new Rectangle2D[] { acid } );

            int exitX = L2X + L2W - 2;
            int exitY = L2Y + L2H - 2;
            AddTeleporter( exitX, exitY, L3X + 1, L3Y + 1 );
        }

        private static void BuildLevel3()
        {
            BuildRoom( L3X, L3Y, L3W, L3H, false, null );

            for ( int y = L3Y + 2; y <= L3Y + L3H - 1; ++y )
                PlaceStatic( L3X + 5, y, MazeWallId );

            for ( int y = L3Y; y <= L3Y + L3H - 3; ++y )
                PlaceStatic( L3X + 11, y, MazeWallId );

            for ( int y = L3Y + 2; y <= L3Y + L3H - 1; ++y )
                PlaceStatic( L3X + 17, y, MazeWallId );

            for ( int y = L3Y; y <= L3Y + L3H - 3; ++y )
                PlaceStatic( L3X + 23, y, MazeWallId );

            int exitX = L3X + L3W - 2;
            int exitY = L3Y + L3H - 2;
            AddTeleporter( exitX, exitY, L4X + 1, L4Y + 9 );
        }

        private static void BuildLevel4()
        {
            BuildRoom( L4X, L4Y, L4W, L4H, false, null );

            // Decorative remains of a moongate.
            PlaceFloorDecor( L4X + 11, L4Y + 9, 3948 );

            int boulderX = L4X + L4W - 2;
            int boulderY = L4Y + 9;
            PlaceFloorDecor( boulderX, boulderY - 1, 4952 );
            AddTeleporter( boulderX, boulderY, L5X + 1, L5Y + 1 );
        }

        private static void BuildLevel5()
        {
            BuildRoom( L5X, L5Y, L5W, L5H, false, null );

            int exitX = L5X + L5W - 2;
            int exitY = L5Y + L5H - 2;
            AddTeleporter( exitX, exitY, BritainSewersReturn.X, BritainSewersReturn.Y );
        }

        private static void BuildRoom( int x0, int y0, int width, int height, bool gasFloor, Rectangle2D[] acidRects )
        {
            for ( int x = x0; x < x0 + width; ++x )
            {
                for ( int y = y0; y < y0 + height; ++y )
                {
                    bool acid = gasFloor;

                    if ( acidRects != null )
                    {
                        for ( int i = 0; i < acidRects.Length && !acid; ++i )
                        {
                            Rectangle2D r = acidRects[i];

                            if ( x >= r.X && x < r.X + r.Width && y >= r.Y && y < r.Y + r.Height )
                                acid = true;
                        }
                    }

                    Static floor = new Static( StoneFloorId );
                    floor.Movable = false;

                    if ( acid )
                        floor.Hue = AcidHue;

                    floor.MoveToWorld( new Point3D( x, y, FloorItemZ ), Map.Felucca );
                }
            }

            for ( int x = x0 - 1; x <= x0 + width; ++x )
            {
                PlaceStatic( x, y0 - 1, WallId );
                PlaceStatic( x, y0 + height, WallId );
            }

            for ( int y = y0; y < y0 + height; ++y )
            {
                PlaceStatic( x0 - 1, y, WallId );
                PlaceStatic( x0 + width, y, WallId );
            }
        }

        private static void PlaceStatic( int x, int y, int itemId )
        {
            Static item = new Static( itemId );
            item.Movable = false;
            item.MoveToWorld( new Point3D( x, y, FloorItemZ ), Map.Felucca );
        }

        private static void PlaceFloorDecor( int x, int y, int itemId )
        {
            Static item = new Static( itemId );
            item.Movable = false;
            item.MoveToWorld( new Point3D( x, y, FloorZ ), Map.Felucca );
        }

        private static void AddTeleporter( int x, int y, int destX, int destY )
        {
            Teleporter teleporter = new Teleporter( new Point3D( destX, destY, FloorZ ), Map.Felucca, false );
            teleporter.SourceEffect = true;
            teleporter.DestEffect = true;
            teleporter.SoundID = 0x1FE;
            teleporter.MoveToWorld( new Point3D( x, y, FloorZ ), Map.Felucca );
        }

        private static void OnHazardTick()
        {
            List<Mobile> players = new List<Mobile>();

            foreach ( Mobile m in World.Mobiles.Values )
            {
                if ( m is PlayerMobile && !m.Deleted && m.Alive && m.Map == Map.Felucca )
                    players.Add( m );
            }

            for ( int i = 0; i < players.Count; ++i )
            {
                Mobile player = players[i];

                for ( int j = 0; j < Hazards.Length; ++j )
                {
                    HazardZone zone = Hazards[j];

                    if ( !zone.Contains( player.X, player.Y ) || player.Z < 0 || player.Z > 15 )
                        continue;

                    ApplyHazard( player, zone.Type );
                    break;
                }
            }
        }

        private static void ApplyHazard( Mobile player, HazardType type )
        {
            if ( player.AccessLevel > AccessLevel.Player )
                return;

            bool protectedByRobe = player.FindItemOnLayer( Layer.OuterTorso ) is AcidProofRobe;

            if ( type == HazardType.Gas )
            {
                int damage = Utility.RandomMinMax( 1, 3 );

                if ( protectedByRobe )
                    damage = Math.Max( 1, damage / 2 );

                player.Damage( damage );

                if ( !protectedByRobe && Utility.RandomDouble() < 0.15 )
                    player.ApplyPoison( player, Poison.Lesser );

                if ( Utility.RandomDouble() < 0.25 )
                {
                    player.LocalOverheadMessage( MessageType.Regular, 0x22, false, "Едкий газ обжигает лёгкие!" );
                    player.FixedParticles( 0x374A, 10, 15, 5021, EffectLayer.Head );
                }

                return;
            }

            int acidDamage = Utility.RandomMinMax( 5, 9 );

            if ( protectedByRobe )
                acidDamage = Math.Max( 1, acidDamage / 2 );

            player.Damage( acidDamage );

            if ( !protectedByRobe && Utility.RandomDouble() < 0.35 )
                player.ApplyPoison( player, Poison.Regular );

            if ( Utility.RandomDouble() < 0.35 )
            {
                player.LocalOverheadMessage( MessageType.Regular, 0x22, false, "Кислота разъедает тебя!" );
                player.FixedParticles( 0x374A, 10, 15, 5021, EffectLayer.Waist );
            }
        }

        private static void OnSpawnTick()
        {
            List<Mobile> allMobiles = new List<Mobile>();

            foreach ( Mobile m in World.Mobiles.Values )
            {
                if ( !m.Deleted && m.Alive && m.Map == Map.Felucca )
                    allMobiles.Add( m );
            }

            for ( int g = 0; g < SpawnGroups.Length; ++g )
            {
                SpawnGroup group = SpawnGroups[g];

                int alive = 0;

                for ( int i = 0; i < allMobiles.Count; ++i )
                {
                    Mobile m = allMobiles[i];

                    if ( m.GetType() == group.CreatureType && group.Bounds.Contains( new Point2D( m.X, m.Y ) ) )
                        alive++;
                }

                int missing = group.Points.Length - alive;

                if ( missing <= 0 )
                    continue;

                for ( int p = 0; p < group.Points.Length && missing > 0; ++p )
                {
                    Point3D point = group.Points[p];

                    if ( IsOccupied( allMobiles, point, 1 ) || IsPlayerNear( allMobiles, point, 6 ) )
                        continue;

                    Mobile spawned = CreateCreature( group.CreatureType, point );

                    if ( spawned != null )
                    {
                        allMobiles.Add( spawned );
                        missing--;
                    }
                }
            }
        }

        private static bool IsOccupied( List<Mobile> mobiles, Point3D point, int range )
        {
            for ( int i = 0; i < mobiles.Count; ++i )
            {
                Mobile m = mobiles[i];

                if ( m.X >= point.X - range && m.X <= point.X + range && m.Y >= point.Y - range && m.Y <= point.Y + range )
                    return true;
            }

            return false;
        }

        private static bool IsPlayerNear( List<Mobile> mobiles, Point3D point, int range )
        {
            for ( int i = 0; i < mobiles.Count; ++i )
            {
                Mobile m = mobiles[i];

                if ( m is PlayerMobile && m.X >= point.X - range && m.X <= point.X + range && m.Y >= point.Y - range && m.Y <= point.Y + range )
                    return true;
            }

            return false;
        }

        private static Mobile CreateCreature( Type type, Point3D point )
        {
            try
            {
                BaseCreature creature = Activator.CreateInstance( type ) as BaseCreature;

                if ( creature == null )
                    return null;

                creature.Home = point;
                creature.RangeHome = 5;
                creature.MoveToWorld( point, Map.Felucca );
                return creature;
            }
            catch
            {
                return null;
            }
        }
    }
}
