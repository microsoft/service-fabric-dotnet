// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using HRESULT = System.Int32;

#if !NET
using LibraryImportAttribute = System.Runtime.InteropServices.DllImportAttribute;
#endif

namespace Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation
{
    static partial class NativeTelemetry
    {
        internal static IFabricMeterProvider2 FabricCreateMeterProvider()
        {
            Marshal.ThrowExceptionForHR(FabricCreateMeterProvider(out IFabricMeterProvider2 meterProvider));
            return meterProvider;
        }

        /// <exception cref="System.NotSupportedException">The Service Fabric runtime does not support typed meter dimensions.</exception>
        internal static IFabricMeterProvider3 FabricCreateMeterProvider3()
        {
            IFabricMeterProvider2 meterProvider = FabricCreateMeterProvider();
            if (meterProvider is IFabricMeterProvider3 meterProvider3)
            {
                return meterProvider3;
            }

            _ = System.Fabric.Interop.Utility.FinalReleaseComObject(meterProvider);
            throw new System.NotSupportedException("The installed Service Fabric runtime does not support meters with typed dimensions. Upgrade the runtime or use IMeterProvider<TValueType>.");
        }

        [LibraryImport("FabricTelemetry")]
        internal static
#if NET
        partial
#else
        extern
#endif
        HRESULT FabricCreateMeterProvider([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IFabricMeterProvider2>))] out IFabricMeterProvider2 meterProvider);

    }
}
