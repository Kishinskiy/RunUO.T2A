using System;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.ChampionLore
{
    public static class ChampionLoreQuestSystem
    {
        private static ChampionLoreVaultAddon m_Vault;

        public static void Configure()
        {
            ChampionLoreProgressManager.Configure();
        }

        public static void Initialize()
        {
            EventSink.ServerStarted += new ServerStartedEventHandler(OnServerStarted);

            CommandSystem.Register("ChampionLore", AccessLevel.Player, new CommandEventHandler(ChampionLore_OnCommand));
            CommandSystem.Register("ChampionLoreStatus", AccessLevel.GameMaster, new CommandEventHandler(ChampionLoreStatus_OnCommand));
        }

        private static void OnServerStarted()
        {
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
            EnsureWorld();

            int clues = 0;
            int fragments = 0;
            int portals = 0;
            int archives = 0;

            for (int i = 0; i < ChampionClueSite.Instances.Count; i++)
            {
                if (ChampionClueSite.Instances[i] != null && !ChampionClueSite.Instances[i].Deleted)
                    clues++;
            }

            for (int i = 0; i < ChampionLoreFragment.Instances.Count; i++)
            {
                if (ChampionLoreFragment.Instances[i] != null && !ChampionLoreFragment.Instances[i].Deleted)
                    fragments++;
            }

            for (int i = 0; i < ChampionLorePortal.Instances.Count; i++)
            {
                if (ChampionLorePortal.Instances[i] != null && !ChampionLorePortal.Instances[i].Deleted)
                    portals++;
            }

            foreach (Item item in World.Items.Values)
            {
                if (item is ChampionLoreArchiveBook && !item.Deleted)
                    archives++;
            }

            e.Mobile.SendMessage(0x35, string.Format(
                "[ChampionLore] Улики: {0}/6, осколки: {1}/18, порталы: {2}, хроники: {3}, хранилище: {4}.",
                clues, fragments, portals, archives, m_Vault != null && !m_Vault.Deleted ? m_Vault.Location.ToString() : "нет"));
        }

        public static void EnsureWorld()
        {
            if (!ChampionLoreConfig.Enabled)
                return;

            if (m_Vault == null || m_Vault.Deleted)
                m_Vault = FindVaultAddon();

            if (m_Vault == null || m_Vault.Deleted)
            {
                m_Vault = new ChampionLoreVaultAddon();
                m_Vault.MoveToWorld(ChampionLoreVaultAddon.Anchor, Map.Felucca);
            }

            Point3D vaultLocation = m_Vault.Location;
            double clueSkill = ChampionLoreConfig.ClueRequiredSkill;
            double fragmentSkill = ChampionLoreConfig.FragmentRequiredEvalInt;

            for (int i = 0; i < ChampionLoreData.Entries.Length; i++)
            {
                ChampionLoreEntry entry = ChampionLoreData.Entries[i];

                EnsureClueSite(entry, clueSkill);

                for (int part = 1; part <= 3; part++)
                    EnsureFragment(entry, part, fragmentSkill, vaultLocation);

                EnsureReturnPortal(entry, vaultLocation);
            }

            for (int i = 0; i < ChampionLoreData.ArchiveSites.Length; i++)
                EnsureArchiveBook(ChampionLoreData.ArchiveSites[i]);
        }

        private static ChampionLoreVaultAddon FindVaultAddon()
        {
            foreach (Item item in World.Items.Values)
            {
                ChampionLoreVaultAddon addon = item as ChampionLoreVaultAddon;

                if (addon != null && !addon.Deleted)
                    return addon;
            }

            return null;
        }

        private static void EnsureClueSite(ChampionLoreEntry entry, double requiredSkill)
        {
            ChampionClueSite site = null;

            for (int i = 0; i < ChampionClueSite.Instances.Count; i++)
            {
                ChampionClueSite candidate = ChampionClueSite.Instances[i];

                if (candidate == null || candidate.Deleted)
                    continue;

                if (string.Equals(candidate.ClueId, entry.Key, StringComparison.OrdinalIgnoreCase))
                {
                    site = candidate;
                    break;
                }
            }

            if (site == null)
            {
                site = new ChampionClueSite(entry.Key, entry.ClueItemID, entry.ClueHue, entry.ClueName, entry.PortalLocation, requiredSkill);
                site.MoveToWorld(entry.ClueLocation, Map.Felucca);
                return;
            }

            site.ItemID = entry.ClueItemID;
            site.Hue = entry.ClueHue;
            site.Name = entry.ClueName;
            site.RequiredSkill = requiredSkill;
            site.PortalLocation = entry.PortalLocation;

            if (site.Map != Map.Felucca || site.X != entry.ClueLocation.X || site.Y != entry.ClueLocation.Y || site.Z != entry.ClueLocation.Z)
                site.MoveToWorld(entry.ClueLocation, Map.Felucca);
        }

        private static void EnsureFragment(ChampionLoreEntry entry, int partIndex, double requiredSkill, Point3D vaultLocation)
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

            Point3D location = ChampionLoreVaultAddon.GetFragmentLocation(vaultLocation, entry.VaultRoom, partIndex);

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

            if (fragment.Map != Map.Felucca || fragment.X != location.X || fragment.Y != location.Y || fragment.Z != location.Z)
                fragment.MoveToWorld(location, Map.Felucca);
        }

        private static void EnsureReturnPortal(ChampionLoreEntry entry, Point3D vaultLocation)
        {
            Point3D location = ChampionLoreVaultAddon.GetReturnPortalLocation(vaultLocation, entry.VaultRoom);
            ChampionLorePortal.CreateOrRefresh(
                "return_" + entry.Key,
                location,
                entry.PortalLocation,
                Map.Felucca,
                TimeSpan.MaxValue,
                true);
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
            if (from == null)
                return;

            if (from.Backpack == null)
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

        public static void OpenPortal(ChampionLoreEntry entry, Mobile from)
        {
            if (entry == null)
                return;

            if (m_Vault == null || m_Vault.Deleted)
                EnsureWorld();

            if (m_Vault == null || m_Vault.Deleted)
                return;

            Point3D arrival = ChampionLoreVaultAddon.GetArrivalLocation(m_Vault.Location, entry.VaultRoom);
            TimeSpan duration = ChampionLoreConfig.PortalDuration;

            ChampionLorePortal.CreateOrRefresh(
                "clue_" + entry.Key,
                entry.PortalLocation,
                arrival,
                Map.Felucca,
                duration,
                false);

            Effects.SendLocationEffect(entry.PortalLocation, Map.Felucca, 0x3709, 30, 10, 1153, 0);
            Effects.PlaySound(entry.PortalLocation, Map.Felucca, 0x1F8);

            if (from != null)
                from.SendMessage(0x35, string.Format("Рядом с находкой раскрывается мерцающий порог в тайное хранилище (открыт ещё {0:F0} мин., затем растает).", duration.TotalMinutes));
        }

        public static bool TryForensicInvestigate(Mobile from, object targeted)
        {
            ChampionClueSite site = targeted as ChampionClueSite;

            if (site != null)
            {
                site.Investigate(from);
                return true;
            }

            ChampionLoreFragment fragment = targeted as ChampionLoreFragment;

            if (fragment != null)
            {
                fragment.TryDecipher(from);
                return true;
            }

            return false;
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

            return false;
        }
    }
}
