using Imaginator.Constants;
using Imaginator.Interfaces;

namespace Imaginator.Loaders;

public class WebLoader: IImageLoader
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    static WebLoader()
    {
        HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd(ImaginatorMetadata.UserAgentHeader);
    }
    
    public async Task<Stream> GetImageStream(string source, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        const int maxRetries = 3;

        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                using var response = await HttpClient.GetAsync(
                    source,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken
                );

                response.EnsureSuccessStatusCode();

                var memoryStream = new MemoryStream();
                await using (var networkStream = await response.Content.ReadAsStreamAsync(cancellationToken))
                {
                    await networkStream.CopyToAsync(memoryStream, cancellationToken);
                }

                memoryStream.Position = 0;
                return memoryStream;
            }
            catch (Exception exception) when (attempt < maxRetries && IsTransient(exception))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), cancellationToken);
            }
        }
        
        throw new HttpRequestException($"Failed to download image from '{source}' after {maxRetries} attempts.");
    }
    
    private static bool IsTransient(Exception exception)
    {
        return exception is HttpRequestException or TaskCanceledException;
    }
}
