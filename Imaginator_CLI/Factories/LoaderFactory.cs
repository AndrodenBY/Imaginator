using Imaginator.Interfaces;
using Imaginator.Loaders;

namespace Imaginator.Factories;

public static class LoaderFactory
{
    private static readonly Lazy<LocalLoader> LocalLoader = new();
    private static readonly Lazy<WebLoader> WebLoader = new();
    
    public static IImageLoader GetLoader(string source)
    {
        var cleanSource = source.Trim().ToLower();

        if (cleanSource.StartsWith("http://") || cleanSource.StartsWith("https://"))
        {
            return WebLoader.Value;
        }

        return LocalLoader.Value;
    }
}
