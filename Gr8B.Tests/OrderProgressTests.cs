using Gr8B.Engine;

namespace Gr8B.Tests;

/// <summary>TSK-028: agregacja ilości i stanu wykonania; anulowana reszta nie jest wykonaniem, a potwierdzenie to osobny stan.</summary>
public class OrderProgressTests
{
    private static OrderProgressSummary Sum(params (decimal ordered, decimal cancelled, decimal accepted)[] lines)
        => OrderProgress.Summarize(lines.Select((l, i) => new LineProgress(i + 1, l.ordered, l.cancelled, l.accepted)));

    [Fact]
    public void Ordered_10_accepted_4_leaves_6_open_and_is_partial()
    {
        var s = Sum((10m, 0m, 4m));
        Assert.Equal((10m, 0m, 4m, 6m, ExecutionState.Partial), (s.Ordered, s.Cancelled, s.Accepted, s.Open, s.State));
    }

    [Fact]
    public void Cancelling_the_rest_closes_the_open_part_without_counting_it_as_execution()
    {
        var s = Sum((10m, 6m, 4m));
        Assert.Equal((4m, 0m, 6m, ExecutionState.Completed), (s.Accepted, s.Open, s.Cancelled, s.State)); // 4 nadal do rozliczenia, 6 anulowane
        Assert.False(s.OverExecuted);
    }

    [Fact]
    public void Cancelled_quantity_never_becomes_execution_and_all_cancelled_is_its_own_state()
    {
        var s = Sum((10m, 10m, 0m));
        Assert.Equal((0m, 0m, 10m, ExecutionState.CancelledRest), (s.Accepted, s.Open, s.Cancelled, s.State));
        Assert.Equal(ExecutionState.NotStarted, Sum((10m, 0m, 0m)).State);
        Assert.Equal(ExecutionState.NotStarted, Sum((0m, 0m, 0m)).State);
    }

    [Fact]
    public void Lines_aggregate_and_one_open_line_keeps_the_order_partial()
    {
        var s = Sum((2m, 0m, 2m), (1m, 0m, 0m));
        Assert.Equal((3m, 2m, 1m, ExecutionState.Partial), (s.Ordered, s.Accepted, s.Open, s.State));
        Assert.Equal(ExecutionState.Completed, Sum((2m, 0m, 2m), (1m, 1m, 0m)).State);
    }

    [Fact]
    public void Execution_above_the_ordered_quantity_is_flagged_not_hidden()
    {
        var s = Sum((10m, 0m, 11m));
        Assert.True(s.OverExecuted);
        Assert.Equal(0m, s.Open); // reszta nie jest ujemna
        Assert.Equal(11m, s.Accepted);
        Assert.True(Sum((10m, 6m, 5m)).OverExecuted); // wykonano więcej niż niewykonana część po anulowaniu
    }

    [Fact]
    public void Labels_describe_execution_separately_from_confirmation()
    {
        Assert.Equal("wykonane częściowo", OrderProgress.Label(ExecutionState.Partial));
        Assert.Equal("reszta anulowana", OrderProgress.Label(ExecutionState.CancelledRest));
        Assert.All(Enum.GetValues<ExecutionState>(), s => Assert.DoesNotContain("potwierdz", OrderProgress.Label(s)));
    }
}
