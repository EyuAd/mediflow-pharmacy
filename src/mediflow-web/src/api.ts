export type AuthenticatedUser = {
  id: string
  username: string
  fullName: string
  role: string
  permissions: string[]
}

export type UserSummary = {
  id: string
  username: string
  fullName: string
  role: string
  isActive: boolean
}

export type CategorySummary = {
  id: string
  name: string
  description: string | null
  isActive: boolean
}

export type MedicineSummary = {
  productKind?: 'Medicine' | 'Cosmetic'
  brand?: string | null
  size?: string | null
  shade?: string | null
  id: string
  categoryId: string
  categoryName: string
  name: string
  genericName: string | null
  strength: string | null
  dosageForm: string
  sellingUnit: string
  requiresPrescription: boolean
  reorderLevel: number
  barcode: string | null
  isActive: boolean
}

export type SaveMedicineInput = {
  productKind?: 'Medicine' | 'Cosmetic'
  brand?: string | null
  size?: string | null
  shade?: string | null
  categoryId: string
  name: string
  genericName: string | null
  strength: string | null
  dosageForm: string
  sellingUnit: string
  requiresPrescription: boolean
  reorderLevel: number
  barcode: string | null
}

export type SupplierSummary = {
  id: string
  name: string
  phone: string | null
  address: string | null
  isActive: boolean
}
export type PurchaseSummary = {
  id: string
  supplierName: string
  invoiceNumber: string | null
  receivedAtUtc: string
  totalCostMinor: number
  currency: string
  itemCount: number
}
export type BatchStockSummary = {
  batchId: string
  medicineId: string
  medicineName: string
  strength: string | null
  batchNumber: string
  expiryDate: string
  quantityOnHand: number
  sellingPriceMinor: number
  currency: string
  isExpired: boolean
  expiresSoon: boolean
}
export type StockAdjustmentSummary = {
  id: string
  batchId: string
  medicineName: string
  batchNumber: string
  quantityDelta: number
  reason: string
  actorName: string
  occurredAtUtc: string
}
export type ReceivePurchaseInput = {
  supplierId: string
  invoiceNumber: string | null
  items: Array<{
    medicineId: string
    batchNumber: string
    expiryDate: string
    quantity: number
    unitCostMinor: number
    sellingPriceMinor: number
  }>
}
export type PatientSummary = {
  id: string
  fullName: string | null
  phone: string | null
  sex: string | null
  dateOfBirth: string | null
  statedAgeYears: number | null
  createdAtUtc: string
}
export type PrescriptionSummary = {
  id: string
  patientId: string | null
  patientName: string | null
  prescriptionNumber: string | null
  prescriptionDate: string | null
  prescriberName: string | null
  institution: string | null
  createdAtUtc: string
  itemCount: number
}
export type PrescriptionDetails = {
  prescription: PrescriptionSummary
  notes: string | null
  items: Array<{
    id: string
    medicineId: string
    medicineName: string
    dosage: string | null
    frequency: string | null
    duration: string | null
    instructions: string | null
    requiresPrescription: boolean
  }>
}
export type CreatePrescriptionInput = {
  patientId: string | null
  prescriptionNumber: string | null
  prescriptionDate: string | null
  prescriberName: string | null
  institution: string | null
  notes: string | null
  items: Array<{
    medicineId: string
    dosage: string | null
    frequency: string | null
    duration: string | null
    instructions: string | null
  }>
}
export type SaleItemSummary = {
  id: string
  medicineId: string
  medicineName: string
  quantity: number
  lineTotalMinor: number
}
export type SaleSummary = {
  id: string
  status: string
  pharmacistUserId: string
  pharmacistName: string
  patientId: string | null
  patientName: string | null
  prescriptionId: string | null
  createdAtUtc: string
  submittedAtUtc: string | null
  totalMinor: number
  currency: string
  items: SaleItemSummary[]
}
export type PaymentSummary = {
  method: string
  amountMinor: number
  currency: string
  reference: string | null
  receivedAtUtc: string
}
export type ReceiptDetails = {
  receiptNumber: string
  completedAtUtc: string
  cashierName: string
  sale: SaleSummary
  payments: PaymentSummary[]
}
export type ReturnableItemSummary = {
  saleItemId: string
  medicineName: string
  soldQuantity: number
  returnableQuantity: number
  lineTotalMinor: number
}
export type ReturnableSaleSummary = {
  saleId: string
  receiptNumber: string
  completedAtUtc: string
  patientName: string | null
  totalMinor: number
  currency: string
  items: ReturnableItemSummary[]
}
export type SaleReturnSummary = {
  id: string
  saleId: string
  receiptNumber: string
  status: string
  reason: string
  refundTotalMinor: number
  currency: string
  approvedBy: string
  approvedAtUtc: string
  executedBy: string | null
  executedAtUtc: string | null
  items: Array<{ saleItemId: string; medicineName: string; quantity: number; refundMinor: number }>
}
export type FinancialReport = {
  productKinds?: Array<{
    productKind: string
    grossSalesMinor: number
    returnsMinor: number
    netRevenueMinor: number
  }>
  from: string
  to: string
  currency: string
  saleCount: number
  grossSalesMinor: number
  returnsMinor: number
  netRevenueMinor: number
  cashCollectedMinor: number
  outstandingCreditMinor: number
  estimatedCostMinor: number
  estimatedGrossProfitMinor: number
  paymentMethods: Array<{
    method: string
    receivedMinor: number
    refundedMinor: number
    netCollectedMinor: number
  }>
  dailyTotals: Array<{
    date: string
    saleCount: number
    grossSalesMinor: number
    returnsMinor: number
    netRevenueMinor: number
  }>
  sales: Array<{
    saleId: string
    receiptNumber: string
    completedAtUtc: string
    patientName: string | null
    cashierName: string
    grossMinor: number
    returnsMinor: number
    netMinor: number
    estimatedCostMinor: number
    estimatedProfitMinor: number
  }>
  returns: Array<{
    returnId: string
    receiptNumber: string
    executedAtUtc: string
    reason: string
    executedBy: string
    refundMethod: string
    reference: string | null
    refundMinor: number
  }>
}
export type InventoryReport = {
  generatedAtUtc: string
  currency: string
  medicineCount: number
  batchCount: number
  totalUnitsOnHand: number
  inventoryCostMinor: number
  potentialRetailMinor: number
  potentialMarginMinor: number
  expiredCostMinor: number
  lowStockItems: Array<{
    medicineId: string
    medicineName: string
    strength: string | null
    quantityOnHand: number
    reservedQuantity: number
    availableQuantity: number
    reorderLevel: number
  }>
  expiryRiskItems: Array<{
    batchId: string
    medicineName: string
    batchNumber: string
    expiryDate: string
    quantityOnHand: number
    costValueMinor: number
    retailValueMinor: number
    isExpired: boolean
  }>
}
export type CurrentStockRow = {
  batchId: string
  productId: string
  productName: string
  productKind: 'Medicine' | 'Cosmetic'
  strength: string | null
  sellingUnit: string
  batchNumber: string
  expiryDate: string
  quantityOnHand: number
  reservedQuantity: number
  availableQuantity: number
  unitCostMinor: number
  sellingPriceMinor: number
  stockValueMinor: number
  retailValueMinor: number
  isExpired: boolean
  isActive: boolean
}
export type CurrentStockReport = {
  generatedAtUtc: string
  currency: string
  productKind: 'Medicine' | 'Cosmetic' | null
  includeZeroStock: boolean
  productCount: number
  batchCount: number
  stockValueMinor: number
  retailValueMinor: number
  rows: CurrentStockRow[]
}
export type AuditEntrySummary = {
  id: string
  actorUserId: string | null
  actorName: string
  action: string
  entityType: string
  entityId: string
  reason: string | null
  occurredAtUtc: string
}
export type BackupSummary = {
  id: string
  fileName: string
  sizeBytes: number
  sha256: string
  createdAtUtc: string
  lastVerifiedAtUtc: string | null
  integrityVerified: boolean
}

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const response = await fetch(path, {
    credentials: 'include',
    headers: { 'Content-Type': 'application/json', ...options?.headers },
    ...options,
  }).catch(() => {
    throw new Error(
      'Cannot reach the pharmacy server. Check the local network connection. If you were saving a payment or receiving stock, check its status before trying again.',
    )
  })

  if (!response.ok) {
    if (response.status === 401 && path !== '/api/auth/login' && path !== '/api/auth/me') {
      window.dispatchEvent(new Event('mediflow-session-expired'))
    }
    const problem = await response.json().catch(() => null)
    const validationMessage = problem?.errors
      ? Object.values(problem.errors).flat().join(' ')
      : null
    throw new Error(
      validationMessage ??
        problem?.detail ??
        problem?.message ??
        problem?.title ??
        (response.status === 403
          ? 'Your account does not have permission for this action.'
          : 'The request could not be completed. Please try again or contact the administrator.'),
    )
  }

  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}

export const authApi = {
  me: () => request<AuthenticatedUser>('/api/auth/me'),
  login: (username: string, password: string) =>
    request<AuthenticatedUser>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    }),
  logout: () => request<void>('/api/auth/logout', { method: 'POST' }),
}

export const usersApi = {
  list: () => request<UserSummary[]>('/api/users'),
  create: (input: { username: string; fullName: string; password: string; role: string }) =>
    request<UserSummary>('/api/users', { method: 'POST', body: JSON.stringify(input) }),
  setActive: (id: string, isActive: boolean) =>
    request<void>(`/api/users/${id}/active`, {
      method: 'PUT',
      body: JSON.stringify({ isActive }),
    }),
}

export const catalogueApi = {
  listCategories: (includeInactive = false) =>
    request<CategorySummary[]>(`/api/catalogue/categories?includeInactive=${includeInactive}`),
  createCategory: (input: { name: string; description: string | null }) =>
    request<CategorySummary>('/api/catalogue/categories', {
      method: 'POST',
      body: JSON.stringify(input),
    }),
  listMedicines: (search = '', includeInactive = false) => {
    const query = new URLSearchParams({ search, includeInactive: String(includeInactive) })
    return request<MedicineSummary[]>(`/api/catalogue/medicines?${query}`)
  },
  createMedicine: (input: SaveMedicineInput) =>
    request<MedicineSummary>('/api/catalogue/medicines', {
      method: 'POST',
      body: JSON.stringify(input),
    }),
  updateMedicine: (id: string, input: SaveMedicineInput) =>
    request<MedicineSummary>(`/api/catalogue/medicines/${id}`, {
      method: 'PUT',
      body: JSON.stringify(input),
    }),
  setMedicineActive: (id: string, isActive: boolean) =>
    request<void>(`/api/catalogue/medicines/${id}/active`, {
      method: 'PUT',
      body: JSON.stringify({ isActive }),
    }),
}

export const inventoryApi = {
  listSuppliers: () => request<SupplierSummary[]>('/api/suppliers'),
  createSupplier: (input: { name: string; phone: string | null; address: string | null }) =>
    request<SupplierSummary>('/api/suppliers', { method: 'POST', body: JSON.stringify(input) }),
  listPurchases: () => request<PurchaseSummary[]>('/api/purchases'),
  receivePurchase: (input: ReceivePurchaseInput) =>
    request<PurchaseSummary>('/api/purchases/receive', {
      method: 'POST',
      body: JSON.stringify(input),
    }),
  listBatchStock: () => request<BatchStockSummary[]>('/api/stock/batches'),
  listAdjustments: () => request<StockAdjustmentSummary[]>('/api/stock/adjustments'),
  createAdjustment: (input: { batchId: string; quantityDelta: number; reason: string }) =>
    request<StockAdjustmentSummary>('/api/stock/adjustments', {
      method: 'POST',
      body: JSON.stringify(input),
    }),
}

export const clinicalApi = {
  listPatients: (search = '') =>
    request<PatientSummary[]>(`/api/patients?${new URLSearchParams({ search })}`),
  createPatient: (input: {
    fullName: string | null
    phone: string | null
    sex: string | null
    dateOfBirth: string | null
    statedAgeYears: number | null
  }) => request<PatientSummary>('/api/patients', { method: 'POST', body: JSON.stringify(input) }),
  listPrescriptions: () => request<PrescriptionSummary[]>('/api/prescriptions'),
  getPrescription: (id: string) => request<PrescriptionDetails>(`/api/prescriptions/${id}`),
  createPrescription: (input: CreatePrescriptionInput) =>
    request('/api/prescriptions', { method: 'POST', body: JSON.stringify(input) }),
}

export const salesApi = {
  cancel: (id: string, reason: string) =>
    request<void>(`/api/sales/${id}/cancel`, { method: 'POST', body: JSON.stringify({ reason }) }),
  listDrafts: () => request<SaleSummary[]>('/api/sales/drafts'),
  createDraft: (input: {
    patientId: string | null
    prescriptionId: string | null
    items: Array<{ medicineId: string; quantity: number }>
  }) => request<SaleSummary>('/api/sales/drafts', { method: 'POST', body: JSON.stringify(input) }),
  submit: (id: string, overrides: Array<{ medicineId: string; reason: string }>) =>
    request<SaleSummary>(`/api/sales/${id}/submit`, {
      method: 'POST',
      body: JSON.stringify({ overrides }),
    }),
  listQueue: () => request<SaleSummary[]>('/api/sales/queue'),
  completePayment: (
    id: string,
    input: {
      idempotencyKey: string
      payments: Array<{ method: string; amountMinor: number; reference: string | null }>
    },
  ) =>
    request<ReceiptDetails>(`/api/sales/${id}/complete-payment`, {
      method: 'POST',
      body: JSON.stringify(input),
    }),
  getReceipt: (id: string) => request<ReceiptDetails>(`/api/sales/${id}/receipt`),
}

export const returnsApi = {
  listEligibleSales: () => request<ReturnableSaleSummary[]>('/api/returns/eligible-sales'),
  approve: (input: {
    saleId: string
    reason: string
    items: Array<{ saleItemId: string; quantity: number }>
  }) =>
    request<SaleReturnSummary>('/api/returns/approve', {
      method: 'POST',
      body: JSON.stringify(input),
    }),
  listApproved: () => request<SaleReturnSummary[]>('/api/returns/approved'),
  execute: (
    id: string,
    input: { idempotencyKey: string; refundMethod: string; reference: string | null },
  ) =>
    request<SaleReturnSummary>(`/api/returns/${id}/execute`, {
      method: 'POST',
      body: JSON.stringify(input),
    }),
}

export const reportsApi = {
  financial: (from: string, to: string) =>
    request<FinancialReport>(`/api/reports/financial?${new URLSearchParams({ from, to })}`),
  inventory: () => request<InventoryReport>('/api/reports/inventory'),
  stock: () => request<CurrentStockReport>('/api/reports/stock?includeZeroStock=true'),
}

export const auditApi = {
  list: (search = '', from = '', to = '') =>
    request<AuditEntrySummary[]>(`/api/audit?${new URLSearchParams({ search, from, to })}`),
}

export const backupsApi = {
  schedule: () => request<BackupScheduleStatus>('/api/backups/schedule'),
  list: () => request<BackupSummary[]>('/api/backups'),
  create: (reason: string) =>
    request<BackupSummary>('/api/backups', { method: 'POST', body: JSON.stringify({ reason }) }),
  verify: (id: string, reason: string) =>
    request<BackupSummary>(`/api/backups/${encodeURIComponent(id)}/verify`, {
      method: 'POST',
      body: JSON.stringify({ reason }),
    }),
  downloadUrl: (id: string) => `/api/backups/${encodeURIComponent(id)}/download`,
}

export type BackupScheduleStatus = {
  enabled: boolean
  hourInEthiopia: number
  lastSuccessUtc: string | null
  nextAttemptUtc: string | null
  error: string | null
  running: boolean
}
export type CreditAccount = {
  saleId: string
  receiptNumber: string
  customerName: string
  creditMinor: number
  repaidMinor: number
  creditRefundedMinor: number
  outstandingMinor: number
  currency: string
}
export type RepaymentSummary = {
  id: string
  saleId: string
  saleReceiptNumber: string
  customerName: string
  amountMinor: number
  method: string
  currency: string
  reference: string | null
  cashierName: string
  receivedAtUtc: string
}
export const creditApi = {
  list: () => request<CreditAccount[]>('/api/credit'),
  history: () => request<RepaymentSummary[]>('/api/credit/repayments'),
  receive: (
    id: string,
    input: {
      idempotencyKey: string
      amountMinor: number
      method: string
      reference: string | null
    },
  ) =>
    request<RepaymentSummary>(`/api/credit/${id}/repayments`, {
      method: 'POST',
      body: JSON.stringify(input),
    }),
}
