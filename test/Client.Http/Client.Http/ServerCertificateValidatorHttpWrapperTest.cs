// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Fuzzy;
using Microsoft.ServiceFabric.Common.Security;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Client.Http;

public abstract class ServerCertificateValidatorHttpWrapperTest
{
    readonly ServerCertificateValidatorHttpWrapper sut;

    // Constructor parameters
    readonly RemoteX509SecuritySettings remoteX509SecuritySettings;
    readonly Mock<ServerCertificateCustomValidationCallback> extendedServerValidation = new();

    readonly List<string> serverCommonNames = fuzzy.List(fuzzy.String);

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ServerCertificateValidatorHttpWrapperTest()
    {
        remoteX509SecuritySettings = new(serverCommonNames.Select(name => new X509Name(name)).ToList());
        sut = new(remoteX509SecuritySettings, extendedServerValidation.Object);
    }

    public sealed class ValidateServerCertificate : ServerCertificateValidatorHttpWrapperTest
    {
        // Method parameters
        readonly object sender = new();
        readonly X509Certificate2 cert = Mock.Of<X509Certificate2>();
        readonly X509Chain chain = Mock.Of<X509Chain>();

        [Fact]
        public void ThrowsWhenExtendedValidationRejectsCertificateAcceptedByStandardValidation()
        {
            const SslPolicyErrors sslPolicyErrors = SslPolicyErrors.None;
            SetupExtendedServerValidation(sslPolicyErrors, false);

            _ = Assert.Throws<AuthenticationException>(
                () => sut.ValidateServerCertificate(sender, cert, chain, sslPolicyErrors));
        }

        [Fact]
        public void ReturnsTrueWhenExtendedValidationAcceptsCertificateRejectedByStandardValidation()
        {
            const SslPolicyErrors sslPolicyErrors = SslPolicyErrors.RemoteCertificateChainErrors;
            SetupExtendedServerValidation(sslPolicyErrors, true);

            Assert.True(sut.ValidateServerCertificate(sender, cert, chain, sslPolicyErrors));
        }

        [Fact]
        public void ReturnsTrueWhenExtendedValidationDefersToStandardValidationThatAcceptsCertificate()
        {
            const SslPolicyErrors sslPolicyErrors = SslPolicyErrors.None;
            SetupExtendedServerValidation(sslPolicyErrors, null);

            Assert.True(sut.ValidateServerCertificate(sender, cert, chain, sslPolicyErrors));
        }

        [Fact]
        public void ThrowsWhenExtendedValidationDefersToStandardValidationThatRejectsCertificate()
        {
            const SslPolicyErrors sslPolicyErrors = SslPolicyErrors.RemoteCertificateNotAvailable;
            SetupExtendedServerValidation(sslPolicyErrors, null);

            _ = Assert.Throws<AuthenticationException>(
                () => sut.ValidateServerCertificate(sender, cert, chain, sslPolicyErrors));
        }

        // Matching specific arguments verifies that the target passes them to the extended validation unchanged.
        void SetupExtendedServerValidation(SslPolicyErrors sslPolicyErrors, bool? result) =>
            extendedServerValidation
                .Setup(_ => _(cert, chain, sslPolicyErrors, serverCommonNames))
                .Returns(result);
    }
}
