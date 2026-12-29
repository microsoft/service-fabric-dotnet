// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

#if !NET
using GeneratedComInterfaceAttribute = System.Runtime.InteropServices.ComImportAttribute;
#endif

namespace Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation;

[GeneratedComInterface]
[Guid("f25ae7ac-5c91-44c4-baee-83ce0e7bad64")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
partial interface IFabricMeterProvider3
{
    #region IFabricMeterProvider

    [return: MarshalUsing(typeof(UniqueComInterfaceMarshaller<IFabricMeter>))]
    IFabricMeter CreateMeter(IntPtr metricNamespace, IntPtr name, uint count, IntPtr dimensionNames);

    #endregion

    #region IFabricMeterProvider2

    [return: MarshalUsing(typeof(UniqueComInterfaceMarshaller<IFabricMeter>))]
    IFabricMeter CreateMeter2(IntPtr meterDescription);

    #endregion

    #region IFabricMeterProvider3

    [return: MarshalUsing(typeof(UniqueComInterfaceMarshaller<IFabricMeter2>))]
    IFabricMeter2 CreateMeter3(IntPtr meterDescription);

    #endregion
}
