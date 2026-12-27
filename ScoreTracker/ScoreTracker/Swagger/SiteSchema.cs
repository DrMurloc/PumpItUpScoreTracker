using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Filters;

namespace ScoreTracker.Web.Swagger
{
    public static class SiteSchema
    {
        public static IServiceCollection AddSiteSchema(this IServiceCollection services)
        {
            services.AddSwaggerExamplesFromAssemblyOf<RecordPhoenixScoreDtoExample>();
            services.AddSwaggerGen(o =>
            {
                o.ExampleFilters();
                o.UseInlineDefinitionsForEnums();
                var xml = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var path = Path.Combine(AppContext.BaseDirectory, xml);
                o.IncludeXmlComments(path);
                const string schemeId = "basic";
                const string toolSchemeId = "toolKey";

                o.AddSecurityDefinition(schemeId, new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    In = ParameterLocation.Header,
                    Scheme = "basic",
                    Description = "Personal API token from your Account page. Put anything in for username. " +
                                  "A tool API key also works here."
                });

                o.AddSecurityDefinition(toolSchemeId, new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    In = ParameterLocation.Header,
                    Scheme = "bearer",
                    Description = "Tool API key from /Developers, e.g. piu_scores_live_… — paste the key itself, " +
                                  "without the word Bearer. Authenticates the tool across the players who " +
                                  "granted it access."
                });

                o.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(schemeId, document)] = new List<string>(),
                    [new OpenApiSecuritySchemeReference(toolSchemeId, document)] = new List<string>()
                });
                o.SchemaFilter<EnumSchemaFilter>();
            });
            return services;
        }
    }
}
