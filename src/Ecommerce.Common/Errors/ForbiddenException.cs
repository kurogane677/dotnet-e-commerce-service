namespace Ecommerce.Common.Errors;

public sealed class ForbiddenException(string message = "Forbidden") : Exception(message);
