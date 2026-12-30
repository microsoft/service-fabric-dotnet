// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Linq;
using System.Net.Http;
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
        readonly HttpRequestMessage sender;
        readonly X509Certificate2 cert;

        readonly string host = fuzzy.String().LettersOrDigits();
        readonly string name = fuzzy.String().LettersOrDigits();

        public ValidateCertificate()
        {
            sender = new HttpRequestMessage(HttpMethod.Get, $"https://{host}/");

            using var key = RSA.Create(2048);
            cert = new CertificateRequest($"CN={name}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
                .CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        }

        void IDisposable.Dispose()
        {
            sender.Dispose();
            cert.Dispose();
        }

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

            Assert.True(sut.ValidateCertificate(sender, cert, null, SslPolicyErrors.None));
        }

        [Fact]
        public void ReturnsTrueWhenNameIsRequestHostAndPlatformFoundNoNameMismatch()
        {
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name(host)]));

            Assert.True(sut.ValidateCertificate(sender, cert, null, SslPolicyErrors.None));
        }

        [Fact]
        public void ReturnsFalseWhenNameIsRequestHostButPlatformFoundNameMismatch()
        {
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name(host)]));

            Assert.False(sut.ValidateCertificate(sender, cert, null, SslPolicyErrors.RemoteCertificateNameMismatch));
        }

        [Fact]
        public void ReturnsFalseWhenNameIsNotRequestHost()
        {
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name(host + fuzzy.String().LettersOrDigits())]));

            Assert.False(sut.ValidateCertificate(sender, cert, null, SslPolicyErrors.None));
        }

        [Fact]
        public void ReturnsTrueWhenNameMatchesAnyCertDnsName()
        {
            string[] dnsNames = fuzzy.Array(DnsName);
            using X509Certificate2 certWithDnsNames = CreateCert(dnsNames);
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name(fuzzy.Element(dnsNames))]));

            Assert.True(sut.ValidateCertificate(sender, certWithDnsNames, null, SslPolicyErrors.RemoteCertificateNameMismatch));
        }

        [Fact]
        public void ReturnsTrueWhenNameMatchesCertWildcardDnsName()
        {
            string domain = DnsName();
            using X509Certificate2 certWithDnsNames = CreateCert($"*.{domain}");
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name($"{Label()}.{domain}")]));

            Assert.True(sut.ValidateCertificate(sender, certWithDnsNames, null, SslPolicyErrors.RemoteCertificateNameMismatch));
        }

        [Fact]
        public void ReturnsFalseWhenNameHasMoreLabelsThanCertWildcardDnsName()
        {
            string domain = DnsName();
            using X509Certificate2 certWithDnsNames = CreateCert($"*.{domain}");
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name($"{DnsName()}.{domain}")]));

            Assert.False(sut.ValidateCertificate(sender, certWithDnsNames, null, SslPolicyErrors.RemoteCertificateNameMismatch));
        }

        [Fact]
        public void ReturnsFalseWhenNameHasSingleLabelAndCertDnsNameIsWildcard()
        {
            using X509Certificate2 certWithDnsNames = CreateCert($"*.{DnsName()}");
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name(Label())]));

            Assert.False(sut.ValidateCertificate(sender, certWithDnsNames, null, SslPolicyErrors.RemoteCertificateNameMismatch));
        }

        [Fact]
        public void ReturnsFalseWhenFirstLabelOfNameDiffersFromCertDnsName()
        {
            string label = Label();
            string domain = DnsName();
            using X509Certificate2 certWithDnsNames = CreateCert($"{label[0]}.{domain}");
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name($"{label}.{domain}")]));

            Assert.False(sut.ValidateCertificate(sender, certWithDnsNames, null, SslPolicyErrors.RemoteCertificateNameMismatch));
        }

        [Fact]
        public void ReturnsFalseWhenNameMatchesCertNameThatIsNotDnsName()
        {
            string email = DnsName();
            SubjectAlternativeNameBuilder subjectAlternativeName = new();
            subjectAlternativeName.AddEmailAddress(email);
            using X509Certificate2 certWithEmail = CreateCert(subjectAlternativeName.Build());
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name(email)]));

            Assert.False(sut.ValidateCertificate(sender, certWithEmail, null, SslPolicyErrors.RemoteCertificateNameMismatch));
        }

        [Fact]
        public void ReturnsFalseWhenCertSubjectAlternativeNameIsMalformed()
        {
            string dnsName = DnsName();
            SubjectAlternativeNameBuilder subjectAlternativeName = new();
            subjectAlternativeName.AddDnsName(dnsName);
            byte[] rawData = subjectAlternativeName.Build().RawData;
            using X509Certificate2 malformedCert = CreateCert(new X509Extension("2.5.29.17", [.. rawData.Take(rawData.Length - 1)], false));
            ServerCertificateValidator sut = new ServerCertificateValidatorHttpWrapper(
                new RemoteX509SecuritySettings([new X509Name(dnsName)]));

            Assert.False(sut.ValidateCertificate(sender, malformedCert, null, SslPolicyErrors.RemoteCertificateNameMismatch));
        }

        static X509Certificate2 CreateCert(params string[] dnsNames)
        {
            SubjectAlternativeNameBuilder subjectAlternativeName = new();
            foreach (string dnsName in dnsNames)
                subjectAlternativeName.AddDnsName(dnsName);

            return CreateCert(subjectAlternativeName.Build());
        }

        static X509Certificate2 CreateCert(X509Extension subjectAlternativeName)
        {
            using var key = RSA.Create(2048);
            CertificateRequest request = new($"CN={Label()}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            request.CertificateExtensions.Add(subjectAlternativeName);
            return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        }

        static string DnsName() =>
            $"{Label()}.{Label()}";

        // Letters and digits don't require escaping in certificate names.
        static string Label() =>
            fuzzy.String().LettersOrDigits();
    }
}
