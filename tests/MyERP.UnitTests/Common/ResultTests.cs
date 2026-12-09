using MyERP.Application.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Common;

public class ResultTests
{
    [Fact]
    public void Success_IsSucceededWithNoError()
    {
        var result = Result.Success();

        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(ErrorKind.None, result.Kind);
    }

    [Fact]
    public void Failure_FromMessage_UsesValidationKind()
    {
        var result = Result.Failure("bad input");

        Assert.False(result.Succeeded);
        Assert.Equal("bad input", result.Error);
        Assert.Equal(ErrorKind.Validation, result.Kind);
    }

    [Fact]
    public void Failure_FromDomainException_PreservesKindAndMessage()
    {
        var result = Result.Failure(new DomainException(ErrorKind.Conflict, "already taken"));

        Assert.False(result.Succeeded);
        Assert.Equal("already taken", result.Error);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
    }

    [Fact]
    public void NotFoundAndConflict_SetTheirKinds()
    {
        Assert.Equal(ErrorKind.NotFound, Result.NotFound("missing").Kind);
        Assert.Equal(ErrorKind.Conflict, Result.Conflict("clash").Kind);
    }

    [Fact]
    public void GenericSuccess_CarriesValue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.Succeeded);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
        Assert.Equal(ErrorKind.None, result.Kind);
    }

    [Fact]
    public void GenericFailures_HaveNoValueAndCorrectKind()
    {
        var failure = Result<int>.Failure("bad");
        Assert.False(failure.Succeeded);
        Assert.Equal(0, failure.Value);
        Assert.Equal(ErrorKind.Validation, failure.Kind);

        Assert.Equal(ErrorKind.NotFound, Result<int>.NotFound("missing").Kind);
        Assert.Equal(ErrorKind.Conflict, Result<int>.Conflict("clash").Kind);
    }
}
