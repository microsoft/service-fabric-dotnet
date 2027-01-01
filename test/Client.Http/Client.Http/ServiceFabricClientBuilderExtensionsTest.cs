// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Client.Http;

public abstract class ServiceFabricClientBuilderExtensionsTest
{
    readonly ServiceFabricClientBuilder sut = new();

    public sealed class UseExtendedServerValidation : ServiceFabricClientBuilderExtensionsTest
    {
        // Method parameters
        readonly ServerCertificateCustomValidationCallback callback = Mock.Of<ServerCertificateCustomValidationCallback>();

        [Fact]
        public void StoresCallbackInBuilderAndReturnsBuilder()
        {
            ServiceFabricClientBuilder actual = sut.UseExtendedServerValidation(callback);

            Assert.Same(sut, actual);
            Assert.Same(callback, sut.Container[typeof(ServerCertificateCustomValidationCallback)]);
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenBuilderIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(
                () => ServiceFabricClientBuilderExtensions.UseExtendedServerValidation(null, callback));
            Assert.Equal("builder", exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenCallbackIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => sut.UseExtendedServerValidation(null));
            Assert.Equal(nameof(callback), exception.ParamName);
        }
    }
}
