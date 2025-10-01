using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace DiscordBotSample.Function
{
    internal class JsonConfigs
    {
        static string jsonPath = "config.json";
        public static async Task ChangePrefix(ulong guildID, string newPrefix)
        {
            var json = await File.ReadAllTextAsync(jsonPath);
            var config = JObject.Parse(json);
            var prefixNode = config.SelectToken("BotSettings.Prefix") as JObject;
            if (prefixNode == null)
            {
                prefixNode = new JObject();
                config["BotSettings"]["Prefix"] = prefixNode;
            }
            string serverIdStr = guildID.ToString();
            prefixNode[serverIdStr] = newPrefix;
            string newConfig = config.ToString(Formatting.Indented);
            await File.WriteAllTextAsync(jsonPath, newConfig);
        }
        public static async Task AddPrefix(ulong guildID, string newPrefix)
        {
            var json = await File.ReadAllTextAsync(jsonPath);
            var config = JObject.Parse(json);
            var prefixNode = config.SelectToken("BotSettings.Prefix") as JObject;
            if (prefixNode == null)
            {
                prefixNode = new JObject();
                config["BotSettings"]["Prefix"] = prefixNode;
            }

            string serverIdStr = guildID.ToString();

            if (!prefixNode.ContainsKey(serverIdStr))
            {
                prefixNode[serverIdStr] = newPrefix;
                string newConfig = config.ToString(Formatting.Indented);
                await File.WriteAllTextAsync(jsonPath, newConfig);
            }
        }

        public static async Task AddAvaibleChannels(ulong guildID, string channelName)
        {
            var json = await File.ReadAllTextAsync(jsonPath);
            var config = JObject.Parse(json);

            var channelsNode = config.SelectToken($"BotSettings.ChannelSettings.{guildID}.AvaibleChannels") as JArray;

            if (channelsNode == null)
            {
                channelsNode = new JArray();
                config["BotSettings"]["ChannelSettings"][guildID]["AvaibleChannels"] = channelsNode;
            }

            if (!channelsNode.Contains(channelName))
            {
                channelsNode.Add(channelName);
            }

            string newConfig = config.ToString(Formatting.Indented);
            await File.WriteAllTextAsync(jsonPath, newConfig);
        }

        public static async Task AddMusicChannels(ulong guildID, string channelName)
        {
            var json = await File.ReadAllTextAsync(jsonPath);
            var config = JObject.Parse(json);

            var channelsNode = config.SelectToken($"BotSettings.ChannelSettings.{guildID}.MusicChannels") as JArray;

            if (channelsNode == null)
            {
                channelsNode = new JArray();
                config["BotSettings"]["ChannelSettings"][guildID]["MusicChannels"] = channelsNode;
            }

            if (!channelsNode.Contains(channelName))
            {
                channelsNode.Add(channelName);
            }

            string newConfig = config.ToString(Formatting.Indented);
            await File.WriteAllTextAsync(jsonPath, newConfig);
        }

        public static async Task RemoveAvaibleChannel(ulong guildID, string channelName)
        {
            var json = await File.ReadAllTextAsync(jsonPath);
            var config = JObject.Parse(json);

            var channelsNode = config.SelectToken($"BotSettings.ChannelSettings.{guildID}.AvaibleChannels") as JArray;

            if (channelsNode != null && channelsNode.Contains(channelName))
            {
                channelsNode.Remove(channelName);
                string newConfig = config.ToString(Formatting.Indented);
                await File.WriteAllTextAsync(jsonPath, newConfig);
            }
        }

        public static async Task RemoveMusicChannel(ulong guildID, string channelName)
        {
            var json = await File.ReadAllTextAsync(jsonPath);
            var config = JObject.Parse(json);

            var channelsNode = config.SelectToken($"BotSettings.ChannelSettings.{guildID}.MusicChannels") as JArray;

            if (channelsNode != null && channelsNode.Contains(channelName))
            {
                channelsNode.Remove(channelName);
                string newConfig = config.ToString(Formatting.Indented);
                await File.WriteAllTextAsync(jsonPath, newConfig);
            }
        }
        public static async Task AddChannelSetting(ulong guildID, bool nonAvaibleChannels, List<string> avaibleChannels, List<string> musicChannels)
        {
            var json = await File.ReadAllTextAsync(jsonPath);
            var config = JObject.Parse(json);

            var settingsPath = $"BotSettings.ChannelSettings.{guildID}";
            var settingsNode = config.SelectToken(settingsPath);

            if (settingsNode != null)
            {
                return;
            }
            var newChannelSetting = new JObject
            {
                ["NonAvaibleChannels"] = nonAvaibleChannels,
                ["AvaibleChannels"] = new JArray(avaibleChannels),
                ["MusicChannels"] = new JArray(musicChannels)
            };
            config["BotSettings"]["ChannelSettings"][guildID.ToString()] = newChannelSetting;

            string newConfig = config.ToString(Formatting.Indented);
            await File.WriteAllTextAsync(jsonPath, newConfig);
        }

        public static async Task SetNonAvaibleChannels(ulong guildID, bool newValue)
        {
            var json = await File.ReadAllTextAsync(jsonPath);
            var config = JObject.Parse(json);

            var settingPath = $"BotSettings.ChannelSettings.{guildID}.NonAvaibleChannels";
            var settingNode = config.SelectToken(settingPath);

            if (settingNode != null)
            {
                config.SelectToken(settingPath).Replace(newValue);
            }
            else
            {
                config["BotSettings"]["ChannelSettings"][guildID]["NonAvaibleChannels"] = newValue;
            }
            string newConfig = config.ToString(Formatting.Indented);
            await File.WriteAllTextAsync(jsonPath, newConfig);
        }


        public class JsonSelector
        {
            public BotSettings BotSettings { get; set; }

        }
        public class ChannelSettings
        {
            public string[] AvaibleChannels { get; set; }
            public string[] MusicChannels { get; set; }
        }
        public class BotSettings
        {
            public string Prefix { get; set; }
            public ChannelSettings ChannelSettings { get; set; }
        }
    }
}