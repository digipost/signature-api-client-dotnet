using Digipost.Signature.Api.Client.Core;

namespace Digipost.Signature.Api.Client.Docs.ClientConfigurationExample
{
    public class CreateClientConfiguration
    {
        /// <summary>
        ///     Certificate authentication, used by public organizations: the certificate signs the document bundle and
        ///     is presented on every request to the Signature API.
        /// </summary>
        public static void FromSecrets()
        {
            const string organizationNumber = "123456789";

            var clientConfiguration = new ClientConfiguration(
                Environment.DifiTest,
                CertificateReader.ReadCertificate(),
                new Sender(organizationNumber));
        }

        /// <summary>
        ///     Certificate authentication, used by public organizations, with the certificate read from the
        ///     certificate store by its thumbprint.
        /// </summary>
        public static void FromThumbprint()
        {
            const string organizationNumber = "123456789";
            const string certificateThumbprint = "3k 7f 30 dd 05 d3 b7 fc...";

            var clientConfiguration = new ClientConfiguration(
                Environment.DifiTest,
                certificateThumbprint,
                new Sender(organizationNumber));
        }

        /// <summary>
        ///     JWT/mTLS authentication, used by private organizations: the certificate signs the document bundle and
        ///     authenticates against mIdP. It is not presented to the Signature API; an access token acquired from mIdP
        ///     is used instead.
        /// </summary>
        public static void FromSecretsWithJwtAuthentication()
        {
            const string organizationNumber = "123456789";
            const string clientId = "your-client-id";
            const string accountId = "your-account-id";

            var clientConfiguration = new ClientConfiguration(
                Environment.DifiTest,
                CertificateReader.ReadCertificate(),
                clientId,
                new AccountId(accountId),
                new Sender(organizationNumber));
        }

        /// <summary>
        ///     JWT/mTLS authentication, used by private organizations, with the certificate read from the certificate
        ///     store by its thumbprint.
        /// </summary>
        public static void FromThumbprintWithJwtAuthentication()
        {
            const string organizationNumber = "123456789";
            const string certificateThumbprint = "3k 7f 30 dd 05 d3 b7 fc...";
            const string clientId = "your-client-id";
            const string accountId = "your-account-id";

            var clientConfiguration = new ClientConfiguration(
                Environment.DifiTest,
                certificateThumbprint,
                clientId,
                new AccountId(accountId),
                new Sender(organizationNumber));
        }
    }
}
