using System;
using System.Collections.Generic;
using Server;

namespace Server.Items
{
    /// <summary>
    /// Небольшая отдельная подземная зала для одного блуждающего алтаря.
    /// Генерируется Nerun's Distro ([GenChampionLore) в открытом океане Фелукки.
    /// </summary>
    public class WanderingAltarDungeonAddon : BaseAddon
    {
        public static readonly List<WanderingAltarDungeonAddon> Instances = new List<WanderingAltarDungeonAddon>();

        private string m_AltarKey;
        private int m_Variant;

        [CommandProperty(AccessLevel.GameMaster)]
        public string AltarKey
        {
            get { return m_AltarKey; }
            set { m_AltarKey = value ?? string.Empty; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public int Variant
        {
            get { return m_Variant; }
        }

        public override BaseAddonDeed Deed
        {
            get { return null; }
        }

        [Constructable]
        public WanderingAltarDungeonAddon()
            : this(string.Empty, 0)
        {
        }

        public WanderingAltarDungeonAddon(string altarKey, int variant)
        {
            m_AltarKey = altarKey ?? string.Empty;
            m_Variant = variant;

            if (!Instances.Contains(this))
                Instances.Add(this);

            BuildRoom();
        }

        public WanderingAltarDungeonAddon(Serial serial)
            : base(serial)
        {
        }

        private void BuildRoom()
        {
            // Комната 13x13 клеток; полезная площадь внутри стен — 11x11.
            for (int y = -6; y <= 6; y++)
            {
                for (int x = -6; x <= 6; x++)
                {
                    AddComponent(new AddonComponent(0x0517 + ((x + y + m_Variant) & 3)), x, y, 1);

                    if (y == -6 || y == 6)
                        AddComponent(new AddonComponent(28), x, y, 1);

                    if (x == -6 || x == 6)
                        AddComponent(new AddonComponent(27), x, y, 1);
                }
            }

            // Классические каменные колонны и жаровни из Third Dawn-диапазона.
            AddComponent(new AddonComponent(119), -2, -2, 1);
            AddComponent(new AddonComponent(119), 2, -2, 1);
            AddComponent(new AddonComponent(119), -2, 2, 1);
            AddComponent(new AddonComponent(119), 2, 2, 1);

            AddComponent(new AddonComponent(3633), -2, 0, 1);
            AddComponent(new AddonComponent(3633), 2, 0, 1);

            // Старая бочка в углу рядом с местом поиска свитка.
            AddComponent(new AddonComponent(4014), 5, 5, 1);
        }

        public override void OnDelete()
        {
            Instances.Remove(this);
            base.OnDelete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);

            writer.Write((int)1);
            writer.Write(m_AltarKey ?? string.Empty);
            writer.Write(m_Variant);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);

            int version = reader.ReadInt();

            if (version >= 1)
            {
                m_AltarKey = reader.ReadString();
                m_Variant = reader.ReadInt();
            }
            else
            {
                m_AltarKey = string.Empty;
                m_Variant = 0;
            }

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }
}
