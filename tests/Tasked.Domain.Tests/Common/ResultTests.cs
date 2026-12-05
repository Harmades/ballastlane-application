using Tasked.Domain.Common;

namespace Tasked.Domain.Tests.Common;

public sealed class ResultTests
{
    [Fact]
    public void Success_exposes_the_value()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void Failure_exposes_the_error_and_hides_the_value()
    {
        Result<int> result = Error.NotFound(ErrorCodes.TaskNotFound, "missing");

        result.IsSuccess.ShouldBeFalse();
        result.Error!.Code.ShouldBe(ErrorCodes.TaskNotFound);
        Should.Throw<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Validation_errors_collect_messages_per_field()
    {
        var errors = new ValidationErrors();
        errors.Add("title", "a");
        errors.Add("title", "b");

        var error = errors.ToError();

        error.Code.ShouldBe(ErrorCodes.ValidationFailed);
        error.Kind.ShouldBe(ErrorKind.Validation);
        error.FieldErrors["title"].ShouldBe(["a", "b"]);
    }
}
