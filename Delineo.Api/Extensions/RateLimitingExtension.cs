using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Delineo.Api.Extensions
{
    public static class RateLimitingExtension
    {
        public const string UploadPolicy = "upload";
        public const string FramePolicy = "frame";
        public const string ReadPolicy = "read";

        /// <summary>
        /// Gercek istemci IP'sini Cloudflare'in CF-Connecting-IP basligindan alir.
        /// Baslik yalnizca guvenilen aglardan (Cloudflare + loopback) gelen isteklerde dikkate alinir,
        /// aksi halde herkes basligi sahteleyip limiti asabilirdi.
        /// </summary>
        public static void ConfigureForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection("ForwardedHeaders");
            var headerName = section["HeaderName"] ?? "CF-Connecting-IP";
            var networks = section.GetSection("TrustedNetworks").Get<string[]>() ?? [];

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
                options.ForwardedForHeaderName = headerName;
                options.ForwardLimit = 1;
                options.KnownProxies.Clear();
                options.KnownNetworks.Clear();

                foreach (var cidr in networks)
                {
                    var (prefix, length) = ParseCidr(cidr);
                    options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix, length));

                    // Kestrel dual-mode soketlerde IPv4 adresleri ::ffff:a.b.c.d olarak raporlayabilir
                    if (prefix.AddressFamily == AddressFamily.InterNetwork)
                        options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix.MapToIPv6(), length + 96));
                }
            });
        }

        public static void ConfigureRateLimiting(this IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection("RateLimiting");
            var upload = section.GetSection("Upload");
            var frame = section.GetSection("Frame");
            var read = section.GetSection("Read");
            var global = section.GetSection("Global");

            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Sunucu genelinde: IP basina toplam tavan + agir yukleme isteklerinde es zamanlilik siniri
                options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                    PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                        RateLimitPartition.GetFixedWindowLimiter(GetClientKey(ctx), _ => FixedWindow(global, 300))),
                    PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                        GetPolicyName(ctx) == UploadPolicy
                            ? RateLimitPartition.GetConcurrencyLimiter(UploadPolicy, _ => new ConcurrencyLimiterOptions
                            {
                                PermitLimit = upload.GetValue("MaxConcurrent", 4),
                                QueueLimit = 0
                            })
                            : RateLimitPartition.GetNoLimiter(string.Empty)));

                options.AddPolicy(UploadPolicy, ctx =>
                    RateLimitPartition.GetFixedWindowLimiter(GetClientKey(ctx), _ => FixedWindow(upload, 10)));

                options.AddPolicy(FramePolicy, ctx =>
                    RateLimitPartition.GetSlidingWindowLimiter(GetClientKey(ctx), _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = frame.GetValue("PermitLimit", 60),
                        Window = TimeSpan.FromSeconds(frame.GetValue("WindowSeconds", 60)),
                        SegmentsPerWindow = frame.GetValue("SegmentsPerWindow", 6),
                        QueueLimit = 0
                    }));

                options.AddPolicy(ReadPolicy, ctx =>
                    RateLimitPartition.GetFixedWindowLimiter(GetClientKey(ctx), _ => FixedWindow(read, 120)));

                options.OnRejected = async (context, cancellationToken) =>
                {
                    var response = context.HttpContext.Response;

                    // Sabit pencere RetryAfter bilgisini verir; kayan pencere ve es zamanlilik limitleyicileri vermez.
                    // Kayan pencerede izinler bir sonraki segmentte acilir; yuklemede kisa bir bekleme yeterli.
                    if (!context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        retryAfter = GetPolicyName(context.HttpContext) == FramePolicy
                            ? TimeSpan.FromSeconds((double)frame.GetValue("WindowSeconds", 60) / frame.GetValue("SegmentsPerWindow", 6))
                            : TimeSpan.FromSeconds(5);
                    }

                    response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

                    var problem = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Çok fazla istek",
                        Detail = "İstek sınırı aşıldı. Lütfen biraz bekleyip tekrar deneyin."
                    };

                    await response.WriteAsJsonAsync(problem, cancellationToken);
                };
            });
        }

        private static FixedWindowRateLimiterOptions FixedWindow(IConfigurationSection section, int defaultLimit) => new()
        {
            PermitLimit = section.GetValue("PermitLimit", defaultLimit),
            Window = TimeSpan.FromSeconds(section.GetValue("WindowSeconds", 60)),
            QueueLimit = 0
        };

        private static string? GetPolicyName(HttpContext ctx) =>
            ctx.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

        /// <summary>
        /// IPv6 istemcileri /64 blogu ile gruplanir; tek bir hat genelde koca bir /64 alir
        /// ve icinde adres degistirerek limiti asmak cok kolaydir.
        /// </summary>
        private static string GetClientKey(HttpContext ctx)
        {
            var ip = ctx.Connection.RemoteIpAddress;
            if (ip is null)
                return "unknown";

            if (ip.IsIPv4MappedToIPv6)
                ip = ip.MapToIPv4();

            if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            {
                var bytes = ip.GetAddressBytes();
                Array.Clear(bytes, 8, 8);
                return new IPAddress(bytes) + "/64";
            }

            return ip.ToString();
        }

        private static (IPAddress Prefix, int Length) ParseCidr(string cidr)
        {
            var parts = cidr.Split('/', 2);
            var prefix = IPAddress.Parse(parts[0]);
            var maxLength = prefix.AddressFamily == AddressFamily.InterNetwork ? 32 : 128;
            var length = parts.Length == 2 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : maxLength;
            return (prefix, length);
        }
    }
}
