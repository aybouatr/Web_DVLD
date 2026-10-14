using DVLD.Business.Interfaces;
using DVLD.Business.Services;
using DVLD.Data.Context;
using DVLD.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DVLD.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDvldServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<DvldDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IPersonService, PersonService>();

        return services;
    }
}
