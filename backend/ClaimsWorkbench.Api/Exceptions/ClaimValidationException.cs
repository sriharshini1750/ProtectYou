namespace ClaimsWorkbench.Api.Exceptions;

// Thrown when a requested claim change breaks a business rule; the controller returns it as a 400.
public class ClaimValidationException(string message) : Exception(message);
