using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBotSample.Function
{
    class ProcessManager
    {
        private static readonly bool IsWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        private static readonly bool IsLinux = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);

        [DllImport("ntdll.dll", SetLastError = true)]
        private static extern int NtSuspendProcess(IntPtr processHandle);

        [DllImport("ntdll.dll", SetLastError = true)]
        private static extern int NtResumeProcess(IntPtr processHandle);

        [DllImport("libc.so.6", SetLastError = true)]
        private static extern int kill(int pid, int signal);

        private static readonly int SIGSTOP = 19;
        private static readonly int SIGCONT = 18;

        public static void Suspend(Process ytdlp,Process ffmpeg, ILogger logger)
        {
            try
            {
                if (IsWindows)
                {
                    int result = NtSuspendProcess(ytdlp.Handle);
                    if (result != 0)
                    {
                        throw new Exception($"Error al suspender el proceso {ytdlp.Id} (Código: {result})");
                    }
                    result = NtSuspendProcess(ffmpeg.Handle);
                    if (result != 0)
                    {
                        throw new Exception($"Error al suspender el proceso {ffmpeg.Id} (Código: {result})");
                    }
                    logger.LogTrace($"Process stoped correctly");
                }
                else if (IsLinux)
                {
                    if (kill(ytdlp.Id, SIGSTOP) != 0)
                    {
                        throw new Exception($"Error al suspender el proceso {ytdlp.Id} en Linux.");
                    }
                    if (kill(ffmpeg.Id, SIGSTOP) != 0)
                    {
                        throw new Exception($"Error al suspender el proceso {ffmpeg.Id} en Linux.");
                    }
                    logger.LogTrace($"Process stoped correctly");
                }
                else
                {
                    logger.LogInformation("Unsupportet platform (yet)");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Suspend(): {ex.Message}");
            }
        }
        public static void Resume(Process ytdlp, Process ffmpeg, ILogger logger)
        {
            try
            {
                if (IsWindows)
                {
                    int result = NtResumeProcess(ytdlp.Handle);
                    if (result != 0)
                    {
                        throw new Exception($"Error al reanudar el proceso {ytdlp.Id} (Código: {result})");
                    }
                    result = NtResumeProcess(ffmpeg.Handle);
                    if (result != 0)
                    {
                        throw new Exception($"Error al reanudar el proceso {ffmpeg.Id} (Código: {result})");
                    }
                    logger.LogTrace($"Process resumed correctly");
                }
                else if (IsLinux)
                {
                    if (kill(ytdlp.Id, SIGCONT) != 0)
                    {
                        throw new Exception($"Error al reanudar el proceso {ytdlp.Id} en Linux.");
                    }
                    if (kill(ffmpeg.Id, SIGCONT) != 0)
                    {
                        throw new Exception($"Error al reanudar el proceso {ffmpeg.Id} en Linux.");
                    }
                    logger.LogTrace($"Process resumed correctly");
                }
                else
                {
                    Console.WriteLine("Sistema operativo no soportado.");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Resume(): {ex.Message}");
            }
        }

    }
}
