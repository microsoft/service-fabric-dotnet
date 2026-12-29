// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Runtime.CompilerServices;

namespace Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation
{
    /// <summary>
    /// Converts typed meter values and dimensions to the binary representation expected by <see cref="IFabricMeter2"/>.
    /// Branches on <c>typeof(T)</c> are folded by the JIT for value types, which keeps recording allocation-free.
    /// </summary>
    static class TypedMeterValues
    {
        internal static void ValidateValueType(Type valueType)
        {
            if (valueType != typeof(long) && valueType != typeof(TimeSpan))
            {
                throw new NotSupportedException($"Meter value type {valueType} is not supported. Supported types are long and TimeSpan.");
            }
        }

        internal static FABRIC_METER_DIMENSION_TYPE GetDimensionType(Type dimensionType)
        {
            if (dimensionType == typeof(string))
                return FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_STRING;
            if (dimensionType == typeof(bool))
                return FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_BOOLEAN;
            if (dimensionType == typeof(long))
                return FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_INT64;
            if (dimensionType == typeof(Guid))
                return FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_GUID;
            if (dimensionType.IsEnum)
            {
                _ = GetEnumUnderlyingTypeSize(dimensionType);
                return FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_ENUM;
            }

            throw new NotSupportedException($"Meter dimension type {dimensionType} is not supported. Supported types are bool, enums, Guid, long and string.");
        }

        internal static uint GetEnumUnderlyingTypeSize(Type enumType)
        {
            switch (Type.GetTypeCode(Enum.GetUnderlyingType(enumType)))
            {
                case TypeCode.SByte:
                case TypeCode.Byte:
                    return 1;
                case TypeCode.Int16:
                case TypeCode.UInt16:
                    return 2;
                case TypeCode.Int32:
                case TypeCode.UInt32:
                    return 4;
                case TypeCode.Int64:
                case TypeCode.UInt64:
                    return 8;
                default:
                    throw new NotSupportedException($"Meter dimension type {enumType} has unsupported underlying type {Enum.GetUnderlyingType(enumType)}.");
            }
        }

        internal static bool IsEnumSigned(Type enumType)
        {
            switch (Type.GetTypeCode(Enum.GetUnderlyingType(enumType)))
            {
                case TypeCode.SByte:
                case TypeCode.Int16:
                case TypeCode.Int32:
                case TypeCode.Int64:
                    return true;
                default:
                    return false;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static long ToInt64<TValue>(TValue value)
        {
            if (typeof(TValue) == typeof(long))
            {
                return Unsafe.As<TValue, long>(ref value);
            }

            return (long)Math.Round(Unsafe.As<TValue, TimeSpan>(ref value).TotalMilliseconds);
        }

        /// <summary>
        /// Returns the string to pin when <typeparamref name="TDimension"/> is <see cref="string"/>, otherwise null.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static string AsString<TDimension>(ref TDimension dimension)
        {
            return typeof(TDimension) == typeof(string) ? Unsafe.As<TDimension, string>(ref dimension) : null;
        }

        /// <summary>
        /// Returns a pointer to the dimension value. <paramref name="dimension"/> must be a stack location and, for strings,
        /// <paramref name="chars"/> must point to the pinned characters returned by <see cref="AsString{TDimension}(ref TDimension)"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static unsafe void* GetPointer<TDimension>(ref TDimension dimension, char* chars, FABRIC_METER_STRING* stringValue, string parameterName)
        {
            if (typeof(TDimension) == typeof(string))
            {
                string value = Unsafe.As<TDimension, string>(ref dimension);
                if (value == null)
                {
                    ThrowArgumentNull(parameterName);
                }

                stringValue->Buffer = chars;
                stringValue->Length = (uint)value.Length;
                return stringValue;
            }

            return Unsafe.AsPointer(ref dimension);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ThrowArgumentNull(string parameterName) => throw new ArgumentNullException(parameterName);
    }
}
