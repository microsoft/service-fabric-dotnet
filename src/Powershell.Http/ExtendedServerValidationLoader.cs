// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.IO;
using System.Management.Automation;
using System.Reflection;
using Microsoft.ServiceFabric.Client.Http;

namespace Microsoft.ServiceFabric.Powershell.Http;

static class ExtendedServerValidationLoader
{
    const string AssemblyFileName = "Microsoft.ServiceFabric.Client.Http.Internal.dll";
    const string TypeName = "Microsoft.ServiceFabric.Client.Http.Internal.ExtendedCertificateHandler";

    internal static ServerCertificateCustomValidationCallback Load()
    {
        string directory = Path.GetDirectoryName(typeof(ExtendedServerValidationLoader).Assembly.Location);

        Assembly assembly;
        try
        {
            assembly = Assembly.LoadFrom(Path.Combine(directory, AssemblyFileName));
        }
        catch (FileNotFoundException e)
        {
            throw new PSInvalidOperationException(Resource.ErrorExtendedServerValidationNotSupported, e);
        }

        object handler = Activator.CreateInstance(assembly.GetType(TypeName, throwOnError: true));

        return (ServerCertificateCustomValidationCallback)Delegate.CreateDelegate(
            typeof(ServerCertificateCustomValidationCallback), handler, "Validate");
    }
}
