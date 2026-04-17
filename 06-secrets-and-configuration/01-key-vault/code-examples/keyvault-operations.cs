// =============================================================================
// Azure Key Vault Operations - AZ-204 Exam Code Examples
// =============================================================================
// NuGet Packages Required:
//   Azure.Identity
//   Azure.Security.KeyVault.Secrets
//   Azure.Security.KeyVault.Keys
//   Azure.Security.KeyVault.Certificates
//   Microsoft.Extensions.Configuration.AzureKeyVault (for configuration integration)
// =============================================================================

using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Azure.Security.KeyVault.Keys;
using Azure.Security.KeyVault.Keys.Cryptography;
using Azure.Security.KeyVault.Certificates;
using Microsoft.Extensions.Configuration;
using System;
using System.Text;
using System.Threading.Tasks;

namespace AZ204.Security.KeyVaultExamples
{
    // =========================================================================
    // 1. SECRET OPERATIONS
    // =========================================================================
    public class SecretOperations
    {
        private readonly SecretClient _client;

        public SecretOperations()
        {
            // Create SecretClient with DefaultAzureCredential
            // This works with managed identity in Azure and Azure CLI locally
            string vaultUri = "https://mykeyvault.vault.azure.net/";
            _client = new SecretClient(new Uri(vaultUri), new DefaultAzureCredential());
        }

        // --- Set a secret ---
        public async Task SetSecretAsync()
        {
            // Simple secret
            KeyVaultSecret secret = await _client.SetSecretAsync("DatabasePassword", "P@ssw0rd123!");

            Console.WriteLine($"Secret Name: {secret.Name}");
            Console.WriteLine($"Secret Version: {secret.Properties.Version}");
            Console.WriteLine($"Secret URI: {secret.Id}");
        }

        // --- Set a secret with properties ---
        public async Task SetSecretWithPropertiesAsync()
        {
            var secret = new KeyVaultSecret("ApiKey", "abc-123-xyz");

            // Set metadata and expiration
            secret.Properties.ContentType = "text/plain";
            secret.Properties.ExpiresOn = DateTimeOffset.UtcNow.AddYears(1);
            secret.Properties.NotBefore = DateTimeOffset.UtcNow;
            secret.Properties.Tags["environment"] = "production";
            secret.Properties.Tags["owner"] = "team-backend";

            KeyVaultSecret result = await _client.SetSecretAsync(secret);
        }

        // --- Get a secret ---
        public async Task GetSecretAsync()
        {
            // Get the latest version
            KeyVaultSecret secret = await _client.GetSecretAsync("DatabasePassword");
            string secretValue = secret.Value;
            Console.WriteLine($"Secret Value: {secretValue}");

            // Get a specific version
            KeyVaultSecret specificVersion = await _client.GetSecretAsync(
                "DatabasePassword", "a1b2c3d4e5f6");
        }

        // --- List all secrets (metadata only, not values) ---
        public async Task ListSecretsAsync()
        {
            // List returns only properties (name, metadata), NOT the secret values
            await foreach (SecretProperties secret in _client.GetPropertiesOfSecretsAsync())
            {
                Console.WriteLine($"Secret: {secret.Name}, Enabled: {secret.Enabled}");

                // To get the value, you must call GetSecretAsync
                if (secret.Enabled == true)
                {
                    KeyVaultSecret fullSecret = await _client.GetSecretAsync(secret.Name);
                    Console.WriteLine($"  Value: {fullSecret.Value}");
                }
            }
        }

        // --- List secret versions ---
        public async Task ListSecretVersionsAsync()
        {
            await foreach (SecretProperties version in
                _client.GetPropertiesOfSecretVersionsAsync("DatabasePassword"))
            {
                Console.WriteLine($"Version: {version.Version}, Created: {version.CreatedOn}");
            }
        }

        // --- Delete a secret (soft delete) ---
        public async Task DeleteSecretAsync()
        {
            // Start the delete operation (soft delete)
            DeleteSecretOperation operation = await _client.StartDeleteSecretAsync("DatabasePassword");

            // Wait for deletion to complete
            await operation.WaitForCompletionAsync();

            Console.WriteLine($"Deleted secret: {operation.Value.Name}");
            Console.WriteLine($"Recovery ID: {operation.Value.RecoveryId}");
        }

        // --- Recover a deleted secret ---
        public async Task RecoverDeletedSecretAsync()
        {
            RecoverDeletedSecretOperation operation =
                await _client.StartRecoverDeletedSecretAsync("DatabasePassword");

            await operation.WaitForCompletionAsync();
            Console.WriteLine($"Recovered: {operation.Value.Name}");
        }

        // --- Purge a deleted secret (permanent deletion) ---
        public async Task PurgeDeletedSecretAsync()
        {
            // Only works if purge protection is NOT enabled
            await _client.PurgeDeletedSecretAsync("DatabasePassword");
        }
    }

    // =========================================================================
    // 2. KEY OPERATIONS
    // =========================================================================
    public class KeyOperations
    {
        private readonly KeyClient _keyClient;

        public KeyOperations()
        {
            string vaultUri = "https://mykeyvault.vault.azure.net/";
            _keyClient = new KeyClient(new Uri(vaultUri), new DefaultAzureCredential());
        }

        // --- Create an RSA key ---
        public async Task CreateRsaKeyAsync()
        {
            var options = new CreateRsaKeyOptions("MyEncryptionKey")
            {
                KeySize = 2048,
                ExpiresOn = DateTimeOffset.UtcNow.AddYears(1),
                KeyOperations =
                {
                    KeyOperation.Encrypt,
                    KeyOperation.Decrypt
                }
            };

            KeyVaultKey key = await _keyClient.CreateRsaKeyAsync(options);
            Console.WriteLine($"Key Name: {key.Name}");
            Console.WriteLine($"Key Type: {key.KeyType}");
            Console.WriteLine($"Key ID: {key.Id}");
        }

        // --- Create an EC key ---
        public async Task CreateEcKeyAsync()
        {
            var options = new CreateEcKeyOptions("MySigningKey")
            {
                CurveName = KeyCurveName.P256,
                KeyOperations =
                {
                    KeyOperation.Sign,
                    KeyOperation.Verify
                }
            };

            KeyVaultKey key = await _keyClient.CreateEcKeyAsync(options);
        }

        // --- Get a key ---
        public async Task GetKeyAsync()
        {
            KeyVaultKey key = await _keyClient.GetKeyAsync("MyEncryptionKey");
            Console.WriteLine($"Key Type: {key.KeyType}");
            Console.WriteLine($"Key Operations: {string.Join(", ", key.KeyOperations)}");
        }

        // --- Encrypt and decrypt using CryptographyClient ---
        public async Task EncryptDecryptAsync()
        {
            // Create a CryptographyClient for a specific key
            KeyVaultKey key = await _keyClient.GetKeyAsync("MyEncryptionKey");
            var cryptoClient = new CryptographyClient(key.Id, new DefaultAzureCredential());

            // Encrypt
            byte[] plaintext = Encoding.UTF8.GetBytes("Sensitive data to encrypt");
            EncryptResult encryptResult = await cryptoClient.EncryptAsync(
                EncryptionAlgorithm.RsaOaep256, plaintext);

            Console.WriteLine($"Encrypted (base64): {Convert.ToBase64String(encryptResult.Ciphertext)}");

            // Decrypt
            DecryptResult decryptResult = await cryptoClient.DecryptAsync(
                EncryptionAlgorithm.RsaOaep256, encryptResult.Ciphertext);

            string decryptedText = Encoding.UTF8.GetString(decryptResult.Plaintext);
            Console.WriteLine($"Decrypted: {decryptedText}");
        }

        // --- Sign and verify ---
        public async Task SignVerifyAsync()
        {
            var cryptoClient = new CryptographyClient(
                new Uri("https://mykeyvault.vault.azure.net/keys/MySigningKey"),
                new DefaultAzureCredential());

            byte[] data = Encoding.UTF8.GetBytes("Data to sign");

            // Create digest
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            byte[] digest = sha256.ComputeHash(data);

            // Sign
            SignResult signResult = await cryptoClient.SignAsync(SignatureAlgorithm.ES256, digest);

            // Verify
            VerifyResult verifyResult = await cryptoClient.VerifyAsync(
                SignatureAlgorithm.ES256, digest, signResult.Signature);

            Console.WriteLine($"Signature valid: {verifyResult.IsValid}");
        }

        // --- List keys ---
        public async Task ListKeysAsync()
        {
            await foreach (KeyProperties key in _keyClient.GetPropertiesOfKeysAsync())
            {
                Console.WriteLine($"Key: {key.Name}, Enabled: {key.Enabled}");
            }
        }

        // --- Rotate a key ---
        public async Task RotateKeyAsync()
        {
            // Rotate creates a new version of the key
            KeyVaultKey newVersion = await _keyClient.RotateKeyAsync("MyEncryptionKey");
            Console.WriteLine($"New version: {newVersion.Properties.Version}");
        }
    }

    // =========================================================================
    // 3. CERTIFICATE OPERATIONS
    // =========================================================================
    public class CertificateOperations
    {
        private readonly CertificateClient _certClient;

        public CertificateOperations()
        {
            string vaultUri = "https://mykeyvault.vault.azure.net/";
            _certClient = new CertificateClient(new Uri(vaultUri), new DefaultAzureCredential());
        }

        // --- Create a self-signed certificate ---
        public async Task CreateSelfSignedCertificateAsync()
        {
            var policy = new CertificatePolicy("Self", "CN=myapp.contoso.com")
            {
                KeyType = CertificateKeyType.Rsa,
                KeySize = 2048,
                ValidityInMonths = 12,
                ContentType = CertificateContentType.Pkcs12
            };

            CertificateOperation operation = await _certClient.StartCreateCertificateAsync(
                "MyCertificate", policy);

            // Wait for certificate creation to complete
            KeyVaultCertificateWithPolicy certificate = await operation.WaitForCompletionAsync();

            Console.WriteLine($"Certificate Name: {certificate.Name}");
            Console.WriteLine($"Certificate Thumbprint: {BitConverter.ToString(certificate.Properties.X509Thumbprint)}");
        }

        // --- Get a certificate ---
        public async Task GetCertificateAsync()
        {
            KeyVaultCertificateWithPolicy certificate =
                await _certClient.GetCertificateAsync("MyCertificate");

            Console.WriteLine($"Subject: {certificate.Policy.Subject}");
            Console.WriteLine($"Expires: {certificate.Properties.ExpiresOn}");

            // Get certificate with specific version
            KeyVaultCertificate certVersion =
                await _certClient.GetCertificateVersionAsync("MyCertificate", "version-id");
        }

        // --- List certificates ---
        public async Task ListCertificatesAsync()
        {
            await foreach (CertificateProperties cert in
                _certClient.GetPropertiesOfCertificatesAsync())
            {
                Console.WriteLine($"Certificate: {cert.Name}, Expires: {cert.ExpiresOn}");
            }
        }

        // --- Delete a certificate ---
        public async Task DeleteCertificateAsync()
        {
            DeleteCertificateOperation operation =
                await _certClient.StartDeleteCertificateAsync("MyCertificate");

            await operation.WaitForCompletionAsync();
        }
    }

    // =========================================================================
    // 4. KEY VAULT IN CONFIGURATION (.NET)
    // =========================================================================
    public class KeyVaultConfiguration
    {
        // --- Add Key Vault as a configuration source ---
        public static void ConfigureWithKeyVault()
        {
            // In Program.cs for ASP.NET Core
            var builder = WebApplication.CreateBuilder(args);

            // Add Key Vault as a configuration provider
            string vaultUri = builder.Configuration["KeyVault:VaultUri"];

            builder.Configuration.AddAzureKeyVault(
                new Uri(vaultUri),
                new DefaultAzureCredential());

            // Now secrets are available via IConfiguration
            // Secret named "ConnectionStrings--Database" maps to
            // Configuration["ConnectionStrings:Database"]
            // (double dashes in secret names become colons in config keys)
        }

        // --- Using Key Vault secrets in configuration ---
        public static void UseSecrets(IConfiguration configuration)
        {
            // Access secrets as regular configuration values
            string dbConnection = configuration["ConnectionStrings:Database"];
            string apiKey = configuration["ExternalApi:Key"];

            // Secrets are cached and refreshed based on the reload interval
        }
    }

    // =========================================================================
    // 5. KEY VAULT REFERENCES IN APP SERVICE
    // =========================================================================
    //
    // In Azure Portal or ARM template, set App Service setting value to:
    //
    //   @Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/MySecret/)
    //
    // Or with named vault:
    //
    //   @Microsoft.KeyVault(VaultName=myvault;SecretName=MySecret;SecretVersion=abc123)
    //
    // The App Service must have:
    //   1. A managed identity (system-assigned or user-assigned)
    //   2. The identity must have "Get" permission on Key Vault secrets
    //
    // In code, read it like any other app setting:
    public class AppServiceKeyVaultReference
    {
        public void ReadKeyVaultReference(IConfiguration configuration)
        {
            // No special code needed -- the reference is resolved by App Service
            string secretValue = configuration["MySecretSetting"];

            // Or using Environment.GetEnvironmentVariable
            string secret = Environment.GetEnvironmentVariable("MySecretSetting");
        }
    }
}
