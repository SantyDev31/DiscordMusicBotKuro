using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBotSample.Function
{
    class Imagenes
    {
        private static readonly HttpClient client = new HttpClient();
        public static async Task<string> PixivUrl(string url)
        {
            int oembed;

            string[] PixivContents;

            string[] PixivJson;

            string AutorLink;

            var Pixiv = await client.GetStringAsync(url);

            PixivContents = Pixiv.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            for (oembed = 180; oembed < PixivContents.Length; oembed++)
            {
                if (PixivContents[oembed].Contains("https://embed.pixiv.net/oembed.php?url"))
                {
                    break;
                }
            }
            //https://embed.pixiv.net/decorate.php?illust_id=88654910&mode=sns-automator

            PixivContents = PixivContents[oembed].Split('"');

            url = await client.GetStringAsync(PixivContents[1]);

            PixivJson = url.Split(',');

            AutorLink = PixivJson[9].ToString();

            PixivContents = AutorLink.Split('"');

            AutorLink = PixivContents[3].Replace(@"\", string.Empty);

            return ("Link del autor " + AutorLink);

        }       
    }    
}
