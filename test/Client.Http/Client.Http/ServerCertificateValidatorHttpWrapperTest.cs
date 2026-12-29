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

        // The standard validation decides on these two values alone, without looking at the certificate.
        const SslPolicyErrors acceptedByStandardValidation = SslPolicyErrors.None;
        const SslPolicyErrors rejectedByStandardValidation = SslPolicyErrors.RemoteCertificateNotAvailable;

        [Fact]
        public void ThrowsWhenExtendedValidationRejectsCertificateAcceptedByStandardValidation()
        {
            SetupExtendedServerValidation(acceptedByStandardValidation, false);

            _ = Assert.Throws<AuthenticationException>(
                () => sut.ValidateServerCertificate(sender, cert, chain, acceptedByStandardValidation));
        }

        [Fact]
        public void ReturnsTrueWhenExtendedValidationAcceptsCertificateRejectedByStandardValidation()
        {
            SetupExtendedServerValidation(rejectedByStandardValidation, true);

            Assert.True(sut.ValidateServerCertificate(sender, cert, chain, rejectedByStandardValidation));
        }

        [Fact]
        public void ReturnsTrueWhenExtendedValidationDefersToStandardValidationThatAcceptsCertificate()
        {
            SetupExtendedServerValidation(acceptedByStandardValidation, null);

            Assert.True(sut.ValidateServerCertificate(sender, cert, chain, acceptedByStandardValidation));
        }

        [Fact]
        public void ThrowsWhenExtendedValidationDefersToStandardValidationThatRejectsCertificate()
        {
            SetupExtendedServerValidation(rejectedByStandardValidation, null);

            _ = Assert.Throws<AuthenticationException>(
                () => sut.ValidateServerCertificate(sender, cert, chain, rejectedByStandardValidation));
        }

        // Matching specific arguments verifies that the target passes them to the extended validation unchanged.
        void SetupExtendedServerValidation(SslPolicyErrors sslPolicyErrors, bool? result) =>
            extendedServerValidation
                .Setup(_ => _(cert, chain, sslPolicyErrors, serverCommonNames))
                .Returns(result);
    }
}
