// using DVLD.Business.DTOs;
// using Microsoft.OpenApi.Any;
// using Microsoft.OpenApi.Models;
// using Swashbuckle.AspNetCore.SwaggerGen;

// namespace DVLD.API.Swagger;

// public class PersonRequestSchemaFilter : ISchemaFilter
// {
//     public void Apply(OpenApiSchema schema, SchemaFilterContext context)
//     {
//         if (context.Type != typeof(PersonRequest))
//         {
//             return;
//         }

//         schema.Example = new OpenApiObject
//         {
//             ["nationalNo"] = new OpenApiString("TEST-100001"),
//             ["firstName"] = new OpenApiString("Amine"),
//             ["lastName"] = new OpenApiString("Bennani"),
//             ["dateOfBirth"] = new OpenApiString("1995-06-15"),
//             ["address"] = new OpenApiString("10 Example Street"),
//             ["gender"] = new OpenApiBoolean(true),
//             ["email"] = new OpenApiString("amine@example.test"),
//             ["phone"] = new OpenApiString("0612345678"),
//             ["nationalityCountryId"] = new OpenApiInteger(1),
//             ["imagePath"] = new OpenApiNull()
//         };

//         schema.Properties["nationalNo"].Description =
//             "Must be unique. Change this value when creating another person.";
//         schema.Properties["dateOfBirth"].Description =
//             "Use YYYY-MM-DD. The date cannot be in the future.";
//         schema.Properties["gender"].Description = "Required: true = male, false = female.";
//         schema.Properties["nationalityCountryId"].Description =
//             "An existing Countries ID. Seed values: 1 = Egypt, 2 = United States, 3 = Germany.";
//         schema.Required.Add("nationalityCountryId");
//     }
// }
