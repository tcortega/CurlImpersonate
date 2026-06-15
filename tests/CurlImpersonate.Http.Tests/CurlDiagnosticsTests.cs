using CurlImpersonate.Http;
using Xunit;

namespace CurlImpersonate.Http.Tests;

// CurlDiagnostics.Handler is process-global and is read from the shared
// event-loop thread, which other test classes drive concurrently. Disabling
// parallelization for this collection keeps those background Report calls from
// racing the handler this class installs.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class CurlDiagnosticsCollection
{
    public const string Name = "CurlDiagnostics";
}

[Collection(CurlDiagnosticsCollection.Name)]
public sealed class CurlDiagnosticsTests
{
    [Fact]
    public void Report_WithHandler_InvokesHandler()
    {
        var received = new List<string>();
        var previous = CurlDiagnostics.Handler;
        CurlDiagnostics.Handler = received.Add;
        try
        {
            CurlDiagnostics.Report("hello");
        }
        finally
        {
            CurlDiagnostics.Handler = previous;
        }

        Assert.Equal(new[] { "hello" }, received);
    }

    [Fact]
    public void Report_WithThrowingHandler_DoesNotPropagate()
    {
        var previous = CurlDiagnostics.Handler;
        CurlDiagnostics.Handler = _ => throw new InvalidOperationException("sink failed");
        try
        {
            // The whole point of the catch in Report: a throwing sink must never
            // escape onto the event-loop thread and tear down live transfers.
            CurlDiagnostics.Report("boom");
        }
        finally
        {
            CurlDiagnostics.Handler = previous;
        }
    }

    [Fact]
    public void Report_WithoutHandler_DoesNotThrow()
    {
        var previous = CurlDiagnostics.Handler;
        CurlDiagnostics.Handler = null;
        try
        {
            CurlDiagnostics.Report("fallback path");
        }
        finally
        {
            CurlDiagnostics.Handler = previous;
        }
    }
}
