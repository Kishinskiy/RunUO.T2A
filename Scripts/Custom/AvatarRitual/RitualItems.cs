using System;
using Server;
using Server.Items;

namespace Server.Custom.AvatarRitual
{
    public class BlackrockShard : Item
    {
        [Constructable]
        public BlackrockShard() : base(0x1779)
        {
            Name = "a shard of blackrock";
            Hue = 0x455;
            Weight = 2.0;
        }

        public BlackrockShard(Serial serial) : base(serial)
        {
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
        }
    }

    public class RitualSkull : Item
    {
        [Constructable]
        public RitualSkull() : base(Utility.RandomList(0x1AE0, 0x1AE1, 0x1AE2, 0x1AE3, 0x1AE4))
        {
            Name = "an ancient skull";
            Weight = 1.0;
        }

        public RitualSkull(Serial serial) : base(serial)
        {
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
        }
    }

    public class WyrmsHeart : Item
    {
        [Constructable]
        public WyrmsHeart() : base(0x1CED)
        {
            Name = "an ancient wyrm's heart";
            Hue = 0x21;
            Weight = 2.0;
        }

        public WyrmsHeart(Serial serial) : base(serial)
        {
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
        }
    }

    public class DaemonBone : Item
    {
        [Constructable]
        public DaemonBone() : this(1)
        {
        }

        [Constructable]
        public DaemonBone(int amount) : base(0xF80)
        {
            Name = "daemon bone";
            Stackable = true;
            Amount = amount;
            Weight = 1.0;
        }

        public DaemonBone(Serial serial) : base(serial)
        {
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
        }
    }

    public class ExecutionersCap : Item
    {
        [Constructable]
        public ExecutionersCap() : base(0xF83)
        {
            Name = "executioner's cap";
            Weight = 1.0;
        }

        public ExecutionersCap(Serial serial) : base(serial)
        {
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
        }
    }
}
