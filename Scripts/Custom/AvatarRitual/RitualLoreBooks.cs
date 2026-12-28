using System;
using Server;
using Server.Items;

namespace Server.Custom.AvatarRitual
{
    public class RudyomBlackrockNotes : BrownBook
    {
        [Constructable]
        public RudyomBlackrockNotes() : base("Notes on Blackrock", "Rudyom of Cove", 4, false)
        {
            Hue = 0x455;

            Pages[0].Lines = new string[]
            {
                "My transmutation wand",
                "did not soften the",
                "blackrock, yet its",
                "blast shattered the",
                "Black Gate upon the",
                "Isle of the Avatar.",
                "Still, the dark",
                "mineral endures."
            };

            Pages[1].Lines = new string[]
            {
                "Shards of that",
                "otherworldly stone",
                "draw the servants of",
                "the Guardian like",
                "moths to a flame.",
                "Balrons and Lich",
                "Lords hoard them in",
                "the depths of"
            };

            Pages[2].Lines = new string[]
            {
                "Hythloth, south of",
                "the ancient Fire",
                "Temple. Should a",
                "fool place a shard",
                "at the center of",
                "the temple's red",
                "pentagram, the veil",
                "may tear anew."
            };

            Pages[3].Lines = new string[]
            {
                "Beware the whispers",
                "from beyond the",
                "ether. Do not",
                "rebuild what was",
                "meant to stay",
                "broken.",
                "",
                "- Rudyom"
            };
        }

        public RudyomBlackrockNotes(Serial serial) : base(serial)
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

    public class FellowshipRitualTome : RedBook
    {
        [Constructable]
        public FellowshipRitualTome() : base("The Crimson Seal", "Unknown Cultist", 5, false)
        {
            Hue = 0x21;

            Pages[0].Lines = new string[]
            {
                "Without the alignment",
                "of the moons, only",
                "blood and dark",
                "relics can open the",
                "way for our Master",
                "at the Fire Temple",
                "on the Isle of the",
                "Avatar."
            };

            Pages[1].Lines = new string[]
            {
                "Lay a shard of",
                "blackrock in the",
                "heart of the star.",
                "Upon its five points",
                "place: a handful of",
                "daemon bones, an",
                "ancient skull, and",
                "an executioner's cap."
            };

            Pages[2].Lines = new string[]
            {
                "Complete the five",
                "points with the",
                "heart of an ancient",
                "wyrm and a scroll",
                "of Summon Daemon.",
                "Then stand near the",
                "star and speak:",
                "In Vas Mani Xen"
            };

            Pages[3].Lines = new string[]
            {
                "If thou wishest to",
                "weaken the Guardian",
                "before he crosses,",
                "offer six severed",
                "parts upon the blood",
                "altar north of the",
                "pentagram. Flesh of",
                "warriors binds him"
            };

            Pages[4].Lines = new string[]
            {
                "far stronger than",
                "the rotting limbs",
                "of the undead.",
                "",
                "May the Guardian",
                "enlighten Britannia."
            };
        }

        public FellowshipRitualTome(Serial serial) : base(serial)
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
