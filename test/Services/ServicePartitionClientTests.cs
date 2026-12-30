// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

namespace Microsoft.ServiceFabric.Services.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Fabric;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.ServiceFabric.Services.Communication.Client;
    using Moq;
    using Xunit;

    /// <summary>
    /// Tests logic related to ServicePartitionClient class.
    /// </summary>
    public class ServicePartitionClientTests
    {
        private static readonly MockRepository Repository = new MockRepository(MockBehavior.Strict);
        private static readonly Uri ExampleUri = new Uri("fabric:/fake/service");
        private static readonly Client.ServicePartitionKey ExampleServicePartitionKey = new Client.ServicePartitionKey(1);
        private static readonly TargetReplicaSelector ExampleTargetReplicaSelector = TargetReplicaSelector.PrimaryReplica;
        private static readonly string ExampleListenerName = "DefaultListener";

        private static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromMilliseconds(50);

        // Due to bugs in BIOS or Hardware Abstraction Layer, Stopwatch sometimes reports slightly smaller value, as
        // documented here: https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.stopwatch?view=net-8.0
        // We need to account for that possibility.
        private static readonly long StopwatchPrecisionMs = 25;

        /// <summary>
        /// Tests handling of cancellation by the passed cancellation token.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task CancelOnToken()
        {
            var retryCount = 5;
            var clientRetryTimeout = TimeSpan.FromMinutes(1);
            var retryDelay = DefaultRetryDelay;

            var result = await this.SetupCancelTestAsync(
                clientRetryTimeout,
                retryCount,
                retryDelay);

            Assert.IsAssignableFrom<OperationCanceledException>(result.ExceptionFromInvoke); // Should indicate a canceled operation.
            Assert.Equal(retryCount, result.CallCount); // Should cancel when token is signaled.
            Assert.True(result.CancellationTokenSource.Token.IsCancellationRequested, "Cancellation should have occured due to the token.");
        }

        /// <summary>
        /// Tests handling of cancellation by the operation timer.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task CancelOnTimer()
        {
            var clientRetryTimeout = TimeSpan.FromSeconds(1);
            var retryCount = (int)(2 * (clientRetryTimeout.Ticks / DefaultRetryDelay.Ticks));
            var retryDelay = DefaultRetryDelay;

            var sw = new Stopwatch();
            sw.Start();
            var result = await this.SetupCancelTestAsync(
                clientRetryTimeout,
                retryCount,
                retryDelay);
            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds > (long)clientRetryTimeout.TotalMilliseconds - StopwatchPrecisionMs, "Should be longer than the ClientRetryTimeout.");
            Assert.IsAssignableFrom<OperationCanceledException>(result.ExceptionFromInvoke); // $"Should indicate a canceled operation. {result.ExceptionFromInvoke}"
            Assert.True(result.CallCount < retryCount, "Should cancel before token is signaled.");
            Assert.False(result.CancellationTokenSource.Token.IsCancellationRequested, "Cancellation should have occured due to the timer.");
        }

        /// <summary>
        /// Tests handling of cancellation after the operation is complete. This is meant to expose bugs where callbacks are registered on cancellation taken.
        /// /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task CancelAfterCall()
        {
            var clientRetryTimeout = TimeSpan.FromSeconds(1);
            var retryCount = (int)(2 * (clientRetryTimeout.Ticks / DefaultRetryDelay.Ticks));
            var retryDelay = DefaultRetryDelay;

            var sw = new Stopwatch();
            sw.Start();
            var result = await this.SetupCancelTestAsync(
                clientRetryTimeout,
                retryCount,
                retryDelay);
            result.CancellationTokenSource.Cancel();
            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds > (long)clientRetryTimeout.TotalMilliseconds - StopwatchPrecisionMs, "Should be longer than the ClientRetryTimeout.");
            Assert.IsAssignableFrom<OperationCanceledException>(result.ExceptionFromInvoke); // $"Should indicate a canceled operation. {result.ExceptionFromInvoke}"
            Assert.True(result.CallCount < retryCount, "Should cancel before token is signaled.");
        }

        /// <summary>
        /// Tests handling of cancellation by the operation timer when retry delay is large.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task CancelOnTimerWithLargeRetryDelay()
        {
            var clientRetryTimeout = TimeSpan.FromSeconds(1);
            var retryCount = (int)(2 * (clientRetryTimeout.Ticks / DefaultRetryDelay.Ticks));
            var retryDelay = TimeSpan.FromTicks(clientRetryTimeout.Ticks * 2);

            var sw = new Stopwatch();
            sw.Start();
            var result = await this.SetupCancelTestAsync(
                clientRetryTimeout,
                retryCount,
                retryDelay);
            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds > (long)clientRetryTimeout.TotalMilliseconds - StopwatchPrecisionMs, "Should be longer than the ClientRetryTimeout.");
            Assert.True(sw.ElapsedMilliseconds < (long)retryDelay.TotalMilliseconds, "Should return before the retry delay.");
            Assert.IsType<InvalidOperationException>(result.ExceptionFromInvoke.InnerException); // Should have the last failure.
            Assert.IsAssignableFrom<OperationCanceledException>(result.ExceptionFromInvoke); // Should indicate a canceled operation.
            Assert.True(result.CallCount < retryCount, "Should cancel before token is signaled.");
            Assert.False(result.CancellationTokenSource.Token.IsCancellationRequested, "Cancellation should have occured due to the timer.");
        }

        [Fact]
        public async Task CancelOnTimerDuringCallReportsItsFailure()
        {
            var timer = CancellationToken.None;
            var failure = new InvalidOperationException();
            var servicePartitionClient = CreateClient(TimeSpan.FromSeconds(1), onGetClient: (attempt, token) => timer = token);

            var exception = await Assert.ThrowsAsync<TaskCanceledException>(() => servicePartitionClient.InvokeWithRetryAsync(client =>
            {
                timer.WaitHandle.WaitOne();
                throw failure;
            }));

            Assert.Same(failure, exception.InnerException);
        }

        [Fact]
        public async Task CancelGettingClientForRetryReportsLastFailure()
        {
            var failure = new InvalidOperationException();
            var cancellation = new CancellationTokenSource();
            var canceled = new OperationCanceledException(cancellation.Token);
            var servicePartitionClient = CreateClient(Timeout.InfiniteTimeSpan, onGetClient: (attempt, token) =>
            {
                if (attempt == 2)
                {
                    cancellation.Cancel();
                    throw canceled;
                }
            });

            var actual = await Assert.ThrowsAsync<OperationCanceledException>(
                () => servicePartitionClient.InvokeWithRetryAsync(client => throw failure, cancellation.Token));

            Assert.Same(failure, actual.InnerException);
            Assert.Equal(cancellation.Token, actual.CancellationToken);
            Assert.Equal(canceled.Message, actual.Message);
#if NET
            Assert.StartsWith(canceled.StackTrace, actual.StackTrace);
#endif
        }

        [Fact]
        public async Task CancelRetriedCallReportsPreviousFailure()
        {
            var calls = 0;
            var failures = new[] { new InvalidOperationException(), new InvalidOperationException() };
            var cancellation = new CancellationTokenSource();
            var servicePartitionClient = CreateClient(Timeout.InfiniteTimeSpan);

            var actual = await Assert.ThrowsAsync<TaskCanceledException>(() => servicePartitionClient.InvokeWithRetryAsync(
                client =>
                {
                    if (calls < failures.Length)
                    {
                        throw failures[calls++];
                    }

                    cancellation.Cancel();
                    throw new FabricTransientException(); // Like FabricClient, when canceled
                },
                cancellation.Token));

            Assert.Same(failures[1], actual.InnerException);
            Assert.Equal(cancellation.Token, actual.CancellationToken);
        }

        [Fact]
        public void OtherExceptionsAreNotReplaced()
        {
            var failure = new InvalidOperationException();
            var ownTimeout = new TaskCanceledException();
            var canceled = new CancellationToken(canceled: true);

            Assert.False(Communication.Client.Utility.TryAddLastFailure(ownTimeout, null, canceled, out _));
            Assert.False(Communication.Client.Utility.TryAddLastFailure(ownTimeout, failure, CancellationToken.None, out _));
            Assert.False(Communication.Client.Utility.TryAddLastFailure(ownTimeout, ownTimeout, canceled, out _));
            Assert.False(Communication.Client.Utility.TryAddLastFailure(new TaskCanceledException(null, failure), new TimeoutException(), canceled, out _));
            Assert.False(Communication.Client.Utility.TryAddLastFailure(new CustomCanceledException(), failure, canceled, out _));
        }

        private static ServicePartitionClient<ICommunicationClient> CreateClient(
            TimeSpan clientRetryTimeout,
            Action<int, CancellationToken> onGetClient = null)
        {
            var attempt = 0;
            var retrySettings = new OperationRetrySettings(clientRetryTimeout);
            var mockFactory = Repository.Create<ICommunicationClientFactory<ICommunicationClient>>();
            mockFactory
                .Setup(f => f.GetClientAsync(ExampleUri, ExampleServicePartitionKey, ExampleTargetReplicaSelector, ExampleListenerName, retrySettings, It.IsAny<CancellationToken>()))
                .Callback((Uri uri, Client.ServicePartitionKey key, TargetReplicaSelector selector, string name, OperationRetrySettings settings, CancellationToken token) => onGetClient?.Invoke(++attempt, token))
                .ReturnsAsync(Mock.Of<ICommunicationClient>());
            mockFactory
                .Setup(f => f.ReportOperationExceptionAsync(It.IsAny<ICommunicationClient>(), It.IsAny<ExceptionInformation>(), retrySettings, CancellationToken.None))
                .ReturnsAsync(new OperationRetryControl() { ShouldRetry = true, MaxRetryCount = int.MaxValue, GetRetryDelay = _ => TimeSpan.Zero });

            return new ServicePartitionClient<ICommunicationClient>(
                mockFactory.Object,
                ExampleUri,
                ExampleServicePartitionKey,
                ExampleTargetReplicaSelector,
                ExampleListenerName,
                retrySettings);
        }

        private async Task<SetupCancelTestResult> SetupCancelTestAsync(
            TimeSpan clientRetryTimeout,
            int retryCount,
            TimeSpan retryDelay)
        {
            var mockClient = Repository.Create<ICommunicationClient>();
            mockClient.SetupAllProperties();

            var mockFactory = Repository.Create<ICommunicationClientFactory<ICommunicationClient>>();
            var mockRetryPolicy = Repository.Create<IRetryPolicy>();
            mockRetryPolicy.Setup(m => m.ClientRetryTimeout).Returns(clientRetryTimeout);

            var operationRetrySettings = new OperationRetrySettings(mockRetryPolicy.Object);
            mockFactory.Setup(f => f.GetClientAsync(
                It.Is<Uri>(u => u == ExampleUri),
                It.Is<Client.ServicePartitionKey>(s => s == ExampleServicePartitionKey),
                It.Is<TargetReplicaSelector>(trs => trs == ExampleTargetReplicaSelector),
                It.Is<string>(l => l == ExampleListenerName),
                It.Is<OperationRetrySettings>(o => o == operationRetrySettings),
                It.IsAny<CancellationToken>()))
                .Returns(Task.FromResult(mockClient.Object));

            var clientException = new InvalidOperationException();
            mockFactory.Setup(f => f.ReportOperationExceptionAsync(
                It.Is<ICommunicationClient>(c => c == mockClient.Object),
                It.Is<ExceptionInformation>(ei => ei.Exception == clientException),
                It.IsAny<OperationRetrySettings>(),
                It.IsAny<CancellationToken>()))
                .Returns(() => Task.FromResult(new OperationRetryControl() { IsTransient = true, ShouldRetry = true, MaxRetryCount = retryCount * 2, GetRetryDelay = c => retryDelay }));

            var servicePartitonClient = new ServicePartitionClient<ICommunicationClient>(
                mockFactory.Object,
                ExampleUri,
                ExampleServicePartitionKey,
                ExampleTargetReplicaSelector,
                ExampleListenerName,
                operationRetrySettings);

            var cts = new CancellationTokenSource();
            var callCount = 0;
            Func<ICommunicationClient, Task> clientCall = (client) =>
            {
                callCount++;
                if (callCount == retryCount)
                {
                    cts.Cancel();
                }

                throw clientException;
            };

            Exception e = null;
            try
            {
                await servicePartitonClient.InvokeWithRetryAsync(clientCall, cts.Token);
            }
            catch (Exception ex)
            {
                e = ex;
            }

            return new SetupCancelTestResult { CallCount = callCount, CancellationTokenSource = cts, ExceptionFromInvoke = e };
        }

        private class CustomCanceledException : OperationCanceledException
        {
        }

        private class SetupCancelTestResult
        {
            public int CallCount { get; set; }

            public CancellationTokenSource CancellationTokenSource { get; set; }

            public Exception ExceptionFromInvoke { get; set; }
        }
    }
}
