using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OBS_Sport_Replay_Controller
{
    public sealed class ThumbnailService
    {
        private const int CacheVersion = 1;
        private const int CacheCapacity = 50;
        private const int MaximumImageBytes = 2 * 1024 * 1024;
        private const int MaximumProbeBytes = 64 * 1024;
        private const int MaximumErrorBytes = 32 * 1024;
        private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan ExtractionTimeout = TimeSpan.FromSeconds(30);
        private static readonly double[] Positions = [0.25, 0.50, 0.75];
        private static readonly SemaphoreSlim OperationLock = new(1, 1);
        private readonly string cacheDirectory;
        private readonly string toolsDirectory;

        public ThumbnailService()
            : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "OBS Sport Replay Controller", "thumbnail-cache"), Path.Combine(AppContext.BaseDirectory, "tools"))
        {
        }

        internal ThumbnailService(string cacheDirectory, string toolsDirectory)
        {
            this.cacheDirectory = cacheDirectory;
            this.toolsDirectory = toolsDirectory;
        }

        public async Task<IReadOnlyList<byte[]>> GetThumbnailsAsync(string videoPath, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(videoPath);
            string fullPath = Path.GetFullPath(videoPath);

            await OperationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                SourceMetadata source = ReadSourceMetadata(fullPath);
                string key = CreateCacheKey(fullPath, source);
                string entryPath = Path.Combine(cacheDirectory, key);
                byte[][]? cached = await TryReadCacheAsync(entryPath, cancellationToken).ConfigureAwait(false);
                if (cached != null)
                {
                    EnsureSourceUnchanged(fullPath, source);
                    Directory.SetLastWriteTimeUtc(entryPath, DateTime.UtcNow);
                    return cached;
                }

                double duration = await GetDurationAsync(fullPath, cancellationToken).ConfigureAwait(false);
                byte[][] thumbnails = new byte[Positions.Length][];
                for (int i = 0; i < Positions.Length; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    thumbnails[i] = await ExtractAsync(fullPath, duration * Positions[i], cancellationToken).ConfigureAwait(false);
                    ValidateJpeg(thumbnails[i]);
                }

                await WriteCacheAsync(entryPath, fullPath, source, thumbnails, cancellationToken).ConfigureAwait(false);
                return thumbnails;
            }
            finally
            {
                OperationLock.Release();
            }
        }

        private static SourceMetadata ReadSourceMetadata(string path)
        {
            FileInfo file = new(path);
            if (!file.Exists)
            {
                throw new FileNotFoundException("The replay file does not exist or is inaccessible.", path);
            }
            if (file.Length <= 0)
            {
                throw new InvalidDataException("The replay file is empty.");
            }
            return new SourceMetadata(file.Length, file.LastWriteTimeUtc.Ticks);
        }

        private static void EnsureSourceUnchanged(string path, SourceMetadata expected)
        {
            if (ReadSourceMetadata(path) != expected)
            {
                throw new IOException("The replay file changed while its thumbnails were being generated.");
            }
        }

        private static string CreateCacheKey(string path, SourceMetadata source)
        {
            string identity = string.Create(CultureInfo.InvariantCulture,
                $"{CacheVersion}\n{path.ToUpperInvariant()}\n{source.Length}\n{source.LastWriteTicks}");
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        }

        private async Task<double> GetDurationAsync(string path, CancellationToken cancellationToken)
        {
            string[] arguments = ["-v", "error", "-select_streams", "v:0", "-show_entries",
                "stream=duration:format=duration", "-of", "json", path];
            byte[] output = await RunProcessAsync("ffprobe.exe", arguments, MaximumProbeBytes, ProbeTimeout, cancellationToken).ConfigureAwait(false);
            try
            {
                using JsonDocument document = JsonDocument.Parse(output);
                JsonElement root = document.RootElement;
                if (!root.TryGetProperty("streams", out JsonElement streams) ||
                    streams.ValueKind != JsonValueKind.Array || streams.GetArrayLength() == 0)
                {
                    throw new InvalidDataException("The replay does not contain a video stream.");
                }
                if (TryReadDuration(streams[0], out double duration) ||
                    (root.TryGetProperty("format", out JsonElement format) && TryReadDuration(format, out duration)))
                {
                    return duration;
                }
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException("ffprobe returned invalid metadata.", exception);
            }
            throw new InvalidDataException("The replay has no valid video duration.");
        }

        private static bool TryReadDuration(JsonElement element, out double duration)
        {
            duration = 0;
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("duration", out JsonElement value))
            {
                return false;
            }
            string? text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out duration) &&
                double.IsFinite(duration) && duration > 0;
        }

        private Task<byte[]> ExtractAsync(string path, double seconds, CancellationToken cancellationToken)
        {
            string[] arguments = ["-hide_banner", "-loglevel", "error", "-nostdin", "-filter_threads", "1",
                "-ss", seconds.ToString("0.#########", CultureInfo.InvariantCulture), "-threads", "2", "-i", path,
                "-map", "0:v:0", "-an", "-sn", "-dn", "-frames:v", "1", "-vf",
                "scale=160:90:force_original_aspect_ratio=decrease", "-c:v", "mjpeg", "-threads:v", "1",
                "-q:v", "4", "-f", "image2pipe", "pipe:1"];
            return RunProcessAsync("ffmpeg.exe", arguments, MaximumImageBytes, ExtractionTimeout, cancellationToken);
        }

        private async Task<byte[]> RunProcessAsync(string executable, string[] arguments, int outputLimit,
            TimeSpan timeout, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string executablePath = Path.Combine(toolsDirectory, executable);
            ProcessStartInfo startInfo = new(executablePath)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using Process process = new() { StartInfo = startInfo };
            try
            {
                if (!process.Start())
                {
                    throw new IOException($"Could not start {executable}.");
                }
            }
            catch (Win32Exception exception)
            {
                throw new IOException($"Could not start {executable} at '{executablePath}'.", exception);
            }

            using CancellationTokenSource timeoutSource = new(timeout);
            using CancellationTokenSource operation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
            try
            {
                try
                {
                    process.PriorityClass = ProcessPriorityClass.BelowNormal;
                }
                catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
                {
                    if (!process.HasExited)
                    {
                        throw new IOException($"Could not set the priority of {executable}.", exception);
                    }
                }

                Task<byte[]> outputTask = ReadBoundedAsync(process.StandardOutput.BaseStream, outputLimit, false, operation);
                Task<byte[]> errorTask = ReadBoundedAsync(process.StandardError.BaseStream, MaximumErrorBytes, true, operation);
                Task exitTask = process.WaitForExitAsync(operation.Token);
                try
                {
                    Task allTasks = Task.WhenAll(outputTask, errorTask, exitTask);
                    Task cancellation = Task.Delay(Timeout.InfiniteTimeSpan, operation.Token);
                    if (await Task.WhenAny(allTasks, cancellation).ConfigureAwait(false) != allTasks)
                    {
                        TerminateProcess(process);
                    }
                    await allTasks.ConfigureAwait(false);
                    cancellationToken.ThrowIfCancellationRequested();
                }
                catch (OperationCanceledException) when (timeoutSource.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                {
                    throw new TimeoutException($"{executable} timed out after {timeout.TotalSeconds} seconds.");
                }
                if (process.ExitCode != 0)
                {
                    string error = Encoding.UTF8.GetString(errorTask.Result).Trim();
                    throw new InvalidDataException($"{executable} exited with code {process.ExitCode}: {error}");
                }
                return outputTask.Result;
            }
            finally
            {
                TerminateProcess(process);
                await process.WaitForExitAsync().ConfigureAwait(false);
            }
        }

        private static void TerminateProcess(Process process)
        {
            if (!process.HasExited)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException) when (process.HasExited)
                {
                }
            }
        }

        private static async Task<byte[]> ReadBoundedAsync(Stream stream, int limit, bool truncate, CancellationTokenSource operation)
        {
            try
            {
                using MemoryStream result = new();
                byte[] buffer = new byte[8192];
                int count;
                while ((count = await stream.ReadAsync(buffer, operation.Token).ConfigureAwait(false)) != 0)
                {
                    int remaining = limit - (int)result.Length;
                    if (!truncate && count > remaining)
                    {
                        throw new InvalidDataException("The external process produced too much output.");
                    }
                    if (remaining > 0)
                    {
                        result.Write(buffer, 0, Math.Min(count, remaining));
                    }
                }
                return result.ToArray();
            }
            catch
            {
                operation.Cancel();
                throw;
            }
        }

        private static async Task<byte[][]?> TryReadCacheAsync(string entryPath, CancellationToken cancellationToken)
        {
            if (!Directory.Exists(entryPath))
            {
                return null;
            }
            try
            {
                byte[][] images = new byte[Positions.Length][];
                for (int i = 0; i < images.Length; i++)
                {
                    string path = Path.Combine(entryPath, $"{i}.jpg");
                    await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 8192, true);
                    if (stream.Length <= 0 || stream.Length > MaximumImageBytes)
                    {
                        throw new InvalidDataException("Invalid cached thumbnail size.");
                    }
                    images[i] = new byte[(int)stream.Length];
                    await stream.ReadExactlyAsync(images[i], cancellationToken).ConfigureAwait(false);
                    ValidateJpeg(images[i]);
                }
                return images;
            }
            catch (Exception exception) when (exception is InvalidDataException or FileNotFoundException or DirectoryNotFoundException or EndOfStreamException)
            {
                if (Directory.Exists(entryPath))
                {
                    Directory.Delete(entryPath, true);
                }
                return null;
            }
        }

        private static void ValidateJpeg(byte[] bytes)
        {
            if (bytes.Length < 4 || bytes[0] != 0xff || bytes[1] != 0xd8 || bytes[^2] != 0xff || bytes[^1] != 0xd9)
            {
                throw new InvalidDataException("The thumbnail is not a complete JPEG image.");
            }
            try
            {
                using MemoryStream stream = new(bytes, writable: false);
                using Image image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
                if (image.Width <= 0 || image.Height <= 0 || image.Width > 160 || image.Height > 90)
                {
                    throw new InvalidDataException("The thumbnail dimensions are invalid.");
                }
                using Bitmap decoded = new(image);
            }
            catch (Exception exception) when (exception is ArgumentException or OutOfMemoryException or System.Runtime.InteropServices.ExternalException)
            {
                throw new InvalidDataException("The thumbnail JPEG is corrupted.", exception);
            }
        }

        private async Task WriteCacheAsync(string entryPath, string sourcePath, SourceMetadata source,
            byte[][] thumbnails, CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(cacheDirectory);
            string temporaryPath = Path.Combine(cacheDirectory, ".tmp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temporaryPath);
            try
            {
                for (int i = 0; i < thumbnails.Length; i++)
                {
                    await File.WriteAllBytesAsync(Path.Combine(temporaryPath, $"{i}.jpg"), thumbnails[i], cancellationToken).ConfigureAwait(false);
                }
                cancellationToken.ThrowIfCancellationRequested();
                EnsureSourceUnchanged(sourcePath, source);
                Directory.SetLastWriteTimeUtc(temporaryPath, DateTime.UtcNow);
                Directory.Move(temporaryPath, entryPath);
                EvictOldEntries();
            }
            finally
            {
                if (Directory.Exists(temporaryPath))
                {
                    Directory.Delete(temporaryPath, true);
                }
            }
        }

        private void EvictOldEntries()
        {
            DirectoryInfo[] entries = new DirectoryInfo(cacheDirectory).EnumerateDirectories()
                .Where(entry => entry.Name.Length == 64 && entry.Name.All(Uri.IsHexDigit))
                .OrderByDescending(entry => entry.LastWriteTimeUtc)
                .ThenBy(entry => entry.Name, StringComparer.Ordinal)
                .ToArray();
            foreach (DirectoryInfo entry in entries.Skip(CacheCapacity))
            {
                entry.Delete(true);
            }
        }

        private readonly record struct SourceMetadata(long Length, long LastWriteTicks);
    }
}
