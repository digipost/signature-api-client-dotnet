using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using Digipost.Api.Client.Shared.Certificate;
using Digipost.Signature.Api.Client.Core.Exceptions;
using Digipost.Signature.Api.Client.Core.Internal;
using Digipost.Signature.Api.Client.Core.Internal.Enums;
using Microsoft.Extensions.Logging;
using Schemas;

namespace Digipost.Signature.Api.Client.Core
{
    public abstract class BaseClient
    {
        protected const int TooManyRequestsStatusCode = 429;
        public static string NextPermittedPollTimeHeader = "X-Next-permitted-poll-time";

        private HttpClient _httpClient;
        private readonly ILogger<BaseClient> _logger;
        private readonly ILoggerFactory _loggerFactory;

        protected BaseClient(ClientConfiguration clientConfiguration, ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<BaseClient>();
            _loggerFactory = loggerFactory;

            ClientConfiguration = clientConfiguration;
            HttpClient = CreateHttpClient();
            RequestHelper = new RequestHelper(HttpClient, _loggerFactory);
        }

        public ClientConfiguration ClientConfiguration { get; }

        internal HttpClient HttpClient
        {
            get => _httpClient;
            set
            {
                _httpClient = value;
                RequestHelper = new RequestHelper(value, _loggerFactory);
            }
        }

        internal RequestHelper RequestHelper { get; private set; }

        protected Sender CurrentSender(Sender jobSender)
        {
            var sender = jobSender ?? ClientConfiguration.GlobalSender;
            if (sender == null)
            {
                throw new SenderNotSpecifiedException();
            }

            if (!ClientConfiguration.CertificateValidationPreferences.ValidateSenderCertificate)
            {
                _logger.LogWarning($"Validation of {nameof(Sender)} certificate is disabled and should only be disabled under special circumstances. This validation is in place to give a better descriptions in case of an invalid sender certificate.");

                return sender;
            }

            ValidateSenderCertificateThrowIfInvalid();

            return sender;
        }

        private void ValidateSenderCertificateThrowIfInvalid()
        {
            var validationResult = CertificateValidator.ValidateCertificateAndChain(ClientConfiguration.Certificate, ClientConfiguration.Environment.AllowedChainCertificates);

            if (validationResult.Type != CertificateValidationType.Valid)
            {
                throw new CertificateException($"Certificate used for {nameof(sender)} is not valid. Are you trying to use a test certificate in a production environment or the other way around? The reason is '{validationResult.Type}', description: '{validationResult.Message}'", null);
            }
        }

        private HttpClient CreateHttpClient()
        {
            var delegatingHandlers = new List<DelegatingHandler>();

            if (ClientConfiguration.UsesJwtAuthentication)
            {
                delegatingHandlers.Add(new BearerTokenAuthenticationHandler(new TokenProvider(ClientConfiguration)));
            }

            delegatingHandlers.Add(new XsdRequestValidationHandler());
            delegatingHandlers.Add(new UserAgentHandler());
            delegatingHandlers.Add(new LoggingHandler(ClientConfiguration, _loggerFactory));

            var client = HttpClientFactory.Create(
                CreateHttpClientHandler(ClientConfiguration.WebProxy, ClientConfiguration.Credential),
                delegatingHandlers.ToArray()
            );

            client.Timeout = TimeSpan.FromMilliseconds(ClientConfiguration.HttpClientTimeoutInMilliseconds);
            client.BaseAddress = ClientConfiguration.ApiUrl;

            return client;
        }

        internal HttpClientHandler CreateHttpClientHandler(WebProxy proxy = null, NetworkCredential credential = null)
        {
            HttpClientHandler handler = new HttpClientHandler();
            if (proxy != null)
            {
                proxy.Credentials = credential;
                handler.Proxy = proxy;
                handler.UseProxy = true;
                handler.UseDefaultCredentials = false;
            }

            // With JWT/mTLS authentication the certificate is presented only to mIdP (see TokenProvider), never to
            // the Signature API itself. Without it, the certificate authenticates every request to the API directly.
            if (!ClientConfiguration.UsesJwtAuthentication)
            {
                var clientCertificates = new X509Certificate2Collection {ClientConfiguration.Certificate};
                handler.ClientCertificates.AddRange(clientCertificates);
            }

            handler.ServerCertificateCustomValidationCallback = ValidateServerCertificateThrowIfInvalid;

            return handler;
        }

        private bool ValidateServerCertificateThrowIfInvalid(HttpRequestMessage message, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslpolicyerrors)
        {
            if (!ClientConfiguration.CertificateValidationPreferences.ValidateResponseCertificate)
            {
                _logger.LogWarning("Validation of response certificate is disabled and should only be disabled under special circumstances. This validation is in place to ensure that the response is from the server you are  expecting.");
                return true;
            }

            // The Signature API's host for JWT/mTLS authentication has an ordinary web-PKI certificate with no
            // organization number, so it gets .NET's default validation (system trust store + hostname
            // verification) instead of the organization-number pinning below.
            if (ClientConfiguration.UsesJwtAuthentication)
            {
                if (sslpolicyerrors != SslPolicyErrors.None)
                {
                    throw new SecurityException($"Certificate received in the response from '{message.RequestUri?.Host}' is not valid. The reason is '{sslpolicyerrors}'.", null);
                }

                return true;
            }

            var x509Certificate2 = new X509Certificate2(certificate);

            var validationResult = CertificateValidator.ValidateCertificateAndChain(x509Certificate2, ClientConfiguration.ServerCertificateOrganizationNumber, ClientConfiguration.Environment.AllowedChainCertificates);

            if (validationResult.Type != CertificateValidationType.Valid)
            {
                throw new SecurityException($"Certificate received in the response is not valid. The reason is '{validationResult.Type}', description: '{validationResult.Message}'", null);
            }

            return true;
        }

        internal static Uri RelativeUrl(Sender sender, JobType jobType, HttpMethod httpMethod)
        {
            var relativeUri = $"/api/{sender.OrganizationNumber}/{jobType.ToString().ToLower()}/signature-jobs";

            var shouldAppendQueryParameter = httpMethod == HttpMethod.Get;
            var pollingQueueDefined = !string.IsNullOrEmpty(sender.PollingQueue.Name);

            if (shouldAppendQueryParameter && pollingQueueDefined)
            {
                relativeUri += $"?{PollingQueue.QueryParameterName}={sender.PollingQueue.Name}";
            }

            return new Uri(relativeUri, UriKind.Relative);
        }
    }
}
