using BankMore.Transfer.Application.Shared;
using BankMore.Transfer.Domain.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace BankMore.Transfer.Application.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        // Registro automático de todos os Validators do FluentValidation
        services.AddValidatorsFromAssembly(assembly); // Agora o método estará disponível

        // Configuração do MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);

            // Registra o Behavior de Validação de forma global para todos os Requests
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.ScanRepositories(assembly);

        return services;
    }

    private static IServiceCollection ScanRepositories(this IServiceCollection services, Assembly assembly)
    {
        var implementations = assembly
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract)
            .Select(t => new
            {
                Impl = t,
                Services = t.GetInterfaces().Where(i => typeof(ITransferService).IsAssignableFrom(i))
            })
            .Where(x => x.Services.Any());

        foreach (var item in implementations)
        {
            foreach (var svc in item.Services)
                services.AddScoped(svc, item.Impl);
        }

        return services;
    }
}


