using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBotSample.Function
{
    internal class EmbedPreset
    {
        public static async Task EmbedNowPlaying(MessageCreateEventArgs @event, string Titulo, string VidURL, string Duración, string Thumbnail)
        {
            var DiscordEmbed = new DiscordEmbedBuilder()
                          .WithTitle("Now Playing")
                          .WithDescription($"[{Titulo}]({VidURL})")
                          .AddField("Duration", $"{Duración}")
                          .WithColor(new DiscordColor(255, 0, 0))
                          .WithImageUrl(Thumbnail)
                          .WithFooter($"{@event.Author.Username}'s Request", $"{@event.Author.AvatarUrl}");
            var MSGEmbed = DiscordEmbed.Build();
            await @event.Channel.SendMessageAsync(MSGEmbed);
        }
        public static async Task EmbedLoop(MessageCreateEventArgs @event, string status)
        {
            DiscordEmoji Loop = DiscordEmoji.FromUnicode("🔂");
            var DiscordEmbed = new DiscordEmbedBuilder()
                          .WithTitle($"Loop {Loop}")
                          .WithDescription(status)       
                          .WithColor(new DiscordColor(255, 0, 0))
                          .WithFooter($"{@event.Author.Username}'s Request", $"{@event.Author.AvatarUrl}");

            var MSGEmbed = DiscordEmbed.Build();
            await @event.Channel.SendMessageAsync(MSGEmbed);
        }
        public static async Task EmbedShuffle(MessageCreateEventArgs @event)
        {
            DiscordEmoji Shuffle = DiscordEmoji.FromUnicode("🔀");
            var DiscordEmbed = new DiscordEmbedBuilder()
                          .WithTitle($"Shuffle {Shuffle}")
                          .WithDescription("the playlist has been shuffled")
                          .WithColor(new DiscordColor(255, 0, 0))
                          .WithFooter($"{@event.Author.Username}'s Request", $"{@event.Author.AvatarUrl}");

            var MSGEmbed = DiscordEmbed.Build();
            await @event.Channel.SendMessageAsync(MSGEmbed);
        }
        public static async Task EmbedAdd1(MessageCreateEventArgs @event, string Titulo, string VidURL, string Thumbnail,string TimeUntilItPlays)
        {
            var embedAdd = new DiscordEmbedBuilder()
                              .WithTitle("Added to playlist")
                              .WithDescription($"[{Titulo}]({VidURL})")
                              .AddField("Time until it plays", $"~{TimeUntilItPlays}")
                              .WithColor(new DiscordColor(255, 0, 0))
                              .WithImageUrl(Thumbnail)
                              .WithFooter($"{@event.Author.Username}'s Request", $"{@event.Author.AvatarUrl}");

            var embedmusicadd = embedAdd.Build();
            await @event.Channel.SendMessageAsync(embedmusicadd);

        }
        public static async Task EmbedAddP(MessageCreateEventArgs @event)
        {
            var embedAdd = new DiscordEmbedBuilder()
                               .WithTitle("Playlist Added Successfully")
                               .WithColor(new DiscordColor(255, 0, 0))
                               .WithFooter($"{@event.Author.Username}'s Request", $"{@event.Author.AvatarUrl}");

            var embedmusicadd = embedAdd.Build();
            await @event.Channel.SendMessageAsync(embedmusicadd);
        }
    }
}
