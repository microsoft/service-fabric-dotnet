// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Fabric;
using System.Fabric.Interop;
using System.Globalization;
using Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation;

namespace Microsoft.ServiceFabric.Diagnostics.Metrics
{
    /// <summary>
    /// Creates meters that pass typed dimension values to the native Service Fabric runtime without allocating managed memory.
    /// </summary>
    sealed class MeterProvider : IMeterProvider
    {
        readonly string[] fixedDimensionNames;
        readonly string[] fixedDimensionValues;
        IFabricMeterProvider3 fabricMeterProvider;

        static Func<IFabricMeterProvider3> createFabricMeterProvider = NativeTelemetry.FabricCreateMeterProvider3;
        static Func<object, int> finalReleaseComObject = Utility.FinalReleaseComObject;

        /// <summary>
        /// Initializes a new instance of the <see cref="MeterProvider"/> class.
        /// </summary>
        /// <param name="serviceContext">The Service Fabric ServiceContext provides fixed dimensions to the native meter provider.</param>
        /// <exception cref="NotSupportedException">The Service Fabric runtime does not support meters with typed dimensions.</exception>
        internal MeterProvider(ServiceContext serviceContext = null)
        {
            fabricMeterProvider = createFabricMeterProvider();

            if (serviceContext != null)
            {
                fixedDimensionNames =
                [
                    nameof(ServiceContext.PartitionId),
                    nameof(ServiceContext.ServiceTypeName),
                    nameof(ServiceContext.ServiceName),
                    nameof(ServiceContext.CodePackageActivationContext.ApplicationName),
                    nameof(ServiceContext.CodePackageActivationContext.ApplicationTypeName)
                ];

                fixedDimensionValues =
                [
                    serviceContext.PartitionId.ToString(),
                    serviceContext.ServiceTypeName,
                    serviceContext.ServiceName.ToString(),
                    serviceContext.CodePackageActivationContext.ApplicationName,
                    serviceContext.CodePackageActivationContext.ApplicationTypeName
                ];
            }
            else
            {
                fixedDimensionNames = [];
                fixedDimensionValues = [];
            }
        }

        public IMeter<TValue> CreateMeter<TValue>(string metricNamespace, string name)
        {
            return new NativeMeter<TValue>(CreateFabricMeter(metricNamespace, name, typeof(TValue), [], []));
        }

        public IMeter<TValue, TDimension1> CreateMeter<TValue, TDimension1>(string metricNamespace, string name, string dimension1Name)
        {
            return new NativeMeter<TValue, TDimension1>(CreateFabricMeter(
                metricNamespace, name, typeof(TValue), [dimension1Name], [typeof(TDimension1)]));
        }

        public IMeter<TValue, TDimension1, TDimension2> CreateMeter<TValue, TDimension1, TDimension2>(string metricNamespace, string name, string dimension1Name, string dimension2Name)
        {
            return new NativeMeter<TValue, TDimension1, TDimension2>(CreateFabricMeter(
                metricNamespace, name, typeof(TValue), [dimension1Name, dimension2Name], [typeof(TDimension1), typeof(TDimension2)]));
        }

        public IMeter<TValue, TDimension1, TDimension2, TDimension3> CreateMeter<TValue, TDimension1, TDimension2, TDimension3>(string metricNamespace, string name, string dimension1Name, string dimension2Name, string dimension3Name)
        {
            return new NativeMeter<TValue, TDimension1, TDimension2, TDimension3>(CreateFabricMeter(
                metricNamespace, name, typeof(TValue), [dimension1Name, dimension2Name, dimension3Name], [typeof(TDimension1), typeof(TDimension2), typeof(TDimension3)]));
        }

        public void Dispose()
        {
            if (fabricMeterProvider != null)
            {
                finalReleaseComObject(fabricMeterProvider);
                fabricMeterProvider = null;
            }
        }

        unsafe IFabricMeter2 CreateFabricMeter(string metricNamespace, string name, Type valueType, string[] dimensionNames, Type[] dimensionTypes)
        {
            if (fabricMeterProvider == null)
                throw new ObjectDisposedException(nameof(MeterProvider));

            _ = metricNamespace ?? throw new ArgumentNullException(nameof(metricNamespace));
            _ = name ?? throw new ArgumentNullException(nameof(name));
            TypedMeterValues.ValidateValueType(valueType);

            var types = new FABRIC_METER_DIMENSION_TYPE[dimensionTypes.Length];
            for (int i = 0; i < dimensionTypes.Length; i++)
            {
                _ = dimensionNames[i] ?? throw new ArgumentNullException($"dimension{i + 1}Name");
                types[i] = TypedMeterValues.GetDimensionType(dimensionTypes[i]);
            }

            using var memory = new UnmanagedMemory();

            var fixedNames = memory.Allocate<IntPtr>(fixedDimensionNames.Length);
            var fixedValues = memory.Allocate<IntPtr>(fixedDimensionValues.Length);
            for (int i = 0; i < fixedDimensionNames.Length; i++)
            {
                fixedNames[i] = memory.String(fixedDimensionNames[i]);
                fixedValues[i] = memory.String(fixedDimensionValues[i]);
            }

            var dimensions = memory.Allocate<FABRIC_METER_DIMENSION_DESCRIPTION>(dimensionNames.Length);
            for (int i = 0; i < dimensionNames.Length; i++)
            {
                dimensions[i].Name = memory.String(dimensionNames[i]);
                dimensions[i].Type = types[i];
                dimensions[i].TypeDescription = types[i] == FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_ENUM
                    ? (IntPtr)CreateEnumDescription(dimensionTypes[i], memory)
                    : IntPtr.Zero;
                dimensions[i].Reserved = IntPtr.Zero;
            }

            FABRIC_METER_DESCRIPTION2 description;
            description.Namespace = memory.String(metricNamespace);
            description.Name = memory.String(name);
            description.FixedDimensionCount = (uint)fixedDimensionNames.Length;
            description.FixedDimensionNames = (IntPtr)fixedNames;
            description.FixedDimensionValues = (IntPtr)fixedValues;
            description.VariableDimensionCount = (uint)dimensionNames.Length;
            description.VariableDimensions = (IntPtr)dimensions;
            description.Reserved = IntPtr.Zero;

            return fabricMeterProvider.CreateMeter3((IntPtr)(&description));
        }

        static unsafe FABRIC_METER_ENUM_DESCRIPTION* CreateEnumDescription(Type enumType, UnmanagedMemory memory)
        {
            bool isSigned = TypedMeterValues.IsEnumSigned(enumType);
            string[] names = Enum.GetNames(enumType);
            Array values = Enum.GetValues(enumType);

            var memberValues = memory.Allocate<long>(names.Length);
            var memberNames = memory.Allocate<IntPtr>(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                object value = values.GetValue(i);
                memberValues[i] = isSigned
                    ? Convert.ToInt64(value, CultureInfo.InvariantCulture)
                    : unchecked((long)Convert.ToUInt64(value, CultureInfo.InvariantCulture));
                memberNames[i] = memory.String(names[i]);
            }

            var description = memory.Allocate<FABRIC_METER_ENUM_DESCRIPTION>(1);
            description->UnderlyingTypeSize = TypedMeterValues.GetEnumUnderlyingTypeSize(enumType);
            description->IsSigned = isSigned ? (byte)1 : (byte)0;
            description->MemberCount = (uint)names.Length;
            description->MemberValues = (IntPtr)memberValues;
            description->MemberNames = (IntPtr)memberNames;
            description->Reserved = IntPtr.Zero;
            return description;
        }
    }
}
