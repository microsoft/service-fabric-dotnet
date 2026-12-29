// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Runtime.InteropServices;

namespace Microsoft.ServiceFabric.Diagnostics.Metrics.Implementation;

enum FABRIC_METER_DIMENSION_TYPE
{
    FABRIC_METER_DIMENSION_TYPE_INVALID = 0,
    FABRIC_METER_DIMENSION_TYPE_STRING = 1,
    FABRIC_METER_DIMENSION_TYPE_BOOLEAN = 2,
    FABRIC_METER_DIMENSION_TYPE_INT64 = 3,
    FABRIC_METER_DIMENSION_TYPE_GUID = 4,
    FABRIC_METER_DIMENSION_TYPE_ENUM = 5,
}

[StructLayout(LayoutKind.Sequential, Pack = 8)]
unsafe struct FABRIC_METER_STRING
{
    public char* Buffer;
    public uint Length;
}

[StructLayout(LayoutKind.Sequential, Pack = 8)]
struct FABRIC_METER_ENUM_DESCRIPTION
{
    public uint UnderlyingTypeSize;
    public byte IsSigned;
    public uint MemberCount;
    public IntPtr MemberValues;
    public IntPtr MemberNames;
    public IntPtr Reserved;
}

[StructLayout(LayoutKind.Sequential, Pack = 8)]
struct FABRIC_METER_DIMENSION_DESCRIPTION
{
    public IntPtr Name;
    public FABRIC_METER_DIMENSION_TYPE Type;
    public IntPtr TypeDescription;
    public IntPtr Reserved;
}

[StructLayout(LayoutKind.Sequential, Pack = 8)]
struct FABRIC_METER_DESCRIPTION2
{
    public IntPtr Namespace;
    public IntPtr Name;
    public uint FixedDimensionCount;
    public IntPtr FixedDimensionNames;
    public IntPtr FixedDimensionValues;
    public uint VariableDimensionCount;
    public IntPtr VariableDimensions;
    public IntPtr Reserved;
}
