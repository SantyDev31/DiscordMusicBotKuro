using DiscordBotSample.Extensions;
using DiscordBotSample.Function;
using DSharpPlus;
using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using DSharpPlus.EventArgs;
using DSharpPlus.Entities;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace DiscordBotSample
{
    public class Program
    {
        private static Random rnd = new Random();
        public static Dictionary<ulong, string> Prefixs;
        private static BotSettings discordSettings;
        private static Dictionary<ulong, Voice> voiceServers = new();
        public static DiscordClient DClient { get; private set; }
        public static async Task Main()
        {
            discordSettings = Startup.AppSettings.BotSettings;
            Prefixs = discordSettings.Prefix;

            try
            {
                DClient = new DiscordClient(new DiscordConfiguration()
                {
                    Intents = DiscordIntents.All,
                    Token = discordSettings.Token,
                    TokenType = TokenType.Bot,
                    AutoReconnect = true,
                    LoggerFactory = Startup.ILoggerFactory,
                });
                await DClient.ConnectAsync();
                Console.WriteLine("Conexion correcta");
            } 
            catch (DSharpPlus.Exceptions.UnauthorizedException)
            {
                Console.WriteLine("ERROR: The token is not valid");
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR: The token is not valid");
                return;
            }


            // Hide this so other parts of the program can't see it
            discordSettings.Token = null;

            DClient.MessageReactionAdded += async (DiscordClient sender, MessageReactionAddEventArgs @react) =>
            {
                if (@react.User == null || @react.Message.Author == null)
                {
                    return;
                }
                if (@react.User.IsBot || !@react.Message.Author.IsBot)
                {
                    return;
                }
                if (@react.Emoji == DiscordEmoji.FromUnicode("⏩") && Reaction.PageSelect < Reaction.Pages.Count - 1)
                {
                    if (Reaction.msgID == @react.Message.Id)
                    {
                        Reaction.PageSelect++;
                        await Reaction.MessageReactions();
                    }
                    return;
                }
                if (@react.Emoji == DiscordEmoji.FromUnicode("⏪") && Reaction.PageSelect != 0)
                {
                    if (Reaction.msgID == @react.Message.Id)
                    {
                        Reaction.PageSelect--;
                        await Reaction.MessageReactions();
                    }
                    return;
                }
            };

            DClient.MessageCreated += async (DiscordClient sender, MessageCreateEventArgs @event) =>
            {
                ulong guildKey = @event.Guild.Id;
                string dochi = @event.Message.Content.ToLower();


                // No Contestar Mensajes de otros bots
                if (@event.Author.IsBot)
                {
                    return;
                }

                await Prefix(guildKey);
                await ChannelSetting(guildKey);

                if (@event.Guild.Owner == @event.Author)
                {
                    _ = Task.Run(() => AdminCommand(@event, dochi));
                }

                //limite para los canales en los que puede hablar el bot
                if (discordSettings.ChannelSettings[guildKey].NonAvaibleChannels)
                {
                    if (discordSettings.ChannelSettings[guildKey].AvaibleChannels != null && discordSettings.ChannelSettings[guildKey].AvaibleChannels.Any(item => item == @event.Channel.Name))
                    {
                        if (dochi.StartsWith(Prefixs[guildKey]))
                        {
                            // Refixed Command Processing here
                            await ProcessPrefixedCommand(@event, Prefixs[guildKey], guildKey, dochi);
                        }
                        else
                        {
                            // Unprefixed Command Processing here
                            await ProcessUnPrefixedCommand(@event, dochi);
                        }
                        return;
                    }

                    if (discordSettings.ChannelSettings[guildKey].MusicChannels != null && discordSettings.ChannelSettings[guildKey].MusicChannels.Any(item => item == @event.Channel.Name))
                    {
                        if (dochi.StartsWith(Prefixs[guildKey]))
                        {
                            // Refixed Command Processing here
                            await ProcessMusicCommand(@event, Prefixs[guildKey], guildKey, dochi);
                        }
                        return;
                    }

                    return;
                }

                if (dochi.StartsWith(Prefixs[guildKey]))
                {
                    // Refixed Command Processing here
                    await ProcessPrefixedCommand(@event, Prefixs[guildKey], guildKey, dochi);
                    await ProcessMusicCommand(@event, Prefixs[guildKey], guildKey, dochi);
                }
                else
                {
                    // Unprefixed Command Processing here
                    await ProcessUnPrefixedCommand(@event, dochi);
                }
            };

            Console.CancelKeyPress += async (object sender, ConsoleCancelEventArgs @event) =>
            {
                @event.Cancel = true;
                await DClient.DisconnectAsync();
                Environment.Exit(0);
            };

            await Task.Delay(-1);
        }

        public static async Task ProcessPrefixedCommand(MessageCreateEventArgs @event, string prefix, ulong guildKey, string command)
        {
            #region Basic

            if (command.StartsWith($"{prefix}test"))
            {
                await @event.Channel.SendMessageAsync("This is a command test");
            }
            if (command.StartsWith($"{prefix}gm"))
            {
                var NoEspaces = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string msg = "";
                ulong GID = ulong.Parse(NoEspaces[1]);
                ulong CID = ulong.Parse(NoEspaces[2]);

                for (int i = 3; i < NoEspaces.Length; i++)
                {
                    msg = $"{msg} {NoEspaces[i]}";
                }

                var guild = DClient.Guilds.Values;
                var canal = guild.First(c => c.Id == GID).GetChannel(CID);

                var SendMSG = await new DiscordMessageBuilder()
                .WithContent(msg)
                .SendAsync(canal);
            }
            if (command.StartsWith($"{prefix}ruleta"))
            {
                var NoEspaces = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var Options = NoEspaces[1].Split('/', StringSplitOptions.RemoveEmptyEntries);
                int Selected = rnd.Next(0, Options.Length - 1);

                await @event.Channel.SendMessageAsync($"La opción ganadora es: {Options[Selected]}");
                return;
            }

            if (command.StartsWith($"{prefix}h"))
            {
                HttpClient MangaR = new HttpClient();

                if (command.Contains("random"))
                {
                    var urlcode = await MangaR.GetAsync($"https://nhentai.to/random/");
                    MangaR.Dispose();


                    if (!urlcode.RequestMessage.RequestUri.AbsolutePath.StartsWith("/g"))
                    {
                        await @event.Channel.SendMessageAsync("Debido a mi estupidez esto puede llegar a fallar :p");
                    }
                    string rndcode = urlcode.RequestMessage.RequestUri.AbsolutePath;
                    await @event.Channel.SendMessageAsync($"https://nhentai.net{rndcode}");

                }
                if (command.Contains("tags"))
                {
                    string realtags;

                    _ = Task.Run(async () =>
                    {
                        string[] tags = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        realtags = tags[2];
                        if (tags.Length > 3)
                        {
                            for (int r = 3; r < tags.Length; r++)
                            {
                                realtags = $"{realtags}+{tags[r]}";
                            }
                        }

                        await Hentai.RhentaiTags(realtags, @event);
                    });
                }
            }

            #endregion Basic

            #region League

            if (command.StartsWith($"{prefix}rank"))
            {
                string data = @event.Message.Content.Remove(0, 5);
                string rangoreal = await LeagueCosa.LoLrank(data);

                //return "No se encontro al Invocador";
                //return "No se encontra al Invocador en esa region";

                await @event.Channel.SendMessageAsync(rangoreal);

            }

            #endregion League

            #region Images

            if (command.StartsWith($"{prefix}autor"))
            {
                if (!(@event.Message.Attachments.Count > 0))
                {
                    return;
                }

                for (int b = 0; b < @event.Message.Attachments.Count; b++)
                {
                    if (@event.Message.Attachments[b].FileName.StartsWith("illust"))
                    {

                        string Id = @event.Message.Attachments[b].FileName.Remove(0, 7);
                        Id = Id.Remove(8);
                        await SaucePixiv.PixivNao(Id, @event);

                    }
                }
            }

            if (command.StartsWith($"{prefix}sauce"))
            {
                if (!(@event.Message.Attachments.Count > 0))
                {
                    return;
                }

                for (int b = 0; b < @event.Message.Attachments.Count; b++)
                {
                    if (StringExtensions.EsImagen(@event.Message.Attachments[b].FileName))
                    {
                        //var coso = new SaucenaoApi.Saucenao()

                        //string url = @event.Message.Attachments[b].Url.ToString();
                        //string ApiKey = Startup.AppSettings.SauceNaoSettings.ApiKey;
                        //await Sauce.SauceNao(url, ApiKey);
                    }
                }
            }

            #endregion Images

        }

        public static async Task ProcessMusicCommand(MessageCreateEventArgs @event, string prefix, ulong guildKey, string command)
        {
            if (command.StartsWith($"{prefix}play"))
            {
                VoiceServer(@event);

                _ = Task.Run(async () =>
                {
                    var msg = @event.Message.Content[$"{prefix}play".Length..].Trim();

                    if (string.IsNullOrEmpty(msg))
                    {
                        return;
                    }

                    await voiceServers[guildKey].ConnectAsync(@event, msg);
                });
                return;
            }

            if (command.StartsWith($"{prefix}loop"))
            {
                VoiceServer(@event);
                await voiceServers[guildKey].LoopState(@event);
                return;
            }

            if (command.StartsWith($"{prefix}pause"))
            {
                VoiceServer(@event);
                await voiceServers[guildKey].PauseAsync(@event);
                return;
            }

            if (command.StartsWith($"{prefix}skip"))
            {
                VoiceServer(@event);
                voiceServers[guildKey].ProcessKill();
            }
            if (command.StartsWith($"{prefix}promote"))
            {
                VoiceServer(@event);
                await voiceServers[guildKey].PromoteSongAsync(@event);
            }

            if (command.StartsWith($"{prefix}resume"))
            {
                VoiceServer(@event);
                await voiceServers[guildKey].ResumeAsync(@event);
                return;
            }
            if (command.StartsWith($"{prefix}shuffle"))
            {
                VoiceServer(@event);
                await voiceServers[guildKey].PlaylistShuffle(@event);
                return;
            }

            if (command.StartsWith($"{prefix}stop"))
            {
                VoiceServer(@event);
                await voiceServers[guildKey].DisconnectAsync(@event);
                return;
            }
            if (command.StartsWith($"{prefix}songlist"))
            {
                VoiceServer(@event);
                Reaction.SongPlaylist(@event, voiceServers[guildKey]);
                await Reaction.Reactions(@event);
            }
            if (command.StartsWith($"{prefix}plrepeat"))
            {
                VoiceServer(@event);
                await voiceServers[guildKey].LoopState(@event);
                return;
            }

        }
        private static void VoiceServer(MessageCreateEventArgs @event)
        {
            if (voiceServers.ContainsKey(@event.Guild.Id))
            {
                return;
            }
            voiceServers.Add(@event.Guild.Id, new Voice());
        }

        private static async Task Prefix(ulong id)
        {
            if (Prefixs.ContainsKey(id))
            {
                return;
            }
            await JsonConfigs.AddPrefix(id, "!");
            Prefixs.Add(id, "!");
        }
        private static async Task ChannelSetting(ulong id)
        {
            if (discordSettings.ChannelSettings.ContainsKey(id))
            {
                return;
            }
            ChannelSettings channelSettings = new ChannelSettings();
            channelSettings.NonAvaibleChannels = false;
            channelSettings.MusicChannels = new List<string>();
            channelSettings.AvaibleChannels = new List<string>();
            await JsonConfigs.AddChannelSetting(id, channelSettings.NonAvaibleChannels, channelSettings.AvaibleChannels, channelSettings.MusicChannels);
            discordSettings.ChannelSettings.Add(id, channelSettings);
        }

        public static async Task AdminCommand(MessageCreateEventArgs @event, string command)
        {
            if (@event.Message.Content.StartsWith("SetPrefix"))
            {
                if (@event.Guild.Owner != @event.Author)
                {
                    await @event.Channel.SendMessageAsync("This commands can only be used by the owner");
                    return;
                }

                string[] MiddleMan = @event.Message.Content.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                string NewPrefix = MiddleMan[MiddleMan.Length - 1];

                Regex rgx = new Regex(@"^[a-zA-Z0-9]*$");

                if (rgx.IsMatch(NewPrefix))
                {
                    await @event.Channel.SendMessageAsync("Please use a valid prefix");
                    return;
                }

                await JsonConfigs.ChangePrefix(@event.Guild.Id, NewPrefix);
                Prefixs[@event.Guild.Id] = NewPrefix;

                return;
            }

            if (@event.Message.Content.StartsWith("AddMusicChannel"))
            {
                if (@event.Guild.Owner != @event.Author)
                {
                    await @event.Channel.SendMessageAsync("This commands can only be used by the owner");
                    return;
                }

                await JsonConfigs.AddMusicChannels(@event.Guild.Id, @event.Channel.Name);
                discordSettings.ChannelSettings[@event.Guild.Id].MusicChannels.Add(@event.Channel.Name);
                return;
            }

            if (@event.Message.Content.StartsWith("AddBotChannel"))
            {
                if (@event.Guild.Owner != @event.Author)
                {
                    await @event.Channel.SendMessageAsync("This commands can only be used by the owner");
                    return;
                }

                await JsonConfigs.AddAvaibleChannels(@event.Guild.Id, @event.Channel.Name);
                discordSettings.ChannelSettings[@event.Guild.Id].AvaibleChannels.Add(@event.Channel.Name);
                return;
            }

            if (@event.Message.Content.StartsWith("DelMusicChannel"))
            {
                if (@event.Guild.Owner != @event.Author)
                {
                    await @event.Channel.SendMessageAsync("This commands can only be used by the owner");
                    return;
                }

                await JsonConfigs.RemoveMusicChannel(@event.Guild.Id, @event.Channel.Name);
                if (discordSettings.ChannelSettings[@event.Guild.Id].MusicChannels.Any(item => item == @event.Channel.Name))
                {
                    discordSettings.ChannelSettings[@event.Guild.Id].MusicChannels.Remove(@event.Channel.Name);
                }
                return;
            }

            if (@event.Message.Content.StartsWith("DelBotChannel"))
            {
                if (@event.Guild.Owner != @event.Author)
                {
                    await @event.Channel.SendMessageAsync("This commands can only be used by the owner");
                    return;
                }

                await JsonConfigs.RemoveAvaibleChannel(@event.Guild.Id, @event.Channel.Name);
                if (discordSettings.ChannelSettings[@event.Guild.Id].AvaibleChannels.Any(item => item == @event.Channel.Name))
                {
                    discordSettings.ChannelSettings[@event.Guild.Id].AvaibleChannels.Remove(@event.Channel.Name);
                }
                return;
            }

            if (@event.Message.Content.StartsWith("LimitBot"))
            {
                if (@event.Guild.Owner != @event.Author)
                {
                    await @event.Channel.SendMessageAsync("This commands can only be used by the owner");
                    return;
                }

                await JsonConfigs.SetNonAvaibleChannels(@event.Guild.Id, true);
                discordSettings.ChannelSettings[@event.Guild.Id].NonAvaibleChannels = true;
                return;
            }

            if (@event.Message.Content.StartsWith("UnlimitBot"))
            {
                if (@event.Guild.Owner != @event.Author)
                {
                    await @event.Channel.SendMessageAsync("This commands can only be used by the owner");
                    return;
                }

                await JsonConfigs.SetNonAvaibleChannels(@event.Guild.Id, false);
                discordSettings.ChannelSettings[@event.Guild.Id].NonAvaibleChannels = false;
                return;
            }
        }
        public static async Task ProcessUnPrefixedCommand(MessageCreateEventArgs @event, string command)
        {
            #region Silly Things
            if (AD.Any(item => item == command))
            {
                await @event.Channel.SendMessageAsync("https://cdn.discordapp.com/attachments/550354371548938254/829353597413097543/IMG_20210322_162443.png");
            }
            if (@event.Message.Content.StartsWith("Me declaro inocente"))
            {
                await @event.Channel.SendMessageAsync($"Como representante de aquí mi cliente {@event.Author.Username}");
                await @event.Channel.SendMessageAsync("Declaro a mi representado como inocente de cualquier delito que se le haya atribuido");
            }
            #endregion
        }

        private static readonly string[] AD = [
            "dochi",
            "docci",
        ];
    }
}
//(!discordSettings.ChannelSettings.AvaibleChannels.Any(item => item == @event.Channel.Name))
