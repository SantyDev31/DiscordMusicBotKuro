using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBotSample
{
    public class AppSettings
    {
        public BotSettings BotSettings { get; set; }
        public TwitchSettings Twitch { get; set; }
    }

    public class BotSettings
    {
        public string Token { get; set; }
        public Dictionary<ulong, string> Prefix { get; set; }
        public Dictionary<ulong, ChannelSettings> ChannelSettings { get; set; }
    }

    public class ChannelSettings
    {
        public bool NonAvaibleChannels { get; set; }
        public List<string> AvaibleChannels { get; set; } = new();
        public List<string> MusicChannels { get; set; } = new();
    }

    public class TwitchSettings
    {
        public string Bearer { get; set; }
    }
}
        



