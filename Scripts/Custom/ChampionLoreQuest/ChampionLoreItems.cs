using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Prompts;

namespace Server.Custom.ChampionLore
{
    /// <summary>
    /// Тайное место-подсказка (надгробие, камень, книга, пень, ларец и т.п.).
    /// Осматривается навыком Forensics или Evaluating Intelligence, открывает
    /// одну из 24 подсказок об алтарях и скрытый лаз в одно из четырёх хранилищ.
    /// </summary>
    public class ChampionLoreHeadstone : Item
    {
        public static readonly List<ChampionLoreHeadstone> Instances = new List<ChampionLoreHeadstone>();

        private string m_SiteKey;
        private double m_RequiredSkill;
        private SkillName m_SkillName;

        [CommandProperty(AccessLevel.GameMaster)]
        public string SiteKey
        {
            get { return m_SiteKey; }
            set { m_SiteKey = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public double RequiredSkill
        {
            get { return m_RequiredSkill; }
            set { m_RequiredSkill = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public SkillName RequiredSkillName
        {
            get { return m_SkillName; }
            set { m_SkillName = value; }
        }

        public ChampionLoreSite Site
        {
            get { return ChampionLoreData.GetSite(m_SiteKey); }
        }

        [Constructable]
        public ChampionLoreHeadstone()
            : base(0x1180)
        {
            Movable = false;
            m_RequiredSkill = ChampionLoreConfig.ClueRequiredSkill;
            m_SkillName = SkillName.Forensics;

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreHeadstone(string siteKey, SkillName skillName, int itemId, int hue, string name, double requiredSkill)
            : base(itemId)
        {
            Movable = false;
            m_SiteKey = siteKey;
            m_SkillName = skillName;
            m_RequiredSkill = requiredSkill;
            Name = name;
            Hue = hue;

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreHeadstone(Serial serial)
            : base(serial)
        {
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

            ChampionLoreSite site = Site;

            if (site == null)
            {
                from.SendMessage(0x22, "Знаки на этой находке стёрты временем.");
                return;
            }

            ChampionLoreQuestSystem.EnsureJournal(from);
            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(from, true);
            bool alreadyFound = progress.HasClue(site.Key);
            string skillDisplay = m_SkillName == SkillName.EvalInt ? "Evaluating Intelligence" : "Forensics";

            if (!alreadyFound)
            {
                double skillValue = from.Skills[m_SkillName].Value;

                if (skillValue < m_RequiredSkill)
                {
                    from.SendMessage(0x22, string.Format("Вы осматриваете {0}, но ваших познаний в {1} недостаточно (требуется {2:F1}).", Name, skillDisplay, m_RequiredSkill));
                    return;
                }

                if (!from.CheckTargetSkill(m_SkillName, this, m_RequiredSkill - 15.0, m_RequiredSkill + 15.0))
                {
                    from.SendMessage(0x3B2, string.Format("Вы тщательно осматриваете находку, но скрытые знаки ускользают от вас. Попробуйте ещё раз ({0}).", skillDisplay));
                    return;
                }

                ChampionLoreProgressManager.AddClue(from, site.Key);

                from.PlaySound(0x249);
                from.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);
                from.SendMessage(0x58, string.Format("Вы раскрыли тайну: {0}. Новая подсказка добавлена в полевой дневник.", Name));
            }
            else
            {
                from.SendMessage(0x3B2, "Эта подсказка уже занесена в ваш дневник. Знаки снова отзываются на прикосновение.");
            }

            ChampionLoreTrapDoor trapDoor = ChampionLoreTrapDoor.Find(site.Key);

            if (trapDoor != null && !trapDoor.Deleted)
            {
                trapDoor.RevealHint();
                string keyword = string.Empty;

                if (site.IsWandering)
                {
                    WanderingAltarDefinition wandering = WanderingAltarsData.Get(site.WanderingKey);
                    if (wandering != null)
                        keyword = wandering.Keyword;
                }
                else
                {
                    ChampionLoreRoom room = ChampionLoreData.GetRoomForPart(site.PartIndex);
                    if (room != null)
                        keyword = room.Keyword;
                }

                from.SendMessage(0x35, string.Format("Рядом открылся скрытый лаз: {0}, {1}, {2}. Осмотрите его навыком Forensics и введите слово-ключ {3}.", trapDoor.X, trapDoor.Y, trapDoor.Z, keyword));
            }

            string title = site.IsWandering
                ? site.Name
                : string.Format("{0} — часть {1}", site.Name, ChampionLoreData.GetRomanPart(site.PartIndex));

            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump(title, site.ClueText));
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

            string skillDisplay = m_SkillName == SkillName.EvalInt ? "Evaluating Intelligence (Оценка Интеллекта)" : "Forensics (Расследование)";
            from.SendMessage(0x3B2, string.Format("{0} хранит скрытые знаки. Используйте навык {1}, чтобы их прочитать.", Name, skillDisplay));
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

            writer.Write(m_SiteKey ?? string.Empty);
            writer.Write(m_RequiredSkill);
            writer.Write((int)m_SkillName);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_SiteKey = reader.ReadString();
            m_RequiredSkill = reader.ReadDouble();
            m_SkillName = version >= 1 ? (SkillName)reader.ReadInt() : SkillName.Forensics;

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }

    /// <summary>
    /// Скрытый лаз: открывается Forensics после найденной подсказки,
    /// затем принимает кодовое слово через Prompt и переносит в хранилище.
    /// </summary>
    public class ChampionLoreTrapDoor : Item
    {
        public static readonly List<ChampionLoreTrapDoor> Instances = new List<ChampionLoreTrapDoor>();

        private string m_SiteKey;
        private string m_Keyword;
        private Point3D m_Destination;
        private Map m_DestinationMap;
        private bool m_HintRevealed;
        private bool m_HasBeenExamined;
        private Timer m_HideTimer;

        [CommandProperty(AccessLevel.GameMaster)]
        public string SiteKey
        {
            get { return m_SiteKey; }
            set { m_SiteKey = value; UpdateAppearance(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string Keyword
        {
            get { return m_Keyword; }
            set { m_Keyword = value; }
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
        public bool HintRevealed
        {
            get { return m_HintRevealed; }
            set { m_HintRevealed = value; UpdateAppearance(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public bool HasBeenExamined
        {
            get { return m_HasBeenExamined; }
            set
            {
                bool current = m_HasBeenExamined;
                m_HasBeenExamined = value;

                if (!current && value)
                    StartHideTimer();
                else if (!value)
                    StopHideTimer();

                UpdateAppearance();
            }
        }

        public ChampionLoreSite Site
        {
            get { return ChampionLoreData.GetSite(m_SiteKey); }
        }

        [Constructable]
        public ChampionLoreTrapDoor()
            : base(0x3E65)
        {
            Movable = false;

            if (!Instances.Contains(this))
                Instances.Add(this);

            UpdateAppearance();
        }

        public ChampionLoreTrapDoor(string siteKey, string keyword, Point3D destination, Map destinationMap)
            : base(0x3E65)
        {
            Movable = false;
            m_SiteKey = siteKey;
            m_Keyword = keyword;
            m_Destination = destination;
            m_DestinationMap = destinationMap;

            if (!Instances.Contains(this))
                Instances.Add(this);

            UpdateAppearance();
        }

        public ChampionLoreTrapDoor(Serial serial)
            : base(serial)
        {
        }

        public static ChampionLoreTrapDoor Find(string siteKey)
        {
            if (string.IsNullOrEmpty(siteKey))
                return null;

            for (int i = Instances.Count - 1; i >= 0; i--)
            {
                ChampionLoreTrapDoor door = Instances[i];

                if (door == null || door.Deleted)
                {
                    Instances.RemoveAt(i);
                    continue;
                }

                if (string.Equals(door.SiteKey, siteKey, StringComparison.OrdinalIgnoreCase))
                    return door;
            }

            return null;
        }

        public bool IsVisibleTo(Mobile m)
        {
            if (Deleted || m == null || !Visible || (!m_HintRevealed && !m_HasBeenExamined))
                return false;

            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(m, false);
            return progress != null && progress.HasClue(m_SiteKey);
        }

        public override void SendInfoTo(NetState state, bool sendOplPacket)
        {
            // Скрытый лаз виден только тем игрокам, которые уже нашли
            // соответствующую подсказку; остальным он не отправляется.
            if (state == null || !IsVisibleTo(state.Mobile))
                return;

            base.SendInfoTo(state, sendOplPacket);
        }

        private void UpdateAppearance()
        {
            ItemID = 0x3E65;
            bool shouldShow = m_HintRevealed || m_HasBeenExamined;

            if (m_HasBeenExamined)
                Name = "скрытый люк в подземелье";
            else if (m_HintRevealed)
                Name = "замаскированная каменная плита";
            else
                Name = "старая каменная плита";

            bool wasVisible = Visible;

            if (wasVisible != shouldShow)
                Visible = shouldShow;

            if (wasVisible && !shouldShow)
                SendRemovePacket();
        }

        public void RevealHint()
        {
            if (Deleted)
                return;

            m_HintRevealed = true;
            UpdateAppearance();
            StartHideTimer();

            // Если предмет уже был видим другому игроку, всё равно отправляем
            // update — SendInfoTo отфильтрует его по прогрессу каждого клиента.
            Delta(ItemDelta.Update);
        }

        public bool CheckReveal(Mobile m)
        {
            if (Deleted || m == null || string.IsNullOrEmpty(m_SiteKey))
                return false;

            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(m, false);
            return progress != null && progress.HasClue(m_SiteKey);
        }

        public void OnRevealed(Mobile m)
        {
            if (Deleted || m == null || !CheckReveal(m))
                return;

            bool wasHidden = !Visible;

            m_HintRevealed = true;
            UpdateAppearance();
            StartHideTimer();
            Delta(ItemDelta.Update);

            if (wasHidden)
                m.SendMessage(0x3B2, "Ваше чутьё подсказывает, что под старыми плитами что-то скрыто. Осмотрите плиту навыком Forensics.");
        }

        public void OnForensicEval(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            ChampionLoreSite site = Site;

            if (site == null)
                return;

            string dungeonName;
            string trapDoorText;
            string keyword;

            if (site.IsWandering)
            {
                WanderingAltarDefinition wandering = WanderingAltarsData.Get(site.WanderingKey);

                if (wandering == null)
                    return;

                dungeonName = wandering.DungeonName;
                trapDoorText = wandering.TrapDoorText;
                keyword = wandering.Keyword;
            }
            else
            {
                ChampionLoreRoom room = ChampionLoreData.GetRoomForPart(site.PartIndex);

                if (room == null)
                    return;

                dungeonName = room.DisplayName;
                trapDoorText = room.TrapDoorText;
                keyword = room.Keyword;
            }

            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(from, false);

            if (progress == null || !progress.HasClue(site.Key))
            {
                from.SendMessage(0x22, "Под слоем пыли вы видите лишь старую каменную плиту. Сначала найдите и осмотрите тайную подсказку, ведущую к этому люку.");
                return;
            }

            if (string.IsNullOrEmpty(m_Keyword) || m_Destination == Point3D.Zero || m_DestinationMap == null || m_DestinationMap == Map.Internal)
                return;

            double skillValue = from.Skills[SkillName.Forensics].Value;

            if (skillValue < ChampionLoreConfig.ClueRequiredSkill)
            {
                from.SendMessage(0x22, string.Format("Вам не хватает знаний Forensics, чтобы разобрать устройство замка (требуется {0:F1}).", ChampionLoreConfig.ClueRequiredSkill));
                return;
            }

            ChampionLoreQuestSystem.EnsureJournal(from);

            bool first = !m_HasBeenExamined;
            HasBeenExamined = true;

            if (first)
            {
                from.PlaySound(0x249);
                from.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);
                from.SendMessage(0x58, "Вы обнаружили скрытый лаз! Каменная плита замаскирована, а замок ждёт кодового слова.");
            }

            from.SendMessage(0x35, "Лаз осмотрен. Теперь дважды щёлкните по нему и введите кодовое слово из записи.");

            string doorText = trapDoorText + "\n\nКодовое слово для этого люка: " + keyword + ".";

            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump(dungeonName + " — скрытый лаз", doorText));
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            if (m_Destination == Point3D.Zero || m_DestinationMap == null || m_DestinationMap == Map.Internal || string.IsNullOrEmpty(m_Keyword))
                return;

            if (!m_HasBeenExamined)
            {
                from.SendMessage(0x3B2, Visible
                    ? "Перед вами старая каменная плита. Осмотрите её навыком Forensics, чтобы найти скрытый механизм."
                    : "Здесь ничего не видно. Поищите скрытый лаз навыком Detect Hidden или осмотрите тайную подсказку.");

                return;
            }

            from.SendMessage(0x3B2, "Каменный замок ждёт кодовое слово. Введите его в поле ввода:");
            from.Prompt = new ChampionLoreTrapDoorPrompt(this);
        }

        public bool TryPasscode(Mobile from, string text)
        {
            if (from == null || from.Deleted || Deleted || !m_HasBeenExamined)
                return false;

            if (string.IsNullOrEmpty(text) || !string.Equals(text.Trim(), m_Keyword, StringComparison.OrdinalIgnoreCase))
            {
                from.SendMessage(0x22, "Замок не поддаётся. Похоже, кодовое слово неверное.");
                return false;
            }

            if (m_Destination == Point3D.Zero || m_DestinationMap == null || m_DestinationMap == Map.Internal)
                return false;

            ChampionLoreProgressManager.SetLastEntrance(from, m_SiteKey);

            Map sourceMap = from.Map == null ? Map.Felucca : from.Map;
            Effects.SendLocationEffect(from.Location, sourceMap, 0x3728, 10, 10);
            from.MoveToWorld(m_Destination, m_DestinationMap);
            Effects.SendLocationEffect(from.Location, from.Map, 0x3728, 10, 10);
            from.PlaySound(0x1FE);
            from.SendMessage(0x35, "Замок щёлкнул, и каменная плита ушла вниз. У точки прибытия видна лестница наверх: дважды щёлкните по ней или сойдите с неё и наступите снова, чтобы вернуться.");

            ChampionLoreSite site = Site;

            if (site != null)
            {
                if (site.IsWandering)
                {
                    from.SendMessage(0x35, "Свиток спрятан в этом мини-подземелье: найдите подозрительное место и используйте Detect Hidden, чтобы проявить его.");
                }
                else
                {
                    ChampionLoreRoom room = ChampionLoreData.GetRoomForPart(site.PartIndex);

                    if (room != null && !string.IsNullOrEmpty(room.HiddenCacheHint))
                        from.SendMessage(0x35, room.HiddenCacheHint);
                }
            }

            return true;
        }

        private void StartHideTimer()
        {
            StopHideTimer();
            m_HideTimer = Timer.DelayCall(TimeSpan.FromMinutes(ChampionLoreConfig.TrapDoorHideMinutes), new TimerCallback(Hide));
        }

        private void StopHideTimer()
        {
            if (m_HideTimer != null)
            {
                m_HideTimer.Stop();
                m_HideTimer = null;
            }
        }

        private void Hide()
        {
            StopHideTimer();
            m_HasBeenExamined = false;
            m_HintRevealed = false;
            UpdateAppearance();
        }

        public override void OnDelete()
        {
            StopHideTimer();
            Instances.Remove(this);
            base.OnDelete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);

            writer.Write(m_SiteKey ?? string.Empty);
            writer.Write(m_Keyword ?? string.Empty);
            writer.Write(m_Destination);
            writer.Write(m_DestinationMap);
            writer.Write(m_HintRevealed);
            writer.Write(m_HasBeenExamined);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();

            m_SiteKey = reader.ReadString();
            m_Keyword = reader.ReadString();
            m_Destination = reader.ReadPoint3D();
            m_DestinationMap = reader.ReadMap();
            m_HintRevealed = reader.ReadBool();
            m_HasBeenExamined = reader.ReadBool();

            UpdateAppearance();

            if (m_HasBeenExamined || m_HintRevealed)
                StartHideTimer();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        private class ChampionLoreTrapDoorPrompt : Prompt
        {
            private readonly ChampionLoreTrapDoor m_Door;

            public ChampionLoreTrapDoorPrompt(ChampionLoreTrapDoor door)
            {
                m_Door = door;
            }

            public override void OnResponse(Mobile from, string text)
            {
                if (m_Door != null)
                    m_Door.TryPasscode(from, text);
            }
        }
    }

    public class ChampionLoreDustPile : Item
    {
        public static readonly List<ChampionLoreDustPile> Instances = new List<ChampionLoreDustPile>();

        private string m_SiteKey;

        [CommandProperty(AccessLevel.GameMaster)]
        public string SiteKey
        {
            get { return m_SiteKey; }
            set { m_SiteKey = value; }
        }

        public ChampionLoreRoom Site
        {
            get { return ChampionLoreData.GetRoom(m_SiteKey); }
        }

        [Constructable]
        public ChampionLoreDustPile()
            : base(0x0913)
        {
            Movable = false;
            Name = "куча вековой пыли";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreDustPile(string siteKey)
            : base(0x0913)
        {
            Movable = false;
            m_SiteKey = siteKey;
            Name = "куча вековой пыли";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreDustPile(Serial serial)
            : base(serial)
        {
        }

        public void OnForensicEval(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            ChampionLoreRoom site = Site;

            if (site == null)
                return;

            from.PlaySound(0x249);
            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump(site.DisplayName + " — пыль в хранилище", site.DustText));
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446);
                return;
            }

            from.SendMessage(0x3B2, "На полу лежит слой вековой пыли. Осмотрите его навыком Forensics.");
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
            writer.Write(m_SiteKey ?? string.Empty);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
            m_SiteKey = reader.ReadString();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }

    public class ChampionLoreMysteriousBook : Item
    {
        public static readonly List<ChampionLoreMysteriousBook> Instances = new List<ChampionLoreMysteriousBook>();

        private string m_SiteKey;

        [CommandProperty(AccessLevel.GameMaster)]
        public string SiteKey
        {
            get { return m_SiteKey; }
            set { m_SiteKey = value; }
        }

        public ChampionLoreRoom Site
        {
            get { return ChampionLoreData.GetRoom(m_SiteKey); }
        }

        [Constructable]
        public ChampionLoreMysteriousBook()
            : base(0x0FEF)
        {
            Movable = false;
            Name = "старая книга в пыльном переплёте";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreMysteriousBook(string siteKey)
            : base(0x0FEF)
        {
            Movable = false;
            m_SiteKey = siteKey;
            Name = "старая книга в пыльном переплёте";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreMysteriousBook(Serial serial)
            : base(serial)
        {
        }

        public void OnForensicEval(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            ChampionLoreRoom site = Site;

            if (site == null)
                return;

            from.PlaySound(0x249);
            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump(site.DisplayName + " — старая книга", site.BookText));
        }

        public void OnInscribeTarget(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 3))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            ChampionLoreRoom site = Site;

            if (site == null || from.Backpack == null)
                return;

            ChampionLoreParchment parchment = new ChampionLoreParchment(site.Key, site.BookText);

            if (!from.Backpack.TryDropItem(from, parchment, false))
            {
                parchment.Delete();
                from.SendMessage(0x22, "В вашем рюкзаке недостаточно места для копии страниц.");
                return;
            }

            from.PlaySound(0x249);
            from.SendMessage(0x58, "Вы переписали страницы старой книги на отдельный свиток.");
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446);
                return;
            }

            from.SendMessage(0x3B2, "Книга выглядит старой и пыльной. Осмотрите её навыком Forensics, а затем перепишите содержимое навыком Inscription.");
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
            writer.Write(m_SiteKey ?? string.Empty);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
            m_SiteKey = reader.ReadString();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }

    public class ChampionLoreParchment : Item
    {
        private string m_SiteKey;
        private string m_Text;

        [CommandProperty(AccessLevel.GameMaster)]
        public string SiteKey
        {
            get { return m_SiteKey; }
            set { m_SiteKey = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string Text
        {
            get { return m_Text; }
            set { m_Text = value; }
        }

        [Constructable]
        public ChampionLoreParchment()
            : base(0x2831)
        {
            Name = "свиток с копией страницы";
            Hue = 0x481;
            Weight = 0.1;
        }

        public ChampionLoreParchment(string siteKey, string text)
            : base(0x2831)
        {
            Name = "свиток с копией страницы";
            Hue = 0x481;
            Weight = 0.1;
            m_SiteKey = siteKey;
            m_Text = text;
        }

        public ChampionLoreParchment(Serial serial)
            : base(serial)
        {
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

            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump("Свиток с копией страниц", m_Text ?? string.Empty));
            from.PlaySound(0x55);
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
            writer.Write(m_SiteKey ?? string.Empty);
            writer.Write(m_Text ?? string.Empty);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
            m_SiteKey = reader.ReadString();
            m_Text = reader.ReadString();
        }
    }

    public class ChampionLoreEvidenceItem : Item
    {
        public static readonly List<ChampionLoreEvidenceItem> Instances = new List<ChampionLoreEvidenceItem>();

        private string m_SiteKey;
        private string m_EvidenceId;
        private string m_DisplayName;
        private string m_Text;

        [CommandProperty(AccessLevel.GameMaster)]
        public string SiteKey
        {
            get { return m_SiteKey; }
            set { m_SiteKey = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string EvidenceId
        {
            get { return m_EvidenceId; }
            set { m_EvidenceId = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string Text
        {
            get { return m_Text; }
            set { m_Text = value; }
        }

        [Constructable]
        public ChampionLoreEvidenceItem()
            : base(0x14EB)
        {
            Movable = false;
            Name = "улика в тайнике";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreEvidenceItem(string siteKey, string evidenceId, string name, int itemId, string text)
            : base(itemId)
        {
            Movable = false;
            m_SiteKey = siteKey;
            m_EvidenceId = evidenceId;
            m_DisplayName = name;
            m_Text = text;
            Name = name;

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreEvidenceItem(Serial serial)
            : base(serial)
        {
        }

        public void OnForensicEval(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            from.PlaySound(0x249);
            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump(string.IsNullOrEmpty(m_DisplayName) ? Name : m_DisplayName, m_Text ?? string.Empty));
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446);
                return;
            }

            from.SendMessage(0x3B2, "Предмет покрыт пылью и следами чужих рук. Осмотрите его навыком Forensics.");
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
            writer.Write(m_SiteKey ?? string.Empty);
            writer.Write(m_EvidenceId ?? string.Empty);
            writer.Write(m_DisplayName ?? string.Empty);
            writer.Write(m_Text ?? string.Empty);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
            m_SiteKey = reader.ReadString();
            m_EvidenceId = reader.ReadString();
            m_DisplayName = reader.ReadString();
            m_Text = reader.ReadString();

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

        public string RequiredClueKey
        {
            get { return ChampionLoreData.GetFragmentKey(m_EntryKey, m_PartIndex); }
        }

        [Constructable]
        public ChampionLoreFragment()
            : base(0x14F0)
        {
            Movable = false;
            Visible = false;
            Hue = 0x481;
            m_RequiredSkill = ChampionLoreConfig.FragmentRequiredEvalInt;

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreFragment(string entryKey, int partIndex, double requiredSkill)
            : base(0x14F0)
        {
            Movable = false;
            Visible = false;
            Hue = 0x481;
            m_EntryKey = entryKey;
            m_PartIndex = partIndex;
            m_RequiredSkill = requiredSkill;
            UpdateAppearance();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreFragment(Serial serial)
            : base(serial)
        {
        }

        private void UpdateAppearance()
        {
            ChampionLoreEntry entry = Entry;

            if (entry != null && m_PartIndex >= 1 && m_PartIndex <= ChampionLoreData.PartsPerEntry)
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

            if (entry == null || m_PartIndex < 1 || m_PartIndex > ChampionLoreData.PartsPerEntry)
            {
                from.SendMessage(0x22, "Письмена на этом осколке не поддаются расшифровке.");
                return;
            }

            ChampionLoreQuestSystem.EnsureJournal(from);
            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(from, true);

            if (!progress.HasClue(RequiredClueKey))
            {
                from.SendMessage(0x22, "Вы ещё не нашли подсказку, к которой относится этот свиток. Сначала отыщите соответствующее место на просторах Британии.");
                return;
            }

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
            reader.ReadInt();

            m_EntryKey = reader.ReadString();
            m_PartIndex = reader.ReadInt();
            m_RequiredSkill = reader.ReadDouble();
            UpdateAppearance();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }

    /// <summary>
    /// Свиток, проявившийся в хранилище после Detect Hidden. Его нужно поднять
    /// в рюкзак и дважды щёлкнуть по нему, чтобы запись добавилась в дневник.
    /// </summary>
    public class ChampionLoreHiddenScroll : Item
    {
        public static readonly List<ChampionLoreHiddenScroll> Instances = new List<ChampionLoreHiddenScroll>();

        private string m_SiteKey;

        [CommandProperty(AccessLevel.GameMaster)]
        public string SiteKey
        {
            get { return m_SiteKey; }
            set { m_SiteKey = value; }
        }

        [Constructable]
        public ChampionLoreHiddenScroll()
            : base(0x14F0)
        {
            Movable = true;
            Weight = 0.1;
            Hue = 0x481;
            LootType = LootType.Blessed;
            Name = "древний свиток с обрывком записи";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreHiddenScroll(string siteKey)
            : this()
        {
            m_SiteKey = siteKey ?? string.Empty;
        }

        public ChampionLoreHiddenScroll(Serial serial)
            : base(serial)
        {
        }

        public static ChampionLoreHiddenScroll FindBySite(string siteKey)
        {
            if (string.IsNullOrEmpty(siteKey))
                return null;

            for (int i = Instances.Count - 1; i >= 0; i--)
            {
                ChampionLoreHiddenScroll scroll = Instances[i];

                if (scroll == null || scroll.Deleted)
                {
                    Instances.RemoveAt(i);
                    continue;
                }

                if (string.Equals(scroll.SiteKey, siteKey, StringComparison.OrdinalIgnoreCase))
                    return scroll;
            }

            return null;
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (!IsChildOf(from.Backpack))
            {
                from.SendMessage(0x3B2, "Поднимите свиток в рюкзак и дважды щёлкните по нему уже там.");
                return;
            }

            ChampionLoreSite site = ChampionLoreData.GetSite(m_SiteKey);

            if (site == null)
            {
                from.SendMessage(0x22, "Письмена на свитке не поддаются расшифровке.");
                return;
            }

            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(from, true);

            if (progress == null)
                return;

            if (!progress.HasClue(site.Key))
            {
                from.SendMessage(0x22, "Свиток относится к подсказке, которой ещё нет в вашем полевом дневнике.");
                return;
            }

            bool already = site.IsWandering
                ? progress.HasFragmentKey(site.Key)
                : progress.HasFragment(site.EntryKey, site.PartIndex);

            if (already)
            {
                from.SendMessage(0x3B2, "Этот свиток уже занесён в ваш полевой дневник.");
                Delete();
                return;
            }

            if (ChampionLoreQuestSystem.ApplyScrollToJournal(from, site))
                Delete();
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
            writer.Write(m_SiteKey ?? string.Empty);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
            m_SiteKey = reader.ReadString();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }

    /// <summary>
    /// Невидимый тайник в каждом из четырёх хранилищ. Detect Hidden рядом с
    /// местом поиска проявляет свиток той подсказки, через которую игрок вошёл.
    /// </summary>
    public class ChampionLoreHiddenCache : Item
    {
        public static readonly List<ChampionLoreHiddenCache> Instances = new List<ChampionLoreHiddenCache>();

        private string m_RoomKey;

        [CommandProperty(AccessLevel.GameMaster)]
        public string RoomKey
        {
            get { return m_RoomKey; }
            set { m_RoomKey = value; }
        }

        [Constructable]
        public ChampionLoreHiddenCache()
            : base(0x0913)
        {
            Movable = false;
            Visible = false;
            Name = "скрытый тайник со свитком";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreHiddenCache(string roomKey)
            : base(0x0913)
        {
            Movable = false;
            Visible = false;
            m_RoomKey = roomKey;
            Name = "скрытый тайник со свитком";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreHiddenCache(Serial serial)
            : base(serial)
        {
        }

        public override void SendInfoTo(NetState state, bool sendOplPacket)
        {
            if (!Visible)
                return;

            base.SendInfoTo(state, sendOplPacket);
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
            writer.Write(m_RoomKey ?? string.Empty);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
            m_RoomKey = reader.ReadString();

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
        public static readonly List<ChampionLoreArchiveBook> Instances = new List<ChampionLoreArchiveBook>();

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

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreArchiveBook(string archiveId)
            : base(0x0FEF)
        {
            Movable = false;
            Name = "Хроника шести спящих алтарей";
            Hue = 0x481;
            m_ArchiveId = archiveId;

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreArchiveBook(Serial serial)
            : base(serial)
        {
        }

        public override void OnDelete()
        {
            Instances.Remove(this);
            base.OnDelete();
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

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }

    /// <summary>
    /// Видимая верёвочная лестница рядом с точкой прибытия хранилища.
    /// Возвращает игрока к тому лазеру, через который он вошёл.
    /// </summary>
    public class ChampionLoreExit : Teleporter
    {
        public static readonly List<ChampionLoreExit> Instances = new List<ChampionLoreExit>();

        private string m_SiteKey;

        [CommandProperty(AccessLevel.GameMaster)]
        public string SiteKey
        {
            get { return m_SiteKey; }
            set { m_SiteKey = value; }
        }

        [Constructable]
        public ChampionLoreExit()
        {
            ItemID = 0x08A5;
            Visible = true;
            Name = "верёвочная лестница наверх";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreExit(string siteKey, Point3D destination, Map destinationMap)
            : base(destination, destinationMap)
        {
            m_SiteKey = siteKey;
            ItemID = 0x08A5;
            Visible = true;
            Name = "верёвочная лестница наверх";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }

        public ChampionLoreExit(Serial serial)
            : base(serial)
        {
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (from.Map != Map || !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446);
                return;
            }

            StartTeleport(from);
        }

        public override void DoTeleport(Mobile m)
        {
            if (m == null || m.Deleted)
                return;

            Point3D destination = PointDest;
            Map destinationMap = MapDest;

            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(m, false);

            if (progress != null && !string.IsNullOrEmpty(progress.LastEntranceSiteKey))
            {
                ChampionLoreSite site = ChampionLoreData.GetSite(progress.LastEntranceSiteKey);

                if (site != null)
                {
                    destination = site.TrapDoorLocation;
                    destinationMap = Map.Felucca;
                }
            }

            if (destination == Point3D.Zero || destinationMap == null || destinationMap == Map.Internal)
                return;

            Effects.SendLocationEffect(m.Location, m.Map, 0x3728, 10, 10);
            BaseCreature.TeleportPets(m, destination, destinationMap);
            m.MoveToWorld(destination, destinationMap);
            Effects.SendLocationEffect(m.Location, destinationMap, 0x3728, 10, 10);
            m.PlaySound(0x1FE);
        }

        public static ChampionLoreExit Find(string siteKey)
        {
            if (string.IsNullOrEmpty(siteKey))
                return null;

            for (int i = Instances.Count - 1; i >= 0; i--)
            {
                ChampionLoreExit exit = Instances[i];

                if (exit == null || exit.Deleted)
                {
                    Instances.RemoveAt(i);
                    continue;
                }

                if (string.Equals(exit.SiteKey, siteKey, StringComparison.OrdinalIgnoreCase))
                    return exit;
            }

            return null;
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
            writer.Write(m_SiteKey ?? string.Empty);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
            m_SiteKey = reader.ReadString();

            ItemID = 0x08A5;
            Visible = true;
            Name = "верёвочная лестница наверх";

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }
}
