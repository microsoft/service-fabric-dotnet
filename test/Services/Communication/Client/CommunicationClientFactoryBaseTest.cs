// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.Threading;
using System.Threading.Tasks;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Services.Client;
using Moq;
using Moq.Protected;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Communication.Client;

public abstract class CommunicationClientFactoryBaseTest : IDisposable
{
    readonly CommunicationClientFactoryBase<ICommunicationClient> sut;

    // Constructor parameters
    readonly bool fireConnectEvents = fuzzy.Boolean();
    readonly IServicePartitionResolver servicePartitionResolver = Mock.Of<IServicePartitionResolver>();
    readonly IEnumerable<IExceptionHandler> exceptionHandlers;
    readonly string traceId = fuzzy.String();

    readonly Mock<IExceptionHandler> exceptionHandler = new();
    readonly IProtectedAsMock<CommunicationClientFactoryBase<ICommunicationClient>, IProtectedMembers> protectedMembers;

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    CommunicationClientFactoryBaseTest()
    {
        exceptionHandlers = [exceptionHandler.Object];
        Mock<CommunicationClientFactoryBase<ICommunicationClient>> factory =
            new(fireConnectEvents, servicePartitionResolver, exceptionHandlers, traceId) { CallBase = true };
        sut = factory.Object;
        protectedMembers = factory.Protected().As<IProtectedMembers>();
    }

    void IDisposable.Dispose() =>
        sut.Dispose();

    public sealed class GetClientAsync_Uri_ServicePartitionKey_TargetReplicaSelector_String_OperationRetrySettings_CancellationToken : CommunicationClientFactoryBaseTest
    {
        new readonly ICommunicationClientFactory<ICommunicationClient> sut;

        // Method parameters
        readonly Uri serviceUri = fuzzy.Uri();
        readonly ServicePartitionKey partitionKey = new(fuzzy.Int64());
        readonly TargetReplicaSelector targetReplicaSelector = TargetReplicaSelector.RandomReplica; // Nonzero, so it can't be mistaken for the Default
        readonly string listenerName = fuzzy.String();
        readonly OperationRetrySettings retrySettings = new();
        readonly CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        readonly string endpoint = fuzzy.String();
        readonly ICommunicationClient client = Mock.Of<ICommunicationClient>();
        readonly TestException failure = new(fuzzy.String());

        public GetClientAsync_Uri_ServicePartitionKey_TargetReplicaSelector_String_OperationRetrySettings_CancellationToken()
        {
            sut = base.sut;
            ResolvedServicePartition partition = StatefulPartition(new ServiceEndpointCollection(listenerName, endpoint).ToString());
            _ = Mock.Get(servicePartitionResolver)
                .Setup(_ => _.ResolveAsync(serviceUri, partitionKey, It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(partition);
            _ = protectedMembers.Setup(_ => _.CreateClientAsync(endpoint, It.IsAny<CancellationToken>())).ReturnsAsync(client);
        }

        [Fact]
        public async Task PropagatesNonTransientCreationFailureThatOccurredWhileWaiting()
        {
            // Arrange
            HandleFailure(isTransient: false);
            TaskCompletionSource<bool> opening = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = protectedMembers.Setup(_ => _.OpenClient(client, It.IsAny<CancellationToken>())).Returns(opening.Task);
            _ = GetClient();
            Task<ICommunicationClient>[] waiting = fuzzy.Array(GetClient);

            // Act
            opening.SetException(failure);

            // Assert
            foreach (Task<ICommunicationClient> request in waiting)
                Assert.Same(failure, (await Assert.ThrowsAsync<AggregateException>(() => request)).InnerException);
            protectedMembers.Verify(_ => _.CreateClientAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        [Fact]
        public async Task InvokesExceptionHandlerOncePerRequestForPropagatedCreationFailure()
        {
            // Arrange
            HandleFailure(isTransient: false);
            TaskCompletionSource<bool> opening = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = protectedMembers.Setup(_ => _.OpenClient(client, It.IsAny<CancellationToken>())).Returns(opening.Task);
            Task<ICommunicationClient>[] requests = [GetClient(), .. fuzzy.Array(GetClient)];

            // Act
            opening.SetException(failure);

            // Assert
            foreach (Task<ICommunicationClient> request in requests)
                _ = await Assert.ThrowsAsync<AggregateException>(() => request);
            ExceptionHandlingResult result = null;
            exceptionHandler.Verify(_ => _.TryHandleException(It.IsAny<ExceptionInformation>(), It.IsAny<OperationRetrySettings>(), out result), Times.Exactly(requests.Length));
        }

        [Fact]
        public async Task CreatesClientWhenCreationFailedBeforeWaiting()
        {
            HandleFailure(isTransient: false);
            _ = protectedMembers.SetupSequence(_ => _.OpenClient(client, It.IsAny<CancellationToken>()))
                .ThrowsAsync(failure)
                .Returns(Task.CompletedTask);
            _ = await Assert.ThrowsAsync<AggregateException>(GetClient);

            ICommunicationClient actual = await GetClient();

            Assert.Same(client, actual);
        }

        [Fact]
        public async Task CreatesClientWhenUnhandledCreationFailureOccurredWhileWaiting()
        {
            // Arrange
            TaskCompletionSource<bool> opening = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = protectedMembers.SetupSequence(_ => _.OpenClient(client, It.IsAny<CancellationToken>()))
                .Returns(opening.Task)
                .Returns(Task.CompletedTask);
            _ = GetClient();
            Task<ICommunicationClient> waiting = GetClient();

            // Act
            opening.SetException(failure); // Not handled by the exception handler

            // Assert
            Assert.Same(client, await waiting);
        }

        [Fact]
        public async Task CreatesClientWhenTransientCreationFailureOccurredWhileWaiting()
        {
            // Arrange
            HandleFailure(isTransient: true);
            TaskCompletionSource<bool> opening = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = protectedMembers.SetupSequence(_ => _.OpenClient(client, It.IsAny<CancellationToken>()))
                .Returns(opening.Task)
                .Returns(Task.CompletedTask);
            _ = GetClient();
            Task<ICommunicationClient> waiting = GetClient();

            // Act
            opening.SetException(failure);

            // Assert
            Assert.Same(client, await waiting);
        }

        [Fact]
        public async Task CreatesClientWhenCreationFailureIsNonTransientOnlyWithOtherRetrySettings()
        {
            // Arrange
            HandleFailure(isTransient: false);
            TaskCompletionSource<bool> opening = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = protectedMembers.SetupSequence(_ => _.OpenClient(client, It.IsAny<CancellationToken>()))
                .Returns(opening.Task)
                .Returns(Task.CompletedTask);
            _ = GetClient();
            Task<ICommunicationClient> waiting =
                sut.GetClientAsync(serviceUri, partitionKey, targetReplicaSelector, listenerName, new OperationRetrySettings(), cancellationToken);

            // Act
            opening.SetException(failure); // Not handled by the exception handler with the waiting request's retry settings

            // Assert
            Assert.Same(client, await waiting);
        }

        [Fact]
        public async Task CreatesClientWhenCreationFailedBecauseItsRequestWasCanceled()
        {
            // Arrange
            HandleFailure(isTransient: false);
            using CancellationTokenSource cancellation = new();
            TaskCompletionSource<bool> opening = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = protectedMembers.SetupSequence(_ => _.OpenClient(client, It.IsAny<CancellationToken>()))
                .Returns(opening.Task)
                .Returns(Task.CompletedTask);
            _ = sut.GetClientAsync(serviceUri, partitionKey, targetReplicaSelector, listenerName, retrySettings, cancellation.Token);
            Task<ICommunicationClient> waiting = GetClient();

            // Act
            cancellation.Cancel();
            opening.SetException(failure); // Like FabricTransport, failing open after cancellation

            // Assert
            Assert.Same(client, await waiting);
        }

        [Fact]
        public async Task ReportsLastFailureWhenCanceledBeforeRetry()
        {
            HandleFailure(isTransient: true, maxRetryCount: 2);
            TestException lastFailure = new(fuzzy.String());
            _ = protectedMembers.SetupSequence(_ => _.OpenClient(client, It.IsAny<CancellationToken>()))
                .ThrowsAsync(failure)
                .ThrowsAsync(lastFailure);
            using CancellationTokenSource cancellation = new();
            ExceptionHandlingResult result = new ExceptionHandlingRetryResult(lastFailure, isTransient: true, TimeSpan.Zero, maxRetryCount: 2);
            _ = exceptionHandler
                .Setup(_ => _.TryHandleException(It.Is<ExceptionInformation>(i => i.Exception == lastFailure), retrySettings, out result))
                .Returns(() =>
                {
                    cancellation.Cancel();
                    return true;
                });

            var exception = await Assert.ThrowsAsync<TaskCanceledException>(() =>
                sut.GetClientAsync(serviceUri, partitionKey, targetReplicaSelector, listenerName, retrySettings, cancellation.Token));

            Assert.Same(lastFailure, exception.InnerException);
            Assert.Equal(cancellation.Token, exception.CancellationToken);
        }

        [Theory, InlineData(false), InlineData(true)]
        public async Task ReportsLastFailureWhenRetryIsCanceled(bool isHandled)
        {
            HandleFailure(isTransient: false, maxRetryCount: 1);
            _ = protectedMembers.Setup(_ => _.OpenClient(client, It.IsAny<CancellationToken>())).ThrowsAsync(failure);
            using CancellationTokenSource cancellation = new();
            OperationCanceledException canceled = new(cancellation.Token);
            _ = Mock.Get(servicePartitionResolver)
                .Setup(_ => _.ResolveAsync(It.IsAny<ResolvedServicePartition>(), It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), cancellation.Token))
                .Callback(cancellation.Cancel)
                .ThrowsAsync(canceled);
            ExceptionHandlingResult result = new ExceptionHandlingThrowResult { ExceptionToThrow = new OperationCanceledException(cancellation.Token) };
            _ = exceptionHandler
                .Setup(_ => _.TryHandleException(It.Is<ExceptionInformation>(i => i.Exception == canceled), retrySettings, out result))
                .Returns(isHandled);

            var exception = await Assert.ThrowsAsync<OperationCanceledException>(() =>
                sut.GetClientAsync(serviceUri, partitionKey, targetReplicaSelector, listenerName, retrySettings, cancellation.Token));

            Assert.Same(failure, exception.InnerException);
            Assert.Equal(cancellation.Token, exception.CancellationToken);
        }

        [Fact]
        public async Task DoesNotReportFailureCausedByCancellation()
        {
            HandleFailure(isTransient: false, maxRetryCount: 1);
            using CancellationTokenSource cancellation = new();
            _ = protectedMembers.Setup(_ => _.OpenClient(client, cancellation.Token))
                .Callback(cancellation.Cancel)
                .ThrowsAsync(failure); // Like FabricTransport, failing open after cancellation

            var exception = await Assert.ThrowsAsync<TaskCanceledException>(() =>
                sut.GetClientAsync(serviceUri, partitionKey, targetReplicaSelector, listenerName, retrySettings, cancellation.Token));

            Assert.Null(exception.InnerException);
        }

        Task<ICommunicationClient> GetClient() =>
            sut.GetClientAsync(serviceUri, partitionKey, targetReplicaSelector, listenerName, retrySettings, cancellationToken);

        // Without retries, requests throw AggregateException instead of retrying with mocks this test doesn't set up
        void HandleFailure(bool isTransient, int maxRetryCount = 0)
        {
            ExceptionHandlingResult result = new ExceptionHandlingRetryResult(failure, isTransient, TimeSpan.Zero, maxRetryCount);
            _ = exceptionHandler
                .Setup(_ => _.TryHandleException(It.Is<ExceptionInformation>(i => i.Exception == failure && i.TargetReplica == targetReplicaSelector), retrySettings, out result))
                .Returns(true);
        }

        // With RandomReplica, avoids the native implementation of ResolvedServicePartition.GetEndpoint() used for primaries
        static ResolvedServicePartition StatefulPartition(string address)
        {
            ResolvedServiceEndpoint endpoint = Type<ResolvedServiceEndpoint>.New();
            endpoint.Property<ServiceEndpointRole>().Set(ServiceEndpointRole.StatefulPrimary);
            endpoint.Property<string>().Set(address);

            SingletonPartitionInformation info = new();
            info.Property<Guid>().Set(Guid.NewGuid());

            ResolvedServicePartition partition = Type<ResolvedServicePartition>.New();
            partition.Property<ICollection<ResolvedServiceEndpoint>>().Set(new List<ResolvedServiceEndpoint> { endpoint });
            partition.Property<ServicePartitionInformation>().Set(info);
            return partition;
        }

        sealed class TestException(string message) : Exception(message);
    }

    // Analog of the protected members of CommunicationClientFactoryBase<T> for Moq.Protected().As<T>()
    interface IProtectedMembers
    {
        Task<ICommunicationClient> CreateClientAsync(string endpoint, CancellationToken cancellationToken);

        Task OpenClient(ICommunicationClient client, CancellationToken cancellationToken);
    }
}
