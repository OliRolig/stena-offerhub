using Microsoft.Extensions.DependencyInjection;
using OfferHub.Application.Maps;

namespace OfferHub.Infrastructure.Adressevaelger;

/// <summary>The Adressevælger token, from Dataforsyningen.</summary>
internal sealed record AdressevaelgerToken(string Value);

public static class DependencyInjection
{
    /// <summary>Registers Klimadatastyrelsen's Adressevælger as the <see cref="IAddressSearch"/>.</summary>
    public static IServiceCollection AddAdressevaelger(this IServiceCollection services, string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        services.AddSingleton(new AdressevaelgerToken(token));
        services.AddHttpClient<IAddressSearch, AdressevaelgerAddressSearch>(client => client.Timeout = TimeSpan.FromSeconds(10));
        return services;
    }
}
