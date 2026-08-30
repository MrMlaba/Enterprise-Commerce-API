namespace EnterpriseCommerce.Domain.Constants;

/// <summary>
/// ISO 4217 codes this deployment accepts for a product's price. Deliberately a small, curated
/// allowlist rather than the full ISO 4217 table (180+ codes) — validating against it is what keeps
/// a typo ("UDS") or an unsupported currency from ever reaching the catalog, and every code here is
/// one FluentValidation and the frontend's currency picker both check against, so the two can't drift.
/// No conversion between them: see README, Design Decisions, for why that's explicitly out of scope.
/// </summary>
public static class Currencies
{
    public const string Usd = "USD";
    public const string Eur = "EUR";
    public const string Gbp = "GBP";
    public const string Zar = "ZAR";
    public const string Jpy = "JPY";
    public const string Aud = "AUD";
    public const string Cad = "CAD";

    public static readonly IReadOnlyCollection<string> All = [Usd, Eur, Gbp, Zar, Jpy, Aud, Cad];
}
