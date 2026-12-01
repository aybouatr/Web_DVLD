using DVLD.API.Swagger;
using DVLD.Business.Interfaces;
using DVLD.Business.Services;
using DVLD.Data.Context;
using DVLD.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

namespace DVLD.API.Extensions;

public static class ServiceCollectionExtensions
{
    // public static IServiceCollection AddDvldSwagger(this IServiceCollection services)
    // {
    //     services.AddEndpointsApiExplorer();
    //     services.AddSwaggerGen(options =>
    //     {
    //         options.SwaggerDoc("v1", new OpenApiInfo
    //         {
    //             Title = "DVLD API",
    //             Version = "v1",
    //             Description = "Test Person CRUD using the People endpoints. Create a person with POST, " +
    //                 "then use the returned ID for GET, PUT and DELETE. " +
    //                 "Use a different nationalNo for each new person."
    //         });
    //         options.SchemaFilter<PersonRequestSchemaFilter>();
    //     });

    //     return services;
    // }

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
