using Imaginator.Helpers;
using Imaginator.Interfaces;

namespace Imaginator.Loaders;

public class LocalLoader: IImageLoader
{
    public Task<Stream> GetImageStream(string source, CancellationToken cancellationToken)
    {
        return !File.Exists(source)
            ? throw new FileNotFoundException($"The file {source} was not found")
            : Task.FromResult<Stream>(FileStreamHelper.OpenRead(source));
    }
}
