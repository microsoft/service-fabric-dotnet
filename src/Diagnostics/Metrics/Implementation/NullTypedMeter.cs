// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

namespace Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation
{
    sealed class NullMeter<TValue, TDimension1> : IMeter<TValue, TDimension1>
    {
        public void Record(TValue value, TDimension1 dimension1) { }

        public void Dispose() { }
    }

    sealed class NullMeter<TValue, TDimension1, TDimension2> : IMeter<TValue, TDimension1, TDimension2>
    {
        public void Record(TValue value, TDimension1 dimension1, TDimension2 dimension2) { }

        public void Dispose() { }
    }

    sealed class NullMeter<TValue, TDimension1, TDimension2, TDimension3> : IMeter<TValue, TDimension1, TDimension2, TDimension3>
    {
        public void Record(TValue value, TDimension1 dimension1, TDimension2 dimension2, TDimension3 dimension3) { }

        public void Dispose() { }
    }
}
