using System;
using System.Collections;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.MonsterBounty
{
    public class MonsterBountyTargetDef
    {
        public string Title;
        public string CreatureTypeName;
        public string LocationName;
        public Point3D SpawnLoc;
        public int RewardGold;
        public double HitsMultiplier;
        public int Hue;

        public MonsterBountyTargetDef(string title, string typeName, string locName, Point3D loc, int reward, double hpMult, int hue)
        {
            Title = title;
            CreatureTypeName = typeName;
            LocationName = locName;
            SpawnLoc = loc;
            RewardGold = reward;
            HitsMultiplier = hpMult;
            Hue = hue;
        }
    }

    public class ActiveMonsterContract
    {
        public int ContractId;
        public string TargetName;
        public string LocationName;
        public int RewardGold;
        public Mobile TargetMobile;
        public DateTime Created;

        public ActiveMonsterContract(int id, string name, string loc, int reward, Mobile mob)
        {
            ContractId = id;
            TargetName = name;
            LocationName = loc;
            RewardGold = reward;
            TargetMobile = mob;
            Created = DateTime.Now;
        }
    }

    public class MonsterBountyTrophy : Item
    {
        private int m_ContractId;
        private string m_TargetName;
        private int m_RewardGold;

        [CommandProperty(AccessLevel.GameMaster)]
        public int ContractId { get { return m_ContractId; } }

        [CommandProperty(AccessLevel.GameMaster)]
        public int RewardGold { get { return m_RewardGold; } }

        public MonsterBountyTrophy(int contractId, string targetName, int rewardGold) : base(0x1AE2)
        {
            m_ContractId = contractId;
            m_TargetName = targetName;
            m_RewardGold = rewardGold;

            Name = String.Format("trophy: head of {0}", targetName);
            Hue = 0x21;
            Weight = 2.0;
        }

        public MonsterBountyTrophy(Serial serial) : base(serial)
        {
        }

        public override void OnSingleClick(Mobile from)
        {
            base.OnSingleClick(from);
            LabelTo(from, String.Format("Bounty value: {0} gold (Drop on any Bulletin Board or City Guard)", m_RewardGold));
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);

            writer.Write(m_ContractId);
            writer.Write(m_TargetName);
            writer.Write(m_RewardGold);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_ContractId = reader.ReadInt();
            m_TargetName = reader.ReadString();
            m_RewardGold = reader.ReadInt();
        }
    }

    public class MonsterBountyMessage : BulletinMessage
    {
        private int m_ContractId;

        public int ContractId { get { return m_ContractId; } }

        public MonsterBountyMessage(int contractId, string subject, string[] lines)
            : base(null, null, subject, lines)
        {
            m_ContractId = contractId;
        }

        public MonsterBountyMessage(Serial serial) : base(serial)
        {
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
            writer.Write(m_ContractId);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_ContractId = reader.ReadInt();
        }
    }


    public class MonsterBountyManager
    {
        private const int MaxActiveContracts = 4;
        private static List<ActiveMonsterContract> m_Contracts = new List<ActiveMonsterContract>();
        private static int m_NextContractId = 1;
        private static Timer m_CheckTimer;

        // База целей (эпоха T2A, локации подземелий Felucca)
        private static MonsterBountyTargetDef[] m_Definitions = new MonsterBountyTargetDef[]
        {
            new MonsterBountyTargetDef("Gorgoroth the Bloodthirsty", "Balron", "Hythloth (Level 4)", new Point3D(6055, 155, 0), 25000, 1.8, 0x455),
            new MonsterBountyTargetDef("Ignis the Scorcher", "AncientWyrm", "Destard (Level 2)", new Point3D(5140, 980, 0), 30000, 1.8, 0x21),
            new MonsterBountyTargetDef("Malakor the Undying", "LichLord", "Deceit (Level 4)", new Point3D(5305, 650, 0), 15000, 1.6, 0x482),
            new MonsterBountyTargetDef("Kragor the Bonecrusher", "OgreLord", "Despise (Level 3)", new Point3D(5550, 820, 0), 6000, 1.5, 0x455),
            new MonsterBountyTargetDef("Vespera the Shadowweaver", "Daemon", "Shame (Level 4)", new Point3D(5600, 110, 0), 12000, 1.6, 0x497),
            new MonsterBountyTargetDef("Zul'Gath the Rotting", "PoisonElemental", "Covetous (Level 3)", new Point3D(5580, 1960, 0), 14000, 1.5, 0x44)
        };

        public static void Initialize()
        {
            Timer.DelayCall(TimeSpan.FromSeconds(10.0), new TimerCallback(StartupCheck));

            m_CheckTimer = new BountyCheckTimer();
            m_CheckTimer.Start();
        }

        private static void StartupCheck()
        {
            CleanBoards();
            FillContracts();

            for (int i = 0; i < m_Contracts.Count; i++)
                PostToAllBoards(m_Contracts[i]);
        }

        public static void OnTick()
        {
            for (int i = m_Contracts.Count - 1; i >= 0; i--)
            {
                ActiveMonsterContract c = m_Contracts[i];

                // Если монстр убит, спавним трофей на его трупе и закрываем спавн
                if (c.TargetMobile != null && !c.TargetMobile.Alive)
                {
                    if (c.TargetMobile.Corpse != null && !c.TargetMobile.Corpse.Deleted)
                    {
                        c.TargetMobile.Corpse.DropItem(new MonsterBountyTrophy(c.ContractId, c.TargetName, c.RewardGold));
                    }
                    c.TargetMobile = null;
                }

                // Если контракт висит дольше 6 часов и не выполнен — обновляем
                if (DateTime.Now - c.Created > TimeSpan.FromHours(6.0))
                {
                    if (c.TargetMobile != null && !c.TargetMobile.Deleted)
                        c.TargetMobile.Delete();

                    RemoveContractMessages(c.ContractId);
                    m_Contracts.RemoveAt(i);
                }
            }

            FillContracts();
        }

        private static void FillContracts()
        {
            int attempts = 0;
            while (m_Contracts.Count < MaxActiveContracts && attempts < 20)
            {
                attempts++;
                MonsterBountyTargetDef def = m_Definitions[Utility.Random(m_Definitions.Length)];

                // Не дублируем уже активную цель
                bool exists = false;
                for (int i = 0; i < m_Contracts.Count; i++)
                {
                    if (m_Contracts[i].TargetName == def.Title)
                    {
                        exists = true;
                        break;
                    }
                }

                if (exists)
                    continue;

                Type mobType = ScriptCompiler.FindTypeByName(def.CreatureTypeName);
                if (mobType == null)
                    continue;

                try
                {
                    BaseCreature bc = (BaseCreature)Activator.CreateInstance(mobType);
                    bc.Name = def.Title;
                    bc.Hue = def.Hue;

                    int newHits = (int)(bc.HitsMax * def.HitsMultiplier);
                    bc.SetHits(newHits);

                    bc.MoveToWorld(def.SpawnLoc, Map.Felucca);
                    bc.Home = def.SpawnLoc;
                    bc.RangeHome = 15;

                    int id = m_NextContractId++;
                    ActiveMonsterContract contract = new ActiveMonsterContract(id, def.Title, def.LocationName, def.RewardGold, bc);
                    m_Contracts.Add(contract);

                    PostToAllBoards(contract);
                }
                catch
                {
                }
            }
        }

        private static void PostToAllBoards(ActiveMonsterContract c)
        {
            string subject = String.Format("BOUNTY: {0} ({1}gp)", c.TargetName, c.RewardGold);

            string[] lines = new string[]
            {
                        "By order of Lord British!",
                        String.Format("A fearsome beast known as {0}", c.TargetName),
                        String.Format("has been sighted in {0}.", c.LocationName),
                        "",
                        String.Format("A reward of {0} gold coins is offered", c.RewardGold),
                        "to any brave warrior who slays this menace.",
                        "",
                        "Bring its severed trophy to any",
                        "Bulletin Board or City Guard to claim your gold!"
            };

            List<BaseBulletinBoard> boards = new List<BaseBulletinBoard>();

            foreach (Item item in World.Items.Values)
            {
                BaseBulletinBoard board = item as BaseBulletinBoard;

                if (board == null || board.Deleted || board.Map == null || board.Map == Map.Internal)
                    continue;

                boards.Add(board);
            }

            foreach (BaseBulletinBoard board in boards)
            {
                bool alreadyPosted = false;
                foreach (Item child in board.Items)
                {
                    MonsterBountyMessage existing = child as MonsterBountyMessage;
                    if (existing != null && existing.ContractId == c.ContractId)
                    {
                        alreadyPosted = true;
                        break;
                    }
                }

                if (!alreadyPosted)
                    board.AddItem(new MonsterBountyMessage(c.ContractId, subject, lines));
            }
        }

        public static bool TryTurnInTrophy(Mobile from, Item dropped)
        {
            MonsterBountyTrophy trophy = dropped as MonsterBountyTrophy;
            if (trophy == null)
                return false;

            int reward = trophy.RewardGold;
            int id = trophy.ContractId;

            trophy.Delete();
            RemoveContractMessages(id);

            for (int i = m_Contracts.Count - 1; i >= 0; i--)
            {
                if (m_Contracts[i].ContractId == id)
                {
                    m_Contracts.RemoveAt(i);
                    break;
                }
            }
            // Выдаём награду золотом в банк или в сумку
            if (reward >= 5000 && from.BankBox != null)
            {
                from.BankBox.DropItem(new BankCheck(reward));
                from.SendMessage(0x48, String.Format("A bank check for {0} gold has been placed in your bank box!", reward));
            }
            else
            {
                from.AddToBackpack(new Gold(reward));
                from.SendMessage(0x48, String.Format("You receive {0} gold coins for completing the bounty!", reward));
            }
            from.PlaySound(0x2E6);
            FillContracts();
            return true;
        }
        private static void RemoveContractMessages(int contractId)
        {
            List<Item> toDelete = new List<Item>();
            foreach (Item item in World.Items.Values)
            {
                MonsterBountyMessage msg = item as MonsterBountyMessage;
                if (msg != null && msg.ContractId == contractId)
                    toDelete.Add(msg);
            }
            for (int i = 0; i < toDelete.Count; i++)
                toDelete[i].Delete();
        }
        private static void CleanBoards()
        {
            List<Item> toDelete = new List<Item>();
            foreach (Item item in World.Items.Values)
            {
                if (item is MonsterBountyMessage)
                    toDelete.Add(item);
            }
            for (int i = 0; i < toDelete.Count; i++)
                toDelete[i].Delete();
        }
        private class BountyCheckTimer : Timer
        {
            public BountyCheckTimer() : base(TimeSpan.FromSeconds(5.0), TimeSpan.FromSeconds(5.0))
            {
                Priority = TimerPriority.OneSecond;
            }
            protected override void OnTick()
            {
                MonsterBountyManager.OnTick();
            }
        }
    }
}
