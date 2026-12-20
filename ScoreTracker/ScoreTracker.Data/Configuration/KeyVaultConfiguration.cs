namespace ScoreTracker.Data.Configuration
{
    public sealed class KeyVaultConfiguration
    {
        public string? VaultUri { get; set; }
        public string? KeyName { get; set; }

        public string? LocalKey { get; set; }
    }
}
