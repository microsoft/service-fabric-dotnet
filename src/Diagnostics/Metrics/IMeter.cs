// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;

namespace Microsoft.ServiceFabric.Diagnostics.Metrics
{
    /// <summary>
    /// Defines a meter for recording telemetry values.
    /// </summary>
    /// <typeparam name="TValueType">The type of the value to be recorded.</typeparam>
    interface IMeter<TValueType> : IDisposable
    {
        /// <summary>
        /// Records a telemetry value.
        /// </summary>
        /// <param name="value">The value to record.</param>
        void Record(TValueType value);
    }

    /// <summary>
    /// Defines a meter for recording telemetry values with one dimension.
    /// </summary>
    /// <typeparam name="TValue">The type of the recorded value: <see cref="long"/> or <see cref="TimeSpan"/> (recorded in milliseconds).</typeparam>
    /// <typeparam name="TDimension1">
    /// The type of the dimension value: <see cref="bool"/>, an enum, <see cref="Guid"/>, <see cref="long"/> or <see cref="string"/>.
    /// </typeparam>
    /// <remarks>
    /// Dimension values are passed to the native runtime in their binary representation, without allocating managed memory.
    /// </remarks>
    interface IMeter<TValue, TDimension1> : IDisposable
    {
        /// <summary>
        /// Records a telemetry value with one dimension.
        /// </summary>
        /// <param name="value">The value to record.</param>
        /// <param name="dimension1">The first dimension value. Strings must not be null.</param>
        void Record(TValue value, TDimension1 dimension1);
    }

    /// <summary>
    /// Defines a meter for recording telemetry values with two dimensions.
    /// </summary>
    /// <typeparam name="TValue">The type of the recorded value: <see cref="long"/> or <see cref="TimeSpan"/> (recorded in milliseconds).</typeparam>
    /// <typeparam name="TDimension1">The type of the first dimension value. See <see cref="IMeter{TValue, TDimension1}"/>.</typeparam>
    /// <typeparam name="TDimension2">The type of the second dimension value. See <see cref="IMeter{TValue, TDimension1}"/>.</typeparam>
    interface IMeter<TValue, TDimension1, TDimension2> : IDisposable
    {
        /// <summary>
        /// Records a telemetry value with two dimensions.
        /// </summary>
        /// <param name="value">The value to record.</param>
        /// <param name="dimension1">The first dimension value. Strings must not be null.</param>
        /// <param name="dimension2">The second dimension value. Strings must not be null.</param>
        void Record(TValue value, TDimension1 dimension1, TDimension2 dimension2);
    }

    /// <summary>
    /// Defines a meter for recording telemetry values with three dimensions.
    /// </summary>
    /// <typeparam name="TValue">The type of the recorded value: <see cref="long"/> or <see cref="TimeSpan"/> (recorded in milliseconds).</typeparam>
    /// <typeparam name="TDimension1">The type of the first dimension value. See <see cref="IMeter{TValue, TDimension1}"/>.</typeparam>
    /// <typeparam name="TDimension2">The type of the second dimension value. See <see cref="IMeter{TValue, TDimension1}"/>.</typeparam>
    /// <typeparam name="TDimension3">The type of the third dimension value. See <see cref="IMeter{TValue, TDimension1}"/>.</typeparam>
    interface IMeter<TValue, TDimension1, TDimension2, TDimension3> : IDisposable
    {
        /// <summary>
        /// Records a telemetry value with three dimensions.
        /// </summary>
        /// <param name="value">The value to record.</param>
        /// <param name="dimension1">The first dimension value. Strings must not be null.</param>
        /// <param name="dimension2">The second dimension value. Strings must not be null.</param>
        /// <param name="dimension3">The third dimension value. Strings must not be null.</param>
        void Record(TValue value, TDimension1 dimension1, TDimension2 dimension2, TDimension3 dimension3);
    }
}
