using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBotSample.Function
{
    internal class Reaction
    {
        public static List<string> PagesDesc = new List<string>();
        public static int PageSelect = 0;
        public static ulong msgID = 0;
        public static DiscordMessage msg = null;

        public static List<DiscordEmbedBuilder> Pages = new List<DiscordEmbedBuilder>
        {

        };
        public static DiscordEmoji forward = DiscordEmoji.FromUnicode("⏩");
        public static DiscordEmoji backward = DiscordEmoji.FromUnicode("⏪");

        public static async Task Reactions(MessageCreateEventArgs @event)
        {
            msg = await @event.Channel.SendMessageAsync(Pages[0]);
            msgID = msg.Id;
            await msg.CreateReactionAsync(backward);
            await msg.CreateReactionAsync(forward);
        }

        public static void SongPlaylist(MessageCreateEventArgs @event, Voice voice)
        {
            Pages.Clear();

            voice.Titles(@event);
            string[] SongNames = voice.getSongTitles().ToArray();

            if (SongNames == null)
            {
                return;
            }

            string PagesName = "";

            for (int i = 0; i < SongNames.Length; i++)
            {
                int count = i + 1;
                PagesName += $"{count}-{SongNames[i]}";
                if (count % 20 == 0)
                {
                    PagesDesc.Add(PagesName);
                    PagesName = "";
                    continue;
                }
            }
            PagesDesc.Add(PagesName);

            for (int p = 0; p < PagesDesc.Count; p++)
            {
                var embedPlaylist = new DiscordEmbedBuilder()
                         .WithTitle("Song list")
                         .WithDescription($"{PagesDesc[p]}")
                         .WithColor(new DiscordColor(255, 0, 0));

                Reaction.Pages.Add(embedPlaylist);
            }
            PagesDesc.Clear();
        }

        public static async Task MessageReactions()
        {
            if (msg == null)
            {
                return;
            }
            await msg.ModifyAsync(x =>
            {
                x.Embed = Pages[PageSelect];
            });
        }
    }
}
