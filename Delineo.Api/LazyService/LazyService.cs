namespace Delineo.Api.LazyService
{
    internal sealed class LazyService<T>(IServiceProvider provider) : Lazy<T>(() => provider.GetRequiredService<T>()) where T : class
    {
    }
}
