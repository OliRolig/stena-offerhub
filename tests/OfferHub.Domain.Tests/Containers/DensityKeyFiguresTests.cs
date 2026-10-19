using OfferHub.Domain.Containers;

namespace OfferHub.Domain.Tests.Containers;

public class DensityKeyFiguresTests
{
    [Theory]
    [InlineData(4, "Blandet pap og papir", "Pap")]
    [InlineData(4, "Bølgepap", "Pap")]
    [InlineData(4, "Blandet kontorpapir", "Papir")]
    [InlineData(5, "ABS mix", "Plast")]
    [InlineData(7, "Flasker og glasemballager", "Glas")]
    [InlineData(7, "Madaffald", "Madaffald")]
    [InlineData(7, "Restaffald småt", "Restaffald")]
    public void Find_FractionCoveredByStudy_ReturnsKeyFigure(int wasteStream, string description, string expected)
    {
        Assert.Equal(expected, DensityKeyFigures.Find(wasteStream, description)?.Name);
    }

    [Theory]
    [InlineData(1, "20-Jern - Til klip")]
    [InlineData(6, "Organisk væske fra lab.")]
    [InlineData(7, "Glasfiber, deponi")]
    [InlineData(7, "Asfalt, rent")]
    [InlineData(null, "Madaffald")]
    public void Find_FractionNotCoveredByStudy_ReturnsNull(int? wasteStream, string description)
    {
        Assert.Null(DensityKeyFigures.Find(wasteStream, description));
    }

    [Theory]
    [InlineData("Bølgepap", "Pap")]
    [InlineData("Bølgepap ENGROS", "Pap")]
    [InlineData("Nye Aviser", "Papir")]
    [InlineData("Indsamlingsaviser", "Papir")]
    [InlineData("Blandet kontorpapir", "Papir")]
    public void Find_UniformPaperOrCardboard_ReturnsGuideline(string description, string expected)
    {
        var figure = DensityKeyFigures.Find(4, description);

        Assert.Equal(expected, figure?.Name);
        Assert.Equal(DensityReliability.Guideline, figure?.Reliability);
    }

    [Theory]
    [InlineData(4, "Blandet pap og papir")]
    [InlineData(4, "Karton, blandet")]
    [InlineData(4, "Bølgepap, små baller")]
    [InlineData(4, "Bl. Kontorpapir til makulering")]
    [InlineData(5, "ABS mix")]
    [InlineData(7, "Restaffald småt")]
    public void Find_MixedOrPressedFraction_ReturnsUncertainFigure(int wasteStream, string description)
    {
        Assert.Equal(DensityReliability.Uncertain, DensityKeyFigures.Find(wasteStream, description)?.Reliability);
    }
}
