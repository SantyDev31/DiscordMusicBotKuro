using DiscordBotSample.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBotSample.Function
{
    class LeagueCosa
    {
        private static readonly HttpClient client = new HttpClient();
      
        public static bool LoLRegion(string lolregion)
        {
            lolregion = lolregion.ToLower();

            for (int e = 0; e < StringExtensions.lolRegion.Length; e++)
            {
                if (lolregion == StringExtensions.lolRegion[e])
                {
                    return true;
                }
            }

            return false;

        }
        private static string HtmlPage;
        private static string Meta;
        private static string rt;

        public static async Task<string> LoLrank(string lolrank)
        {

            var realdata = lolrank.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (LeagueCosa.LoLRegion(realdata[0]))
            {
                string Invocador = "";
                string Server = realdata[0];

                if (realdata.Length > 1)
                {
                    Invocador = realdata[1];

                    for (int u = 2; u < realdata.Length; u++)
                    {
                        Invocador = Invocador + " " + realdata[u];
                    }
                }
            //https://euw.op.gg/summoners/euw/hide%20on%20bush
                HtmlPage = await client.GetStringAsync($"https://{realdata[0]}.op.gg/summoners/{realdata[0]}/{Invocador}");
                string[] wea = HtmlPage.Split('<', '>', StringSplitOptions.RemoveEmptyEntries);

                for (int p = 0; p < wea.Length; p++)
                {
                    if (wea[p].Contains("Lose") && wea[p].Contains("Win"))
                    {
                        Meta = wea[p];

                        string[] DataI = Meta.Split('/', StringSplitOptions.RemoveEmptyEntries);
                        //0Win 0Lose Win Rate 0%
                        //1Win 2Lose Win Rate 33%
                        for (int j = 0; j < DataI.Length; j++)
                        {
                            if (StringExtensions.RankName.Any(item => DataI.Contains(item)))
                            {
                                rt = DataI[j];                               
                            }
                            if (DataI[j].Contains("Win") && DataI[j].Contains("Lose"))
                            {
                                rt += $" {DataI[j]}";
                                break;
                            }
                        }
                        break;
                    }
                }
                if(rt != null)
                {
                    return rt;
                }
                return "No se encontro al Invocador";
            }
            return "No se encontra al Invocador en esa region";
        }
    }
}
