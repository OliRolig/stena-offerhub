namespace OfferHub.Domain.Quotations;

/// <summary>How a fraction gets from the customer to Stena.</summary>
public enum DeliveryMethod
{
    /// <summary>Stena collects the containers at the customer; the default (user group, 21.10.2026).</summary>
    StenaCollects,

    /// <summary>The customer delivers the material to Stena; only in special cases, and without transport.</summary>
    CustomerDelivers,
}
