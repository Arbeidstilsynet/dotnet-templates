namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;

/// <summary>
/// Indicates that a Sak changed after its status was read.
/// </summary>
public class SakConcurrencyConflictException(Guid sakId, Exception innerException)
    : Exception(
        $"Sak with ID {sakId} changed while the transition was being processed.",
        innerException
    ) { }
