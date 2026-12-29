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

        public bool HasClue(string siteKey)
        {
            return !string.IsNullOrEmpty(siteKey) && m_Clues.Contains(siteKey);
        }

        public bool HasEntryClue(string entryKey)
        {
            ChampionLoreEntry entry = ChampionLoreData.GetEntry(entryKey);
            return entry != null && HasClue(entry.SiteKey);
        }

        public bool AddClue(string siteOrEntryKey)
        {
            if (string.IsNullOrEmpty(siteOrEntryKey))
                return false;

            ChampionLoreSite site = ChampionLoreData.GetSite(siteOrEntryKey);
            string siteKey = site != null ? site.Key : null;

            if (siteKey == null)
            {
                ChampionLoreEntry entry = ChampionLoreData.GetEntry(siteOrEntryKey);
                if (entry != null)
                    siteKey = entry.SiteKey;
            }

            if (string.IsNullOrEmpty(siteKey))
                return false;

            return m_Clues.Add(siteKey);
        }

        public bool HasFragment(string entryKey, int partIndex)
        {
            if (string.IsNullOrEmpty(entryKey) || partIndex < 1 || partIndex > 3)
                return false;

            return m_Fragments.Contains(ChampionLoreData.GetFragmentKey(entryKey, partIndex));
        }

        public bool AddFragment(string entryKey, int partIndex)
        {
            if (string.IsNullOrEmpty(entryKey) || partIndex < 1 || partIndex > 3)
                return false;

            return m_Fragments.Add(ChampionLoreData.GetFragmentKey(entryKey, partIndex));
        }

        public int GetFragmentCount(string entryKey)
        {
            if (string.IsNullOrEmpty(entryKey))
                return 0;

            int count = 0;

            for (int i = 1; i <= 3; i++)
            {
                if (HasFragment(entryKey, i))
                    count++;
            }

            return count;
        }

        public bool IsComplete(string entryKey)
        {
            return GetFragmentCount(entryKey) >= 3;
        }

        public int TotalClues
        {
            get { return m_Clues.Count; }
        }

        public int TotalFragments
        {
            get { return m_Fragments.Count; }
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
            if (m == null || ChampionLoreData.GetEntry(entryKey) == null || partIndex < 1 || partIndex > 3)
                return false;

            ChampionLoreProgress progress = GetProgress(m.Serial, true);
            bool added = progress.AddFragment(entryKey, partIndex);

            if (added)
                Save();

            return added;
        }

        public static void Reset(Serial serial)
        {
            if (m_Players.Remove(serial))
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
                writer.Write(1); // version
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

                    if (version != 1)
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

                            if (ChampionLoreData.IsValidSiteKey(clueId) || ChampionLoreData.IsValidClueId(clueId))
                                progress.AddClue(clueId);
                        }

                        int fragmentCount = reader.ReadInt();

                        for (int j = 0; j < fragmentCount; j++)
                        {
                            string fragmentKey = reader.ReadString();

                            if (ChampionLoreData.IsValidFragmentKey(fragmentKey))
                            {
                                int sep = fragmentKey.LastIndexOf('_');

                                if (sep > 0)
                                {
                                    string entryKey = fragmentKey.Substring(0, sep);
                                    int part;

                                    if (int.TryParse(fragmentKey.Substring(sep + 1), out part))
                                        progress.AddFragment(entryKey, part);
                                }
                            }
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
