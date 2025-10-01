using DiscordBotSample.Function;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBotSample.Extensions
{
    public static class StringExtensions
    {
        public static string RemoveSuffix(this string current, string suffix)
        {
            if (current.EndsWith(suffix))
            {
                return current.Substring(0, current.Length - suffix.Length);
            }

            return current;
        }

        private static string[] ExtensionesImagen = new string[]
        {
            ".png",
            ".jpg",
            ".gif",
            ".webp",
        };
        public static bool EsImagen(string cosoImagen)
        {
            cosoImagen = cosoImagen.ToLower();

            for (int i = 0; i < ExtensionesImagen.Length; i++)
            {
                if (cosoImagen.EndsWith(ExtensionesImagen[i]))
                {
                    return true;
                }
                
            }
            return false;
        }

        public static string[] lolRegion = new string[]
        {
            "euw",
            "eune",
            "las",
            "lan",
            "na",
            "oce",
            "ru",
            "br",
            "kr",
            "tr",
            "jp",

        };

        public static string[] RankName = new string[]
        {
            "Iron",
            "Bronze",
            "Silver",
            "Gold",
            "Platinum",
            "Diamond",
            "Master",
            "GrandMaster",
            "Challenger"
         };
    }
}
