using OfferHub.Domain.Sites;

namespace OfferHub.Infrastructure.InMemory.Sites;

/// <summary>
/// Stena Recycling's branches in Denmark, with addresses and positions from stenarecycling.com ("Find filial").
/// </summary>
/// <remarks>
/// The codes are the workbook's profit-centre codes ("Opslag" sheet). Matching a code to a site is our assumption
/// for København (AM), Blommenslyst (FYN) and Vissenbjerg (VIS); confirm with Stena if in doubt.
/// </remarks>
public static class SampleBranches
{
    public static IReadOnlyList<Branch> Create() =>
    [
        new("FYN", "Stena Blommenslyst", "Ravnebjerggyden 3, 5491 Blommenslyst", new(55.389305, 10.258479)),
        new("BRO", "Stena Brøndby", "Banemarksvej 40, 2605 Brøndby", new(55.65866, 12.373213)),
        new("ESB", "Stena Esbjerg", "Amerikavej 21, 6700 Esbjerg", new(55.45561, 8.46448)),
        new("FAR", "Stena Farum", "Rugmarken 10, 3520 Farum", new(55.81746, 12.373627)),
        new("FRH", "Stena Frederikshavn", "Nordre Kaj 47, 9900 Frederikshavn", new(57.442146, 10.554388)),
        new("GRE", "Stena Grenaa", "Plutovej 3, 8500 Grenaa", new(56.419178, 10.926612)),
        new("HER", "Stena Herning", "Miljøvej 4, 7400 Herning", new(56.11907, 9.005584)),
        new("HJOR", "Stena Hjørring", "Miljøvej 10, 9800 Hjørring", new(57.45338, 10.033958)),
        new("AM", "Stena København", "Prøvestensbroen 7, 2300 København S", new(55.670883, 12.62878)),
        new("KG", "Stena Køge", "Nordhavnsvej 16, 4600 Køge", new(55.457985, 12.19665)),
        new("KOL", "Stena Kolding", "Metalvej 10, 6000 Kolding", new(55.509933, 9.449867)),
        new("NSB", "Stena Nørresundby", "Korsholm 8, 9400 Nørresundby", new(57.07135, 9.885157)),
        new("RAN", "Stena Randers", "Kulholmsvej 36, 8930 Randers NØ", new(56.46081, 10.056409)),
        new("RPH", "Stena Rødkærsbro", "Frederiksgade 19-21, 8840 Rødkærsbro", new(56.351784, 9.497869)),
        new("ROS", "Stena Roskilde", "Navervej 19, 4000 Roskilde", new(55.63832, 12.119801)),
        new("TIL", "Stena Tilst", "Anelystparken 51, 8381 Tilst", new(56.18462, 10.093552)),
        new("VIS", "Stena Vissenbjerg", "Damsbovej 20, 5492 Vissenbjerg", new(55.39387, 10.155202)),
    ];
}
