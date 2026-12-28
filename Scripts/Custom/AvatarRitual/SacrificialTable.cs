using System;
using Server;
using Server.Items;

namespace Server.Custom.AvatarRitual
{
    public class SacrificialTable : Item
    {
        private bool m_HasHead;
        private bool m_HasTorso;
        private bool m_HasLeftArm;
        private bool m_HasRightArm;
        private bool m_HasLeftLeg;
        private bool m_HasRightLeg;

        private int m_PlayerPartsCount;

        [CommandProperty(AccessLevel.GameMaster)]
        public int PlayerPartsCount
        {
            get { return m_PlayerPartsCount; }
        }

        [Constructable]
        public SacrificialTable() : base(0x1E6C)
        {
            Name = "Sacrificial Altar of the Fire Temple";
            Movable = false;
        }

        public SacrificialTable(Serial serial) : base(serial)
        {
        }

        public bool IsComplete()
        {
            return m_HasHead && m_HasTorso && m_HasLeftArm && m_HasRightArm && m_HasLeftLeg && m_HasRightLeg;
        }

        public int GetBossHpReductionPercent()
        {
            if (m_PlayerPartsCount >= 6)
                return 25;

            return m_PlayerPartsCount * 4;
        }

        public void ResetTable()
        {
            m_HasHead = false;
            m_HasTorso = false;
            m_HasLeftArm = false;
            m_HasRightArm = false;
            m_HasLeftLeg = false;
            m_HasRightLeg = false;
            m_PlayerPartsCount = 0;
            Hue = 0;
        }

        public override void OnSingleClick(Mobile from)
        {
            base.OnSingleClick(from);

            int total = (m_HasHead ? 1 : 0) + (m_HasTorso ? 1 : 0) + (m_HasLeftArm ? 1 : 0) +
                        (m_HasRightArm ? 1 : 0) + (m_HasLeftLeg ? 1 : 0) + (m_HasRightLeg ? 1 : 0);

            if (IsComplete())
            {
                LabelTo(from, String.Format("Sacrifice complete (Player parts: {0}/6, Boss HP penalty: -{1}%)", m_PlayerPartsCount, GetBossHpReductionPercent()));
            }
            else
            {
                LabelTo(from, String.Format("Body parts sacrificed: {0}/6 (Player parts: {1})", total, m_PlayerPartsCount));
            }
        }

        public override bool OnDragDrop(Mobile from, Item dropped)
        {
            if (AvatarRitualSystem.InProgress)
            {
                from.SendMessage("The ritual is already in progress; the altar is sealed.");
                return false;
            }
            if (DateTime.Now < AvatarRitualSystem.NextAvailable)
            {
                from.SendMessage("The pentagram has not yet recovered from the last summoning.");
                return false;
            }

            bool accepted = false;

            if (dropped is Head && !m_HasHead) { m_HasHead = true; accepted = true; }
            else if (dropped is Torso && !m_HasTorso) { m_HasTorso = true; accepted = true; }
            else if (dropped is LeftArm && !m_HasLeftArm) { m_HasLeftArm = true; accepted = true; }
            else if (dropped is RightArm && !m_HasRightArm) { m_HasRightArm = true; accepted = true; }
            else if (dropped is LeftLeg && !m_HasLeftLeg) { m_HasLeftLeg = true; accepted = true; }
            else if (dropped is RightLeg && !m_HasRightLeg) { m_HasRightLeg = true; accepted = true; }

            if (accepted)
            {
                bool isPlayerPart = (dropped.Name != null && dropped.Name.IndexOf(" of ") >= 0);

                if (isPlayerPart)
                {
                    m_PlayerPartsCount++;
                    from.SendMessage(0x21, "The altar consumes the warrior's flesh! A dark tether will weaken the Guardian.");
                }
                else
                {
                    from.SendMessage("The altar greedily consumes the rotting flesh...");
                }

                dropped.Delete();
                Effects.SendLocationEffect(this.Location, this.Map, 0x3709, 10, 30, 0x21, 0);
                Effects.PlaySound(this.Location, this.Map, 0x1F1);

                if (IsComplete())
                {
                    this.Hue = 0x21;
                    from.SendMessage(0x26, "The blood sacrifice is complete! The Guardian will be weakened.");
                }

                return true;
            }

            from.SendMessage("The altar rejects this item, or that body part has already been offered.");
            return false;
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)1);

            writer.Write(m_HasHead);
            writer.Write(m_HasTorso);
            writer.Write(m_HasLeftArm);
            writer.Write(m_HasRightArm);
            writer.Write(m_HasLeftLeg);
            writer.Write(m_HasRightLeg);
            writer.Write(m_PlayerPartsCount);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_HasHead = reader.ReadBool();
            m_HasTorso = reader.ReadBool();
            m_HasLeftArm = reader.ReadBool();
            m_HasRightArm = reader.ReadBool();
            m_HasLeftLeg = reader.ReadBool();
            m_HasRightLeg = reader.ReadBool();
            m_PlayerPartsCount = reader.ReadInt();

            if (version == 0)
                reader.ReadItem();
        }
    }
}