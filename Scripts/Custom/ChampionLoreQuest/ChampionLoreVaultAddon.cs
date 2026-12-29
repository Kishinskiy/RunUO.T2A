using System;
using Server;
using Server.Items;

namespace Server.Custom.ChampionLore
{
    /// <summary>
    /// Шесть скрытых хранилищ, в которые ведут порталы от внешних улик.
    /// Комплекс строится один раз в пустой области Felucca и сохраняется в мире.
    /// </summary>
    public class ChampionLoreVaultAddon : BaseAddon
    {
        public const int RoomSize = 15;
        public const int RoomSpacingX = 40;
        public const int RoomSpacingY = 40;

        public static readonly Point3D Anchor = new Point3D(6500, 100, 100);

        private static readonly int[] RoomFloorHues = new int[]
        {
            1109, // Unholy Terror
            1108, // Vermin Horde
            1153, // Cold Blood
            1161, // Abyss
            1167, // Arachnid
            1157  // Forest Lord
        };

        public override bool ShareHue { get { return false; } }

        [Constructable]
        public ChampionLoreVaultAddon()
        {
            BuildRooms();
        }

        public ChampionLoreVaultAddon(Serial serial)
            : base(serial)
        {
        }

        private void BuildRooms()
        {
            for (int room = 0; room < 6; room++)
            {
                Point2D origin = GetRoomOrigin(room);
                int floorHue = room >= 0 && room < RoomFloorHues.Length ? RoomFloorHues[room] : 0;

                for (int x = 0; x < RoomSize; x++)
                {
                    for (int y = 0; y < RoomSize; y++)
                    {
                        bool border = x == 0 || y == 0 || x == RoomSize - 1 || y == RoomSize - 1;

                        AddonComponent component;

                        if (border)
                        {
                            component = new AddonComponent(27);
                        }
                        else
                        {
                            component = new AddonComponent(0x0517 + ((x + y) % 4));
                            component.Hue = floorHue;
                        }

                        AddComponent(component, origin.X + x, origin.Y + y, 0);
                    }
                }
            }
        }

        public static Point2D GetRoomOrigin(int roomIndex)
        {
            int column = roomIndex % 4;
            int row = roomIndex / 4;
            return new Point2D(column * RoomSpacingX, row * RoomSpacingY);
        }

        public static Point3D GetRoomPoint(Point3D addonLocation, int roomIndex, int localX, int localY, int localZ)
        {
            Point2D origin = GetRoomOrigin(roomIndex);
            return new Point3D(addonLocation.X + origin.X + localX, addonLocation.Y + origin.Y + localY, addonLocation.Z + localZ);
        }

        public static Point3D GetArrivalLocation(Point3D addonLocation, int roomIndex)
        {
            return GetRoomPoint(addonLocation, roomIndex, 7, 11, 0);
        }

        public static Point3D GetReturnPortalLocation(Point3D addonLocation, int roomIndex)
        {
            return GetRoomPoint(addonLocation, roomIndex, 7, 13, 0);
        }

        public static Point3D GetFragmentLocation(Point3D addonLocation, int roomIndex, int partIndex)
        {
            int localX;

            switch (partIndex)
            {
                case 1: localX = 4; break;
                case 2: localX = 7; break;
                default: localX = 10; break;
            }

            return GetRoomPoint(addonLocation, roomIndex, localX, 5, 0);
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
        }
    }
}
