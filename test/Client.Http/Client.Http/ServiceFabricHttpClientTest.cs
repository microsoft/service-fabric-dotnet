// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Fuzzy;
using Microsoft.ServiceFabric.Common.Security;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Client.Http;

public abstract class ServiceFabricHttpClientTest
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class CreateAsync : ServiceFabricHttpClientTest, IDisposable
    {
        // Method parameters
        readonly ServiceFabricClientBuilder builder = new();
        readonly CancellationToken cancellation = TestContext.Current.CancellationToken;

        readonly HttpClientHandler httpClientHandler = new();
        readonly Mock<ServerCertificateCustomValidationCallback> callback = new();

        // Server certificate parameters of the callback
        readonly X509Certificate2 certificate = CreateCertificate();
        readonly X509Chain chain = Mock.Of<X509Chain>();
        readonly List<string> serverCommonNames = fuzzy.List(fuzzy.String);

        // The standard validation decides on these two values alone, without looking at the certificate.
        const SslPolicyErrors acceptedByStandardValidation = SslPolicyErrors.None;
        const SslPolicyErrors rejectedByStandardValidation = SslPolicyErrors.RemoteCertificateNotAvailable;

        void IDisposable.Dispose()
        {
            certificate.Dispose();
            httpClientHandler.Dispose();
        }

        [Theory, InlineData(SecurityType.Claims), InlineData(SecurityType.X509)]
        public async Task AcceptsCertificateAcceptedByStandardValidationWhenCallbackIsNotConfigured(SecurityType security)
        {
            UseSecurity(security, WithNames(serverCommonNames));
            using IServiceFabricClient client = await ServiceFabricHttpClient.CreateAsync(builder, cancellation);

            Assert.True(ValidateCertificate(acceptedByStandardValidation));
        }

        [Theory, InlineData(SecurityType.Claims), InlineData(SecurityType.X509)]
        public async Task RejectsCertificateRejectedByStandardValidationWhenCallbackIsNotConfigured(SecurityType security)
        {
            UseSecurity(security, WithNames(serverCommonNames));
            using IServiceFabricClient client = await ServiceFabricHttpClient.CreateAsync(builder, cancellation);

            _ = Assert.Throws<AuthenticationException>(() => ValidateCertificate(rejectedByStandardValidation));
        }

        [Theory, InlineData(SecurityType.Claims), InlineData(SecurityType.X509)]
        public async Task AcceptsCertificateRejectedByStandardValidationWhenCallbackReturnsTrue(SecurityType security)
        {
            UseSecurity(security, WithNames(serverCommonNames));
            _ = SetupCallback(rejectedByStandardValidation, serverCommonNames).Returns(true);
            using IServiceFabricClient client = await CreateClientWithCallback();

            Assert.True(ValidateCertificate(rejectedByStandardValidation));
        }

        [Theory, InlineData(SecurityType.Claims), InlineData(SecurityType.X509)]
        public async Task RejectsCertificateAcceptedByStandardValidationWhenCallbackReturnsFalse(SecurityType security)
        {
            UseSecurity(security, WithNames(serverCommonNames));
            _ = SetupCallback(acceptedByStandardValidation, serverCommonNames).Returns(false);
            using IServiceFabricClient client = await CreateClientWithCallback();

            _ = Assert.Throws<AuthenticationException>(() => ValidateCertificate(acceptedByStandardValidation));
        }

        [Theory, InlineData(SecurityType.Claims), InlineData(SecurityType.X509)]
        public async Task AcceptsCertificateAcceptedByStandardValidationWhenCallbackReturnsNull(SecurityType security)
        {
            UseSecurity(security, WithNames(serverCommonNames));
            _ = SetupCallback(acceptedByStandardValidation, serverCommonNames).Returns((bool?)null);
            using IServiceFabricClient client = await CreateClientWithCallback();

            Assert.True(ValidateCertificate(acceptedByStandardValidation));
            VerifyCallback(acceptedByStandardValidation);
        }

        [Theory, InlineData(SecurityType.Claims), InlineData(SecurityType.X509)]
        public async Task RejectsCertificateRejectedByStandardValidationWhenCallbackReturnsNull(SecurityType security)
        {
            UseSecurity(security, WithNames(serverCommonNames));
            _ = SetupCallback(rejectedByStandardValidation, serverCommonNames).Returns((bool?)null);
            using IServiceFabricClient client = await CreateClientWithCallback();

            _ = Assert.Throws<AuthenticationException>(() => ValidateCertificate(rejectedByStandardValidation));
            VerifyCallback(rejectedByStandardValidation);
        }

        [Fact]
        public async Task PropagatesExceptionThrownByCallback()
        {
            var expected = new Exception(fuzzy.String());
            UseSecurity(SecurityType.X509, WithNames(serverCommonNames));
            _ = SetupCallback(acceptedByStandardValidation, serverCommonNames).Throws(expected);
            using IServiceFabricClient client = await CreateClientWithCallback();

            Exception actual = Assert.Throws<Exception>(() => ValidateCertificate(acceptedByStandardValidation));

            Assert.Same(expected, actual);
        }

        [Fact]
        public async Task PassesEmptyServerCommonNamesToCallbackWhenServerIsIdentifiedByThumbprint()
        {
            UseSecurity(SecurityType.X509, WithThumbprint(fuzzy.String()));
            _ = SetupCallback(rejectedByStandardValidation, []).Returns(true);
            using IServiceFabricClient client = await CreateClientWithCallback();

            Assert.True(ValidateCertificate(rejectedByStandardValidation));
        }

        [Theory, InlineData(SecurityType.Claims), InlineData(SecurityType.X509)]
        public async Task PassesUpdatedServerCommonNamesToCallbackAfterSecuritySettingsAreRefreshed(SecurityType security)
        {
            List<string> updatedNames = fuzzy.List(fuzzy.String);
            UseSecurity(security, WithNames(serverCommonNames), WithNames(updatedNames));
            _ = SetupCallback(rejectedByStandardValidation, updatedNames).Returns(true);
            using IServiceFabricClient client = await CreateClientWithCallback();

            await RefreshSecuritySettings(client);

            Assert.True(ValidateCertificate(rejectedByStandardValidation));
        }

        [Theory, InlineData(SecurityType.Claims), InlineData(SecurityType.X509)]
        public async Task UsesSameSecuritySettingsForStandardValidationWhenTheyAreRefreshedDuringCallback(SecurityType security)
        {
            // The standard validation accepts a certificate with this error only if its thumbprint is in the settings.
            const SslPolicyErrors sslPolicyErrors = SslPolicyErrors.RemoteCertificateNameMismatch;
            UseSecurity(security, WithThumbprint(certificate.Thumbprint), WithThumbprint(fuzzy.String()));
            using IServiceFabricClient client = await CreateClientWithCallback();
            _ = SetupCallback(sslPolicyErrors, [])
                .Callback(() => RefreshSecuritySettings(client).GetAwaiter().GetResult())
                .Returns((bool?)null);

            Assert.True(ValidateCertificate(sslPolicyErrors));

            // The next validation uses the refreshed settings.
            callback.Reset();
            _ = Assert.Throws<AuthenticationException>(() => ValidateCertificate(sslPolicyErrors));
        }

        [Fact]
        public async Task KeepsSecuritySettingsWhenTokenRefreshFails()
        {
            // The standard validation accepts a certificate with this error only if its thumbprint is in the settings.
            const SslPolicyErrors sslPolicyErrors = SslPolicyErrors.RemoteCertificateNameMismatch;
            var expected = new Exception(fuzzy.String());
            var settings = new Queue<SecuritySettings>(
            [
                new AzureActiveDirectorySecuritySettings(
                    (_, _) => Task.FromResult($"{fuzzy.Int32():x}"), WithThumbprint(certificate.Thumbprint)),
                new AzureActiveDirectorySecuritySettings(
                    (_, _) => Task.FromException<string>(expected), WithThumbprint(fuzzy.String())),
            ]);
            _ = builder
                .UseEndpoints(new Uri("https://localhost:19080"))
                .UseAzureActiveDirectorySecurity(_ => Task.FromResult(settings.Dequeue()))
                .ConfigureHttpClientSettings(httpClientHandler, new AzureActiveDirectoryClusterHandler());
            using IServiceFabricClient client = await CreateClientWithCallback();

            Exception actual = await Assert.ThrowsAsync<Exception>(() => RefreshSecuritySettings(client));

            Assert.Same(expected, actual);
            Assert.True(ValidateCertificate(sslPolicyErrors));
        }

        [Fact]
        public async Task ThrowsInvalidOperationExceptionWhenCallbackIsConfiguredWithoutSecurity() =>
            await VerifyCallbackIsNotSupported();

        [Fact]
        public async Task ThrowsInvalidOperationExceptionWhenCallbackIsConfiguredWithWindowsSecurity()
        {
            _ = builder.UseWindowsSecurity();

            await VerifyCallbackIsNotSupported();
        }

        async Task VerifyCallbackIsNotSupported()
        {
            _ = builder.UseEndpoints(new Uri("http://localhost:19080")).UseExtendedServerValidation(callback.Object);

            InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => ServiceFabricHttpClient.CreateAsync(builder, cancellation));

            Assert.Equal(SR.ErrorExtendedServerValidationRequiresCertificateSecurity, exception.Message);
        }

        // The client gets the initial settings when it is created and the refreshed settings after that.
        void UseSecurity(SecurityType security, RemoteX509SecuritySettings initial, RemoteX509SecuritySettings refreshed = null)
        {
            var remaining = new Queue<RemoteX509SecuritySettings>([initial, refreshed]);

            _ = security == SecurityType.X509
                ? builder.UseX509Security(_ =>
                    Task.FromResult<SecuritySettings>(new X509SecuritySettings(certificate, remaining.Dequeue())))
                : builder.UseClaimsSecurity(_ =>
                    Task.FromResult<SecuritySettings>(new ClaimsSecuritySettings($"{fuzzy.Int32():x}", remaining.Dequeue())));

            _ = builder
                .UseEndpoints(new Uri("https://localhost:19080"))
                .ConfigureHttpClientSettings(httpClientHandler, new ForbidFirstRequestHandler());
        }

        // Matching specific arguments verifies that the client passes them to the callback unchanged.
        Moq.Language.Flow.ISetup<ServerCertificateCustomValidationCallback, bool?> SetupCallback(
            SslPolicyErrors sslPolicyErrors, List<string> names) =>
            callback.Setup(_ => _(certificate, chain, sslPolicyErrors, names));

        // The callback returns null by default. Only this verifies that the client has called it, once, with these arguments.
        void VerifyCallback(SslPolicyErrors sslPolicyErrors)
        {
            callback.Verify(_ => _(certificate, chain, sslPolicyErrors, serverCommonNames), Times.Once);
            callback.Verify(
                _ => _(
                    It.IsAny<X509Certificate2>(),
                    It.IsAny<X509Chain>(),
                    It.IsAny<SslPolicyErrors>(),
                    It.IsAny<IReadOnlyCollection<string>>()),
                Times.Once);
        }

        async Task<IServiceFabricClient> CreateClientWithCallback() =>
            await ServiceFabricHttpClient.CreateAsync(builder.UseExtendedServerValidation(callback.Object), cancellation);

        bool ValidateCertificate(SslPolicyErrors sslPolicyErrors) =>
            httpClientHandler.ServerCertificateCustomValidationCallback(
                new HttpRequestMessage(), certificate, chain, sslPolicyErrors);

        // The client refreshes its security settings and sends the request again when the server forbids it.
        async Task RefreshSecuritySettings(IServiceFabricClient client) =>
            _ = await ((ServiceFabricHttpClient)client).SendAsync(() => new HttpRequestMessage(), string.Empty, cancellation);

        static RemoteX509SecuritySettings WithNames(List<string> names) =>
            new(names.Select(name => new X509Name(name)).ToList());

        static RemoteX509SecuritySettings WithThumbprint(string thumbprint) =>
            new([thumbprint]);

        static X509Certificate2 CreateCertificate()
        {
            using var key = RSA.Create();
            var request = new CertificateRequest("CN=test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            return request.CreateSelfSigned(DateTimeOffset.Now, DateTimeOffset.Now.AddDays(1));
        }

        sealed class ForbidFirstRequestHandler : DelegatingHandler
        {
            int requests;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation) =>
                Task.FromResult(new HttpResponseMessage(
                    Interlocked.Increment(ref requests) == 1 ? HttpStatusCode.Forbidden : HttpStatusCode.OK));
        }

        // Returns the metadata that the client needs to get a token and forbids all other requests.
        sealed class AzureActiveDirectoryClusterHandler : DelegatingHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation) =>
                Task.FromResult(request.RequestUri.AbsolutePath.EndsWith("GetAadMetadata", StringComparison.Ordinal)
                    ? new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{\"type\":\"aad\",\"metadata\":{\"cluster\":\"test\"}}"),
                    }
                    : new HttpResponseMessage(HttpStatusCode.Forbidden));
        }
    }
}
