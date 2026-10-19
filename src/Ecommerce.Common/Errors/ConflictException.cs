namespace Ecommerce.Common.Errors;

public sealed class ConflictException(string message) : Exception(message);
