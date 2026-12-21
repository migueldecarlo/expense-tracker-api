namespace ExpenseTracker.Api.Errors;

/// <summary>The requested record does not exist (HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>The request breaks a business rule (HTTP 400).</summary>
public class BusinessRuleException(string message) : Exception(message);

/// <summary>The request conflicts with data already saved (HTTP 409).</summary>
public class ConflictException(string message) : Exception(message);
