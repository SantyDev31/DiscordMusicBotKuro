using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;

namespace DiscordBotSample.Function
{
    class SaucePixiv
    {
        public static async Task PixivNao(string id, MessageCreateEventArgs @event)
        {
            var json = new WebClient().DownloadString($"https://embed.pixiv.net/oembed.php?url=https%3A%2F%2Fwww.pixiv.net%2Fartworks%2F{id}");
            var PixivData = JsonSerializer.Deserialize<JsonPixiv>(json);

            var embedAutor = new DiscordEmbedBuilder()
                .WithTitle($"{PixivData.title}")
                .WithDescription($"[{PixivData.author_name}]({PixivData.author_url})")
                .AddField($"Full Image",$"[Click here](https://www.pixiv.net/en/artworks/{id})")
                .WithImageUrl($"{PixivData.thumbnail_url}")
                .WithColor(new DiscordColor(255, 0, 0));

            var PixivAu = embedAutor.Build();

            await @event.Channel.SendMessageAsync(PixivAu);
            //https://embed.pixiv.net/oembed_iframe.php?type=illust&id=

        }
        public class JsonPixiv
        {
            public string title { get; set; }
            public string thumbnail_url { get; set; }
            public string author_url { get; set; }
            public string author_name { get; set; }

        }
    }
}
