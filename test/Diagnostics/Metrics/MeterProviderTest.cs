// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Fabric;
using System.Fabric.Interop;
using System.Runtime.InteropServices;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Diagnostics.Metrics
{
    // Tests share the static native provider factory, so they are kept in one class to run sequentially.
    public sealed class MeterProviderTest : IDisposable
    {
        static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

        enum SignedEnum : short { Negative = -1, Positive = 2 }
        enum UnsignedEnum : ulong { Max = ulong.MaxValue }
        enum ByteEnum : byte { One = 1 }

        readonly ServiceContext serviceContext = fuzzy.ServiceContext();
        readonly IFabricMeterProvider3 fabricMeterProvider = Mock.Of<IFabricMeterProvider3>();
        readonly IFabricMeter2 fabricMeter = Mock.Of<IFabricMeter2>();
        readonly Func<object, int> finalReleaseComObject = Mock.Of<Func<object, int>>();
        readonly MeterProvider sut;

        CapturedDescription captured;

        public MeterProviderTest()
        {
            typeof(MeterProvider).Field<Func<IFabricMeterProvider3>>().Set(() => fabricMeterProvider);
            typeof(MeterProvider).Field<Func<object, int>>().Set(finalReleaseComObject);
            sut = new MeterProvider(serviceContext);

            Mock.Get(fabricMeterProvider)
                .Setup(p => p.CreateMeter3(It.IsAny<IntPtr>()))
                .Callback((IntPtr description) => captured = CapturedDescription.Read(description))
                .Returns(fabricMeter);
        }

        public void Dispose()
        {
            typeof(MeterProvider).Field<Func<IFabricMeterProvider3>>().Set(NativeTelemetry.FabricCreateMeterProvider3);
            typeof(MeterProvider).Field<Func<object, int>>().Set(Utility.FinalReleaseComObject);
        }

        [Fact]
        public void CreateMeterDescribesNameAndFixedDimensions()
        {
            string metricNamespace = fuzzy.String();
            string name = fuzzy.String();

            IMeter<long> meter = sut.CreateMeter<long>(metricNamespace, name);

            Assert.IsType<NativeMeter<long>>(meter);
            Assert.Equal(metricNamespace, captured.Namespace);
            Assert.Equal(name, captured.Name);
            Assert.Equal(
                [
                    nameof(ServiceContext.PartitionId),
                    nameof(ServiceContext.ServiceTypeName),
                    nameof(ServiceContext.ServiceName),
                    nameof(ServiceContext.CodePackageActivationContext.ApplicationName),
                    nameof(ServiceContext.CodePackageActivationContext.ApplicationTypeName)
                ],
                captured.FixedDimensionNames);
            Assert.Equal(
                [
                    serviceContext.PartitionId.ToString(),
                    serviceContext.ServiceTypeName,
                    serviceContext.ServiceName.ToString(),
                    serviceContext.CodePackageActivationContext.ApplicationName,
                    serviceContext.CodePackageActivationContext.ApplicationTypeName
                ],
                captured.FixedDimensionValues);
            Assert.Empty(captured.Dimensions);
        }

        [Fact]
        public void CreateMeterDescribesTypedDimensions()
        {
            IMeter<TimeSpan, string, bool, Guid> meter = sut.CreateMeter<TimeSpan, string, bool, Guid>(fuzzy.String(), fuzzy.String(), "S", "B", "G");

            Assert.IsType<NativeMeter<TimeSpan, string, bool, Guid>>(meter);
            Assert.Equal(["S", "B", "G"], Array.ConvertAll(captured.Dimensions, d => d.Name));
            Assert.Equal(
                [
                    FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_STRING,
                    FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_BOOLEAN,
                    FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_GUID,
                ],
                Array.ConvertAll(captured.Dimensions, d => d.Type));
            Assert.All(captured.Dimensions, d => Assert.Null(d.Enum));
        }

        [Fact]
        public void CreateMeterDescribesEnumDimensions()
        {
            _ = sut.CreateMeter<long, SignedEnum, UnsignedEnum, ByteEnum>(fuzzy.String(), fuzzy.String(), "Signed", "Unsigned", "Byte");

            Assert.All(captured.Dimensions, d => Assert.Equal(FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_ENUM, d.Type));

            CapturedEnum signed = captured.Dimensions[0].Enum;
            Assert.Equal(2u, signed.UnderlyingTypeSize);
            Assert.True(signed.IsSigned);
            Assert.Equal([nameof(SignedEnum.Positive), nameof(SignedEnum.Negative)], signed.MemberNames);
            Assert.Equal([2L, -1L], signed.MemberValues);

            CapturedEnum unsigned = captured.Dimensions[1].Enum;
            Assert.Equal(8u, unsigned.UnderlyingTypeSize);
            Assert.False(unsigned.IsSigned);
            Assert.Equal([nameof(UnsignedEnum.Max)], unsigned.MemberNames);
            Assert.Equal([-1L], unsigned.MemberValues);

            CapturedEnum byteEnum = captured.Dimensions[2].Enum;
            Assert.Equal(1u, byteEnum.UnderlyingTypeSize);
            Assert.False(byteEnum.IsSigned);
            Assert.Equal([1L], byteEnum.MemberValues);
        }

        [Fact]
        public void CreateMeterDescribesInt64Dimension()
        {
            IMeter<long, long> meter = sut.CreateMeter<long, long>(fuzzy.String(), fuzzy.String(), "L");

            Assert.IsType<NativeMeter<long, long>>(meter);
            Assert.Equal(FABRIC_METER_DIMENSION_TYPE.FABRIC_METER_DIMENSION_TYPE_INT64, Assert.Single(captured.Dimensions).Type);
        }

        [Fact]
        public void CreateMeterThrowsForUnsupportedTypesWithoutCallingNative()
        {
            _ = Assert.Throws<NotSupportedException>(() => sut.CreateMeter<int>(fuzzy.String(), fuzzy.String()));
            _ = Assert.Throws<NotSupportedException>(() => sut.CreateMeter<long, int>(fuzzy.String(), fuzzy.String(), "D"));
            _ = Assert.Throws<NotSupportedException>(() => sut.CreateMeter<long, string, object>(fuzzy.String(), fuzzy.String(), "D1", "D2"));

            Mock.Get(fabricMeterProvider).Verify(p => p.CreateMeter3(It.IsAny<IntPtr>()), Times.Never);
        }

        [Fact]
        public void CreateMeterThrowsForNullNames()
        {
            _ = Assert.Throws<ArgumentNullException>(() => sut.CreateMeter<long>(null, fuzzy.String()));
            _ = Assert.Throws<ArgumentNullException>(() => sut.CreateMeter<long>(fuzzy.String(), null));
            _ = Assert.Throws<ArgumentNullException>(() => sut.CreateMeter<long, string>(fuzzy.String(), fuzzy.String(), null));
        }

        [Fact]
        public void CreateMeterWithoutServiceContextHasNoFixedDimensions()
        {
            var sut = new MeterProvider();

            _ = sut.CreateMeter<long>(fuzzy.String(), fuzzy.String());

            Assert.Empty(captured.FixedDimensionNames);
            Assert.Empty(captured.FixedDimensionValues);
        }

        [Fact]
        public void DisposeReleasesNativeProviderOnce()
        {
            sut.Dispose();
            sut.Dispose();

            Mock.Get(finalReleaseComObject).Verify(f => f(fabricMeterProvider), Times.Once);
            _ = Assert.Throws<ObjectDisposedException>(() => sut.CreateMeter<long>(fuzzy.String(), fuzzy.String()));
        }

        sealed class CapturedEnum
        {
            public uint UnderlyingTypeSize;
            public bool IsSigned;
            public string[] MemberNames;
            public long[] MemberValues;
        }

        sealed class CapturedDimension
        {
            public string Name;
            public FABRIC_METER_DIMENSION_TYPE Type;
            public CapturedEnum Enum;
        }

        sealed class CapturedDescription
        {
            public string Namespace;
            public string Name;
            public string[] FixedDimensionNames;
            public string[] FixedDimensionValues;
            public CapturedDimension[] Dimensions;

            public static unsafe CapturedDescription Read(IntPtr pointer)
            {
                var description = (FABRIC_METER_DESCRIPTION2*)pointer;
                var result = new CapturedDescription
                {
                    Namespace = Marshal.PtrToStringUni(description->Namespace),
                    Name = Marshal.PtrToStringUni(description->Name),
                    FixedDimensionNames = ReadStrings(description->FixedDimensionNames, description->FixedDimensionCount),
                    FixedDimensionValues = ReadStrings(description->FixedDimensionValues, description->FixedDimensionCount),
                    Dimensions = new CapturedDimension[description->VariableDimensionCount],
                };

                var dimensions = (FABRIC_METER_DIMENSION_DESCRIPTION*)description->VariableDimensions;
                for (int i = 0; i < result.Dimensions.Length; i++)
                {
                    var enumDescription = (FABRIC_METER_ENUM_DESCRIPTION*)dimensions[i].TypeDescription;
                    result.Dimensions[i] = new CapturedDimension
                    {
                        Name = Marshal.PtrToStringUni(dimensions[i].Name),
                        Type = dimensions[i].Type,
                        Enum = enumDescription == null ? null : new CapturedEnum
                        {
                            UnderlyingTypeSize = enumDescription->UnderlyingTypeSize,
                            IsSigned = enumDescription->IsSigned != 0,
                            MemberNames = ReadStrings(enumDescription->MemberNames, enumDescription->MemberCount),
                            MemberValues = new Span<long>((void*)enumDescription->MemberValues, (int)enumDescription->MemberCount).ToArray(),
                        },
                    };
                }

                return result;
            }

            static unsafe string[] ReadStrings(IntPtr array, uint count)
            {
                var result = new string[count];
                for (int i = 0; i < count; i++)
                    result[i] = Marshal.PtrToStringUni(((IntPtr*)array)[i]);
                return result;
            }
        }
    }
}
