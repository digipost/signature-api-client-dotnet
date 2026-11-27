using System;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using Digipost.Api.Client.Shared.Certificate;
using Digipost.Signature.Api.Client.Core.Internal.Asice;
using Digipost.Signature.Api.Client.Core.Tests.Utilities;
using Xunit;

namespace Digipost.Signature.Api.Client.Core.Tests
{
    public class ClientConfigurationTests
    {
        public class ConstructorMethod : ClientConfigurationTests
        {
            [Fact(Skip = "Skipping - does not run on Linux yet.")]
            public void Constructor_with_certificate_thumbprint()
            {
                //Arrange
                var environment = Environment.DifiTest;
                var sender = CoreDomainUtility.GetSender();

                var certificate = CertificateUtility.SenderCertificate("2d 7f 30 dd 05 d3 b7 fc 7a e5 97 3a 73 f8 49 08 3b 20 40 ed");

                //Act
                var clientConfiguration = new ClientConfiguration(
                    environment,
                    certificate.Thumbprint, CoreDomainUtility.JwtClientId, CoreDomainUtility.GetAccountId(), sender);

                //Assert
                Assert.Equal(environment, clientConfiguration.Environment);
                Assert.Equal(sender, clientConfiguration.GlobalSender);
                Assert.Equal(certificate, clientConfiguration.Certificate);
            }

            [Fact]
            public void Constructor_with_no_sender_and_certificate_thumbprint_exists()
            {
                //Arrange

                //Act
                new ClientConfiguration(Environment.DifiTest, CoreDomainUtility.GetPostenTestCertificate(), CoreDomainUtility.JwtClientId, CoreDomainUtility.GetAccountId());

                //Assert
            }

            [Fact]
            public void Constructor_with_client_id_and_account_id()
            {
                //Arrange
                var environment = Environment.DifiTest;
                var sender = CoreDomainUtility.GetSender();
                var x509Certificate = CoreDomainUtility.GetTestCertificate();
                var accountId = new AccountId("123456");

                //Act
                var clientConfiguration = new ClientConfiguration(
                    environment,
                    x509Certificate,
                    "client-id",
                    accountId,
                    sender);

                //Assert
                Assert.Equal(environment, clientConfiguration.Environment);
                Assert.Equal(sender, clientConfiguration.GlobalSender);
                Assert.Equal(x509Certificate, clientConfiguration.Certificate);
                Assert.Equal("client-id", clientConfiguration.ClientId);
                Assert.Equal(accountId, clientConfiguration.AccountId);
            }

            [Theory]
            [InlineData(null)]
            [InlineData("")]
            [InlineData("   ")]
            public void Throws_on_blank_client_id(string clientId)
            {
                //Arrange
                //Act
                //Assert
                Assert.Throws<ArgumentException>(() => new ClientConfiguration(
                    Environment.DifiTest,
                    CoreDomainUtility.GetTestCertificate(),
                    clientId,
                    new AccountId("123456")));
            }

            [Fact]
            public void Throws_on_null_account_id()
            {
                //Arrange
                //Act
                //Assert
                Assert.Throws<ArgumentException>(() => new ClientConfiguration(
                    Environment.DifiTest,
                    CoreDomainUtility.GetTestCertificate(),
                    "client-id",
                    null));
            }

            [Fact]
            public void Constructor_with_client_id_and_account_id_uses_jwt_authentication()
            {
                //Arrange
                //Act
                var clientConfiguration = new ClientConfiguration(
                    Environment.DifiTest,
                    CoreDomainUtility.GetTestCertificate(),
                    CoreDomainUtility.JwtClientId,
                    CoreDomainUtility.GetAccountId());

                //Assert
                Assert.True(clientConfiguration.UsesJwtAuthentication);
            }

            [Fact]
            public void Constructor_with_certificate_without_jwt_authentication()
            {
                //Arrange
                var environment = Environment.DifiTest;
                var sender = CoreDomainUtility.GetSender();
                var x509Certificate = CoreDomainUtility.GetTestCertificate();

                //Act
                var clientConfiguration = new ClientConfiguration(
                    environment,
                    x509Certificate, sender);

                //Assert
                Assert.Equal(environment, clientConfiguration.Environment);
                Assert.Equal(sender, clientConfiguration.GlobalSender);
                Assert.Equal(x509Certificate, clientConfiguration.Certificate);
                Assert.Null(clientConfiguration.ClientId);
                Assert.Null(clientConfiguration.AccountId);
                Assert.False(clientConfiguration.UsesJwtAuthentication);
            }

            [Fact]
            public void Constructor_with_no_sender_without_jwt_authentication()
            {
                //Arrange
                //Act
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, CoreDomainUtility.GetPostenTestCertificate());

                //Assert
                Assert.Null(clientConfiguration.GlobalSender);
                Assert.False(clientConfiguration.UsesJwtAuthentication);
            }
        }

        public class ApiUrlProperty : ClientConfigurationTests
        {
            [Fact]
            public void Is_environment_url_without_jwt_authentication()
            {
                //Arrange
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, CoreDomainUtility.GetTestCertificate());

                //Act
                var apiUrl = clientConfiguration.ApiUrl;

                //Assert
                Assert.Equal(new Uri("https://api.difitest.signering.posten.no"), apiUrl);
            }

            [Fact]
            public void Is_jwt_authentication_url_with_jwt_authentication()
            {
                //Arrange
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, CoreDomainUtility.GetTestCertificate(), CoreDomainUtility.JwtClientId, CoreDomainUtility.GetAccountId());

                //Act
                var apiUrl = clientConfiguration.ApiUrl;

                //Assert
                Assert.Equal(new Uri("https://api.sign.difitest.digipost.no"), apiUrl);
            }

            [Fact]
            public void Throws_configuration_exception_with_jwt_authentication_when_environment_has_no_jwt_authentication_url()
            {
                //Arrange
                var environment = Environment.DifiTest;
                environment.JwtAuthenticationUrl = null;
                var clientConfiguration = new ClientConfiguration(environment, CoreDomainUtility.GetTestCertificate(), CoreDomainUtility.JwtClientId, CoreDomainUtility.GetAccountId());

                //Act
                //Assert
                Assert.Throws<Digipost.Signature.Api.Client.Core.Exceptions.ConfigurationException>(() => clientConfiguration.ApiUrl);
            }
        }

        public class EnableDocumentBundleDiskDumpMethod : ClientConfigurationTests
        {
            [Fact]
            public void Adds_document_bundle_to_disk_processor()
            {
                //Arrange
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, CoreDomainUtility.GetPostenTestCertificate(), CoreDomainUtility.JwtClientId, CoreDomainUtility.GetAccountId());

                //Act
                clientConfiguration.EnableDocumentBundleDiskDump(@"\\vmware-host\Shared Folders\Downloads");

                //Assert
                Assert.Contains(clientConfiguration.DocumentBundleProcessors, p => p.GetType() == typeof(DocumentBundleToDiskProcessor));
            }
        }
    }
}
