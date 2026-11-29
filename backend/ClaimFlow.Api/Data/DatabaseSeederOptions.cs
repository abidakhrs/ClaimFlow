namespace ClaimFlow.Api.Data;

public class DatabaseSeederOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; } = true;

    public string Password { get; set; } = "Passw0rd!";
}
