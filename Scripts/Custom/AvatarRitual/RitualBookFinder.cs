using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Targeting;

namespace Server.Custom.AvatarRitual
{
    public class RitualBookFinder
    {
        // Запоминаем кулдаун по уникальному ключу (карта + координаты шкафа)
        private static Dictionary<string, DateTime> m_Cooldowns = new Dictionary<string, DateTime>();

        // Тайлы книжных шкафов с книгами в UO (T2A)
        private static bool IsFilledBookcase(int itemID)
        {
            int id = itemID & 0x3FFF;
            return (id >= 0xA97 && id <= 0xA9A) || (id >= 0xA9D && id <= 0xA9E);
        }

        public static bool TrySearchBookcase(Mobile from, object targeted)
        {
            int itemID = 0;
            Point3D loc = Point3D.Zero;

            if (targeted is Item)
            {
                Item item = (Item)targeted;
                itemID = item.ItemID;
                loc = item.GetWorldLocation();
            }
            else if (targeted is StaticTarget)
            {
                StaticTarget st = (StaticTarget)targeted;
                itemID = st.ItemID;
                loc = st.Location;
            }
            else
            {
                return false;
            }

            if (!IsFilledBookcase(itemID))
                return false;

            if (from.Map == null || !from.InRange(loc, 2))
            {
                from.SendMessage("You are too far away to examine the books.");
                return true;
            }

            string key = String.Format("{0}_{1}_{2}_{3}", from.Map.MapID, loc.X, loc.Y, loc.Z);

            DateTime nextAvailable;
            if (m_Cooldowns.TryGetValue(key, out nextAvailable) && DateTime.Now < nextAvailable)
            {
                from.SendMessage("You sift through the dusty tomes, but find nothing unusual.");
                return true;
            }

            // Проверка навыка Evaluating Intelligence (нужно хотя бы 40.0+)
            if (from.Skills[SkillName.EvalInt].Value < 40.0)
            {
                from.SendMessage("The arcane notes on these shelves are beyond your understanding.");
                return true;
            }

            from.PlaySound(0x55); // Звук перелистывания страниц

            if (from.CheckSkill(SkillName.EvalInt, 40.0, 90.0) && Utility.RandomDouble() < 0.35)
            {
                Item book = Utility.RandomBool() ? (Item)new RudyomBlackrockNotes() : (Item)new FellowshipRitualTome();
                from.AddToBackpack(book);
                from.SendMessage(0x48, "Hidden behind the old volumes, you discover a secret manuscript!");

                m_Cooldowns[key] = DateTime.Now + TimeSpan.FromHours(2);
            }
            else
            {
                from.SendMessage("You study the shelves carefully, but find only mundane treatises.");
                m_Cooldowns[key] = DateTime.Now + TimeSpan.FromMinutes(15);
            }

            return true;
        }
    }
}
