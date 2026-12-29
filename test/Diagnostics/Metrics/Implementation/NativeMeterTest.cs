// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Fabric.Interop;
using Inspector;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation
{
    public sealed unsafe class NativeMeterTest
    {
        enum ShortEnum : short { Value = -2 }

        readonly FakeFabricMeter fabricMeter = new FakeFabricMeter();

        static string ReadString(void* value)
        {
            var stringValue = (FABRIC_METER_STRING*)value;
            return new string(stringValue->Buffer, 0, (int)stringValue->Length);
        }

        [Fact]
        public void RecordPassesValueWithoutDimensions()
        {
            new NativeMeter<long>(fabricMeter).Record(42);

            Assert.Equal(42, fabricMeter.Value);
            Assert.Equal(0u, fabricMeter.Count);
        }

        [Fact]
        public void RecordPassesBinaryDimensionValues()
        {
            var guid = Guid.NewGuid();
            string actualString = null;
            byte actualBool = 0;
            Guid actualGuid = default;
            fabricMeter.OnRecord = values =>
            {
                actualString = ReadString(values[0]);
                actualBool = *(byte*)values[1];
                actualGuid = *(Guid*)values[2];
            };
            var sut = new NativeMeter<TimeSpan, string, bool, Guid>(fabricMeter);

            sut.Record(TimeSpan.FromTicks(15_005), "caf\u00e9", true, guid);

            Assert.Equal(2, fabricMeter.Value);
            Assert.Equal(3u, fabricMeter.Count);
            Assert.Equal("caf\u00e9", actualString);
            Assert.Equal(1, actualBool);
            Assert.Equal(guid, actualGuid);
        }

        [Fact]
        public void RecordPassesInt64AndEnumDimensionValues()
        {
            long actualInt64 = 0;
            short actualEnum = 0;
            fabricMeter.OnRecord = values =>
            {
                actualInt64 = *(long*)values[0];
                actualEnum = *(short*)values[1];
            };
            var sut = new NativeMeter<long, long, ShortEnum>(fabricMeter);

            sut.Record(-1, long.MinValue, ShortEnum.Value);

            Assert.Equal(-1, fabricMeter.Value);
            Assert.Equal(2u, fabricMeter.Count);
            Assert.Equal(long.MinValue, actualInt64);
            Assert.Equal((short)ShortEnum.Value, actualEnum);
        }

        [Fact]
        public void RecordPassesEmptyString()
        {
            string actualString = null;
            fabricMeter.OnRecord = values => actualString = ReadString(values[0]);

            new NativeMeter<long, string>(fabricMeter).Record(1, string.Empty);

            Assert.Equal(string.Empty, actualString);
        }

        [Fact]
        public void RecordThrowsForNullStringWithoutCallingNative()
        {
            var sut = new NativeMeter<long, bool, bool, string>(fabricMeter);

            var exception = Assert.Throws<ArgumentNullException>(() => sut.Record(1, true, false, null));

            Assert.Equal("dimension3", exception.ParamName);
            Assert.Equal(0, fabricMeter.CallCount);
        }

        [Fact]
        public void DisposeReleasesNativeMeterOnceAndRecordThrowsAfterDispose()
        {
            var finalReleaseComObject = Mock.Of<Func<object, int>>();
            typeof(NativeMeter).Field<Func<object, int>>().Set(finalReleaseComObject);
            try
            {
                var sut = new NativeMeter<long, string>(fabricMeter);
                sut.Dispose();
                sut.Dispose();

                Mock.Get(finalReleaseComObject).Verify(f => f(fabricMeter), Times.Once);
                _ = Assert.Throws<ObjectDisposedException>(() => sut.Record(1, "value"));
            }
            finally
            {
                typeof(NativeMeter).Field<Func<object, int>>().Set(Utility.FinalReleaseComObject);
            }
        }

#if NET
        [Fact]
        public void RecordDoesNotAllocate()
        {
            var sut = new NativeMeter<TimeSpan, string, ShortEnum, Guid>(fabricMeter);
            var noDimensions = new NativeMeter<long>(fabricMeter);
            var int64 = new NativeMeter<long, long, bool>(fabricMeter);
            var dimension = "dimension";
            var guid = Guid.NewGuid();

            // Warm up to exclude allocations from JIT compilation and tiering.
            for (int i = 0; i < 1000; i++)
            {
                sut.Record(TimeSpan.FromMilliseconds(i), dimension, ShortEnum.Value, guid);
                noDimensions.Record(i);
                int64.Record(i, i, true);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                sut.Record(TimeSpan.FromMilliseconds(i), dimension, ShortEnum.Value, guid);
                noDimensions.Record(i);
                int64.Record(i, i, true);
            }

            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
#endif

        delegate void RecordCallback(void** values);

        sealed class FakeFabricMeter : IFabricMeter2
        {
            public RecordCallback OnRecord;
            public int CallCount;
            public long Value;
            public uint Count;

            public void Record(long value, uint variableDimensionCount, IntPtr variableDimensionValues)
            {
                CallCount++;
                Value = value;
                Count = variableDimensionCount;
                OnRecord?.Invoke((void**)variableDimensionValues);
            }
        }
    }
}
