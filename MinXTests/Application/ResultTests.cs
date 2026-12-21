using MinXEnterpriseCommunications.Application;

namespace MinXTests.Application;

public class ResultTests
{
    [Fact]
    public void Success_DefaultValue_HasNoError()
    {
        var result = Result<Guid>.Success(Guid.Empty);

        Assert.True(result.IsSuccess);
        Assert.Equal(Guid.Empty, result.Value);
        Assert.Null(result.Error);
        Assert.Null(result.ErrorType);
    }

    [Fact]
    public void Failure_Conflict_HasNoValue()
    {
        var result = Result<string>.Failure("Contact already exists.", ErrorType.Conflict);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal("Contact already exists.", result.Error);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public void Failure_EmptyError_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Result<string>.Failure(" "));
    }
}
