namespace Qinti.Api.Domain;

public sealed record Error(string Code, string Title, string Detail, int Status);
