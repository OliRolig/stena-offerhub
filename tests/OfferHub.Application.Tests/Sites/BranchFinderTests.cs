using OfferHub.Application.Maps;
using OfferHub.Application.Sites;
using OfferHub.Domain.Sites;

namespace OfferHub.Application.Tests.Sites;

public class BranchFinderTests
{
    private static readonly GeoPoint _customer = new(56.41, 10.88);

    private static readonly Branch[] _branches =
    [
        new("RAN", "Stena Randers", "Kulholmsvej 36, 8930 Randers", new(56.46081, 10.056409)),
        new("GRE", "Stena Grenaa", "Plutovej 3, 8500 Grenaa", new(56.419178, 10.926612)),
    ];

    [Fact]
    public async Task FindDistancesAsync_DrivingDistances_OrdersNearestFirst()
    {
        var finder = new BranchFinder(new FakeBranches(), new FakeRoutes([61.24m, 4.31m]));

        var distances = await finder.FindDistancesAsync(_customer);

        Assert.Equal(["GRE", "RAN"], distances.Select(d => d.Branch.Code));
        Assert.Equal(4.3m, distances[0].DistanceKm);
        Assert.False(distances[0].IsEstimated);
    }

    [Fact]
    public async Task FindDistancesAsync_NoRoute_EstimatesFromStraightLine()
    {
        var finder = new BranchFinder(new FakeBranches(), new UnavailableRouteDistanceService());

        var distances = await finder.FindDistancesAsync(_customer);

        Assert.All(distances, d => Assert.True(d.IsEstimated));
        var grenaa = distances.Single(d => d.Branch.Code == "GRE");
        var straightLine = (decimal)_customer.StraightLineKmTo(_branches[1].Location);
        Assert.Equal(Math.Round(straightLine * BranchFinder.RoadFactor, 1), grenaa.DistanceKm);
    }

    [Fact]
    public async Task FindDistanceAsync_DrivingDistance_ReturnsRoundedDistance()
    {
        var finder = new BranchFinder(new FakeBranches(), new FakeRoutes([33.04m]));

        var distance = await finder.FindDistanceAsync(_customer, _branches[0].Location);

        Assert.Equal(new DestinationDistance(33.0m, IsEstimated: false), distance);
    }

    [Fact]
    public async Task FindDistanceAsync_NoRoute_EstimatesFromStraightLine()
    {
        var finder = new BranchFinder(new FakeBranches(), new UnavailableRouteDistanceService());

        var distance = await finder.FindDistanceAsync(_customer, _branches[0].Location);

        var straightLine = (decimal)_customer.StraightLineKmTo(_branches[0].Location);
        Assert.Equal(new DestinationDistance(Math.Round(straightLine * BranchFinder.RoadFactor, 1), IsEstimated: true), distance);
    }

    private sealed class FakeBranches : IBranchRepository
    {
        public Task<IReadOnlyList<Branch>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Branch>>(_branches);
    }

    private sealed class FakeRoutes(IReadOnlyList<decimal?> distances) : IRouteDistanceService
    {
        public Task<IReadOnlyList<decimal?>> GetDrivingDistancesKmAsync(
            GeoPoint origin, IReadOnlyList<GeoPoint> destinations, CancellationToken cancellationToken = default) =>
            Task.FromResult(distances);
    }
}
