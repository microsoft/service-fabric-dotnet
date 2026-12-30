// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.ServiceFabric.Services.Communication.Client
{
    internal sealed class Utility
    {
        internal static bool ShouldRetryOperation(
            string currentExceptionId,
            int maxRetryCount,
            ref string lastSeenExceptionId,
            ref int currentRetryCount)
        {
            if (maxRetryCount == 0)
            {
                return false;
            }

            if (currentExceptionId == lastSeenExceptionId)
            {
                if (currentRetryCount >= maxRetryCount)
                {
                    // We have retried max number of times.
                    return false;
                }

                ++currentRetryCount;
                return true;
            }

            // The current retriable exception is different from the exception that was last seen,
            // reset the retry tracking variables
            lastSeenExceptionId = currentExceptionId;
            currentRetryCount = 1;
            return true;
        }

        /// <summary>
        /// Replaces the <paramref name="exception"/> of a canceled operation with an equivalent that has the <paramref name="lastFailure"/>
        /// as its <see cref="Exception.InnerException"/>.
        /// </summary>
        internal static bool TryAddLastFailure(Exception exception, Exception lastFailure, CancellationToken cancellation, out Exception canceled)
        {
            canceled = null;

            // The exception may be the failure itself or already have an inner exception, e.g. from a nested retry loop
            if (lastFailure == null || lastFailure == exception || exception.InnerException != null || !cancellation.IsCancellationRequested)
                return false;

            // Callers may depend on the exact type and the token
            CancellationToken token = (exception as OperationCanceledException)?.CancellationToken ?? default;
            if (exception.GetType() == typeof(OperationCanceledException))
                canceled = new OperationCanceledException(exception.Message, lastFailure, token);
            else if (exception.GetType() == typeof(TaskCanceledException))
#if NET
                canceled = new TaskCanceledException(exception.Message, lastFailure, token);
#else
                canceled = new TaskCanceledException(exception.Message, lastFailure);
#endif
            else
                return false;

#if NET
            // Show where the operation was canceled
            if (exception.StackTrace != null)
                _ = ExceptionDispatchInfo.SetRemoteStackTrace(canceled, exception.StackTrace);
#else
            // .NET Framework has no public way to create TaskCanceledException with both an inner exception and a token
            typeof(OperationCanceledException).GetProperty(nameof(OperationCanceledException.CancellationToken)).SetValue(canceled, token);
#endif
            return true;
        }
    }
}
