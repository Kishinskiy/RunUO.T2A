using System;
using System.Collections.Generic;
using System.IO;
using Server;

namespace Server.Custom.ChampionLore
{
    public sealed class ChampionLoreProgress
    {
        private readonly HashSet<string> m_Clues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> m_Fragments = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public string LastEntranceSiteKey { get; set; }

        public bool HasClue(string siteKey)
        {
            return !string.IsNullOrEmpty(siteKey) && m_Clues.Contains(siteKey);
        }

        public bool HasEntryClue(string entryKey)
        {
            for (int part = 1; part <= ChampionLoreData.PartsPerEntry; part++)
            {
                if (HasClue(ChampionLoreData.GetFragmentKey(entryKey, part)))
                    return true;
            }

            return false;
        }

        public int GetClueCount(string entryKey)
        {
            int count = 0;

            for (int part = 1; part <= ChampionLoreData.PartsPerEntry; part++)
            {
                if (HasClue(ChampionLoreData.GetFragmentKey(entryKey, part)))
                    count++;
            }

            return count;
        }

        public bool AddClue(string siteOrEntryKey)
        {
            if (string.IsNullOrEmpty(siteOrEntryKey))
                return false;

            ChampionLoreSite site = ChampionLoreData.GetSite(siteOrEntryKey);

            if (site == null)
                return false;

            return m_Clues.Add(site.Key);
        }

        public bool HasFragment(string entryKey, int partIndex)
        {
            if (string.IsNullOrEmpty(entryKey) || partIndex < 1 || partIndex > ChampionLoreData.PartsPerEntry)
                return false;

            return HasFragmentKey(ChampionLoreData.GetFragmentKey(entryKey, partIndex));
        }

        public bool AddFragment(string entryKey, int partIndex)
        {
            if (string.IsNullOrEmpty(entryKey) || partIndex < 1 || partIndex > ChampionLoreData.PartsPerEntry)
                return false;

            return AddFragmentKey(ChampionLoreData.GetFragmentKey(entryKey, partIndex));
        }

        public bool HasFragmentKey(string fragmentKey)
        {
            return !string.IsNullOrEmpty(fragmentKey) && m_Fragments.Contains(fragmentKey);
        }

        public bool AddFragmentKey(string fragmentKey)
        {
            if (!ChampionLoreData.IsValidFragmentKey(fragmentKey))
                return false;

            return m_Fragments.Add(fragmentKey);
        }

        public int GetFragmentCount(string entryKey)
        {
            if (string.IsNullOrEmpty(entryKey))
                return 0;

            int count = 0;

            for (int i = 1; i <= ChampionLoreData.PartsPerEntry; i++)
            {
                if (HasFragment(entryKey, i))
                    count++;
            }

            return count;
        }

        public bool IsComplete(string entryKey)
        {
            return GetFragmentCount(entryKey) >= ChampionLoreData.PartsPerEntry;
        }

        public int WanderingClueCount
        {
            get
            {
                int count = 0;

                for (int i = 0; i < WanderingAltarsData.Sites.Length; i++)
                {
                    if (HasClue(WanderingAltarsData.Sites[i].Key))
                        count++;
                }

                return count;
            }
        }

        public int WanderingFragmentCount
        {
            get
            {
                int count = 0;

                for (int i = 0; i < WanderingAltarsData.Sites.Length; i++)
                {
                    if (HasFragmentKey(WanderingAltarsData.Sites[i].Key))
                        count++;
                }

                return count;
            }
        }

        public bool IsWanderingComplete
        {
            get { return WanderingFragmentCount >= WanderingAltarsData.Sites.Length; }
        }

        public int TotalChampionClues
        {
            get
            {
                int count = 0;

                for (int i = 0; i < ChampionLoreData.Entries.Length; i++)
                    count += GetClueCount(ChampionLoreData.Entries[i].Key);

                return count;
            }
        }

        public int TotalChampionFragments
        {
            get
            {
                int count = 0;

                for (int i = 0; i < ChampionLoreData.Entries.Length; i++)
                    count += GetFragmentCount(ChampionLoreData.Entries[i].Key);

                return count;
            }
        }

        public int TotalClues
        {
            get { return TotalChampionClues + WanderingClueCount; }
        }

        public int TotalFragments
        {
            get { return TotalChampionFragments + WanderingFragmentCount; }
        }

        public int CompletedEntries
        {
            get
            {
                int count = 0;

                for (int i = 0; i < ChampionLoreData.Entries.Length; i++)
                {
                    if (IsComplete(ChampionLoreData.Entries[i].Key))
                        count++;
                }

                return count;
            }
        }

        public List<string> GetClueIds()
        {
            return new List<string>(m_Clues);
        }

        public List<string> GetFragmentKeys()
        {
            return new List<string>(m_Fragments);
        }
    }

    public static class ChampionLoreProgressManager
    {
        private static readonly string SavePath = Path.Combine(Core.BaseDirectory, "Saves/Custom/ChampionLoreQuest.bin");

        private static readonly Dictionary<Serial, ChampionLoreProgress> m_Players =
            new Dictionary<Serial, ChampionLoreProgress>();

        public static void Configure()
        {
            EventSink.WorldLoad += OnLoad;
            EventSink.WorldSave += OnSave;
            EventSink.Shutdown += OnShutdown;
        }

        public static ChampionLoreProgress GetProgress(Mobile m, bool create)
        {
            if (m == null)
                return null;

            return GetProgress(m.Serial, create);
        }

        public static ChampionLoreProgress GetProgress(Serial serial, bool create)
        {
            ChampionLoreProgress progress;

            if (m_Players.TryGetValue(serial, out progress))
                return progress;

            if (!create)
                return null;

            progress = new ChampionLoreProgress();
            m_Players[serial] = progress;
            return progress;
        }

        public static bool AddClue(Mobile m, string clueId)
        {
            if (m == null || (!ChampionLoreData.IsValidSiteKey(clueId) && !ChampionLoreData.IsValidClueId(clueId)))
                return false;

            ChampionLoreProgress progress = GetProgress(m.Serial, true);
            bool added = progress.AddClue(clueId);

            if (added)
                Save();

            return added;
        }

        public static bool AddFragment(Mobile m, string entryKey, int partIndex)
        {
            if (m == null || ChampionLoreData.GetEntry(entryKey) == null || partIndex < 1 || partIndex > ChampionLoreData.PartsPerEntry)
                return false;

            ChampionLoreProgress progress = GetProgress(m.Serial, true);
            bool added = progress.AddFragment(entryKey, partIndex);

            if (added)
                Save();

            return added;
        }

        public static bool AddFragmentKey(Mobile m, string fragmentKey)
        {
            if (m == null || !ChampionLoreData.IsValidFragmentKey(fragmentKey))
                return false;

            ChampionLoreProgress progress = GetProgress(m.Serial, true);
            bool added = progress.AddFragmentKey(fragmentKey);

            if (added)
                Save();

            return added;
        }

        public static void SetLastEntrance(Mobile m, string siteKey)
        {
            if (m == null || ChampionLoreData.GetSite(siteKey) == null)
                return;

            ChampionLoreProgress progress = GetProgress(m.Serial, true);
            progress.LastEntranceSiteKey = siteKey;
            Save();
        }

        public static void Reset(Serial serial)
        {
            if (m_Players.Remove(serial))
                Save();
        }

        public static void ResetAll()
        {
            m_Players.Clear();
            Save();
        }

        private static void OnShutdown(ShutdownEventArgs e)
        {
            Save();
        }

        private static void OnSave(WorldSaveEventArgs e)
        {
            Save();
        }

        public static void Save()
        {
            BinaryFileWriter writer = null;

            try
            {
                string folder = Path.GetDirectoryName(SavePath);

                if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                writer = new BinaryFileWriter(SavePath, true);
                writer.Write(2); // version
                writer.Write(m_Players.Count);

                foreach (KeyValuePair<Serial, ChampionLoreProgress> kvp in m_Players)
                {
                    writer.Write((int)kvp.Key);

                    List<string> clues = kvp.Value.GetClueIds();
                    writer.Write(clues.Count);

                    for (int i = 0; i < clues.Count; i++)
                        writer.Write(clues[i]);

                    List<string> fragments = kvp.Value.GetFragmentKeys();
                    writer.Write(fragments.Count);

                    for (int i = 0; i < fragments.Count; i++)
                        writer.Write(fragments[i]);

                    writer.Write(kvp.Value.LastEntranceSiteKey ?? string.Empty);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ChampionLore] Save error: " + ex);
            }
            finally
            {
                if (writer != null)
                    writer.Close();
            }
        }

        private static void OnLoad()
        {
            m_Players.Clear();

            if (!File.Exists(SavePath) || new FileInfo(SavePath).Length == 0)
                return;

            try
            {
                using (FileStream stream = new FileStream(SavePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (BinaryReader binReader = new BinaryReader(stream))
                {
                    GenericReader reader = new BinaryFileReader(binReader);
                    int version = reader.ReadInt();

                    if (version < 1 || version > 2)
                        return;

                    int playerCount = reader.ReadInt();

                    for (int i = 0; i < playerCount; i++)
                    {
                        Serial serial = (Serial)reader.ReadInt();
                        ChampionLoreProgress progress = new ChampionLoreProgress();

                        int clueCount = reader.ReadInt();

                        for (int j = 0; j < clueCount; j++)
                        {
                            string clueId = reader.ReadString();

                            if (ChampionLoreData.IsValidSiteKey(clueId))
                                progress.AddClue(clueId);
                        }

                        int fragmentCount = reader.ReadInt();

                        for (int j = 0; j < fragmentCount; j++)
                        {
                            string fragmentKey = reader.ReadString();

                            if (ChampionLoreData.IsValidFragmentKey(fragmentKey))
                                progress.AddFragmentKey(fragmentKey);
                        }

                        if (version >= 2)
                        {
                            string lastSite = reader.ReadString();

                            if (ChampionLoreData.GetSite(lastSite) != null)
                                progress.LastEntranceSiteKey = lastSite;
                        }

                        m_Players[serial] = progress;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ChampionLore] Load error: " + ex);
            }
        }
    }
}
