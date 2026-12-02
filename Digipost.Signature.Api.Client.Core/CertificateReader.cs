using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json;

namespace Digipost.Signature.Api.Client.Core
{ 
    public class CertificateReader
    {
        private readonly ILogger<CertificateReader> _logger;

        private CertificateReader(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<CertificateReader>();
        }

        public static X509Certificate2 ReadCertificate()
        {
            var certificateReader = new CertificateReader(new NullLoggerFactory());
            return certificateReader.ReadCertificatePrivate();
        }

        public static X509Certificate2 ReadCertificate(ILoggerFactory loggerFactory)
        {
            var certificateReader = new CertificateReader(loggerFactory);
            return certificateReader.ReadCertificatePrivate();
        }
        
        /// <summary>
        ///     Reads the certificate configured under <c>{configurationPrefix}:Path:Absolute</c> and
        ///     <c>{configurationPrefix}:Password</c> instead of the default <c>Certificate</c> prefix. Lets tests use a
        ///     second certificate, e.g. a private organization's certificate for JWT/mTLS authentication alongside a
        ///     public organization's certificate for certificate authentication.
        /// </summary>
        internal static X509Certificate2 ReadCertificate(ILoggerFactory loggerFactory, string configurationPrefix)
        {
            var certificateReader = new CertificateReader(loggerFactory);
            return certificateReader.ReadCertificatePrivate(configurationPrefix);
        }

        X509Certificate2 ReadCertificatePrivate(string configurationPrefix = "Certificate")
        {
            var pathToSecrets = $"{System.Environment.GetEnvironmentVariable("HOME")}/.microsoft/usersecrets/organization-certificate/secrets.json";
            _logger.LogDebug($"Reading certificate details from secrets file: {pathToSecrets}");
            var fileExists = File.Exists(pathToSecrets);

            if (!fileExists)
            {
                _logger.LogDebug($"Did not find file at {pathToSecrets}");
            }
            
            var certificateConfig = File.ReadAllText(pathToSecrets);
            var deserializeObject = JsonConvert.DeserializeObject<Dictionary<string, string>>(certificateConfig);

            deserializeObject.TryGetValue($"{configurationPrefix}:Path:Absolute", out var certificatePath);
            deserializeObject.TryGetValue($"{configurationPrefix}:Password", out var certificatePassword);

            _logger.LogDebug("Reading certificate from path found in secrets file: " + certificatePath);
            var certExists = File.Exists(certificatePath);

            if (!certExists)
            {
                _logger.LogDebug($"Did not find file at {certificatePath}");
            }
            return new X509Certificate2(certificatePath, certificatePassword, X509KeyStorageFlags.Exportable);
        }
    }
}
