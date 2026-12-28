using System;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.AvatarRitual
{
    public class AvatarRitualLootHook
    {
        public static void OnCreatureDeath(BaseCreature bc, Container corpse)
        {
            if (bc == null || corpse == null || bc.Summoned || bc.Controlled)
                return;

            // Не даём реагентам падать с самого финального босса ритуала
            if (bc is GuardianAvatarBoss)
                return;

            string typeName = bc.GetType().Name;

            switch (typeName)
            {
                case "Balron":
                    // Кости демона (1-3 шт.) с шансом 40%
                    if (Utility.RandomDouble() < 0.40)
                        corpse.DropItem(new DaemonBone(Utility.RandomMinMax(1, 3)));

                    // Осколок Чёрного Камня с шансом 15%
                    if (Utility.RandomDouble() < 0.15)
                        corpse.DropItem(new BlackrockShard());
                    break;

                case "LichLord":
                    // Древний череп с шансом 25%
                    if (Utility.RandomDouble() < 0.25)
                        corpse.DropItem(new RitualSkull());

                    // Осколок Чёрного Камня с шансом 10%
                    if (Utility.RandomDouble() < 0.10)
                        corpse.DropItem(new BlackrockShard());
                    break;

                case "AncientWyrm":
                    // Сердце Древнего Вирма с шансом 35%
                    if (Utility.RandomDouble() < 0.35)
                        corpse.DropItem(new WyrmsHeart());
                    break;

                case "Reaper":
                case "Corpser":
                    // Гриб Палача с шансом 20%
                    if (Utility.RandomDouble() < 0.20)
                        corpse.DropItem(new ExecutionersCap());
                    break;
            }
        }
    }
}
