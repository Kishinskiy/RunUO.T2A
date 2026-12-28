using System;
using System.IO;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.AvatarRitual
{
    public class AvatarRitualSystem
    {
        // Точные координаты центра нативной пентаграммы на Острове Аватара
        private static readonly Point3D PentagramCenter = new Point3D(4595, 3574, 75);
        private static readonly Map RitualMap = Map.Felucca;
        private const string RitualPhrase = "in vas mani xen";

        private static bool m_InProgress;
        private static int m_CurrentWave;
        private static int m_BossHpReductionPercent;
        private static DateTime m_NextAvailable = DateTime.MinValue;
        private static DateTime m_LastActivity = DateTime.MinValue;

        private static List<Mobile> m_SpawnedMobs = new List<Mobile>();
        private static Timer m_WaveTimer;

        public static bool InProgress { get { return m_InProgress; } }
        public static DateTime NextAvailable
        {
            get { return m_NextAvailable; }
            set { m_NextAvailable = value; }
        }

        public static void Initialize()
        {
            EventSink.Speech += new SpeechEventHandler(OnSpeech);
            EventSink.WorldSave += new WorldSaveEventHandler(OnWorldSave);
            EventSink.WorldLoad += new WorldLoadEventHandler(OnWorldLoad);
        }

        private static void OnSpeech(SpeechEventArgs e)
        {
            if (e.Handled || e.Mobile == null || !e.Mobile.Player || !e.Mobile.Alive)
                return;

            if (e.Mobile.Map != RitualMap || !e.Mobile.InRange(PentagramCenter, 6))
                return;

            if (e.Speech.ToLower().Trim() != RitualPhrase)
                return;

            if (DateTime.Now < m_NextAvailable)
            {
                TimeSpan left = m_NextAvailable - DateTime.Now;
                e.Mobile.SendMessage(String.Format("The gate is sealed. Next ritual available in {0}h {1}m.", (int)left.TotalHours, left.Minutes));
                return;
            }

            if (m_InProgress)
            {
                e.Mobile.SendMessage("The ritual is already in progress!");
                return;
            }

            List<Item> ritualItems;
            string missingError;

            if (!ValidatePentagramOfferings(out ritualItems, out missingError))
            {
                e.Mobile.SendMessage(0x21, missingError);
                return;
            }

            for (int i = 0; i < ritualItems.Count; i++)
            {
                Effects.SendLocationParticles(EffectItem.Create(ritualItems[i].Location, RitualMap, EffectItem.DefaultDuration), 0x3709, 10, 30, 5052);
                ritualItems[i].Delete();
            }

            // Сканируем статический жертвенный стол севернее пентаграммы
            m_BossHpReductionPercent = ProcessStaticSacrificialTable(e.Mobile);

            StartRitual();
            e.Handled = true;
        }

        // Проверяем, является ли ID тайла частью кровавого жертвенного стола в UO
        private static bool IsBloodTableTile(int itemID)
        {
            int id = itemID & 0x3FFF;
            return (id >= 0x1E6C && id <= 0x1E75) || (id >= 0x1201 && id <= 0x1206);
        }

        private static int ProcessStaticSacrificialTable(Mobile caster)
        {
            if (RitualMap == null)
                return 0;

            // Ищем тайлы статического жертвенного стола севернее пентаграммы
            List<Point3D> tableTiles = new List<Point3D>();
            for (int x = PentagramCenter.X - 8; x <= PentagramCenter.X + 8; x++)
            {
                for (int y = PentagramCenter.Y - 22; y <= PentagramCenter.Y - 4; y++)
                {
                    StaticTile[] statics = RitualMap.Tiles.GetStaticTiles(x, y, true);
                    for (int i = 0; i < statics.Length; i++)
                    {
                        if (IsBloodTableTile(statics[i].ID))
                        {
                            tableTiles.Add(new Point3D(x, y, statics[i].Z));
                        }
                    }
                }
            }

            // Резервная зона поиска севернее пентаграммы, если ID стола нестандартный
            Point3D searchCenter = tableTiles.Count > 0 ? tableTiles[0] : new Point3D(PentagramCenter.X, PentagramCenter.Y - 12, PentagramCenter.Z);
            int searchRadius = tableTiles.Count > 0 ? 3 : 8;

            Item head = null;
            Item torso = null;
            Item leftArm = null;
            Item rightArm = null;
            Item leftLeg = null;
            Item rightLeg = null;

            IPooledEnumerable eable = RitualMap.GetItemsInRange(searchCenter, searchRadius);
            foreach (Item item in eable)
            {
                if (!item.Movable)
                    continue;

                // Если нашли тайлы стола, проверяем близость предмета к любому тайлу стола
                if (tableTiles.Count > 0)
                {
                    bool nearTable = false;
                    for (int i = 0; i < tableTiles.Count; i++)
                    {
                        if (Math.Abs(item.X - tableTiles[i].X) <= 1 &&
                            Math.Abs(item.Y - tableTiles[i].Y) <= 1 &&
                            Math.Abs(item.Z - tableTiles[i].Z) <= 12)
                        {
                            nearTable = true;
                            break;
                        }
                    }

                    if (!nearTable)
                        continue;
                }

                if (head == null && item is Head) head = item;
                else if (torso == null && item is Torso) torso = item;
                else if (leftArm == null && item is LeftArm) leftArm = item;
                else if (rightArm == null && item is RightArm) rightArm = item;
                else if (leftLeg == null && item is LeftLeg) leftLeg = item;
                else if (rightLeg == null && item is RightLeg) rightLeg = item;
            }
            eable.Free();

            // Жертва срабатывает, только если собраны все 6 частей тела
            if (head == null || torso == null || leftArm == null || rightArm == null || leftLeg == null || rightLeg == null)
                return 0;

            Item[] parts = new Item[] { head, torso, leftArm, rightArm, leftLeg, rightLeg };
            int playerPartsCount = 0;

            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Name != null && parts[i].Name.IndexOf(" of ") >= 0)
                    playerPartsCount++;

                Effects.SendLocationEffect(parts[i].Location, RitualMap, 0x3709, 10, 30, 0x21, 0);
                parts[i].Delete();
            }

            Effects.PlaySound(searchCenter, RitualMap, 0x1F1);

            int reduction = (playerPartsCount >= 6) ? 25 : (playerPartsCount * 4);

            if (reduction > 0)
                caster.SendMessage(0x26, String.Format("The blood altar consumes the fallen warriors' flesh! The Guardian's strength is weakened by {0}%.", reduction));
            else
                caster.SendMessage(0x3B2, "The blood altar consumes the rotting limbs, though undead flesh cannot bind the Guardian.");

            return reduction;
        }

        private static bool ValidatePentagramOfferings(out List<Item> consumed, out string error)
        {
            consumed = new List<Item>();
            error = "";

            if (RitualMap == null)
            {
                error = "Ritual map error.";
                return false;
            }

            // 1. Центр (4595, 3574, 75) — Осколок Чёрного Камня
            Item centerBlackrock = null;
            IPooledEnumerable centerEable = RitualMap.GetItemsInRange(PentagramCenter, 1);
            foreach (Item item in centerEable)
            {
                if (item.Movable && item is BlackrockShard && Math.Abs(item.Z - PentagramCenter.Z) <= 5)
                {
                    centerBlackrock = item;
                    break;
                }
            }
            centerEable.Free();

            if (centerBlackrock == null)
            {
                error = "A shard of blackrock must be placed in the center of the pentagram!";
                return false;
            }
            consumed.Add(centerBlackrock);

            // 2. 5 лучей звезды вокруг центра (радиус 3, высота Z около 75)
            Item daemonBone = null;
            Item skull = null;
            Item execCap = null;
            Item daemonScroll = null;
            Item wyrmHeart = null;

            IPooledEnumerable ringEable = RitualMap.GetItemsInRange(PentagramCenter, 3);
            foreach (Item item in ringEable)
            {
                if (!item.Movable || item == centerBlackrock || Math.Abs(item.Z - PentagramCenter.Z) > 5)
                    continue;

                if (daemonBone == null && (item is DaemonBone || item.ItemID == 0xF80) && item.Amount >= 5)
                    daemonBone = item;
                else if (skull == null && (item is RitualSkull || (item.ItemID >= 0x1AE0 && item.ItemID <= 0x1AE4)))
                    skull = item;
                else if (execCap == null && (item is ExecutionersCap || item.ItemID == 0xF83))
                    execCap = item;
                else if (daemonScroll == null && (item is SummonDaemonScroll || item.ItemID == 0x1F69))
                    daemonScroll = item;
                else if (wyrmHeart == null && item is WyrmsHeart)
                    wyrmHeart = item;
            }
            ringEable.Free();

            if (daemonBone == null) { error = "The star points lack Daemon Bones (at least 5)!"; return false; }
            if (skull == null) { error = "The star points lack an Ancient Skull!"; return false; }
            if (execCap == null) { error = "The star points lack an Executioner's Cap!"; return false; }
            if (daemonScroll == null) { error = "The star points lack a Summon Daemon scroll!"; return false; }
            if (wyrmHeart == null) { error = "The star points lack an Ancient Wyrm's Heart!"; return false; }
            consumed.Add(daemonBone);
            consumed.Add(skull);
            consumed.Add(execCap);
            consumed.Add(daemonScroll);
            consumed.Add(wyrmHeart);
            return true;
        }
        private static void StartRitual()
        {
            m_InProgress = true;
            m_CurrentWave = 0;
            m_LastActivity = DateTime.Now;
            m_SpawnedMobs.Clear();
            Effects.PlaySound(PentagramCenter, RitualMap, 0x208);
            Effects.SendLocationEffect(PentagramCenter, RitualMap, 0x3709, 30, 10, 0x21, 0);
            Announce(0x21, "The blackrock shatters! The Gate of the Guardian is open!");
            SpawnNextWave();
            if (m_WaveTimer != null)
                m_WaveTimer.Stop();
            m_WaveTimer = new RitualWaveTimer();
            m_WaveTimer.Start();
        }
        public static void OnTimerTick()
        {
            if (!m_InProgress)
            {
                StopTimer();
                return;
            }
            for (int i = m_SpawnedMobs.Count - 1; i >= 0; i--)
            {
                Mobile m = m_SpawnedMobs[i];
                if (m == null || m.Deleted || !m.Alive)
                {
                    m_SpawnedMobs.RemoveAt(i);
                    m_LastActivity = DateTime.Now;
                }
            }
            if (DateTime.Now - m_LastActivity > TimeSpan.FromMinutes(30))
            {
                AbortRitual();
                return;
            }
            if (m_SpawnedMobs.Count == 0)
            {
                if (m_CurrentWave < 5)
                    SpawnNextWave();
                else
                    CompleteRitual();
            }
        }
        private static void SpawnNextWave()
        {
            m_CurrentWave++;
            m_LastActivity = DateTime.Now;
            Effects.PlaySound(PentagramCenter, RitualMap, 0x165);
            switch (m_CurrentWave)
            {
                case 1:
                    Announce(0x26, "Wave I: Hounds of the Abyss burst from the flames!");
                    SpawnMonstersByName("HellHound", 4);
                    SpawnMonstersByName("HeadlessOne", 3);
                    break;
                case 2:
                    Announce(0x26, "Wave II: Winged guardians descend upon the pyramid!");
                    SpawnMonstersByName("Gargoyle", 5);
                    break;
                case 3:
                    Announce(0x26, "Wave III: Greater daemons and lords of the undead!");
                    SpawnMonstersByName("Daemon", 3);
                    SpawnMonstersByName("LichLord", 2);
                    break;
                case 4:
                    Announce(0x26, "Wave IV: The Guardian's vanguard!");
                    SpawnMonstersByName("Balron", 2);
                    SpawnMonstersByName("Daemon", 2);
                    break;
                case 5:
                    Announce(0x21, "FINAL: Avatar of the Guardian steps into Britannia!");
                    GuardianAvatarBoss boss = new GuardianAvatarBoss(m_BossHpReductionPercent);
                    Point3D loc = GetSurfaceSpawnPoint();
                    boss.MoveToWorld(loc, RitualMap);
                    boss.Home = PentagramCenter;
                    boss.RangeHome = 12;
                    m_SpawnedMobs.Add(boss);
                    break;
            }
        }
        private static void SpawnMonstersByName(string typeName, int count)
        {
            Type type = ScriptCompiler.FindTypeByName(typeName);
            if (type == null)
                return;
            for (int i = 0; i < count; i++)
            {
                try
                {
                    BaseCreature bc = (BaseCreature)Activator.CreateInstance(type);
                    Point3D loc = GetSurfaceSpawnPoint();
                    bc.MoveToWorld(loc, RitualMap);
                    bc.Home = PentagramCenter;
                    bc.RangeHome = 12;
                    m_SpawnedMobs.Add(bc);
                }
                catch
                {
                }
            }
        }
        // Спавн строго на высоте площадки пирамиды Z = 75
        private static Point3D GetSurfaceSpawnPoint()
        {
            int z = PentagramCenter.Z;
            for (int i = 0; i < 20; i++)
            {
                int x = PentagramCenter.X + Utility.RandomMinMax(-4, 4);
                int y = PentagramCenter.Y + Utility.RandomMinMax(-4, 4);
                if (RitualMap.CanFit(x, y, z, 16, false, false))
                    return new Point3D(x, y, z);
            }
            return PentagramCenter;
        }
        private static void CompleteRitual()
        {
            m_InProgress = false;
            m_NextAvailable = DateTime.Now + TimeSpan.FromHours(24);
            StopTimer();
            Announce(0x48, "The gate is sealed! The pentagram falls silent for 24 hours.");
        }
        private static void AbortRitual()
        {
            for (int i = 0; i < m_SpawnedMobs.Count; i++)
            {
                if (m_SpawnedMobs[i] != null && !m_SpawnedMobs[i].Deleted)
                    m_SpawnedMobs[i].Delete();
            }
            m_SpawnedMobs.Clear();
            m_InProgress = false;
            StopTimer();
            Announce(0x3B2, "The ritual is broken. The daemons return to the Abyss.");
        }
        private static void Announce(int hue, string text)
        {
            if (RitualMap == null)
                return;
            IPooledEnumerable eable = RitualMap.GetMobilesInRange(PentagramCenter, 18);
            foreach (Mobile m in eable)
            {
                if (m.Player)
                    m.SendMessage(hue, text);
            }
            eable.Free();
        }
        private static void StopTimer()
        {
            if (m_WaveTimer != null)
            {
                m_WaveTimer.Stop();
                m_WaveTimer = null;
            }
        }
        private static void OnWorldSave(WorldSaveEventArgs e)
        {
            string dir = Path.Combine(Core.BaseDirectory, "Saves/Custom");
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            string filePath = Path.Combine(dir, "AvatarRitual.bin");
            using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                BinaryFileWriter writer = new BinaryFileWriter(fs, true);
                writer.Write((int)0);
                writer.Write(m_NextAvailable);
                writer.Close();
            }
        }
        private static void OnWorldLoad()
        {
            string filePath = Path.Combine(Core.BaseDirectory, "Saves/Custom/AvatarRitual.bin");
            if (!File.Exists(filePath))
                return;
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                BinaryFileReader reader = new BinaryFileReader(new BinaryReader(fs));
                int version = reader.ReadInt();
                m_NextAvailable = reader.ReadDateTime();
                reader.Close();
            }
        }
        private class RitualWaveTimer : Timer
        {
            public RitualWaveTimer() : base(TimeSpan.FromSeconds(3.0), TimeSpan.FromSeconds(3.0))
            {
                Priority = TimerPriority.TwoFiftyMS;
            }
            protected override void OnTick()
            {
                AvatarRitualSystem.OnTimerTick();
            }
        }
    }
}
