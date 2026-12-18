using Gr8B.Engine;
using Gr8B.Security;

namespace Gr8B.Tests;

/// <summary>TSK-030: zamknięcie projektu z otwartymi częściami wymaga osobnego prawa i powodu.</summary>
public class ProjectClosePolicyTests
{
    private static ProjectMeasuresResult With(params ProjectCloseIssue[] issues) => new(Array.Empty<ProjectMeasure>(), issues, Array.Empty<string>());
    private static readonly ProjectCloseIssue Open = new(ProjectCloseIssueCodes.OpenOrderQuantity, "SO-1", "Otwarta ilość");

    [Fact]
    public void Project_without_open_parts_closes_without_exception()
        => Assert.Equal(new ProjectCloseDecision(true, false, null), ProjectClosePolicy.Decide(With(), false, null));

    [Fact]
    public void Open_parts_without_the_exception_right_are_refused()
    {
        var d = ProjectClosePolicy.Decide(With(Open), false, "Klient zrezygnował z reszty dostaw");
        Assert.False(d.Allowed);
        Assert.Contains("Zamknięcie projektu z wyjątkiem", d.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("krótko")]
    public void Exception_requires_a_reason(string? reason)
    {
        var d = ProjectClosePolicy.Decide(With(Open), true, reason);
        Assert.False(d.Allowed);
        Assert.True(d.IsException);
    }

    [Fact]
    public void Exception_with_right_and_reason_is_allowed_and_marked()
        => Assert.Equal(new ProjectCloseDecision(true, true, null), ProjectClosePolicy.Decide(With(Open), true, "Klient zrezygnował z reszty dostaw"));

    [Fact]
    public void Exception_right_is_separate_from_project_maintenance()
    {
        Assert.NotEqual(OperationRights.ProjectMaintain, OperationRights.ProjectCloseWithException);
        Assert.True(OperationRights.IsKnown(OperationRights.ProjectCloseWithException));
    }
}
