using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.ChampionLore
{
    public class ChampionClueSite : Item
    {
        public static readonly List<ChampionClueSite> Instances = new List<ChampionClueSite>();

        private string m_ClueId;
        private double m_RequiredSkill;
        private Point3D m_PortalLocation;

        [CommandProperty(AccessLevel.GameMaster)]
        public string ClueId
        {
            get { return m_ClueId; }
            set { m_ClueId = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public double RequiredSkill
        {
            get { return m_RequiredSkill; }
            set { m_RequiredSkill = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Point3D PortalLocation
        {
            get { return m_PortalLocation; }
            set { m_PortalLocation = value; }
        }

        public ChampionLoreEntry Entry
        {
            get { return ChampionLoreData.GetEntry(m_ClueId); }
        }

        [Constructable]
        public ChampionClueSite()
            : base(0x1165)
        {
            Movable = false;
            m_RequiredSkill = ChampionLoreConfig.ClueRequiredSkill;

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionClueSite(string clueId, int itemId, int hue, string name, Point3D portalLocation, double requiredSkill)
            : base(itemId)
        {
            Movable = false;
            m_ClueId = clueId;
            m_RequiredSkill = requiredSkill;
            m_PortalLocation = portalLocation;
            Name = name;
            Hue = hue;

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public void Investigate(Mobile from)
        {
            if (from == null || from.Deleted || Deleted || from.Map == null)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            ChampionLoreEntry entry = Entry;

            if (entry == null)
            {
                from.SendMessage(0x22, "Древние знаки на этом предмете стёрты временем.");
                return;
            }

            ChampionLoreQuestSystem.EnsureJournal(from);
            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(from, true);
            bool alreadyFound = progress.HasClue(entry.Key);

            if (!alreadyFound)
            {
                double skillValue = from.Skills[SkillName.Forensics].Value;

                if (skillValue < m_RequiredSkill)
                {
                    from.SendMessage(0x22, string.Format("Вы осматриваете {0}, но ваших познаний в Forensics недостаточно (требуется {1:F1}).", Name, m_RequiredSkill));
                    return;
                }

                if (!from.CheckTargetSkill(SkillName.Forensics, this, m_RequiredSkill - 15.0, m_RequiredSkill + 15.0))
                {
                    from.SendMessage(0x3B2, "Вы тщательно осматриваете находку, но скрытые знаки ускользают от вас. Попробуйте ещё раз.");
                    return;
                }

                ChampionLoreProgressManager.AddClue(from, entry.Key);

                from.PlaySound(0x249);
                from.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);
                from.SendMessage(0x58, string.Format("Вы раскрыли тайну: {0}. Запись добавлена в полевой дневник.", Name));
            }
            else
            {
                from.SendMessage(0x3B2, "Эти знаки уже занесены в ваш полевой дневник. Камень снова отзывается на прикосновение.");
            }

            ChampionLoreQuestSystem.OpenPortal(entry, from);

            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump(entry.Title + " — внешняя улика", entry.ClueText));
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            from.SendMessage(0x3B2, string.Format("{0} хранит следы древних знаков. Используйте навык Forensics (Расследование), чтобы осмотреть находку.", Name));
        }

        public override void OnDelete()
        {
            Instances.Remove(this);
            base.OnDelete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);

            writer.Write(m_ClueId ?? string.Empty);
            writer.Write(m_RequiredSkill);
            writer.Write(m_PortalLocation);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_ClueId = reader.ReadString();
            m_RequiredSkill = reader.ReadDouble();
            m_PortalLocation = reader.ReadPoint3D();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }

    public class ChampionLoreFragment : Item
    {
        public static readonly List<ChampionLoreFragment> Instances = new List<ChampionLoreFragment>();

        private string m_EntryKey;
        private int m_PartIndex;
        private double m_RequiredSkill;

        [CommandProperty(AccessLevel.GameMaster)]
        public string EntryKey
        {
            get { return m_EntryKey; }
            set { m_EntryKey = value; UpdateAppearance(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public int PartIndex
        {
            get { return m_PartIndex; }
            set { m_PartIndex = value; UpdateAppearance(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public double RequiredSkill
        {
            get { return m_RequiredSkill; }
            set { m_RequiredSkill = value; }
        }

        public ChampionLoreEntry Entry
        {
            get { return ChampionLoreData.GetEntry(m_EntryKey); }
        }

        [Constructable]
        public ChampionLoreFragment()
            : base(0x14F0)
        {
            Movable = false;
            Hue = 0x481;
            m_RequiredSkill = ChampionLoreConfig.FragmentRequiredEvalInt;

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreFragment(string entryKey, int partIndex, double requiredSkill)
            : base(0x14F0)
        {
            Movable = false;
            Hue = 0x481;
            m_EntryKey = entryKey;
            m_PartIndex = partIndex;
            m_RequiredSkill = requiredSkill;
            UpdateAppearance();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        private void UpdateAppearance()
        {
            ChampionLoreEntry entry = Entry;

            if (entry != null && m_PartIndex >= 1 && m_PartIndex <= 3)
                Name = string.Format("Осколок свитка: {0} — {1}", entry.ShortName, entry.GetPartTitle(m_PartIndex));
            else
                Name = "древний осколок свитка";
        }

        public void TryDecipher(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 3))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            ChampionLoreEntry entry = Entry;

            if (entry == null || m_PartIndex < 1 || m_PartIndex > 3)
            {
                from.SendMessage(0x22, "Письмена на этом осколке не поддаются расшифровке.");
                return;
            }

            ChampionLoreQuestSystem.EnsureJournal(from);
            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(from, true);
            bool already = progress.HasFragment(entry.Key, m_PartIndex);

            if (!already)
            {
                double skillValue = from.Skills[SkillName.EvalInt].Value;

                if (skillValue < m_RequiredSkill)
                {
                    from.SendMessage(0x22, string.Format("Ваш Evaluating Intelligence слишком низок, чтобы прочесть осколок (требуется {0:F1}).", m_RequiredSkill));
                    return;
                }

                if (!from.CheckTargetSkill(SkillName.EvalInt, this, m_RequiredSkill - 15.0, m_RequiredSkill + 15.0))
                {
                    from.SendMessage(0x3B2, "Вы вглядываетесь в письмена, но смысл ускользает от вас. Попробуйте ещё раз.");
                    return;
                }

                ChampionLoreProgressManager.AddFragment(from, entry.Key, m_PartIndex);

                from.PlaySound(0x249);
                from.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);
                from.SendMessage(0x58, string.Format("Осколок расшифрован: {0} — {1}. Запись добавлена в полевой дневник.", entry.ShortName, entry.GetPartTitle(m_PartIndex)));

                if (progress.IsComplete(entry.Key))
                {
                    from.SendMessage(0x35, string.Format("Все три осколка свитка «{0}» собраны! В дневнике открылась полная запись.", entry.ShortName));
                    from.PlaySound(0x1F7);
                    from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
                }
            }
            else
            {
                from.SendMessage(0x3B2, "Этот осколок уже расшифрован и записан в ваш дневник.");
            }

            string title = string.Format("{0}: {1} — {2}", entry.Title, ChampionLoreData.GetRomanPart(m_PartIndex), entry.GetPartTitle(m_PartIndex));

            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump(title, entry.GetFragmentText(m_PartIndex)));
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            TryDecipher(from);
        }

        public override void OnDelete()
        {
            Instances.Remove(this);
            base.OnDelete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);

            writer.Write(m_EntryKey ?? string.Empty);
            writer.Write(m_PartIndex);
            writer.Write(m_RequiredSkill);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_EntryKey = reader.ReadString();
            m_PartIndex = reader.ReadInt();
            m_RequiredSkill = reader.ReadDouble();
            UpdateAppearance();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }

    public class ChampionLoreJournal : Item
    {
        [Constructable]
        public ChampionLoreJournal()
            : base(0x2252)
        {
            Name = "Полевой дневник искателя алтарей";
            Hue = 0x481;
            Weight = 1.0;
            LootType = LootType.Blessed;
        }

        public ChampionLoreJournal(Serial serial)
            : base(serial)
        {
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);
            list.Add("Двойной щелчок — открыть записи об алтарях");
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || Deleted)
                return;

            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
                return;
            }

            ChampionLoreQuestSystem.OpenJournal(from);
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

    public class ChampionLoreArchiveBook : Item
    {
        private string m_ArchiveId;

        [CommandProperty(AccessLevel.GameMaster)]
        public string ArchiveId
        {
            get { return m_ArchiveId; }
            set { m_ArchiveId = value; }
        }

        [Constructable]
        public ChampionLoreArchiveBook()
            : base(0x0FEF)
        {
            Movable = false;
            Name = "Хроника шести спящих алтарей";
            Hue = 0x481;
        }

        public ChampionLoreArchiveBook(string archiveId)
            : base(0x0FEF)
        {
            Movable = false;
            Name = "Хроника шести спящих алтарей";
            Hue = 0x481;
            m_ArchiveId = archiveId;
        }

        public ChampionLoreArchiveBook(Serial serial)
            : base(serial)
        {
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            ChampionLoreQuestSystem.OpenArchive(from);
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
            writer.Write(m_ArchiveId ?? string.Empty);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
            m_ArchiveId = reader.ReadString();
        }
    }

    public class ChampionLorePortal : Item
    {
        public static readonly List<ChampionLorePortal> Instances = new List<ChampionLorePortal>();

        private string m_Key;
        private Point3D m_Destination;
        private Map m_DestinationMap;
        private DateTime m_Expires;
        private bool m_Persistent;
        private Timer m_ExpireTimer;

        [CommandProperty(AccessLevel.GameMaster)]
        public string Key
        {
            get { return m_Key; }
            set { m_Key = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Point3D Destination
        {
            get { return m_Destination; }
            set { m_Destination = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Map DestinationMap
        {
            get { return m_DestinationMap; }
            set { m_DestinationMap = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime Expires
        {
            get { return m_Expires; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public bool Persistent
        {
            get { return m_Persistent; }
        }

        [Constructable]
        public ChampionLorePortal()
            : base(0x0F6C)
        {
            Movable = false;
            Light = LightType.Circle300;
            m_Expires = DateTime.MaxValue;
            UpdateAppearance();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLorePortal(string key, Point3D destination, Map destinationMap, TimeSpan duration, bool persistent)
            : base(0x0F6C)
        {
            Movable = false;
            Light = LightType.Circle300;
            m_Key = key;
            m_Destination = destination;
            m_DestinationMap = destinationMap;
            m_Persistent = persistent;
            m_Expires = persistent ? DateTime.MaxValue : DateTime.UtcNow + duration;
            UpdateAppearance();

            if (!Instances.Contains(this))
                Instances.Add(this);

            ScheduleExpiry();
        }

        private void UpdateAppearance()
        {
            if (m_Persistent)
            {
                Name = "Обратный порог тайного хранилища";
                Hue = 0x481;
            }
            else
            {
                Name = "Мерцающий порог тайного хранилища";
                Hue = 1153;
            }
        }

        public void Refresh(TimeSpan duration)
        {
            if (m_Persistent || Deleted)
                return;

            m_Expires = DateTime.UtcNow + duration;
            ScheduleExpiry();
        }

        private void ScheduleExpiry()
        {
            if (m_ExpireTimer != null)
            {
                m_ExpireTimer.Stop();
                m_ExpireTimer = null;
            }

            if (m_Persistent || m_Expires == DateTime.MaxValue)
                return;

            TimeSpan left = m_Expires - DateTime.UtcNow;

            if (left <= TimeSpan.Zero)
            {
                m_ExpireTimer = Timer.DelayCall(TimeSpan.Zero, new TimerCallback(Expire));
                return;
            }

            m_ExpireTimer = Timer.DelayCall(left, new TimerCallback(Expire));
        }

        private void Expire()
        {
            if (Deleted)
                return;

            Effects.PlaySound(GetWorldLocation(), Map, 0x1FE);
            PublicOverheadMessage(MessageType.Regular, 0x3B2, false, "*Мерцающий порог растворяется в воздухе*");
            Delete();
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || !from.Player || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            Teleport(from);
        }

        public override bool OnMoveOver(Mobile m)
        {
            if (m != null && m.Player && !Deleted && m.Map == Map)
            {
                Teleport(m);
                return false;
            }

            return true;
        }

        private void Teleport(Mobile from)
        {
            if (from == null || from.Deleted)
                return;

            if (m_Destination == Point3D.Zero || m_DestinationMap == null || m_DestinationMap == Map.Internal)
            {
                from.SendMessage(0x22, "Порог мутнеет и не имеет выхода.");
                return;
            }

            Map sourceMap = from.Map == null ? Map.Felucca : from.Map;
            Point3D sourceLocation = from.Location;

            Effects.SendLocationEffect(sourceLocation, sourceMap, 0x3728, 10, 10, 0, 0);
            BaseCreature.TeleportPets(from, m_Destination, m_DestinationMap);
            from.MoveToWorld(m_Destination, m_DestinationMap);
            Effects.SendLocationEffect(from.Location, from.Map, 0x3728, 10, 10, 0, 0);
            from.PlaySound(0x1FE);
        }

        public static ChampionLorePortal Find(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            for (int i = Instances.Count - 1; i >= 0; i--)
            {
                ChampionLorePortal portal = Instances[i];

                if (portal == null || portal.Deleted)
                {
                    Instances.RemoveAt(i);
                    continue;
                }

                if (string.Equals(portal.Key, key, StringComparison.OrdinalIgnoreCase))
                    return portal;
            }

            return null;
        }

        public static ChampionLorePortal CreateOrRefresh(string key, Point3D location, Point3D destination, Map destinationMap, TimeSpan duration, bool persistent)
        {
            ChampionLorePortal portal = Find(key);

            if (portal != null)
            {
                portal.Destination = destination;
                portal.DestinationMap = destinationMap;

                if (!portal.Persistent)
                    portal.Refresh(duration);

                if (portal.Map != Map.Felucca || portal.X != location.X || portal.Y != location.Y || portal.Z != location.Z)
                    portal.MoveToWorld(location, Map.Felucca);

                return portal;
            }

            portal = new ChampionLorePortal(key, destination, destinationMap, duration, persistent);
            portal.MoveToWorld(location, Map.Felucca);
            return portal;
        }

        public override void OnDelete()
        {
            if (m_ExpireTimer != null)
            {
                m_ExpireTimer.Stop();
                m_ExpireTimer = null;
            }

            Instances.Remove(this);
            base.OnDelete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);

            writer.Write(m_Key ?? string.Empty);
            writer.Write(m_Destination);
            writer.Write(m_DestinationMap);
            writer.Write(m_Expires);
            writer.Write(m_Persistent);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_Key = reader.ReadString();
            m_Destination = reader.ReadPoint3D();
            m_DestinationMap = reader.ReadMap();
            m_Expires = reader.ReadDateTime();
            m_Persistent = reader.ReadBool();
            UpdateAppearance();

            if (!Instances.Contains(this))
                Instances.Add(this);

            if (!m_Persistent)
            {
                if (m_Expires <= DateTime.UtcNow)
                    Timer.DelayCall(TimeSpan.Zero, new TimerCallback(Expire));
                else
                    ScheduleExpiry();
            }
        }
    }
}
