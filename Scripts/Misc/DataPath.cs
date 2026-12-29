using System;
using System.IO;
using Microsoft.Win32;

namespace Server.Misc
{
    public class DataPath
    {
        /* If you have not installed Ultima Online,
		 * or wish the server to use a separate set of datafiles,
		 * change the 'CustomPath' value.
		 * Example:
		 *  private static string CustomPath = @"C:\Program Files\Ultima Online";
		 */
        private static string CustomPath = null;

        /* The following is a list of files which a required for proper execution:
		 *
		 * Multi.idx
		 * Multi.mul
		 * VerData.mul
		 * TileData.mul
		 * Map*.mul or Map*LegacyMUL.uop
		 * StaIdx*.mul
		 * Statics*.mul
		 * MapDif*.mul
		 * MapDifL*.mul
		 * StaDif*.mul
		 * StaDifL*.mul
		 * StaDifI*.mul
		 */

        [CallPriority( Int32.MinValue + 1 )]
        public static void Configure()
        {
            string cfgPath = ReadCustomPathFromConfig(Path.Combine(Core.BaseDirectory, "Config", "DataPath.cfg"));
            if (!String.IsNullOrEmpty(cfgPath))
                CustomPath = cfgPath;

            if (CustomPath != null)
                Core.DataDirectories.Add(CustomPath);

            if (Core.DataDirectories.Count == 0 && !Core.Service)
            {
                Console.WriteLine("Enter the Ultima Online directory:");
                Console.Write("> ");

                Core.DataDirectories.Add(Console.ReadLine());
            }

            Console.WriteLine("DataPath: {0}", String.Join(", ", Core.DataDirectories.ToArray()));

        }

        private static string ReadCustomPathFromConfig(string filePath)
        {
            if (!File.Exists(filePath))
                return null;

            foreach (string rawLine in File.ReadAllLines(filePath))
            {
                string line = rawLine.Trim();
                if (line.StartsWith("CustomPath=", StringComparison.OrdinalIgnoreCase))
                    return line.Substring("CustomPath=".Length).Trim().Trim('"');
            }
            return null;
        }
    }
}
