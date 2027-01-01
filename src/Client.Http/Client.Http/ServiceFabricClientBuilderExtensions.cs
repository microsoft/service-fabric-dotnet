// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Linq;
using System.Net.Http;

namespace Microsoft.ServiceFabric.Client.Http
{
    /// <summary>
    /// Extensions for IServiceFabricClientBuilder for configuring ServiceFabricHttpClient.
    /// </summary>
    public static class ServiceFabricClientBuilderExtensions
    {
        /// <summary>
        /// Configures a callback that checks the server certificate before the standard validation of the client and returns
        /// the <paramref name="builder"/>.
        /// </summary>
        /// <param name="builder">The client builder.</param>
        /// <param name="callback">
        /// The callback. When it returns <see langword="true"/> or <see langword="false"/>, that result is final and the
        /// standard validation does not run. When it returns <see langword="null"/>, the standard validation decides.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="builder"/> or <paramref name="callback"/> is <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// Requires X509 or claims security. With any other security, <see cref="ServiceFabricClientBuilder.BuildAsync"/>
        /// fails with <see cref="InvalidOperationException"/>.
        /// </remarks>
        public static ServiceFabricClientBuilder UseExtendedServerValidation(
            this ServiceFabricClientBuilder builder,
            ServerCertificateCustomValidationCallback callback)
        {
            if (builder == null)
                throw new ArgumentNullException(nameof(builder));
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));

            builder.Container[typeof(ServerCertificateCustomValidationCallback)] = callback;
            return builder;
        }

        /// <summary>
        /// Configure IServiceFabricClientBuilder to create IServiceFabricClient implementation which communicates with Service Fabric cluster via the REST http gateway using the provided HttpClientHandler and DelegatingHandlers.
        /// </summary>
        /// <param name="builder">Builder </param>
        /// <param name="innerHandler">The inner handler which is responsible for processing the HTTP response messages. When null or not provided, <see cref="System.Net.Http.HttpClientHandler"/> will be used as last handler in channel.</param>
        /// <param name="delegateHandlers">An ordered list of <see cref="System.Net.Http.DelegatingHandler"/> instances to be invoked in HTTP message channel as message flows to and from the last handler in the channel.</param>
        /// <returns>IServiceFabricClientBuilder instance.</returns>
        public static ServiceFabricClientBuilder ConfigureHttpClientSettings(this ServiceFabricClientBuilder builder, HttpClientHandler innerHandler, params DelegatingHandler[] delegateHandlers)
        {
            if (innerHandler == null)
                throw new ArgumentNullException(nameof(innerHandler));

            if (delegateHandlers.Any(handler => handler == null))
                throw new ArgumentException(SR.ErrorNullDelegateHandler);

            builder.Container[typeof(HttpClientHandler)] = innerHandler;
            builder.Container[typeof(DelegatingHandler[])] = delegateHandlers;
            return builder;
        }
    }
}
