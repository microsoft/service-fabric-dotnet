// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Fuzzy;
using Microsoft.ServiceFabric.Common.Security;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Client.Http;

public abstract class ServiceFabricClientBuilderExtensionsTest
{
    readonly ServiceFabricClientBuilder sut = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class UseExtendedServerValidation : ServiceFabricClientBuilderExtensionsTest, IDisposable
    {
        // Method parameters
        readonly Mock<ServerCertificateCustomValidationCallback> callback = new();

        readonly HttpClientHandler httpClientHandler = new();
        readonly RemoteX509SecuritySettings remoteX509SecuritySettings = new(new List<X509Name> { new(fuzzy.String()) });

        public void Dispose() => httpClientHandler.Dispose();

        [Fact]
        public async Task ValidatesServerCertificateWithCallbackWhenClientUsesX509Security()
        {
            using RSA key = RSA.Create();
            var request = new CertificateRequest("CN=client", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using X509Certificate2 clientCertificate = request.CreateSelfSigned(DateTimeOffset.Now, DateTimeOffset.Now.AddDays(1));
            SecuritySettings securitySettings = new X509SecuritySettings(clientCertificate, remoteX509SecuritySettings);
            sut.UseX509Security(_ => Task.FromResult(securitySettings));

            await VerifyCallbackValidatesServerCertificate();
        }

        [Fact]
        public async Task ValidatesServerCertificateWithCallbackWhenClientUsesClaimsSecurity()
        {
            SecuritySettings securitySettings = new ClaimsSecuritySettings(fuzzy.String(), remoteX509SecuritySettings);
            sut.UseClaimsSecurity(_ => Task.FromResult(securitySettings));

            await VerifyCallbackValidatesServerCertificate();
        }

        [Fact]
        public async Task FailsToBuildClientWithoutSecurity() =>
            await VerifyBuildFails();

        [Fact]
        public async Task FailsToBuildClientWithWindowsSecurity()
        {
            sut.UseWindowsSecurity();

            await VerifyBuildFails();
        }

        async Task VerifyCallbackValidatesServerCertificate()
        {
            // The standard validation always rejects this error, so only the callback can accept the certificate.
            const SslPolicyErrors sslPolicyErrors = SslPolicyErrors.RemoteCertificateNotAvailable;
            X509Certificate2 serverCertificate = Mock.Of<X509Certificate2>();
            X509Chain chain = Mock.Of<X509Chain>();
            callback
                .Setup(_ => _(serverCertificate, chain, sslPolicyErrors, It.IsAny<IReadOnlyCollection<string>>()))
                .Returns(true);

            using IServiceFabricClient client = await sut
                .UseEndpoints(new Uri("https://localhost:19080"))
                .ConfigureHttpClientSettings(httpClientHandler)
                .UseExtendedServerValidation(callback.Object)
                .BuildAsync(TestContext.Current.CancellationToken);

            Assert.True(httpClientHandler.ServerCertificateCustomValidationCallback(
                new HttpRequestMessage(), serverCertificate, chain, sslPolicyErrors));
        }

        async Task VerifyBuildFails()
        {
            sut.UseEndpoints(new Uri("http://localhost:19080")).UseExtendedServerValidation(callback.Object);

            InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.BuildAsync(TestContext.Current.CancellationToken));

            Assert.Equal(SR.ErrorExtendedServerValidationRequiresCertificateSecurity, exception.Message);
        }
    }
}
