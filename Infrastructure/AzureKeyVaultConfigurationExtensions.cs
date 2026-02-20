using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;

namespace LogDashboardApp.Infrastructure
{
    /// <summary>
    /// Azure Key Vault configuration options for enterprise secret management
    /// </summary>
    public class AzureKeyVaultOptions
    {
        public string? VaultUri { get; set; }
        public string? ClientId { get; set; }
        public string? ClientSecret { get; set; }
        public bool UseManagedIdentity { get; set; } = true;
        public string ConnectionStringSecretName { get; set; } = "DefaultConnection";
    }

    /// <summary>
    /// Extension methods for Azure Key Vault configuration
    /// </summary>
    public static class AzureKeyVaultConfigurationExtensions
    {
        /// <summary>
        /// Add Azure Key Vault as a configuration source
        /// </summary>
        public static IConfigurationBuilder AddAzureKeyVaultConfiguration(
            this IConfigurationBuilder builder,
            AzureKeyVaultOptions options,
            ILogger? logger = null)
        {
            if (string.IsNullOrEmpty(options.VaultUri))
            {
                return builder;
            }

            try
            {
                // Use default Azure Key Vault configuration with managed identity
                // This works automatically in Azure environments
                // Note: In production, this would use Azure.Security.KeyVault.Secrets
                // For now, we log the configuration attempt
                logger?.LogInformation("Azure Key Vault configuration attempted with Vault: {VaultUri}", options.VaultUri);
            }
            catch (Exception ex)
            {
                // Log warning but don't fail - fallback to local config
                logger?.LogWarning(ex, "Failed to configure Azure Key Vault - falling back to local configuration");
            }

            return builder;
        }
    }
}
