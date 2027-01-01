// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Microsoft.ServiceFabric.Powershell.Http;

public abstract class ConnectClusterCmdletTest
{
    // Each test runs Connect-SFCluster in a new PowerShell process with its own copy of the module, because the process
    // cannot unload the optional assembly that the module loads from its folder.
    public sealed class UseExtendedServerValidation : ConnectClusterCmdletTest, IDisposable
    {
#if NETFRAMEWORK
        const string powerShell = "powershell.exe";
#else
        const string powerShell = "pwsh";
#endif

        // The client reports the original exception when it does not recognize how HttpClient wraps it, which depends on
        // the version of .NET and the operating system.
        const string certificateRejected =
            "InvalidCredentialsException: |AuthenticationException: Server Cert validation failed";

        const string connected = "Connected Successfully!";

        const string acceptingHandler =
            "public bool? Validate(X509Certificate2 a, X509Chain b, SslPolicyErrors c, IReadOnlyCollection<string> d) " +
            "{ return true; }";
        const string incompatibleHandler = "public bool Validate(X509Certificate2 a) { return true; }";

        readonly string moduleDirectory = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}");
        readonly TcpListener server = new(IPAddress.Loopback, port: 0);

        public UseExtendedServerValidation()
        {
            _ = Directory.CreateDirectory(moduleDirectory);
            foreach (string assembly in new[]
            {
                "Microsoft.Identity.Client.dll",
                "Microsoft.ServiceFabric.Client.Http.dll",
                "Microsoft.ServiceFabric.Powershell.Http.dll",
                "Newtonsoft.Json.dll",
            })
                File.Copy(Path.Combine(AppContext.BaseDirectory, assembly), Path.Combine(moduleDirectory, assembly));

            server.Start();
        }

        void IDisposable.Dispose()
        {
            server.Stop();
            Directory.Delete(moduleDirectory, recursive: true);
        }

        [Fact]
        public async Task KeepsStandardValidationWhenOmitted()
        {
            string output = await ConnectToSecureCluster(acceptingHandler, string.Empty);

            Assert.Matches(certificateRejected, output);
            Assert.DoesNotContain(connected, output);
        }

        [Fact]
        public async Task ConnectsToServerAcceptedByExtendedValidation()
        {
            string output = await ConnectToSecureCluster(acceptingHandler, "-UseExtendedServerValidation");

            Assert.Contains(connected, output);
        }

        [Fact]
        public async Task FailsWhenExtendedValidationIsNotInstalled()
        {
            string output = await ConnectToSecureCluster(handler: null, "-UseExtendedServerValidation");

            Assert.Contains("PSInvalidOperationException: UseExtendedServerValidation is not supported", output);
        }

        // The cmdlet looks for the extended validation only after it accepts the type of security.
        [Theory, InlineData("-AzureActiveDirectory"), InlineData("-DSTS")]
        public async Task SupportsClaimsSecurity(string security)
        {
            string output = await RunPowerShell(
                "Connect-SFCluster -ConnectionEndpoint https://localhost:19080 -ServerCommonName expected.name " +
                "-ClientTimeout 1 -UseExtendedServerValidation " + security);

            Assert.Contains("PSInvalidOperationException: UseExtendedServerValidation is not supported", output);
        }

        [Fact]
        public async Task FailsWhenExtendedValidationIsIncompatible()
        {
            string output = await ConnectToSecureCluster(incompatibleHandler, "-UseExtendedServerValidation");

            Assert.Contains("ArgumentException: ", output);
            Assert.DoesNotContain(connected, output);
        }

        [Theory, InlineData(""), InlineData("-WindowsCredential -ClientTimeout 1")]
        public async Task FailsWhenSecurityDoesNotUseServerCertificate(string security)
        {
            string output = await RunPowerShell(
                "Connect-SFCluster -ConnectionEndpoint http://localhost:19080 -UseExtendedServerValidation " + security);

            Assert.Contains("PSInvalidOperationException: UseExtendedServerValidation requires X509Credential", output);
        }

        // The server uses a self-signed certificate that does not match the expected name.
        // The standard validation rejects it.
        async Task<string> ConnectToSecureCluster(string handler, string validationSwitch)
        {
            string certificateFile = Path.Combine(moduleDirectory, "certificate.pfx");
            File.WriteAllBytes(certificateFile, CreateCertificate());
            using var certificate = new X509Certificate2(certificateFile);
            _ = RespondWithClusterManifest(certificate);

            return await RunPowerShell(
                (handler == null ? string.Empty : InstallExtendedValidation(handler)) + $@"
                $certificate = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2 '{certificateFile}'
                Connect-SFCluster `
                    -ConnectionEndpoint https://localhost:{((IPEndPoint)server.LocalEndpoint).Port} `
                    -X509Credential -ClientCertificate $certificate -ServerCommonName expected.name {validationSwitch}");
        }

        string InstallExtendedValidation(string handler) => $@"
            Add-Type -OutputAssembly '{Path.Combine(moduleDirectory, "Microsoft.ServiceFabric.Client.Http.Internal.dll")}' -TypeDefinition '
                using System.Collections.Generic;
                using System.Net.Security;
                using System.Security.Cryptography.X509Certificates;
                namespace Microsoft.ServiceFabric.Client.Http.Internal {{ public class ExtendedCertificateHandler {{ {handler} }} }}'";

        async Task RespondWithClusterManifest(X509Certificate2 certificate)
        {
            // The client connects again after it rejects the certificate.
            while (true)
            {
                try
                {
                    await RespondToNextClient(certificate);
                }
                catch (Exception e) when (e is AuthenticationException or IOException)
                {
                }
            }
        }

        async Task RespondToNextClient(X509Certificate2 certificate)
        {
            using TcpClient client = await server.AcceptTcpClientAsync();
            using var stream = new SslStream(client.GetStream());
            await stream.AuthenticateAsServerAsync(certificate);
            _ = await stream.ReadAsync(new byte[4096], 0, 4096);

            const string content = "{\"Manifest\":\"\"}";
            byte[] response = Encoding.ASCII.GetBytes(
                "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nConnection: close\r\n" +
                $"Content-Length: {content.Length}\r\n\r\n{content}");
            await stream.WriteAsync(response, 0, response.Length);
        }

        async Task<string> RunPowerShell(string script)
        {
            string scriptFile = Path.Combine(moduleDirectory, "test.ps1");
            File.WriteAllText(scriptFile, $@"
                $ErrorActionPreference = 'Stop'
                try {{
                    Import-Module '{Path.Combine(moduleDirectory, "Microsoft.ServiceFabric.Powershell.Http.dll")}'
                    {script}
                }}
                catch {{
                    [Console]::WriteLine($_.Exception.ToString())
                }}");

            using var process = Process.Start(new ProcessStartInfo(powerShell)
            {
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{scriptFile}\"",
                RedirectStandardOutput = true,
                UseShellExecute = false,
            });
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            using CancellationTokenRegistration _ = timeout.Token.Register(process.Kill);

            string output = await process.StandardOutput.ReadToEndAsync();
            process.WaitForExit();

            return output;
        }

        static byte[] CreateCertificate()
        {
            using var key = RSA.Create();
            var request = new CertificateRequest("CN=test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using X509Certificate2 certificate = request.CreateSelfSigned(
                DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(1));

            return certificate.Export(X509ContentType.Pfx);
        }
    }
}
