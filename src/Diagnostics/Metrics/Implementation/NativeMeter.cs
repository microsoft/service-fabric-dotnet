// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Fabric.Interop;

namespace Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation
{
    abstract class NativeMeter : IDisposable
    {
        IFabricMeter2 fabricMeter;

        static Func<object, int> finalReleaseComObject = Utility.FinalReleaseComObject;

        protected NativeMeter(IFabricMeter2 fabricMeter)
        {
            this.fabricMeter = fabricMeter ?? throw new ArgumentNullException(nameof(fabricMeter));
        }

        protected IFabricMeter2 FabricMeter => fabricMeter ?? throw new ObjectDisposedException(GetType().Name);

        public void Dispose()
        {
            if (fabricMeter != null)
            {
                finalReleaseComObject(fabricMeter);
                fabricMeter = null;
            }
        }
    }

    sealed class NativeMeter<TValue> : NativeMeter, IMeter<TValue>
    {
        internal NativeMeter(IFabricMeter2 fabricMeter) : base(fabricMeter) { }

        public void Record(TValue value)
        {
            FabricMeter.Record(TypedMeterValues.ToInt64(value), 0, IntPtr.Zero);
        }
    }

    sealed class NativeMeter<TValue, TDimension1> : NativeMeter, IMeter<TValue, TDimension1>
    {
        internal NativeMeter(IFabricMeter2 fabricMeter) : base(fabricMeter) { }

        public unsafe void Record(TValue value, TDimension1 dimension1)
        {
            IFabricMeter2 meter = FabricMeter;
            FABRIC_METER_STRING string1;
            fixed (char* chars1 = TypedMeterValues.AsString(ref dimension1))
            {
                void* values = TypedMeterValues.GetPointer(ref dimension1, chars1, &string1, nameof(dimension1));
                meter.Record(TypedMeterValues.ToInt64(value), 1, (IntPtr)(&values));
            }
        }
    }

    sealed class NativeMeter<TValue, TDimension1, TDimension2> : NativeMeter, IMeter<TValue, TDimension1, TDimension2>
    {
        internal NativeMeter(IFabricMeter2 fabricMeter) : base(fabricMeter) { }

        public unsafe void Record(TValue value, TDimension1 dimension1, TDimension2 dimension2)
        {
            IFabricMeter2 meter = FabricMeter;
            FABRIC_METER_STRING string1, string2;
            void** values = stackalloc void*[2];
            fixed (char* chars1 = TypedMeterValues.AsString(ref dimension1))
            fixed (char* chars2 = TypedMeterValues.AsString(ref dimension2))
            {
                values[0] = TypedMeterValues.GetPointer(ref dimension1, chars1, &string1, nameof(dimension1));
                values[1] = TypedMeterValues.GetPointer(ref dimension2, chars2, &string2, nameof(dimension2));
                meter.Record(TypedMeterValues.ToInt64(value), 2, (IntPtr)values);
            }
        }
    }

    sealed class NativeMeter<TValue, TDimension1, TDimension2, TDimension3> : NativeMeter, IMeter<TValue, TDimension1, TDimension2, TDimension3>
    {
        internal NativeMeter(IFabricMeter2 fabricMeter) : base(fabricMeter) { }

        public unsafe void Record(TValue value, TDimension1 dimension1, TDimension2 dimension2, TDimension3 dimension3)
        {
            IFabricMeter2 meter = FabricMeter;
            FABRIC_METER_STRING string1, string2, string3;
            void** values = stackalloc void*[3];
            fixed (char* chars1 = TypedMeterValues.AsString(ref dimension1))
            fixed (char* chars2 = TypedMeterValues.AsString(ref dimension2))
            fixed (char* chars3 = TypedMeterValues.AsString(ref dimension3))
            {
                values[0] = TypedMeterValues.GetPointer(ref dimension1, chars1, &string1, nameof(dimension1));
                values[1] = TypedMeterValues.GetPointer(ref dimension2, chars2, &string2, nameof(dimension2));
                values[2] = TypedMeterValues.GetPointer(ref dimension3, chars3, &string3, nameof(dimension3));
                meter.Record(TypedMeterValues.ToInt64(value), 3, (IntPtr)values);
            }
        }
    }
}
