using System.Linq;
using System.Security.Cryptography.X509Certificates;
using Digipost.Signature.Api.Client.Core.Exceptions;
using Digipost.Signature.Api.Client.Core.Tests.Stubs;
using Xunit;
using static Digipost.Signature.Api.Client.Core.Tests.Utilities.CoreDomainUtility;

namespace Digipost.Signature.Api.Client.Core.Tests
{
    public class BaseClientTests
    {
        public class ConstructorMethod : BaseClientTests
        {
            [Fact]
            public void Initializes_with_properties()
            {
                //Arrange
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, GetBringCertificate(), JwtClientId, GetAccountId())
                {
                    HttpClientTimeoutInMilliseconds = 1441
                };

                //Act
                var clientStub = new ClientStub(clientConfiguration);

                //Assert
                Assert.Equal(clientConfiguration, clientStub.ClientConfiguration);
                Assert.NotNull(clientStub.RequestHelper);
                Assert.Equal(clientConfiguration.HttpClientTimeoutInMilliseconds, clientStub.HttpClient.Timeout.TotalMilliseconds);
            }

            [Fact]
            public void Initializes_with_jwt_auth_config()
            {
                //Arrange
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, GetBringCertificate(), "client-id", new AccountId("123456"), new Sender(BringPublicOrganizationNumber));

                //Act
                var clientStub = new ClientStub(clientConfiguration);

                //Assert
                Assert.Equal(clientConfiguration, clientStub.ClientConfiguration);
                Assert.NotNull(clientStub.RequestHelper);
            }

            [Fact]
            public void Initializes_without_jwt_auth_config()
            {
                //Arrange
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, GetBringCertificate(), new Sender(BringPublicOrganizationNumber));

                //Act
                var clientStub = new ClientStub(clientConfiguration);

                //Assert
                Assert.Equal(clientConfiguration, clientStub.ClientConfiguration);
                Assert.NotNull(clientStub.RequestHelper);
            }
        }

        public class BaseAddressProperty : BaseClientTests
        {
            [Fact]
            public void Is_certificate_authentication_host_without_jwt_authentication()
            {
                //Arrange
                //Act
                var clientStub = new ClientStub(new ClientConfiguration(Environment.DifiTest, GetBringCertificate()));

                //Assert
                Assert.Equal(Environment.DifiTest.Url, clientStub.HttpClient.BaseAddress);
            }

            [Fact]
            public void Is_jwt_authentication_host_with_jwt_authentication()
            {
                //Arrange
                //Act
                var clientStub = new ClientStub(new ClientConfiguration(Environment.DifiTest, GetBringCertificate(), JwtClientId, GetAccountId()));

                //Assert
                Assert.Equal(Environment.DifiTest.JwtAuthenticationUrl, clientStub.HttpClient.BaseAddress);
            }
        }

        public class CreateHttpClientHandlerMethod : BaseClientTests
        {
            [Fact]
            public void Presents_certificate_to_signature_api_without_jwt_authentication()
            {
                //Arrange
                var certificate = GetBringCertificate();
                var clientStub = new ClientStub(new ClientConfiguration(Environment.DifiTest, certificate));

                //Act
                var handler = clientStub.CreateHttpClientHandler();

                //Assert
                Assert.Contains(certificate, handler.ClientCertificates.Cast<X509Certificate2>());
            }

            [Fact]
            public void Does_not_present_certificate_to_signature_api_with_jwt_authentication()
            {
                //Arrange
                var clientStub = new ClientStub(new ClientConfiguration(Environment.DifiTest, GetBringCertificate(), JwtClientId, GetAccountId()));

                //Act
                var handler = clientStub.CreateHttpClientHandler();

                //Assert
                Assert.Empty(handler.ClientCertificates);
            }
        }

        public class CurrentSenderMethod : BaseClientTests
        {
            [Fact]
            public void Can_disable_sender_certificate_validation()
            {
                //Arrange
                var sender = new Sender(BringPublicOrganizationNumber);
                var incorrectSenderCertificate = GetPostenTestCertificate();
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, incorrectSenderCertificate, JwtClientId, GetAccountId())
                {
                    CertificateValidationPreferences = {ValidateSenderCertificate = false}
                };
                var client = new ClientStub(clientConfiguration);

                //Act
                var actual = client.GetCurrentSender(sender);

                //Assert
            }

            [Fact]
            public void Returns_client_client_configuration_sender_if_only_set()
            {
                //Arrange
                var expected = new Sender(BringPublicOrganizationNumber);
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, GetBringCertificate(), JwtClientId, GetAccountId(), expected)
                {
                    CertificateValidationPreferences = {ValidateSenderCertificate = false}
                };
                var client = new ClientStub(clientConfiguration);

                //Act
                var actual = client.GetCurrentSender(null);

                //Assert
                Assert.Equal(expected, actual);
            }

            [Fact]
            public void Returns_job_sender_if_both_set()
            {
                //Arrange
                var expected = new Sender(BringPublicOrganizationNumber);
                var clientConfigurationSender = new Sender(PostenOrganizationNumber);
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, GetBringCertificate(), JwtClientId, GetAccountId(), clientConfigurationSender)
                {
                    CertificateValidationPreferences = {ValidateSenderCertificate = false}
                };
                var client = new ClientStub(clientConfiguration);

                //Act
                var actual = client.GetCurrentSender(expected);

                //Assert
                Assert.Equal(expected, actual);
            }

            [Fact]
            public void Returns_job_sender_if_only_set()
            {
                //Arrange
                var expected = new Sender(BringPublicOrganizationNumber);
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, GetBringCertificate(), JwtClientId, GetAccountId())
                {
                    CertificateValidationPreferences = {ValidateSenderCertificate = false}
                };
                var client = new ClientStub(clientConfiguration);

                //Act
                var actual = client.GetCurrentSender(expected);

                //Assert
                Assert.Equal(expected, actual);
            }

            [Fact]
            public void Throws_exception_on_no_sender()
            {
                //Arrange
                var clientConfiguration = new ClientConfiguration(Environment.DifiTest, GetPostenTestCertificate(), JwtClientId, GetAccountId());
                var client = new ClientStub(clientConfiguration);

                //Act
                Assert.Throws<SenderNotSpecifiedException>(() => client.GetCurrentSender(null));
            }
        }
    }
}
