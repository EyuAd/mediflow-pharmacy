namespace MediFlow.Application.Sales;

public sealed record CancelSaleRequest(string Reason);

public sealed record DraftSaleItemRequest(Guid MedicineId, decimal Quantity);
public sealed record CreateDraftSaleRequest(Guid? PatientId, Guid? PrescriptionId, IReadOnlyCollection<DraftSaleItemRequest> Items);
public sealed record PrescriptionOverrideRequest(Guid MedicineId, string Reason);
public sealed record SubmitSaleRequest(IReadOnlyCollection<PrescriptionOverrideRequest> Overrides);
public sealed record SaleItemSummary(Guid Id, Guid MedicineId, string MedicineName, decimal Quantity, long LineTotalMinor);
public sealed record SaleSummary(Guid Id, string Status, Guid PharmacistUserId, string PharmacistName, Guid? PatientId, string? PatientName, Guid? PrescriptionId, DateTime CreatedAtUtc, DateTime? SubmittedAtUtc, long TotalMinor, string Currency, IReadOnlyCollection<SaleItemSummary> Items);
public sealed record ReceivePaymentLineRequest(string Method, long AmountMinor, string? Reference);
public sealed record CompleteSaleRequest(Guid IdempotencyKey, IReadOnlyCollection<ReceivePaymentLineRequest> Payments);
public sealed record PaymentSummary(string Method, long AmountMinor, string Currency, string? Reference, DateTime ReceivedAtUtc);
public sealed record ReceiptDetails(string ReceiptNumber, DateTime CompletedAtUtc, string CashierName, SaleSummary Sale, IReadOnlyCollection<PaymentSummary> Payments);
