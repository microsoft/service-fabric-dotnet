// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Fuzzy;
using Microsoft.ServiceFabric.Client.Http;
using Microsoft.ServiceFabric.Common.Security;
using Xunit;

namespace Microsoft.ServiceFabric.Client;

public abstract class ServerCertificateValidatorTest
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class ValidateCertificate : ServerCertificateValidatorTest, IDisposable
    {
        readonly X509Certificate2 cert;

        readonly string name = fuzzy.String().LettersOrDigits();

        public ValidateCertificate()
        {
            using var key = RSA.Create(2048);
            cert = new CertificateRequest($"CN={name}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
                .CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        }

        void IDisposable.Dispose() =>
            cert.Dispose();

        [Fact]
        public void ReturnsFalseWhenTrustedCertThumbprintIsDifferent()
        {
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([cert.Thumbprint + fuzzy.String()]));

            Assert.False(sut.ValidateCertificate(null, cert, null, SslPolicyErrors.None));
        }

        [Fact]
        public void ReturnsTrueWhenTrustedCertNameMatchesAndIssuerCertThumbprintIsNull()
        {
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name(name)]));

            Assert.True(sut.ValidateCertificate(null, cert, null, SslPolicyErrors.None));
        }
    }
}
