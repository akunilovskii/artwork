using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace Artwork.Win.Services;

// One line per connection. No HTTP listener or arbitrary code evaluation.
internal static class PlayerControl
{
    public static async Task ListenAsync(Func<string, Task<object>> execute, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            using var pipe = new NamedPipeServerStream($"Artwork.Motherland.{Environment.ProcessId}",
                PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await pipe.WaitForConnectionAsync(stop);
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stop);
                deadline.CancelAfter(TimeSpan.FromSeconds(55));
                var buffer = new byte[256];
                var length = 0;
                while (length < buffer.Length)
                {
                    var count = await pipe.ReadAsync(buffer.AsMemory(length), deadline.Token);
                    if (count == 0) break;
                    length += count;
                    if (buffer[length - 1] == 10) break;
                }
                if (length == 0 || buffer[length - 1] != 10) continue;
                var request = Encoding.UTF8.GetString(buffer, 0, length).Trim();
                object response;
                try { response = await execute(request); }
                catch (Exception ex) { response = new { error = ex.GetType().Name }; }
                var json = JsonSerializer.Serialize(response);
                await pipe.WriteAsync(Encoding.UTF8.GetBytes(json + "\n"), deadline.Token);
            }
            catch (OperationCanceledException) { }
            catch (IOException) { }

        }
    }
}
