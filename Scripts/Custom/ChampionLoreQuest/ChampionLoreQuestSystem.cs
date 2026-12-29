using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Targeting;

namespace Server.Custom.ChampionLore
{
    public static class ChampionLoreQuestSystem
    {
        private static KhaldunDecorationAddon m_Dungeon;

        private static readonly Point3D ChampionDungeonAnchor = new Point3D(6648, 3516, -1);

        private sealed class EvidenceDefinition
        {
            public string Id;
            public string Name;
            public int ItemID;
            public string Text;
        }

        private static readonly EvidenceDefinition[] EvidenceDefinitions = new EvidenceDefinition[]
        {
            new EvidenceDefinition
            {
                Id = "bottles", Name = "бутылки вина", ItemID = 0x09C5,
                Text = "На бутылках сохранились отпечатки пальцев и засохшие капли вина. Кто-то долго сидел в этом хранилище, дожидаясь ночи и прислушиваясь к шагам наверху."
            },
            new EvidenceDefinition
            {
                Id = "deed", Name = "старая долговая расписка", ItemID = 0x14EF,
                Text = "Бумага скреплена королевской печатью. В тексте упоминаются старые шахты и подземелья, где когда-то искали следы первых алтарей, но имена вымараны чернилами."
            },
            new EvidenceDefinition
            {
                Id = "rope", Name = "моток верёвки", ItemID = 0x14FA,
                Text = "Верёвка ещё пахнет сыростью и землёй. Похоже, по ней спускались в колодец или тайный лаз, а затем обрезали конец, чтобы никто не нашёл обратного пути."
            },
            new EvidenceDefinition
            {
                Id = "map", Name = "старая карта", ItemID = 0x14EB,
                Text = "На карте отмечены кладбища, руины и старые дороги Британии, а между ними — едва заметные линии, сходящиеся к четырём скрытым тайникам. На полях приписано: «Слова спят в камне»."
            },
            new EvidenceDefinition
            {
                Id = "tools", Name = "воровской инструмент", ItemID = 0x1EBB,
                Text = "Набор тонких отмычек и щупов покрыт пылью. Лезвия слишком малы для замков городских домов — такими вскрывают хитрые механизмы старых каменных плит."
            }
        };

        public static void Configure()
        {
            ChampionLoreProgressManager.Configure();
        }

        public static void Initialize()
        {
            CommandSystem.Register("ChampionLore", AccessLevel.Player, new CommandEventHandler(ChampionLore_OnCommand));
            CommandSystem.Register("ChampionLoreStatus", AccessLevel.GameMaster, new CommandEventHandler(ChampionLoreStatus_OnCommand));
            CommandSystem.Register("ChampionLoreReset", AccessLevel.GameMaster, new CommandEventHandler(ChampionLoreReset_OnCommand));
        }

        /// <summary>
        /// Полностью пересоздаёт объекты ChampionLore и подземелья (вызывается из [GenChampionLore / Createworld).
        /// </summary>
        public static void RegenerateWorld()
        {
            List<Item> oldItems = new List<Item>();

            foreach (Item item in World.Items.Values)
            {
                if (item == null || item.Deleted)
                    continue;

                if (item is ChampionLoreHeadstone ||
                    item is ChampionLoreTrapDoor ||
                    item is ChampionLoreExit ||
                    item is ChampionLoreHiddenCache ||
                    item is ChampionLoreHiddenScroll ||
                    item is ChampionLoreDustPile ||
                    item is ChampionLoreMysteriousBook ||
                    item is ChampionLoreArchiveBook ||
                    item is ChampionLoreFragment ||
                    item is ChampionLoreEvidenceItem ||
                    item is KhaldunDecorationAddon ||
                    item is WanderingAltarDungeonAddon)
                {
                    oldItems.Add(item);
                }
            }

            for (int i = 0; i < oldItems.Count; i++)
            {
                if (oldItems[i] != null && !oldItems[i].Deleted)
                    oldItems[i].Delete();
            }

            ChampionLoreHeadstone.Instances.Clear();
            ChampionLoreTrapDoor.Instances.Clear();
            ChampionLoreExit.Instances.Clear();
            ChampionLoreHiddenCache.Instances.Clear();
            ChampionLoreHiddenScroll.Instances.Clear();
            ChampionLoreDustPile.Instances.Clear();
            ChampionLoreMysteriousBook.Instances.Clear();
            ChampionLoreArchiveBook.Instances.Clear();
            ChampionLoreFragment.Instances.Clear();
            ChampionLoreEvidenceItem.Instances.Clear();
            WanderingAltarDungeonAddon.Instances.Clear();
            KhaldunDecorationAddon.Instance = null;
            m_Dungeon = null;

            EnsureWorld();
        }

        private static void ChampionLore_OnCommand(CommandEventArgs e)
        {
            if (e.Mobile == null)
                return;

            if (!ChampionLoreConfig.Enabled)
            {
                e.Mobile.SendMessage(0x22, "Система поисков алтарей чемпионов отключена в Config/ChampionLoreQuest.cfg.");
                return;
            }

            EnsureJournal(e.Mobile);
            OpenJournal(e.Mobile);
        }

        private static void ChampionLoreStatus_OnCommand(CommandEventArgs e)
        {
            int championSites = 0;
            int wanderingSites = 0;
            int trapdoors = 0;
            int championCaches = 0;
            int wanderingCaches = 0;
            int exits = 0;
            int dust = 0;
            int books = 0;
            int archives = 0;
            int miniDungeons = 0;

            for (int i = 0; i < ChampionLoreHeadstone.Instances.Count; i++)
            {
                ChampionLoreHeadstone headstone = ChampionLoreHeadstone.Instances[i];

                if (headstone == null || headstone.Deleted)
                    continue;

                if (!string.IsNullOrEmpty(headstone.SiteKey) && headstone.SiteKey.StartsWith("wandering_", StringComparison.OrdinalIgnoreCase))
                    wanderingSites++;
                else
                    championSites++;
            }

            for (int i = 0; i < ChampionLoreTrapDoor.Instances.Count; i++)
                if (ChampionLoreTrapDoor.Instances[i] != null && !ChampionLoreTrapDoor.Instances[i].Deleted) trapdoors++;

            for (int i = 0; i < ChampionLoreHiddenCache.Instances.Count; i++)
            {
                ChampionLoreHiddenCache cache = ChampionLoreHiddenCache.Instances[i];

                if (cache == null || cache.Deleted)
                    continue;

                if (!string.IsNullOrEmpty(cache.RoomKey) && cache.RoomKey.StartsWith("wander_", StringComparison.OrdinalIgnoreCase))
                    wanderingCaches++;
                else
                    championCaches++;
            }

            for (int i = 0; i < ChampionLoreExit.Instances.Count; i++)
                if (ChampionLoreExit.Instances[i] != null && !ChampionLoreExit.Instances[i].Deleted) exits++;

            for (int i = 0; i < ChampionLoreDustPile.Instances.Count; i++)
                if (ChampionLoreDustPile.Instances[i] != null && !ChampionLoreDustPile.Instances[i].Deleted) dust++;

            for (int i = 0; i < ChampionLoreMysteriousBook.Instances.Count; i++)
                if (ChampionLoreMysteriousBook.Instances[i] != null && !ChampionLoreMysteriousBook.Instances[i].Deleted) books++;

            for (int i = 0; i < WanderingAltarDungeonAddon.Instances.Count; i++)
                if (WanderingAltarDungeonAddon.Instances[i] != null && !WanderingAltarDungeonAddon.Instances[i].Deleted) miniDungeons++;

            foreach (Item item in World.Items.Values)
                if (item is ChampionLoreArchiveBook && !item.Deleted) archives++;

            KhaldunDecorationAddon dungeon = FindChampionDungeon();

            e.Mobile.SendMessage(0x35, string.Format(
                "[ChampionLore] Обычные места: {0}/18, блуждающие: {1}/11, лазы: {2}/29, тайники: {3}/4 + {4}/11, выходы: {5}/15, пыль: {6}/4, книги: {7}/4, хроники: {8}/2, подземелье: {9}, мини-подземелий: {10}/11.",
                championSites, wanderingSites, trapdoors, championCaches, wanderingCaches, exits, dust, books, archives,
                dungeon != null && !dungeon.Deleted ? dungeon.Location.ToString() : "нет", miniDungeons));
        }

        private static void ChampionLoreReset_OnCommand(CommandEventArgs e)
        {
            if (e.Mobile == null)
                return;

            if (e.Arguments.Length > 0 && string.Equals(e.Arguments[0], "all", StringComparison.OrdinalIgnoreCase))
            {
                ChampionLoreProgressManager.ResetAll();
                ResetWorldHintStates();
                e.Mobile.SendMessage(0x35, "[ChampionLoreReset] Прогресс всех игроков и состояние подсказок сброшены.");
                return;
            }

            Mobile target = e.Mobile;

            if (e.Arguments.Length > 0)
            {
                string name = string.Join(" ", e.Arguments);
                Mobile found = null;

                foreach (Mobile m in World.Mobiles.Values)
                {
                    if (m != null && !m.Deleted && m is PlayerMobile && string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        found = m;
                        break;
                    }
                }

                if (found == null)
                {
                    e.Mobile.SendMessage(0x22, string.Format("[ChampionLoreReset] Игрок «{0}» не найден. Используйте: [ChampionLoreReset, [ChampionLoreReset Имя] или [ChampionLoreReset all].", name));
                    return;
                }

                target = found;
            }

            ChampionLoreProgressManager.Reset(target.Serial);
            ResetWorldHintStates();
            e.Mobile.SendMessage(0x35, string.Format("[ChampionLoreReset] Прогресс игрока {0} и состояние подсказок сброшены.", target.Name));
        }

        private static void ResetWorldHintStates()
        {
            for (int i = 0; i < ChampionLoreTrapDoor.Instances.Count; i++)
            {
                ChampionLoreTrapDoor door = ChampionLoreTrapDoor.Instances[i];

                if (door == null || door.Deleted)
                    continue;

                door.HasBeenExamined = false;
                door.HintRevealed = false;
            }

            for (int i = 0; i < ChampionLoreFragment.Instances.Count; i++)
            {
                ChampionLoreFragment fragment = ChampionLoreFragment.Instances[i];

                if (fragment != null && !fragment.Deleted)
                    fragment.Visible = false;
            }

            List<ChampionLoreHiddenScroll> scrolls = new List<ChampionLoreHiddenScroll>(ChampionLoreHiddenScroll.Instances);

            for (int i = 0; i < scrolls.Count; i++)
            {
                ChampionLoreHiddenScroll scroll = scrolls[i];

                if (scroll != null && !scroll.Deleted)
                    scroll.Delete();
            }

            ChampionLoreHiddenScroll.Instances.Clear();
        }

        public static void EnsureWorld()
        {
            if (!ChampionLoreConfig.Enabled)
                return;

            EnsureDungeon();
            EnsureWanderingDungeons();

            bool legacyWorld = CleanupLegacySites();

            double clueSkill = ChampionLoreConfig.ClueRequiredSkill;

            for (int i = 0; i < ChampionLoreData.Sites.Length; i++)
            {
                ChampionLoreSite site = ChampionLoreData.Sites[i];
                EnsureHeadstone(site, clueSkill);
                EnsureTrapDoor(site);
            }

            for (int i = 0; i < WanderingAltarsData.Sites.Length; i++)
            {
                ChampionLoreSite site = WanderingAltarsData.Sites[i];
                EnsureHeadstone(site, clueSkill);
                EnsureTrapDoor(site);
            }

            for (int i = 0; i < ChampionLoreData.Rooms.Length; i++)
            {
                ChampionLoreRoom room = ChampionLoreData.Rooms[i];
                EnsureExit(room);
                EnsureDustPile(room);
                EnsureMysteriousBook(room);
                EnsureHiddenCache(room);
            }

            for (int i = 0; i < ChampionLoreData.ArchiveSites.Length; i++)
                EnsureArchiveBook(ChampionLoreData.ArchiveSites[i]);
        }

        private static bool CleanupLegacySites()
        {
            bool migrated = false;

            if (ChampionLoreHeadstone.Instances.Count > 0)
            {
                List<ChampionLoreHeadstone> oldHeadstones = new List<ChampionLoreHeadstone>(ChampionLoreHeadstone.Instances);

                for (int i = 0; i < oldHeadstones.Count; i++)
                {
                    ChampionLoreHeadstone headstone = oldHeadstones[i];

                    if (headstone == null)
                        continue;

                    if (headstone.Deleted)
                    {
                        ChampionLoreHeadstone.Instances.Remove(headstone);
                        continue;
                    }

                    if (ChampionLoreData.GetSite(headstone.SiteKey) == null)
                    {
                        // Old 4-site headstones/possible renamed schemes.
                        if (headstone.SiteKey == "britain" || headstone.SiteKey == "moonglow" || headstone.SiteKey == "vesper" || headstone.SiteKey == "yew")
                            migrated = true;

                        headstone.Delete();
                    }
                }
            }

            if (ChampionLoreTrapDoor.Instances.Count > 0)
            {
                List<ChampionLoreTrapDoor> oldDoors = new List<ChampionLoreTrapDoor>(ChampionLoreTrapDoor.Instances);

                for (int i = 0; i < oldDoors.Count; i++)
                {
                    ChampionLoreTrapDoor door = oldDoors[i];

                    if (door == null)
                        continue;

                    if (door.Deleted)
                    {
                        ChampionLoreTrapDoor.Instances.Remove(door);
                        continue;
                    }

                    if (ChampionLoreData.GetSite(door.SiteKey) == null)
                    {
                        if (door.SiteKey == "britain" || door.SiteKey == "moonglow" || door.SiteKey == "vesper" || door.SiteKey == "yew")
                            migrated = true;

                        door.Delete();
                    }
                }
            }

            // The old world scroll objects and fake evidence props are replaced by
            // a single invisible cache per basement. Journal progress is preserved.
            List<ChampionLoreFragment> oldFragments = new List<ChampionLoreFragment>(ChampionLoreFragment.Instances);

            for (int i = 0; i < oldFragments.Count; i++)
            {
                ChampionLoreFragment fragment = oldFragments[i];

                if (fragment == null)
                    continue;

                if (fragment.Deleted)
                {
                    ChampionLoreFragment.Instances.Remove(fragment);
                    continue;
                }

                fragment.Delete();
                migrated = true;
            }

            List<ChampionLoreEvidenceItem> oldEvidence = new List<ChampionLoreEvidenceItem>(ChampionLoreEvidenceItem.Instances);

            for (int i = 0; i < oldEvidence.Count; i++)
            {
                ChampionLoreEvidenceItem evidence = oldEvidence[i];

                if (evidence == null)
                    continue;

                if (evidence.Deleted)
                {
                    ChampionLoreEvidenceItem.Instances.Remove(evidence);
                    continue;
                }

                evidence.Delete();
                migrated = true;
            }

            List<WanderingAltarDungeonAddon> oldWanderingDungeons = new List<WanderingAltarDungeonAddon>(WanderingAltarDungeonAddon.Instances);

            for (int i = 0; i < oldWanderingDungeons.Count; i++)
            {
                WanderingAltarDungeonAddon addon = oldWanderingDungeons[i];

                if (addon == null)
                    continue;

                if (addon.Deleted)
                {
                    WanderingAltarDungeonAddon.Instances.Remove(addon);
                    continue;
                }

                if (WanderingAltarsData.Get(addon.AltarKey) == null)
                {
                    addon.Delete();
                    migrated = true;
                }
            }

            if (migrated)
                Console.WriteLine("[ChampionLore] Выполнена миграция мира: 18 обычных и 11 блуждающих мест-подсказок, 4 хранилища и 11 мини-подземелий.");

            return migrated;
        }

        private static void EnsureDungeon()
        {
            if (m_Dungeon == null || m_Dungeon.Deleted)
            {
                if (KhaldunDecorationAddon.Instance != null && !KhaldunDecorationAddon.Instance.Deleted)
                {
                    m_Dungeon = KhaldunDecorationAddon.Instance;
                }
                else
                {
                    foreach (Item item in World.Items.Values)
                    {
                        KhaldunDecorationAddon addon = item as KhaldunDecorationAddon;

                        if (addon != null && !addon.Deleted)
                        {
                            m_Dungeon = addon;
                            break;
                        }
                    }
                }
            }

            if (m_Dungeon == null || m_Dungeon.Deleted)
            {
                m_Dungeon = new KhaldunDecorationAddon();
                m_Dungeon.MoveToWorld(ChampionDungeonAnchor, Map.Felucca);
            }
            else if (m_Dungeon.Map != Map.Felucca ||
                     m_Dungeon.X != ChampionDungeonAnchor.X ||
                     m_Dungeon.Y != ChampionDungeonAnchor.Y ||
                     m_Dungeon.Z != ChampionDungeonAnchor.Z)
            {
                m_Dungeon.MoveToWorld(ChampionDungeonAnchor, Map.Felucca);
            }
        }

        private static void EnsureHeadstone(ChampionLoreSite site, double requiredSkill)
        {
            ChampionLoreHeadstone headstone = null;

            for (int i = 0; i < ChampionLoreHeadstone.Instances.Count; i++)
            {
                ChampionLoreHeadstone candidate = ChampionLoreHeadstone.Instances[i];

                if (candidate == null || candidate.Deleted)
                    continue;

                if (string.Equals(candidate.SiteKey, site.Key, StringComparison.OrdinalIgnoreCase))
                {
                    headstone = candidate;
                    break;
                }
            }

            if (headstone == null)
            {
                headstone = new ChampionLoreHeadstone(site.Key, site.Skill, site.ItemID, site.Hue, site.Name, requiredSkill);
                headstone.MoveToWorld(site.Location, Map.Felucca);
                return;
            }

            headstone.ItemID = site.ItemID;
            headstone.Hue = site.Hue;
            headstone.Name = site.Name;
            headstone.RequiredSkill = requiredSkill;
            headstone.RequiredSkillName = site.Skill;

            if (headstone.Map != Map.Felucca || headstone.X != site.Location.X || headstone.Y != site.Location.Y || headstone.Z != site.Location.Z)
                headstone.MoveToWorld(site.Location, Map.Felucca);
        }

        private static void EnsureTrapDoor(ChampionLoreSite site)
        {
            ChampionLoreTrapDoor door = ChampionLoreTrapDoor.Find(site.Key);
            string keyword;
            Point3D destination;

            if (site.IsWandering)
            {
                WanderingAltarDefinition def = WanderingAltarsData.Get(site.WanderingKey);

                if (def == null)
                    return;

                keyword = def.Keyword;
                destination = def.ArrivalLocation;
            }
            else
            {
                ChampionLoreRoom room = ChampionLoreData.GetRoomForPart(site.PartIndex);

                if (room == null)
                    return;

                keyword = room.Keyword;
                destination = room.BasementArrival;
            }

            if (door == null)
            {
                door = new ChampionLoreTrapDoor(site.Key, keyword, destination, Map.Felucca);
                door.MoveToWorld(site.TrapDoorLocation, Map.Felucca);
                return;
            }

            door.Keyword = keyword;
            door.Destination = destination;
            door.DestinationMap = Map.Felucca;

            if (door.Map != Map.Felucca || door.X != site.TrapDoorLocation.X || door.Y != site.TrapDoorLocation.Y || door.Z != site.TrapDoorLocation.Z)
                door.MoveToWorld(site.TrapDoorLocation, Map.Felucca);
        }

        private static void EnsureExit(ChampionLoreRoom room)
        {
            EnsureExit(room.Key, GetExitLocation(room.Key), room.TrapDoorLocation);
        }

        private static void EnsureExit(string key, Point3D location, Point3D defaultDestination)
        {
            ChampionLoreExit exit = ChampionLoreExit.Find(key);

            if (exit == null)
            {
                exit = new ChampionLoreExit(key, defaultDestination, Map.Felucca);
                exit.MoveToWorld(location, Map.Felucca);
                return;
            }

            exit.PointDest = defaultDestination;
            exit.MapDest = Map.Felucca;

            if (exit.Map != Map.Felucca || exit.X != location.X || exit.Y != location.Y || exit.Z != location.Z)
                exit.MoveToWorld(location, Map.Felucca);
        }

        private static void EnsureWanderingDungeons()
        {
            for (int i = 0; i < WanderingAltarsData.Altars.Length; i++)
            {
                WanderingAltarDefinition def = WanderingAltarsData.Altars[i];
                WanderingAltarDungeonAddon addon = null;

                for (int j = 0; j < WanderingAltarDungeonAddon.Instances.Count; j++)
                {
                    WanderingAltarDungeonAddon candidate = WanderingAltarDungeonAddon.Instances[j];

                    if (candidate == null || candidate.Deleted)
                        continue;

                    if (string.Equals(candidate.AltarKey, def.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        addon = candidate;
                        break;
                    }
                }

                if (addon == null)
                {
                    addon = new WanderingAltarDungeonAddon(def.Key, def.Index);
                    addon.MoveToWorld(def.DungeonAnchor, Map.Felucca);
                }
                else if (addon.Map != Map.Felucca || addon.X != def.DungeonAnchor.X || addon.Y != def.DungeonAnchor.Y || addon.Z != def.DungeonAnchor.Z)
                {
                    addon.MoveToWorld(def.DungeonAnchor, Map.Felucca);
                }

                EnsureHiddenCache(def.CacheRoomKey, def.CacheLocation);
                EnsureExit(def.ExitKey, def.ExitLocation, def.TrapDoorLocation);
            }
        }

        private static KhaldunDecorationAddon FindChampionDungeon()
        {
            if (m_Dungeon != null && !m_Dungeon.Deleted)
                return m_Dungeon;

            if (KhaldunDecorationAddon.Instance != null && !KhaldunDecorationAddon.Instance.Deleted)
            {
                m_Dungeon = KhaldunDecorationAddon.Instance;
                return m_Dungeon;
            }

            foreach (Item item in World.Items.Values)
            {
                KhaldunDecorationAddon addon = item as KhaldunDecorationAddon;

                if (addon != null && !addon.Deleted)
                {
                    m_Dungeon = addon;
                    return m_Dungeon;
                }
            }

            return null;
        }

        private static Point3D GetExitLocation(string roomKey)
        {
            switch (roomKey)
            {
                case "britain": return new Point3D(6658, 3522, 0);
                case "moonglow": return new Point3D(6614, 3521, 0);
                case "vesper": return new Point3D(6570, 3528, 0);
                case "yew": return new Point3D(6710, 3519, 0);
                default: return new Point3D(6658, 3522, 0);
            }
        }

        private static void EnsureDustPile(ChampionLoreRoom room)
        {
            ChampionLoreDustPile pile = null;

            for (int i = 0; i < ChampionLoreDustPile.Instances.Count; i++)
            {
                ChampionLoreDustPile candidate = ChampionLoreDustPile.Instances[i];

                if (candidate == null || candidate.Deleted)
                    continue;

                if (string.Equals(candidate.SiteKey, room.Key, StringComparison.OrdinalIgnoreCase))
                {
                    pile = candidate;
                    break;
                }
            }

            Point3D location = GetDustLocation(room.Key);

            if (pile == null)
            {
                pile = new ChampionLoreDustPile(room.Key);
                pile.MoveToWorld(location, Map.Felucca);
                return;
            }

            if (pile.Map != Map.Felucca || pile.X != location.X || pile.Y != location.Y || pile.Z != location.Z)
                pile.MoveToWorld(location, Map.Felucca);
        }

        private static void EnsureMysteriousBook(ChampionLoreRoom room)
        {
            ChampionLoreMysteriousBook book = null;

            for (int i = 0; i < ChampionLoreMysteriousBook.Instances.Count; i++)
            {
                ChampionLoreMysteriousBook candidate = ChampionLoreMysteriousBook.Instances[i];

                if (candidate == null || candidate.Deleted)
                    continue;

                if (string.Equals(candidate.SiteKey, room.Key, StringComparison.OrdinalIgnoreCase))
                {
                    book = candidate;
                    break;
                }
            }

            Point3D location = GetBookLocation(room.Key);

            if (book == null)
            {
                book = new ChampionLoreMysteriousBook(room.Key);
                book.MoveToWorld(location, Map.Felucca);
                return;
            }

            if (book.Map != Map.Felucca || book.X != location.X || book.Y != location.Y || book.Z != location.Z)
                book.MoveToWorld(location, Map.Felucca);
        }

        private static void EnsureHiddenCache(ChampionLoreRoom room)
        {
            EnsureHiddenCache(room.Key, GetHiddenCacheLocation(room.Key));
        }

        private static void EnsureHiddenCache(string roomKey, Point3D location)
        {
            ChampionLoreHiddenCache cache = null;

            for (int i = 0; i < ChampionLoreHiddenCache.Instances.Count; i++)
            {
                ChampionLoreHiddenCache candidate = ChampionLoreHiddenCache.Instances[i];

                if (candidate == null || candidate.Deleted)
                    continue;

                if (string.Equals(candidate.RoomKey, roomKey, StringComparison.OrdinalIgnoreCase))
                {
                    cache = candidate;
                    break;
                }
            }

            if (cache == null)
            {
                cache = new ChampionLoreHiddenCache(roomKey);
                cache.MoveToWorld(location, Map.Felucca);
                return;
            }

            if (cache.Map != Map.Felucca || cache.X != location.X || cache.Y != location.Y || cache.Z != location.Z)
                cache.MoveToWorld(location, Map.Felucca);
        }

        private static Point3D GetHiddenCacheLocation(string roomKey)
        {
            switch (roomKey)
            {
                case "britain": return new Point3D(6667, 3524, 0);
                case "moonglow": return new Point3D(6622, 3518, 0);
                case "vesper": return new Point3D(6579, 3526, 0);
                case "yew": return new Point3D(6723, 3513, 0);
                default: return new Point3D(6667, 3524, 0);
            }
        }

        private static void EnsureEvidence(ChampionLoreRoom room)
        {
            Point3D[] locations = GetEvidenceLocations(room.Key);

            for (int i = 0; i < EvidenceDefinitions.Length && i < locations.Length; i++)
            {
                EvidenceDefinition def = EvidenceDefinitions[i];
                ChampionLoreEvidenceItem evidence = null;

                for (int j = 0; j < ChampionLoreEvidenceItem.Instances.Count; j++)
                {
                    ChampionLoreEvidenceItem candidate = ChampionLoreEvidenceItem.Instances[j];

                    if (candidate == null || candidate.Deleted)
                        continue;

                    if (string.Equals(candidate.SiteKey, room.Key, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(candidate.EvidenceId, def.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        evidence = candidate;
                        break;
                    }
                }

                if (evidence == null)
                {
                    evidence = new ChampionLoreEvidenceItem(room.Key, def.Id, def.Name, def.ItemID, def.Text);
                    evidence.MoveToWorld(locations[i], Map.Felucca);
                    continue;
                }

                evidence.ItemID = def.ItemID;
                evidence.Name = def.Name;
                evidence.Text = def.Text;

                if (evidence.Map != Map.Felucca || evidence.X != locations[i].X || evidence.Y != locations[i].Y || evidence.Z != locations[i].Z)
                    evidence.MoveToWorld(locations[i], Map.Felucca);
            }
        }

        private static void EnsureFragment(ChampionLoreEntry entry, int partIndex, double requiredSkill, bool hideExisting)
        {
            ChampionLoreFragment fragment = null;

            for (int i = 0; i < ChampionLoreFragment.Instances.Count; i++)
            {
                ChampionLoreFragment candidate = ChampionLoreFragment.Instances[i];

                if (candidate == null || candidate.Deleted)
                    continue;

                if (candidate.PartIndex == partIndex && string.Equals(candidate.EntryKey, entry.Key, StringComparison.OrdinalIgnoreCase))
                {
                    fragment = candidate;
                    break;
                }
            }

            Point3D location = GetFragmentLocation(entry.Key, partIndex);

            if (fragment == null)
            {
                fragment = new ChampionLoreFragment(entry.Key, partIndex, requiredSkill);
                fragment.MoveToWorld(location, Map.Felucca);
                return;
            }

            fragment.EntryKey = entry.Key;
            fragment.PartIndex = partIndex;
            fragment.RequiredSkill = requiredSkill;
            fragment.ItemID = 0x14F0;
            fragment.Hue = 0x481;

            if (hideExisting)
                fragment.Visible = false;

            if (fragment.Map != Map.Felucca || fragment.X != location.X || fragment.Y != location.Y || fragment.Z != location.Z)
                fragment.MoveToWorld(location, Map.Felucca);
        }

        private static int GetEntryIndex(string entryKey)
        {
            for (int i = 0; i < ChampionLoreData.Entries.Length; i++)
            {
                if (string.Equals(ChampionLoreData.Entries[i].Key, entryKey, StringComparison.OrdinalIgnoreCase))
                    return i;
            }

            return 0;
        }

        private static Point3D GetFragmentLocation(string entryKey, int partIndex)
        {
            int roomIndex = Math.Max(1, Math.Min(4, partIndex)) - 1;
            int entryIndex = Math.Max(0, Math.Min(5, GetEntryIndex(entryKey)));

            Point3D[][] roomPositions = new Point3D[][]
            {
                new Point3D[] { new Point3D(6658, 3517, 0), new Point3D(6659, 3517, 0), new Point3D(6660, 3517, 0), new Point3D(6661, 3517, 0), new Point3D(6662, 3517, 0), new Point3D(6662, 3518, 0) },
                new Point3D[] { new Point3D(6614, 3523, 0), new Point3D(6615, 3523, 0), new Point3D(6616, 3523, 0), new Point3D(6617, 3523, 0), new Point3D(6618, 3523, 0), new Point3D(6618, 3524, 0) },
                new Point3D[] { new Point3D(6570, 3526, 0), new Point3D(6571, 3526, 0), new Point3D(6572, 3526, 0), new Point3D(6573, 3526, 0), new Point3D(6574, 3526, 0), new Point3D(6575, 3526, 0) },
                new Point3D[] { new Point3D(6711, 3521, 0), new Point3D(6712, 3521, 0), new Point3D(6713, 3521, 0), new Point3D(6714, 3521, 0), new Point3D(6715, 3521, 0), new Point3D(6716, 3521, 0) }
            };

            return roomPositions[roomIndex][entryIndex];
        }

        private static Point3D GetDustLocation(string roomKey)
        {
            switch (roomKey)
            {
                case "britain": return new Point3D(6660, 3523, 0);
                case "moonglow": return new Point3D(6616, 3525, 0);
                case "vesper": return new Point3D(6574, 3527, 0);
                case "yew": return new Point3D(6714, 3520, 0);
                default: return new Point3D(6660, 3523, 0);
            }
        }

        private static Point3D GetBookLocation(string roomKey)
        {
            switch (roomKey)
            {
                case "britain": return new Point3D(6659, 3524, 0);
                case "moonglow": return new Point3D(6615, 3525, 0);
                case "vesper": return new Point3D(6575, 3527, 0);
                case "yew": return new Point3D(6715, 3520, 0);
                default: return new Point3D(6659, 3524, 0);
            }
        }

        private static Point3D[] GetEvidenceLocations(string roomKey)
        {
            switch (roomKey)
            {
                case "britain":
                    return new Point3D[] { new Point3D(6658, 3525, 0), new Point3D(6659, 3525, 0), new Point3D(6660, 3525, 0), new Point3D(6661, 3525, 0), new Point3D(6662, 3525, 0) };
                case "moonglow":
                    return new Point3D[] { new Point3D(6614, 3526, 0), new Point3D(6615, 3526, 0), new Point3D(6616, 3526, 0), new Point3D(6617, 3526, 0), new Point3D(6618, 3526, 0) };
                case "vesper":
                    return new Point3D[] { new Point3D(6576, 3527, 0), new Point3D(6570, 3525, 0), new Point3D(6571, 3525, 0), new Point3D(6572, 3525, 0), new Point3D(6573, 3525, 0) };
                case "yew":
                    return new Point3D[] { new Point3D(6711, 3519, 0), new Point3D(6712, 3519, 0), new Point3D(6713, 3519, 0), new Point3D(6714, 3519, 0), new Point3D(6715, 3519, 0) };
                default:
                    return new Point3D[0];
            }
        }

        private static ChampionLoreArchiveBook FindArchiveBook(string archiveId)
        {
            foreach (Item item in World.Items.Values)
            {
                ChampionLoreArchiveBook book = item as ChampionLoreArchiveBook;

                if (book != null && !book.Deleted && string.Equals(book.ArchiveId, archiveId, StringComparison.OrdinalIgnoreCase))
                    return book;
            }

            return null;
        }

        private static void EnsureArchiveBook(ChampionLoreArchiveSite site)
        {
            ChampionLoreArchiveBook book = FindArchiveBook(site.ArchiveId);

            if (book == null)
            {
                book = new ChampionLoreArchiveBook(site.ArchiveId);
                book.MoveToWorld(site.Location, Map.Felucca);
                return;
            }

            book.ItemID = 0x0FEF;
            book.Hue = 0x481;
            book.Name = "Хроника шести спящих алтарей";

            if (book.Map != Map.Felucca || book.X != site.Location.X || book.Y != site.Location.Y || book.Z != site.Location.Z)
                book.MoveToWorld(site.Location, Map.Felucca);
        }

        public static ChampionLoreJournal EnsureJournal(Mobile from)
        {
            if (from == null || from.Backpack == null)
                return null;

            ChampionLoreJournal journal = from.Backpack.FindItemByType<ChampionLoreJournal>();

            if (journal != null)
                return journal;

            journal = new ChampionLoreJournal();

            if (!from.Backpack.TryDropItem(from, journal, false))
            {
                journal.MoveToWorld(from.Location, from.Map);
                from.SendMessage(0x35, "В рюкзаке не нашлось места — полевой дневник лёг у ваших ног.");
            }
            else
            {
                from.SendMessage(0x35, "В вашем рюкзаке появился «Полевой дневник искателя алтарей».");
            }

            return journal;
        }

        public static void OpenJournal(Mobile from)
        {
            if (from == null || from.Backpack == null)
                return;

            if (from.Backpack.FindItemByType<ChampionLoreJournal>() == null)
                EnsureJournal(from);

            from.CloseGump(typeof(ChampionLoreJournalGump));
            from.SendGump(new ChampionLoreJournalGump(from));
            from.PlaySound(0x55);
        }

        public static void OpenArchive(Mobile from)
        {
            if (from == null)
                return;

            EnsureJournal(from);

            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump("Хроника шести спящих алтарей", ChampionLoreData.ArchiveIntroText));
            from.PlaySound(0x55);
        }

        private static bool ValidateHeadstoneSkill(Mobile from, ChampionLoreHeadstone headstone)
        {
            if (headstone == null || headstone.RequiredSkillName == SkillName.Forensics)
                return true;

            if (from != null)
                from.SendMessage(0x3B2, "Эти знаки расшифровываются навыком Evaluating Intelligence (Оценка Интеллекта).");

            return false;
        }

        private static bool ValidateHeadstoneEvalInt(Mobile from, ChampionLoreHeadstone headstone)
        {
            if (headstone == null || headstone.RequiredSkillName == SkillName.EvalInt)
                return true;

            if (from != null)
                from.SendMessage(0x3B2, "Эти следы осматриваются навыком Forensics (Расследование).");

            return false;
        }

        public static bool TryForensicInvestigate(Mobile from, object targeted)
        {
            ChampionLoreHeadstone headstone = targeted as ChampionLoreHeadstone;

            if (headstone != null)
            {
                if (ValidateHeadstoneSkill(from, headstone))
                    headstone.Investigate(from);

                return true;
            }

            ChampionLoreTrapDoor trapDoor = targeted as ChampionLoreTrapDoor;

            if (trapDoor != null)
            {
                trapDoor.OnForensicEval(from);
                return true;
            }

            ChampionLoreDustPile dust = targeted as ChampionLoreDustPile;

            if (dust != null)
            {
                dust.OnForensicEval(from);
                return true;
            }

            ChampionLoreMysteriousBook book = targeted as ChampionLoreMysteriousBook;

            if (book != null)
            {
                book.OnForensicEval(from);
                return true;
            }

            ChampionLoreEvidenceItem evidence = targeted as ChampionLoreEvidenceItem;

            if (evidence != null)
            {
                evidence.OnForensicEval(from);
                return true;
            }

            ChampionLoreFragment fragment = targeted as ChampionLoreFragment;

            if (fragment != null)
            {
                fragment.TryDecipher(from);
                return true;
            }

            StaticTarget staticTarget = targeted as StaticTarget;

            if (staticTarget != null && from != null && from.Map != null)
                return TryForensicStaticTarget(from, staticTarget.Location);

            return false;
        }

        private static bool TryForensicStaticTarget(Mobile from, Point3D location)
        {
            ChampionLoreHeadstone headstone = FindClosestHeadstone(from.Map, location, 2);

            if (headstone != null)
            {
                if (ValidateHeadstoneSkill(from, headstone))
                    headstone.Investigate(from);

                return true;
            }

            ChampionLoreTrapDoor trapDoor = FindClosestTrapDoor(from.Map, location, 2);

            if (trapDoor != null)
            {
                trapDoor.OnForensicEval(from);
                return true;
            }

            ChampionLoreDustPile dust = FindClosestDustPile(from.Map, location, 2);

            if (dust != null)
            {
                dust.OnForensicEval(from);
                return true;
            }

            ChampionLoreMysteriousBook book = FindClosestBook(from.Map, location, 2);

            if (book != null)
            {
                book.OnForensicEval(from);
                return true;
            }

            ChampionLoreEvidenceItem evidence = FindClosestEvidence(from.Map, location, 2);

            if (evidence != null)
            {
                evidence.OnForensicEval(from);
                return true;
            }

            return false;
        }

        private static bool IsNear(Item item, Map map, Point3D location, int range, out int distance)
        {
            distance = int.MaxValue;

            if (item == null || item.Deleted || item.Map != map)
                return false;

            int dx = Math.Abs(item.X - location.X);
            int dy = Math.Abs(item.Y - location.Y);

            if (dx > range || dy > range)
                return false;

            distance = dx + dy;
            return true;
        }

        private static ChampionLoreHeadstone FindClosestHeadstone(Map map, Point3D location, int range)
        {
            ChampionLoreHeadstone best = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < ChampionLoreHeadstone.Instances.Count; i++)
            {
                ChampionLoreHeadstone item = ChampionLoreHeadstone.Instances[i];
                int distance;

                if (IsNear(item, map, location, range, out distance) && distance < bestDistance)
                {
                    best = item;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static ChampionLoreTrapDoor FindClosestTrapDoor(Map map, Point3D location, int range)
        {
            ChampionLoreTrapDoor best = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < ChampionLoreTrapDoor.Instances.Count; i++)
            {
                ChampionLoreTrapDoor item = ChampionLoreTrapDoor.Instances[i];
                int distance;

                if (IsNear(item, map, location, range, out distance) && distance < bestDistance)
                {
                    best = item;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static ChampionLoreDustPile FindClosestDustPile(Map map, Point3D location, int range)
        {
            ChampionLoreDustPile best = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < ChampionLoreDustPile.Instances.Count; i++)
            {
                ChampionLoreDustPile item = ChampionLoreDustPile.Instances[i];
                int distance;

                if (IsNear(item, map, location, range, out distance) && distance < bestDistance)
                {
                    best = item;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static ChampionLoreMysteriousBook FindClosestBook(Map map, Point3D location, int range)
        {
            ChampionLoreMysteriousBook best = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < ChampionLoreMysteriousBook.Instances.Count; i++)
            {
                ChampionLoreMysteriousBook item = ChampionLoreMysteriousBook.Instances[i];
                int distance;

                if (IsNear(item, map, location, range, out distance) && distance < bestDistance)
                {
                    best = item;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static ChampionLoreEvidenceItem FindClosestEvidence(Map map, Point3D location, int range)
        {
            ChampionLoreEvidenceItem best = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < ChampionLoreEvidenceItem.Instances.Count; i++)
            {
                ChampionLoreEvidenceItem item = ChampionLoreEvidenceItem.Instances[i];
                int distance;

                if (IsNear(item, map, location, range, out distance) && distance < bestDistance)
                {
                    best = item;
                    bestDistance = distance;
                }
            }

            return best;
        }

        public static bool TryEvaluateLore(Mobile from, object targeted)
        {
            ChampionLoreJournal journal = targeted as ChampionLoreJournal;

            if (journal != null)
            {
                if (from != null)
                {
                    if (!journal.IsChildOf(from.Backpack))
                        from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
                    else
                        OpenJournal(from);
                }

                return true;
            }

            ChampionLoreHeadstone headstone = targeted as ChampionLoreHeadstone;

            if (headstone != null)
            {
                if (ValidateHeadstoneEvalInt(from, headstone))
                    headstone.Investigate(from);

                return true;
            }

            ChampionLoreFragment fragment = targeted as ChampionLoreFragment;

            if (fragment != null)
            {
                fragment.TryDecipher(from);
                return true;
            }

            ChampionLoreArchiveBook archive = targeted as ChampionLoreArchiveBook;

            if (archive != null)
            {
                archive.OnDoubleClick(from);
                return true;
            }

            ChampionLoreMysteriousBook book = targeted as ChampionLoreMysteriousBook;

            if (book != null)
            {
                book.OnForensicEval(from);
                return true;
            }

            ChampionLoreParchment parchment = targeted as ChampionLoreParchment;

            if (parchment != null)
            {
                if (from != null && parchment.IsChildOf(from.Backpack))
                {
                    from.CloseGump(typeof(ChampionLoreTextGump));
                    from.SendGump(new ChampionLoreTextGump("Свиток с копией страниц", parchment.Text ?? string.Empty));
                }

                return true;
            }

            return false;
        }

        public static bool TryInscribe(Mobile from, object targeted)
        {
            ChampionLoreMysteriousBook book = targeted as ChampionLoreMysteriousBook;

            if (book == null)
                return false;

            book.OnInscribeTarget(from);
            return true;
        }

        public static bool ApplyScrollToJournal(Mobile from, ChampionLoreSite site)
        {
            if (from == null || from.Deleted || site == null)
                return false;

            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(from, true);

            if (progress == null || !progress.HasClue(site.Key))
            {
                from.SendMessage(0x22, "Сначала найдите подсказку, к которой относится этот свиток.");
                return false;
            }

            if (site.IsWandering)
            {
                WanderingAltarDefinition def = WanderingAltarsData.Get(site.WanderingKey);

                if (def == null)
                    return false;

                if (progress.HasFragmentKey(site.Key))
                {
                    from.SendMessage(0x3B2, "Этот свиток уже занесён в ваш полевой дневник.");
                    return false;
                }

                if (!ChampionLoreProgressManager.AddFragmentKey(from, site.Key))
                    return false;

                from.PlaySound(0x3D);
                from.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);
                from.SendMessage(0x58, string.Format("Вы расшифровали свиток: {0}. Запись добавлена в полевой дневник.", def.Title));

                from.CloseGump(typeof(ChampionLoreTextGump));
                from.SendGump(new ChampionLoreTextGump(def.Title, def.FragmentText));

                if (progress.IsWanderingComplete)
                {
                    from.SendMessage(0x35, "Все одиннадцать свитков блуждающих алтарей собраны! В дневнике открылась полная запись.");
                    from.PlaySound(0x1F7);
                    from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
                }

                return true;
            }

            ChampionLoreEntry entry = ChampionLoreData.GetEntry(site.EntryKey);

            if (entry == null)
                return false;

            if (progress.HasFragment(site.EntryKey, site.PartIndex))
            {
                from.SendMessage(0x3B2, "Этот свиток уже занесён в ваш полевой дневник.");
                return false;
            }

            if (!ChampionLoreProgressManager.AddFragment(from, site.EntryKey, site.PartIndex))
                return false;

            from.PlaySound(0x3D);
            from.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);
            from.SendMessage(0x58, string.Format("Вы расшифровали свиток: {0} — {1}. Запись добавлена в полевой дневник.", entry.ShortName, entry.GetPartTitle(site.PartIndex)));

            from.CloseGump(typeof(ChampionLoreTextGump));
            from.SendGump(new ChampionLoreTextGump(string.Format("{0}: {1} — {2}", entry.Title, ChampionLoreData.GetRomanPart(site.PartIndex), entry.GetPartTitle(site.PartIndex)), entry.GetFragmentText(site.PartIndex)));

            if (progress.IsComplete(entry.Key))
            {
                from.SendMessage(0x35, string.Format("Все три свитка «{0}» собраны! В дневнике открылась полная запись.", entry.ShortName));
                from.PlaySound(0x1F7);
                from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
            }

            return true;
        }

        public static void TryRevealHiddenItems(Mobile src, Point3D p, int range, out bool found)
        {
            found = false;

            if (src == null || src.Deleted || src.Map == null)
                return;

            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(src, false);
            int searchRange = Math.Max(2, range);
            IPooledEnumerable eable = src.Map.GetItemsInRange(p, searchRange);

            foreach (Item item in eable)
            {
                ChampionLoreTrapDoor door = item as ChampionLoreTrapDoor;

                if (door != null && !door.Deleted && !door.Visible && door.CheckReveal(src))
                {
                    door.OnRevealed(src);
                    found = true;
                    continue;
                }

                ChampionLoreHiddenCache cache = item as ChampionLoreHiddenCache;

                if (cache == null || cache.Deleted || progress == null)
                    continue;

                ChampionLoreSite site = ChampionLoreData.GetSite(progress.LastEntranceSiteKey);

                if (site == null)
                    continue;

                if (site.IsWandering)
                {
                    WanderingAltarDefinition def = WanderingAltarsData.Get(site.WanderingKey);

                    if (def == null || !string.Equals(cache.RoomKey, def.CacheRoomKey, StringComparison.OrdinalIgnoreCase))
                        continue;
                }
                else
                {
                    ChampionLoreRoom cacheRoom = ChampionLoreData.GetRoom(cache.RoomKey);
                    ChampionLoreRoom siteRoom = ChampionLoreData.GetRoomForPart(site.PartIndex);

                    if (cacheRoom == null || siteRoom == null || !string.Equals(cacheRoom.Key, siteRoom.Key, StringComparison.OrdinalIgnoreCase))
                        continue;
                }

                // Искать нужно именно у места тайника, а не в любой точке комнаты.
                if (!Utility.InRange(p, cache.Location, 2) || !Utility.InRange(src.Location, cache.Location, 3))
                    continue;

                found = true;

                if (!progress.HasClue(site.Key))
                    continue;

                bool already = site.IsWandering
                    ? progress.HasFragmentKey(site.Key)
                    : progress.HasFragment(site.EntryKey, site.PartIndex);

                if (already)
                {
                    src.SendMessage(0x3B2, "В этом тайнике вы уже находили свой свиток.");
                    continue;
                }

                if (ChampionLoreHiddenScroll.FindBySite(site.Key) != null)
                {
                    src.SendMessage(0x3B2, "Проявленный свиток уже лежит рядом или в вашем рюкзаке.");
                    continue;
                }

                ChampionLoreHiddenScroll scroll = new ChampionLoreHiddenScroll(site.Key);
                scroll.MoveToWorld(cache.Location, cache.Map);

                src.PlaySound(0x3D);
                src.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);
                Effects.SendLocationParticles(EffectItem.Create(cache.Location, cache.Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 2023);
                src.SendMessage(0x58, "Вы нащупали скрытый свиток! Он проявился рядом — поднимите его в рюкзак и дважды щёлкните по нему, чтобы вписать запись в дневник.");
            }

            eable.Free();
        }
    }
}
