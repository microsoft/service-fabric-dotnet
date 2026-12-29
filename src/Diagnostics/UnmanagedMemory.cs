// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Microsoft.ServiceFabric.Diagnostics;

/// <summary>
/// Owns unmanaged memory for arguments of a native call and frees it on dispose.
/// </summary>
sealed class UnmanagedMemory : IDisposable
{
    readonly List<IntPtr> allocations = [];

    internal unsafe T* Allocate<T>(int count) where T : unmanaged
    {
        IntPtr memory = Marshal.AllocHGlobal(sizeof(T) * Math.Max(count, 1));
        allocations.Add(memory);
        return (T*)memory;
    }

    internal IntPtr String(string value)
    {
        IntPtr memory = Marshal.StringToHGlobalUni(value);
        allocations.Add(memory);
        return memory;
    }

    public void Dispose()
    {
        foreach (IntPtr memory in allocations)
            Marshal.FreeHGlobal(memory);

        allocations.Clear();
    }
}
