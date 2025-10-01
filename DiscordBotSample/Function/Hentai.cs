using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using System.Net.Http;

using HtmlAgilityPack;

namespace DiscordBotSample.Function
{
    internal class Hentai
    {
        public static int Pages;
        public static async Task RhentaiTags(string tags, MessageCreateEventArgs @event)
        {
            var doc = new HtmlWeb();
            var list = new List<NhentaiEntry>();
            var data = await doc.LoadFromWebAsync($"https://nhentai.to/search?q={tags}");
            var group = data.DocumentNode.SelectNodes("/html/body/div[2]/div[2]");
            var MaxPages = data.DocumentNode.SelectNodes("/html/body/div[2]/section[2]/a[8]");

            foreach (var itemsPs in MaxPages)
            {
                var PagesRed = itemsPs.Attributes["href"].Value;
                string[] FullLine = PagesRed.Split('=', StringSplitOptions.RemoveEmptyEntries);
                Pages = Int32.Parse(FullLine[FullLine.Length - 1]);
            }

            Random rnd = new Random();
            int page = rnd.Next(0, Pages);

            var datapage = await doc.LoadFromWebAsync($"https://nhentai.net/search/?q={tags}&page={page}");
            var grouppage = datapage.DocumentNode.SelectNodes("/html/body/div[2]/div[2]");

            foreach (var items in grouppage)
            {
                foreach (var item in items.ChildNodes)
                {
                    // Url
                    var linkItem = item.SelectSingleNode("a[1]");
                    var link = linkItem.Attributes["href"].Value;
                    var thumbnailItem = item.SelectSingleNode("a[1]/img[1]");
                    var thumbnail = thumbnailItem.Attributes["data-src"].Value;
                    list.Add(new NhentaiEntry()
                    {
                        Link = link,
                        ThumbnailUrl = thumbnail,
                        Name = item.InnerText,
                    });
                }
            }
            Random code = new Random();
            int Result = code.Next(0, list.Count);

            var embedHentai = new DiscordEmbedBuilder()
                .WithTitle($"{list[Result].Name}")
                .WithDescription($"[Watch here](https://nhentai.net{list[Result].Link})")
                .WithImageUrl($"{list[Result].ThumbnailUrl}")
                .WithColor(new DiscordColor(255, 0, 0));

            var HentiaE = embedHentai.Build();

            await @event.Channel.SendMessageAsync(HentiaE);
        }

        public class NhentaiEntry
        {
            public string Link { get; set; }
            public string ThumbnailUrl { get; set; }
            public string Name { get; set; }
        }
    }
}
