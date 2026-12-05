using MediatR;
using Microsoft.Extensions.DependencyInjection;
using MyERP.Application.Behaviors;

namespace MyERP.Application.Extensions;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Registers MediatR (every handler in this assembly) and the pipeline
    /// behaviors. The web app and the smoke tests both call this, so the tests
    /// run through exactly the pipeline production uses.
    /// </summary>
    public static IServiceCollection AddApplicationMessaging(this IServiceCollection services)
    {
        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(typeof(ApplicationLayerMarker).Assembly);
            config.AddOpenBehavior(typeof(IdempotencyBehavior<,>));
        });

        return services;
    }
}
