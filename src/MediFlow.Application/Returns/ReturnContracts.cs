namespace MediFlow.Application.Returns;

public sealed record ReturnableItemSummary(Guid SaleItemId, string MedicineName, decimal SoldQuantity, decimal ReturnableQuantity, long LineTotalMinor);
public sealed record ReturnableSaleSummary(Guid SaleId, string ReceiptNumber, DateTime CompletedAtUtc, string? PatientName, long TotalMinor, string Currency, IReadOnlyCollection<ReturnableItemSummary> Items);
public sealed record ApproveReturnItemRequest(Guid SaleItemId, decimal Quantity);
public sealed record ApproveReturnRequest(Guid SaleId, string Reason, IReadOnlyCollection<ApproveReturnItemRequest> Items);
public sealed record ReturnItemSummary(Guid SaleItemId, string MedicineName, decimal Quantity, long RefundMinor);
public sealed record SaleReturnSummary(Guid Id, Guid SaleId, string ReceiptNumber, string Status, string Reason, long RefundTotalMinor, string Currency, string ApprovedBy, DateTime ApprovedAtUtc, string? ExecutedBy, DateTime? ExecutedAtUtc, IReadOnlyCollection<ReturnItemSummary> Items);
public sealed record ExecuteReturnRequest(Guid IdempotencyKey, string RefundMethod, string? Reference);
