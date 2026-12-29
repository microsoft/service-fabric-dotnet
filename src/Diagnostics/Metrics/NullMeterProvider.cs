// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation;

namespace Microsoft.ServiceFabric.Diagnostics.Metrics
{
    sealed class NullMeterProvider<TValueType> : IMeterProvider<TValueType>
    {
        public IMeter<TValueType> CreateMeter(string metricNamespace, string name)
        {
            return new NullMeter<TValueType>();
        }

        public IMeter1D<TValueType> CreateMeter(string metricNamespace, string name, string dimension1)
        {
            return new NullMeter1D<TValueType>();
        }

        public IMeter2D<TValueType> CreateMeter(string metricNamespace, string name, string dimension1, string dimension2)
        {
            return new NullMeter2D<TValueType>();
        }

        public IMeter3D<TValueType> CreateMeter(string metricNamespace, string name, string dimension1, string dimension2, string dimension3)
        {
            return new NullMeter3D<TValueType>();
        }

        public void Dispose() { }
    }

    /// <summary>
    /// An <see cref="IMeterProvider"/> that creates meters which discard recorded values.
    /// </summary>
    sealed class NullMeterProvider : IMeterProvider
    {
        public IMeter<TValue> CreateMeter<TValue>(string metricNamespace, string name)
        {
            return new NullMeter<TValue>();
        }

        public IMeter<TValue, TDimension1> CreateMeter<TValue, TDimension1>(string metricNamespace, string name, string dimension1Name)
        {
            return new NullMeter<TValue, TDimension1>();
        }

        public IMeter<TValue, TDimension1, TDimension2> CreateMeter<TValue, TDimension1, TDimension2>(string metricNamespace, string name, string dimension1Name, string dimension2Name)
        {
            return new NullMeter<TValue, TDimension1, TDimension2>();
        }

        public IMeter<TValue, TDimension1, TDimension2, TDimension3> CreateMeter<TValue, TDimension1, TDimension2, TDimension3>(string metricNamespace, string name, string dimension1Name, string dimension2Name, string dimension3Name)
        {
            return new NullMeter<TValue, TDimension1, TDimension2, TDimension3>();
        }

        public void Dispose() { }
    }
}
