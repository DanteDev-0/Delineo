using Delineo.Api.LazyService;
using Delineo.Core.Interface;
using Delineo.Infrastructure;
using Delineo.Infrastructure.Repository;
using Delineo.Service;
using Delineo.Service.Mapper;
using Microsoft.EntityFrameworkCore;

namespace Delineo.Api.Extensions
{
    public static class ServiceExtension
    {
        public const string CorsPolicyName = "DelineoCorsPolicy";
        public static void ConfigureSqlContext(this IServiceCollection services, IConfiguration configuration) =>
            services.AddDbContext<RepositoryContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("sqlConnection")));

        public static void ConfigureRepositoryManager(this IServiceCollection services) =>
            services.AddScoped<IRepositoryManager, RepositoryManager>();

        public static void ConfigureServiceManager(this IServiceCollection services)
        {
            services.AddTransient(typeof(Lazy<>), typeof(LazyService<>));

            services.AddSingleton<IProfileExtractor, ProfileExtractor>();
            services.AddSingleton<IArtifactCalculatorService, ArtifactCalculatorService>();
            services.AddSingleton<ISvgGenerator, SvgGeneratorService>();
            services.AddScoped<IServiceManager, ServiceManager>();
            services.AddSingleton<IFileStorageService, LocalFileService>();
            services.AddAutoMapper(typeof(ArtifactProfile).Assembly);
            services.AddScoped<IArtifactService, ArtifactService>();
            services.AddSingleton<IFrameValidator, FrameValidator>();
        }

        public static void ConfigureCors(this IServiceCollection services)
        {
            services.AddCors(options =>
            {
                options.AddPolicy(CorsPolicyName, builder =>
                {
                    builder
                        .AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader();
                });
            });
        }
    }
}
