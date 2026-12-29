using System;
using Server;
using Server.Commands;
using Server.Custom.ChampionLore;

namespace Server.Commands
{
    public class GenChampionLoreSpawn
    {
        public static void Initialize()
        {
            CommandSystem.Register("GenChampionLore", AccessLevel.Administrator, new CommandEventHandler(GenChampionLore_OnCommand));
        }

        [Usage("GenChampionLore")]
        [Description("Rebuilds the 18 champion clue sites, 11 wandering-altar clue sites, 4 Going Gumshoe basements, 11 mini-dungeons and archive books in Felucca.")]
        public static void GenChampionLore_OnCommand(CommandEventArgs e)
        {
            if (!Core.UOTD)
                e.Mobile.SendMessage(0x22, "Warning: ChampionLoreQuest is intended for the Third Dawn era.");

            ChampionLoreQuestSystem.RegenerateWorld();

            e.Mobile.SendMessage(0x35, "ChampionLoreQuest generated in Felucca: 18 champion sites, 11 wandering-altar sites, 29 trapdoors, 4 Going Gumshoe basements, 11 mini-dungeons, 15 hidden caches and 2 archive books.");
        }
    }
}
