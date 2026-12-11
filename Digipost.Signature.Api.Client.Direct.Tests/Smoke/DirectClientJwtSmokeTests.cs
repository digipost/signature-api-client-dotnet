using System.Linq;
using System.Threading.Tasks;
using Digipost.Signature.Api.Client.Core;
using Digipost.Signature.Api.Client.Core.Enums;
using Digipost.Signature.Api.Client.Core.Identifier;
using Digipost.Signature.Api.Client.Core.Tests.Smoke;
using Digipost.Signature.Api.Client.Core.Utilities;
using Digipost.Signature.Api.Client.Direct.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using static Digipost.Signature.Api.Client.Core.Tests.Utilities.CoreDomainUtility;
using static Digipost.Signature.Api.Client.Direct.Tests.Utilities.DomainUtility;

namespace Digipost.Signature.Api.Client.Direct.Tests.Smoke
{
    /// <summary>
    ///     Smoke tests for JWT/mTLS authentication, which is for private organizations. Public organizations use
    ///     certificate authentication, covered by <see cref="DirectClientSmokeTests" />.
    ///     Requires a private organization's certificate issued for mIdP, configured under
    ///     <c>JwtCertificate:Path:Absolute</c> and <c>JwtCertificate:Password</c> in the same secrets file as the
    ///     certificate authentication smoke tests' certificate. Its CA chain must be trusted locally for the mTLS
    ///     handshake with mIdP to succeed. The build pipeline sets both up in <c>.github/workflows/test.yml</c>.
    ///     Private organizations cannot request authenticated signatures, so jobs here use
    ///     <see cref="SignatureType.AdvancedSignature" />. The tests only create jobs: auto-signing (devmodesign) is
    ///     not available on the JWT/mTLS API host yet.
    /// </summary>
    public class DirectJwtSmokeTestsFixture : SmokeTests
    {
        public const string ClientId = "01a217aa-fc29-7393-b98d-7521b14862c1";
        public const string AccountIdValue = "397";
        public const string PrivateOrganizationNumber = "810304642";

        /// <summary>
        ///     An organization that <see cref="AccountIdValue" /> is authorized to send on behalf of.
        /// </summary>
        public const string BrokeredOrganizationNumber = "910909142";

        // Created on first use rather than in the constructor, so a missing JwtCertificate:* fails each test with
        // the certificate reader's exception instead of failing the class fixture.
        private readonly System.Lazy<DirectClient> _directClient = new System.Lazy<DirectClient>(() => CreateDirectClient(Endpoint));

        public DirectClient DirectClient => _directClient.Value;

        private static DirectClient CreateDirectClient(Environment environment)
        {
            var serviceProvider = LoggingUtility.CreateServiceProviderAndSetUpLogging();

            var clientConfig = new ClientConfiguration(environment, GetJwtSmokeTestCertificate(), ClientId, new AccountId(AccountIdValue), new Sender(PrivateOrganizationNumber))
            {
                LogRequestAndResponse = true,
                CertificateValidationPreferences = {ValidateSenderCertificate = false}
            };

            return new DirectClient(clientConfig, serviceProvider.GetService<ILoggerFactory>());
        }
    }

    public class DirectClientJwtSmokeTests : IClassFixture<DirectJwtSmokeTestsFixture>
    {
        private readonly DirectJwtSmokeTestsFixture _fixture;

        public DirectClientJwtSmokeTests(DirectJwtSmokeTestsFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Can_create_job_with_one_signer()
        {
            var signer = new PersonalIdentificationNumber("01048200229");
            var job = new Job("Job title", GetSingleDirectDocument(), new[] {AdvancedSigner(signer)}, "Reference", GetExitUrls());

            var jobResponse = await _fixture.DirectClient.Create(job).ConfigureAwait(false);

            AssertJobCreatedFor(jobResponse, signer);
        }

        [Fact]
        public async Task Can_create_job_with_multiple_documents()
        {
            var signer = new PersonalIdentificationNumber("01048200229");
            var job = new Job("Job title", GetMultipleDirectDocuments(), new[] {AdvancedSigner(signer)}, "Reference", GetExitUrls());

            var jobResponse = await _fixture.DirectClient.Create(job).ConfigureAwait(false);

            AssertJobCreatedFor(jobResponse, signer);
        }

        [Fact]
        public async Task Can_create_pollable_job()
        {
            var signer = new PersonalIdentificationNumber("12345678910");
            var sender = new Sender(DirectJwtSmokeTestsFixture.PrivateOrganizationNumber);
            var job = new Job("Job title", GetSingleDirectDocument(), new[] {AdvancedSigner(signer)}, "Reference", GetExitUrls(), sender, StatusRetrievalMethod.Polling);

            var jobResponse = await _fixture.DirectClient.Create(job).ConfigureAwait(false);

            AssertJobCreatedFor(jobResponse, signer);
        }

        [Fact]
        public async Task Can_create_job_on_behalf_of_another_sender()
        {
            var signer = new PersonalIdentificationNumber("01048200229");
            var brokeredSender = new Sender(DirectJwtSmokeTestsFixture.BrokeredOrganizationNumber);
            var job = new Job("Job title", GetSingleDirectDocument(), new[] {AdvancedSigner(signer)}, "Reference", GetExitUrls(), brokeredSender);

            var jobResponse = await _fixture.DirectClient.Create(job).ConfigureAwait(false);

            AssertJobCreatedFor(jobResponse, signer);
        }

        private static Signer AdvancedSigner(SignerIdentifier identifier)
        {
            return new Signer(identifier) {SignatureType = SignatureType.AdvancedSignature};
        }

        private static void AssertJobCreatedFor(JobResponse jobResponse, PersonalIdentificationNumber signer)
        {
            Assert.True(jobResponse.JobId > 0);
            var signerResponse = Assert.Single(jobResponse.Signers);
            Assert.True(signer.IsSameAs(signerResponse.Identifier), $"Expected the job's signer to be {signer}, but was {signerResponse.Identifier}.");
            Assert.NotNull(signerResponse.RedirectUrl);
        }
    }
}
