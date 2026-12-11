namespace OnlineJudgeAdmin.Core.Domain.Models;

public partial class Problem
{
    public int? ProblemId { get; set; }

    public string? Title { get; set; } = null!;

    public string? Description { get; set; }

    public string? Input { get; set; }

    public string? Output { get; set; }

    public string? SampleInput { get; set; }

    public string? SampleOutput { get; set; }

    public string? Spj { get; set; } = null!;

    public string? Hint { get; set; }

    // Link to the PDF statement, for problems whose statement is kept as the original PDF.
    public string? StatementPdf { get; set; }

    public string? Source { get; set; }

    public string? OriginSource { get; set; }

    public DateTime? InDate { get; set; }

    public int? TimeLimit { get; set; }

    public int? MemoryLimit { get; set; }

    public string? Defunct { get; set; }

    public int? Accepted { get; set; }

    public int? Submit { get; set; }

    public int? Solved { get; set; }

    public virtual ICollection<ContestProblem>? ContestProblems { get; set; }

    public virtual ICollection<Solution>? Solutions { get; set; }

    public virtual ICollection<Classification>? Classifications { get; set; }

    public virtual ICollection<ProblemSample> SampleCases { get; set; } = new List<ProblemSample>();
}
