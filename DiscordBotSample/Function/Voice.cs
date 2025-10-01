using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using DSharpPlus.VoiceNext;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;

namespace DiscordBotSample.Function
{
    class Voice
    {
        private static readonly VoiceNextExtension VoiceNextExtension = Program.DClient.UseVoiceNext(new VoiceNextConfiguration()
        {
            AudioFormat = new AudioFormat(sampleRate: 48000, channelCount: 2, voiceApplication: VoiceApplication.Music),
            EnableIncoming = false,
            PacketQueueSize = 500
        });

        private bool repeat;
        private bool waitFor;
        private List<string> songTitles;

        private ILogger logger;
        private VoiceNextConnection connection;
        private PlayingStatus playingStatus;

        private Process ytdlProcess;
        private Process ffmpegProcess;
        public Voice()
        {
            repeat = false;
            waitFor = true;
            playingStatus = new();
            songTitles = [];
        }
        public async Task ConnectAsync(MessageCreateEventArgs @event, string target)
        {
            connection = VoiceNextExtension.GetConnection(@event.Guild);

            if (connection is null)
            {
                if (playingStatus.Queue.Count > 0)
                {
                    playingStatus.NowPlaying.Metadata = null;
                    playingStatus.Queue.Clear();
                }
                // Not Connected
                var member = @event.Guild.GetMemberAsync(@event.Author.Id);

                if (member.Result.VoiceState is null)
                {
                    await @event.Channel.SendMessageAsync("User is not in a voice channel");
                    return;
                }

                var canal = member.Result.VoiceState.Channel;

                connection = await VoiceNextExtension.ConnectAsync(canal);
            }

            logger = Startup.ILoggerFactory.CreateLogger($"{nameof(Voice)} => {@event.Guild.Name}");

            // No url will search on youtube, otherwise will thry the specified service
            if (!target.StartsWith("http"))
            {
                target = $"ytsearch:{target}";
            }

            await SongsData(target, @event);
        }
        public async Task SongsData(string target, MessageCreateEventArgs @event)
        {
            bool IsNotListed = true;
            string PlaylistOption = target.Contains("list") ? "--yes-playlist" : "--no-playlist";

            using var ytdlInfo = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "yt-dlp",
                    Arguments = $@"--dump-json {PlaylistOption} --ignore-no-formats-error -i --parse-metadata "":(?P<formats>)"" --parse-metadata "":(?P<thumbnails>)"" --parse-metadata "":(?P<categories>)"" --parse-metadata "":(?P<tags>)"" --parse-metadata "":(?P<automatic_captions>)"" --parse-metadata "":(?P<subtitles>)"" --parse-metadata "":(?P<requested_formats>)"" ""{target}""",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                }
            };

            ytdlInfo.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                    logger.LogError($"ytdl-info => {ytdlInfo.StartInfo.FileName} {ytdlInfo.StartInfo.Arguments} => {e.Data}");
            };

            ytdlInfo.Exited += (sender, e) =>
            {
                logger.LogTrace("ytdl-info Finished");
            };

            ytdlInfo.Start();
            ytdlInfo.BeginErrorReadLine();

            var queueTitles = playingStatus.Queue.Select(x => x.title).ToHashSet();
            string nowPlayingTitle = playingStatus.NowPlaying.Metadata?.title ?? string.Empty;

            await Task.Run(async () =>
            {
                using StreamReader ConsoleReader = ytdlInfo.StandardOutput;
                string LineRead;

                List<Task> processingTasks = new();

                while ((LineRead = await ConsoleReader.ReadLineAsync()) != null)
                {
                    string lineCopy = LineRead; // Evita problemas con capturas en lambdas

                    if (lineCopy.StartsWith("ERROR") || lineCopy.StartsWith("WARNING"))
                        continue;

                    processingTasks.Add(Task.Run(async () =>
                    {
                        var Metadata = JsonSerializer.Deserialize<Metadata>(lineCopy);
                        if (Metadata == null)
                        {
                            await @event.Channel.SendMessageAsync("Something Went Wrong");
                            return;
                        }

                        if (queueTitles.Contains(Metadata.title) || nowPlayingTitle.Contains(Metadata.title))
                        {
                            await @event.Channel.SendMessageAsync("Song already listed or playing");
                            IsNotListed = false;
                            return;
                        }

                        if (Metadata.title.StartsWith("youtube video"))
                            return;

                        lock (playingStatus.Queue)
                        {
                            playingStatus.Queue.Add(Metadata);
                            queueTitles.Add(Metadata.title);
                        }

                        _ = Task.Run(() => PlaySender(@event));
                    }));
                }
                await Task.WhenAll(processingTasks);
            });

            if (playingStatus.NowPlaying.Metadata != null && IsNotListed)
            {
                if (target.Contains("playlist?") || target.Contains("list"))
                {
                    await EmbedPreset.EmbedAddP(@event);
                    return;
                }

                string TimeUntil = TimeCalc();
                if (playingStatus.Queue.Count > 1 && !TimeUntil.StartsWith("0Horas 0 Minutos 0 Segundos"))
                {
                    await EmbedPreset.EmbedAdd1(@event, playingStatus.Queue.Last().title, playingStatus.Queue.Last().webpage_url, playingStatus.Queue.Last().thumbnail, TimeUntil);
                }
            }
        }
        private async Task PlaySender(MessageCreateEventArgs @event)
        {
            while (playingStatus.Queue.Count > 0 && playingStatus.NowPlaying.Metadata == null)
            {
                playingStatus.NowPlaying.NewData(playingStatus.Queue[0]);
                await EmbedPreset.EmbedNowPlaying(@event, playingStatus.NowPlaying.Metadata.title, playingStatus.NowPlaying.Metadata.webpage_url, playingStatus.NowPlaying.Metadata.duration_string, playingStatus.NowPlaying.Metadata.thumbnail);
                await PlayAsync();

                while (repeat)
                {
                    await PlayAsync();
                }
            }
        }
        private async Task PlayAsync()
        {
            using var ytdlContent = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "yt-dlp",
                    Arguments = $@"--quiet --no-playlist --geo-bypass --force-ipv4 --socket-timeout 5 --format bestaudio ""{playingStatus.NowPlaying.Metadata.webpage_url}"" -o -",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                },
                EnableRaisingEvents = true
            };

            using var ffmpeg = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "ffmpeg",
                    Arguments = "-re -i - -ac 2 -f s16le -ar 48000 -hide_banner pipe:1",
                    RedirectStandardOutput = true,
                    RedirectStandardInput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                },
                EnableRaisingEvents = true
            };


            ffmpeg.ErrorDataReceived += (sender, e) =>
            {
                if (string.IsNullOrWhiteSpace(e.Data)) return;

                if (e.Data.StartsWith("size="))
                {
                    logger.LogInformation($"ffmpeg => {playingStatus.NowPlaying.Metadata?.title} => {e.Data}");

                    string[] info = e.Data.Split(" ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    const string timePattern = "time=";

                    foreach (string entry in info)
                    {
                        if (entry.StartsWith(timePattern))
                        {
                            playingStatus.NowPlaying.TimeElapsed = entry[timePattern.Length..];
                            break;
                        }
                    }
                }
                else
                {
                    logger.LogError($"ffmpeg error: {e.Data}");
                }
            };

            ytdlContent.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                    logger.LogError($"yt-dlp error: {e.Data}");
            };

            ffmpeg.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                    logger.LogError($"ffmpeg error: {e.Data}");
            };

            ytdlContent.Exited += (sender, e) =>
            {
                logger.LogInformation("yt-dlp proceso terminado.");
                if (!ffmpeg.HasExited)
                {
                    ffmpeg.Kill();
                }
            };

            ffmpeg.Exited += (sender, e) =>
            {
                logger.LogInformation("ffmpeg proceso terminado.");
                if (!ytdlContent.HasExited)
                {
                    ytdlContent.Kill();
                }
            };

            try
            {
                ytdlContent.Start();
                ffmpeg.Start();

                ytdlContent.BeginErrorReadLine();
                ffmpeg.BeginErrorReadLine();

                var copyTask = Task.Run(async () =>
                {
                    const int bufferSize = 2048;
                    await ytdlContent.StandardOutput.BaseStream.CopyToAsync(ffmpeg.StandardInput.BaseStream, bufferSize);
                    await ffmpeg.StandardInput.FlushAsync();
                    ffmpeg.StandardInput.Close();
                });

                var txStream = connection.GetTransmitSink();
                await connection.SendSpeakingAsync(true);

                ytdlProcess = Process.GetProcessById(ytdlContent.Id);
                ffmpegProcess = Process.GetProcessById(ffmpeg.Id);

                await Task.WhenAll(
                    ffmpeg.StandardOutput.BaseStream.CopyToAsync(txStream),
                    copyTask
                );

                await txStream.FlushAsync();
                await connection.SendSpeakingAsync(false);
                await connection.WaitForPlaybackFinishAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error en PlayAsync");
            }
            finally
            {
                logger.LogInformation("Finalizando procesos y limpiando recursos.");
                if (!ytdlContent.HasExited) ytdlContent.Kill();
                if (!ffmpeg.HasExited) ffmpeg.Kill();

                ytdlContent.Dispose();
                ffmpeg.Dispose();

                ytdlProcess = null;
                ffmpegProcess = null;

                if (playingStatus.NowPlaying.Metadata != null && !repeat)
                {
                    int songIndex = playingStatus.Queue.FindIndex(x => x.title == playingStatus.NowPlaying.Metadata.title);

                    if (songIndex >= 0)
                    {
                        if (!repeat)
                        {
                            playingStatus.Queue.RemoveAt(songIndex);
                        }
                        else
                        {
                            playingStatus.Queue.Add(playingStatus.Queue[songIndex]);
                            playingStatus.Queue.RemoveAt(songIndex);
                        }
                    }

                    playingStatus.NowPlaying.Metadata = null;
                }
            }
        }
        public async Task DisconnectAsync(MessageCreateEventArgs @event)
        {
            if (connection is null)
            {
                return;
            }

            await @event.Message.RespondAsync("Player disconnected");

            repeat = false;
            waitFor = true;
            playingStatus = new();
            songTitles = [];

            connection.Disconnect();
            ProcessKill();
        }
        public async Task PauseAsync(MessageCreateEventArgs @event)
        {
            if (connection is null)
            {
                return;
            }
            if(ffmpegProcess is null || ytdlProcess is null)
            {
                return;
            }

            ProcessManager.Suspend(ytdlProcess, ffmpegProcess, logger);
            await @event.Message.RespondAsync("Player paused");
            connection.Pause();
        }
        public async Task ResumeAsync(MessageCreateEventArgs @event)
        {
            if (connection is null && connection.IsPlaying)
            {
                return;
            }
            if (ffmpegProcess is null || ytdlProcess is null)
            {
                return;
            }
            ProcessManager.Resume(ytdlProcess, ffmpegProcess, logger);
            await @event.Message.RespondAsync("Player resumed");
            await connection.ResumeAsync();
        }
        public async Task LoopState(MessageCreateEventArgs @event)
        {
            repeat = !repeat;
            if (repeat)
            {
                await EmbedPreset.EmbedLoop(@event, "ON");
                return;
            }
            if (!repeat)
            {
                await EmbedPreset.EmbedLoop(@event, "OFF");
                return;
            }
        }
        public async Task PlaylistShuffle(MessageCreateEventArgs @event)
        {
            var rnd = new Random();

            for (int i = 0; i < playingStatus.Queue.Count; i++)
            {
                playingStatus.Queue = playingStatus.Queue.OrderBy(x => rnd.Next()).ToList();
            }
            await EmbedPreset.EmbedShuffle(@event);
        }
        public async Task PromoteSongAsync(MessageCreateEventArgs @event)
        {
            string[] messageParts = @event.Message.Content.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (messageParts.Length < 2)
            {
                await @event.Channel.SendMessageAsync("Please provide a song name or index.");
                return;
            }

            bool isNumericIndex = int.TryParse(messageParts[1], out int selectedIndex);

            if (isNumericIndex)
            {
                selectedIndex -= 1; // Convert to zero-based index
                if (selectedIndex < 0 || selectedIndex >= playingStatus.Queue.Count)
                {
                    await @event.Channel.SendMessageAsync("Invalid position.");
                    return;
                }

                var songToPromote = playingStatus.Queue[selectedIndex];
                playingStatus.Queue.RemoveAt(selectedIndex);
                playingStatus.Queue.Insert(0, songToPromote);

                await @event.Channel.SendMessageAsync($"Promoted: {songToPromote.title}");
                return;
            }

            // Concatenate the song name from the message
            string searchSongName = string.Join(" ", messageParts.Skip(1)).ToLower();

            // Search parameters
            int minGroupSize = 4;
            List<string> searchSubstrings = new();
            List<int> matchingIndexes = new();

            // Split song name into substrings
            for (int i = 0; i < searchSongName.Length; i += minGroupSize)
            {
                string substring = searchSongName.Substring(i, Math.Min(minGroupSize, searchSongName.Length - i));
                searchSubstrings.Add(substring);
            }

            // Find potential matches in the queue
            foreach (var song in playingStatus.Queue.Select((song, index) => new { song, index }))
            {
                if (song.song.title.ToLower().Contains(searchSubstrings[0]))
                {
                    matchingIndexes.Add(song.index);
                }
            }

            // Refine the matches using all substrings
            matchingIndexes = matchingIndexes
                .Where(index => searchSubstrings.All(sub => playingStatus.Queue[index].title.ToLower().Contains(sub)))
                .ToList();

            // Process search results
            if (matchingIndexes.Count == 1)
            {
                int songIndex = matchingIndexes[0];
                var songToPromote = playingStatus.Queue[songIndex];

                playingStatus.Queue.RemoveAt(songIndex);
                playingStatus.Queue.Insert(0, songToPromote);

                await @event.Channel.SendMessageAsync($"Promoted: {songToPromote.title}");
            }
            else
            {
                string foundSongsMessage = matchingIndexes.Count > 0
                    ? string.Join("\n", matchingIndexes.Select(index => $"Found at {index}: {playingStatus.Queue[index].title}"))
                    : "No matching songs found.";

                await @event.Channel.SendMessageAsync(foundSongsMessage);
            }
        }
        public void ProcessKill()
        {
            if (ffmpegProcess == null || ytdlProcess == null)
            {
                return;
            }
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                Process.Start(new ProcessStartInfo("Taskkill", $"/T /F /PID {ytdlProcess.Id}") { UseShellExecute = false })?.WaitForExit();
            }
            else if (Environment.OSVersion.Platform == PlatformID.Unix)
            {
                Process.Start(new ProcessStartInfo("kill", $"-s SIGINT {ytdlProcess.Id}") { UseShellExecute = false })?.WaitForExit();
            }
            else
            {
                // Unsupported
                throw new Exception("Unsupportet platform (yet)");
            }
            ytdlProcess.Close();
            ffmpegProcess.Close();
            waitFor = false;
        }
        public void Titles(MessageCreateEventArgs @event)
        {
            songTitles.Clear();
            for (int i = 0; i < playingStatus.Queue.Count; i++)
            {
                songTitles.Add($"[{playingStatus.Queue[i].title}]({playingStatus.Queue[i].webpage_url}) \n");
            }
        }
        private string TimeCalc()
        {
            int totalHours = 0, totalMinutes = 0, totalSeconds = 0;

            string[] currentTimeParts = playingStatus.NowPlaying.TimeElapsed.Split(':', StringSplitOptions.RemoveEmptyEntries);
            int.TryParse(currentTimeParts[0], out int elapsedHours);
            int.TryParse(currentTimeParts[1], out int elapsedMinutes);

            string[] secondsParts = currentTimeParts[2].Split('.');
            int.TryParse(secondsParts[0], out int elapsedSeconds);

            for (int i = 0; i < playingStatus.Queue.Count - 1; i++)
            {
                string[] durationParts = playingStatus.Queue[i].duration_string.Split(':', StringSplitOptions.RemoveEmptyEntries);
                int trackHours = 0, trackMinutes = 0, trackSeconds = 0;

                if (durationParts.Length == 3)
                {
                    int.TryParse(durationParts[0], out trackHours);
                    int.TryParse(durationParts[1], out trackMinutes);
                    int.TryParse(durationParts[2], out trackSeconds);
                }
                else if (durationParts.Length == 2)
                {
                    int.TryParse(durationParts[0], out trackMinutes);
                    int.TryParse(durationParts[1], out trackSeconds);
                }
                else if (durationParts.Length == 1)
                {
                    int.TryParse(durationParts[0], out trackSeconds);
                }

                totalHours += trackHours;
                totalMinutes += trackMinutes;
                totalSeconds += trackSeconds;
            }

            totalMinutes += totalSeconds / 60;
            totalSeconds %= 60;
            totalHours += totalMinutes / 60;
            totalMinutes %= 60;

            int remainingHours = totalHours - elapsedHours;
            int remainingMinutes = totalMinutes - elapsedMinutes;
            int remainingSeconds = totalSeconds - elapsedSeconds;

            if (remainingSeconds < 0)
            {
                remainingSeconds += 60;
                remainingMinutes--;
            }
            if (remainingMinutes < 0)
            {
                remainingMinutes += 60;
                remainingHours--;
            }

            return $"{remainingHours} Hours {remainingMinutes} Minutes {remainingSeconds} Seconds";
        }
        public List<string> getSongTitles()
        {
            return songTitles;
        }
        public class PlayingStatus
        {
            public NowPlaying NowPlaying { get; set; } = new NowPlaying();
            public List<Metadata> Queue { get; set; } = new List<Metadata>();
            public int TimeUntilItPlays { get; set; } = new int();
        }
        public class NowPlaying
        {
            public Metadata Metadata { get; set; }
            public string TimeElapsed { get; set; }

            public void NewData(Metadata data)
            {
                TimeElapsed = "00:00:00";
                Metadata = data;
            }
        }
        public class Metadata
        {
            public MessageCreateEventArgs RequestMessage { get; set; }
            public string title { get; set; }
            public string thumbnail { get; set; }
            public string id { get; set; }
            public double duration { get; set; }
            public string duration_string { get; set; }
            public string artist { get; set; }
            public string description { get; set; }
            public string webpage_url { get; set; }
        }
    }
}
