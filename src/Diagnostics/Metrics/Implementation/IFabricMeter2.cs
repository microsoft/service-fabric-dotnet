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

namespace Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation
{
    [GeneratedComInterface]
    [Guid("76681739-c7ad-4791-b639-3baf6e867643")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    partial interface IFabricMeter2
    {
        /// <param name="value">The value to record. Negative values are recorded as 0.</param>
        /// <param name="variableDimensionCount">The number of variable dimensions described when the meter was created.</param>
        /// <param name="variableDimensionValues">
        /// Array of <paramref name="variableDimensionCount"/> pointers to dimension values in the binary representation
        /// described by <see cref="FABRIC_METER_DIMENSION_DESCRIPTION.Type"/>.
        /// </param>
        void Record(long value, uint variableDimensionCount, IntPtr variableDimensionValues);
    }
}
