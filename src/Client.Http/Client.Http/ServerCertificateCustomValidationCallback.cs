// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System.Collections.Generic;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace Microsoft.ServiceFabric.Client.Http;

/// <summary>Checks a server certificate before the standard validation of the client.</summary>
/// <param name="certificate">
/// The certificate that the server presented, or <see langword="null"/> if it presented none. Do not dispose or keep it.
/// </param>
/// <param name="chain">
/// The chain that .NET built for the certificate, or <see langword="null"/> if there is none. Do not dispose or keep it.
/// </param>
/// <param name="sslPolicyErrors">The errors that .NET found in the certificate.</param>
/// <param name="serverCommonNames">The server common names in the current security settings. Empty if there are none.</param>
/// <returns>
/// <see langword="true"/> to accept the certificate or <see langword="false"/> to reject it, in both cases without the
/// standard validation; <see langword="null"/> to let the standard validation decide.
/// </returns>
/// <remarks>Calls can run concurrently. If the callback throws, the connection fails.</remarks>
public delegate bool? ServerCertificateCustomValidationCallback(
    X509Certificate2 certificate,
    X509Chain chain,
    SslPolicyErrors sslPolicyErrors,
    IReadOnlyCollection<string> serverCommonNames);
