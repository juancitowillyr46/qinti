using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Http;

internal static class ResultExtensions
{
    public static IResult ToOk<T>(this Result<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();

    public static IResult ToAccepted<T>(this Result<T> result) =>
        result.IsSuccess ? Results.Accepted(uri: null, value: result.Value) : result.Error.ToProblem();

    public static IResult ToProblem(this Error error) =>
        new ProblemResult(error.Status, error.Code, error.Title, error.Detail);
}
