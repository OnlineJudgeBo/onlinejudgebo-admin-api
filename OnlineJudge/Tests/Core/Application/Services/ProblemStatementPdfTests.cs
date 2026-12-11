using System.ComponentModel.DataAnnotations;
using OnlineJudgeAdminApi.DataTransferObjects;

public class ProblemStatementPdfTests
{
    [Theory]
    [InlineData(null, true, null)]
    [InlineData("  ", true, null)]
    [InlineData(" https://bucket.s3.amazonaws.com/a.pdf ", true, "https://bucket.s3.amazonaws.com/a.pdf")]
    [InlineData("javascript:alert(1)", false, "javascript:alert(1)")]
    public void ProblemForUpdate_StatementPdf_AcceptsOnlyWebLinks(string? value, bool valid, string? stored)
    {
        var problem = new ProblemForUpdate { StatementPdf = value };

        Assert.Equal(stored, problem.StatementPdf);
        Assert.Equal(valid, Validator.TryValidateProperty(problem.StatementPdf, new ValidationContext(problem) { MemberName = nameof(ProblemForUpdate.StatementPdf) }, null));
    }
}
