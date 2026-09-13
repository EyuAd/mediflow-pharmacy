namespace MediFlow.Application.Clinical;

public interface IClinicalService
{
    Task<IReadOnlyCollection<PatientSummary>> ListPatientsAsync(string? search, CancellationToken cancellationToken);
    Task<PatientSummary> CreatePatientAsync(SavePatientRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<PrescriptionSummary>> ListPrescriptionsAsync(CancellationToken cancellationToken);
    Task<PrescriptionDetails> GetPrescriptionAsync(Guid prescriptionId, CancellationToken cancellationToken);
    Task<PrescriptionDetails> CreatePrescriptionAsync(CreatePrescriptionRequest request, Guid actorUserId, CancellationToken cancellationToken);
}
