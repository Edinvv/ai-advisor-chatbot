namespace AiAdvisor.Infrastructure.LLM.Tools;

// Visa requirements are stored as a static lookup table.
// This tool does NOT call any external API — the data is a fixed snapshot
// and will go out of date. Any combination not in the table returns an
// explicit "no data" message rather than guessing.
public sealed class VisaTool
{
    private static readonly Dictionary<string, string> Data = new()
    {
        // US passport
        ["US-JP"] = "Visa not required. Stay up to 90 days.",
        ["US-TH"] = "Visa not required. Stay up to 30 days.",
        ["US-FR"] = "Visa not required (Schengen). Up to 90 days within any 180-day period.",
        ["US-DE"] = "Visa not required (Schengen). Up to 90 days within any 180-day period.",
        ["US-IT"] = "Visa not required (Schengen). Up to 90 days within any 180-day period.",
        ["US-ES"] = "Visa not required (Schengen). Up to 90 days within any 180-day period.",
        ["US-GB"] = "Visa not required. Stay up to 6 months.",
        ["US-AU"] = "eTA (Electronic Travel Authority) required — apply online before travel.",
        ["US-SG"] = "Visa not required. Stay up to 90 days.",
        ["US-AE"] = "Visa not required. Stay up to 30 days.",
        ["US-MX"] = "Visa not required. Stay up to 180 days.",
        ["US-BR"] = "Visa not required. Stay up to 90 days.",
        ["US-IN"] = "e-Visa required — apply at indianvisaonline.gov.in.",
        ["US-CN"] = "Visa required — apply at a Chinese embassy or consulate.",
        ["US-RU"] = "Visa required — apply at a Russian embassy or consulate.",

        // UK passport
        ["GB-US"] = "ESTA required (not a visa) — apply at esta.cbp.dhs.gov. Stay up to 90 days.",
        ["GB-JP"] = "Visa not required. Stay up to 90 days.",
        ["GB-FR"] = "Visa not required. Up to 90 days within any 180-day period.",
        ["GB-AU"] = "eVisitor visa required — apply online before travel.",
        ["GB-TH"] = "Visa not required. Stay up to 30 days.",
        ["GB-AE"] = "Visa not required. Stay up to 30 days.",
        ["GB-IN"] = "e-Visa required — apply online.",
        ["GB-SG"] = "Visa not required. Stay up to 30 days.",

        // Australian passport
        ["AU-US"] = "ESTA required — apply at esta.cbp.dhs.gov. Stay up to 90 days.",
        ["AU-JP"] = "Visa not required. Stay up to 90 days.",
        ["AU-GB"] = "Visa not required. Stay up to 6 months.",
        ["AU-FR"] = "Visa not required (Schengen). Up to 90 days within any 180-day period.",
        ["AU-TH"] = "Visa not required. Stay up to 30 days.",
        ["AU-SG"] = "Visa not required. Stay up to 90 days.",
        ["AU-IN"] = "e-Visa required — apply online.",
        ["AU-AE"] = "Visa not required. Stay up to 30 days.",

        // Canadian passport
        ["CA-US"] = "Visa not required. Stay up to 6 months.",
        ["CA-JP"] = "Visa not required. Stay up to 90 days.",
        ["CA-FR"] = "Visa not required (Schengen). Up to 90 days within any 180-day period.",
        ["CA-GB"] = "Visa not required. Stay up to 6 months.",
        ["CA-TH"] = "Visa not required. Stay up to 30 days.",
        ["CA-AU"] = "eTA required — apply online before travel.",
        ["CA-IN"] = "e-Visa required — apply online.",
        ["CA-AE"] = "Visa not required. Stay up to 30 days.",

        // Japanese passport
        ["JP-US"] = "ESTA required — apply at esta.cbp.dhs.gov. Stay up to 90 days.",
        ["JP-GB"] = "Visa not required. Stay up to 6 months.",
        ["JP-FR"] = "Visa not required (Schengen). Up to 90 days within any 180-day period.",
        ["JP-AU"] = "eTA required — apply online before travel.",
        ["JP-TH"] = "Visa not required. Stay up to 30 days.",
        ["JP-SG"] = "Visa not required. Stay up to 90 days.",
        ["JP-AE"] = "Visa not required. Stay up to 30 days.",
        ["JP-CN"] = "Visa not required (2024 mutual exemption). Stay up to 15 days.",
        ["JP-IN"] = "e-Visa required — apply online.",
    };

    public Task<string> GetVisaRequirementsAsync(
        string passportCountry,
        string destinationCountry,
        CancellationToken _ = default)
    {
        var passport    = passportCountry.ToUpperInvariant().Trim();
        var destination = destinationCountry.ToUpperInvariant().Trim();

        if (passport == destination)
            return Task.FromResult("No visa required — you are a citizen of this country.");

        if (!Data.TryGetValue($"{passport}-{destination}", out var requirement))
            return Task.FromResult(
                $"This tool does not have visa data for {passport} passport holders visiting {destination}. " +
                "No information will be provided to avoid giving incorrect travel advice. " +
                "Please check the official government source: your country's foreign affairs ministry, " +
                "the destination country's embassy website, or iatatravelcentre.com.");

        return Task.FromResult(
            $"{passport} passport → {destination}: {requirement} " +
            "Note: this data is a static snapshot and may be outdated — " +
            "always confirm requirements with the official embassy or government source before travel.");
    }
}
