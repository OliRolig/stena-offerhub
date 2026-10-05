using Microsoft.Extensions.DependencyInjection;

namespace OfferHub.Application.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_EmptyServiceCollection_ReturnsSameCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddApplication();

        Assert.Same(services, result);
    }
}
