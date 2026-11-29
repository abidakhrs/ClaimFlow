using ClaimFlow.Api.Common;

namespace ClaimFlow.Tests;

public class PaginationTests
{
    [Theory]
    [InlineData(0, 0, 1, 20)]
    [InlineData(-5, -5, 1, 20)]
    [InlineData(2, 50, 2, 50)]
    [InlineData(3, 5000, 3, 100)]
    public void Normalize_ClampsValues(int page, int pageSize, int expectedPage, int expectedSize)
    {
        var (p, s) = Pagination.Normalize(page, pageSize);
        Assert.Equal(expectedPage, p);
        Assert.Equal(expectedSize, s);
    }

    [Fact]
    public void ClaimReference_IsZeroPadded()
    {
        var reference = ClaimReferences.Generate(123);
        Assert.EndsWith("-000123", reference);
        Assert.StartsWith("CF-", reference);
    }
}
