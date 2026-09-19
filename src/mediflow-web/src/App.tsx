import { useEffect, useState } from 'react'
import './App.css'
import { authApi, type AuthenticatedUser } from './api'
import { LoginPage } from './LoginPage'
import { UserManagement } from './UserManagement'
import { Catalogue } from './Catalogue'
import { Purchasing } from './Purchasing'
import { StockView } from './StockView'
import { ClinicalRecords } from './ClinicalRecords'
import { Dispensing } from './Dispensing'
import { CashierQueue } from './CashierQueue'
import { Returns } from './Returns'
import { FinancialReports } from './FinancialReports'
import { AuditLog } from './AuditLog'
import { BackupManagement } from './BackupManagement'
import { ExpiryNotifications } from './ExpiryNotifications'
import { CreditAccounts } from './CreditAccounts'

type WorkspaceView =
  | 'overview'
  | 'dispensing'
  | 'queue'
  | 'credit'
  | 'returns'
  | 'reports'
  | 'audit'
  | 'backups'
  | 'catalogue'
  | 'stock'
  | 'purchases'
  | 'clinical'
  | 'users'

function App() {
  const [user, setUser] = useState<AuthenticatedUser | null>(null)
  const [checkingSession, setCheckingSession] = useState(true)
  const [view, setView] = useState<WorkspaceView>('overview')

  useEffect(() => {
    authApi
      .me()
      .then(setUser)
      .catch(() => setUser(null))
      .finally(() => setCheckingSession(false))
  }, [])

  if (checkingSession) return <main className="loading-screen">Opening MediFlow…</main>
  if (!user) return <LoginPage onAuthenticated={setUser} />

  async function logout() {
    await authApi.logout()
    setUser(null)
  }

  const canManageUsers = user.permissions.includes('users.manage')
  const canViewCatalogue = user.permissions.includes('stock.view')
  const canManageCatalogue = user.permissions.includes('catalogue.manage')
  const canManagePurchases = user.permissions.includes('purchases.manage')
  const canManageClinical =
    user.permissions.includes('patients.manage') &&
    user.permissions.includes('prescriptions.manage')
  const canPrepareSales = user.permissions.includes('sales.prepare')
  const canReceivePayments = user.permissions.includes('payments.receive')
  const canAdjustStock = user.permissions.includes('stock.adjust')
  const canApproveReturns = user.permissions.includes('returns.approve')
  const canExecuteReturns = user.permissions.includes('returns.execute')
  const canViewFinancialReports = user.permissions.includes('reports.financial.view')
  const canViewAudit = user.permissions.includes('audit.view')
  const canManageBackups = user.permissions.includes('backup.create')
  return (
    <div className="application-shell">
      <aside>
        <div className="wordmark">
          <span className="wordmark-icon">M</span>
          <strong>MediFlow</strong>
        </div>
        <nav aria-label="Main navigation">
          <button
            className={view === 'overview' ? 'selected' : ''}
            onClick={() => setView('overview')}
            type="button"
          >
            Overview
          </button>
          {canPrepareSales && (
            <button
              className={view === 'dispensing' ? 'selected' : ''}
              onClick={() => setView('dispensing')}
              type="button"
            >
              Dispensing
            </button>
          )}
          {canReceivePayments && (
            <button
              className={view === 'queue' ? 'selected' : ''}
              onClick={() => setView('queue')}
              type="button"
            >
              Cashier queue
            </button>
          )}
          {(canApproveReturns || canExecuteReturns) && (
            <button
              className={view === 'returns' ? 'selected' : ''}
              onClick={() => setView('returns')}
              type="button"
            >
              Returns
            </button>
          )}
          {canReceivePayments && (
            <button
              className={view === 'credit' ? 'selected' : ''}
              onClick={() => setView('credit')}
              type="button"
            >
              Customer credit
            </button>
          )}
          {canViewFinancialReports && (
            <button
              className={view === 'reports' ? 'selected' : ''}
              onClick={() => setView('reports')}
              type="button"
            >
              Reports
            </button>
          )}
          {canViewAudit && (
            <button
              className={view === 'audit' ? 'selected' : ''}
              onClick={() => setView('audit')}
              type="button"
            >
              Audit log
            </button>
          )}
          {canManageBackups && (
            <button
              className={view === 'backups' ? 'selected' : ''}
              onClick={() => setView('backups')}
              type="button"
            >
              Backup & recovery
            </button>
          )}
          {canViewCatalogue && (
            <button
              className={view === 'catalogue' ? 'selected' : ''}
              onClick={() => setView('catalogue')}
              type="button"
            >
              Medicines
            </button>
          )}
          {canViewCatalogue && (
            <button
              className={view === 'stock' ? 'selected' : ''}
              onClick={() => setView('stock')}
              type="button"
            >
              Stock
            </button>
          )}
          {canManagePurchases && (
            <button
              className={view === 'purchases' ? 'selected' : ''}
              onClick={() => setView('purchases')}
              type="button"
            >
              Purchases
            </button>
          )}
          {canManageClinical && (
            <button
              className={view === 'clinical' ? 'selected' : ''}
              onClick={() => setView('clinical')}
              type="button"
            >
              Patients & prescriptions
            </button>
          )}
          {canManageUsers && (
            <button
              className={view === 'users' ? 'selected' : ''}
              onClick={() => setView('users')}
              type="button"
            >
              Users
            </button>
          )}
        </nav>
        <div className="account-card">
          <strong>{user.fullName}</strong>
          <span>{user.role}</span>
          <button className="text-button" onClick={() => void logout()} type="button">
            Sign out
          </button>
        </div>
      </aside>
      <main className="workspace">
        <header>
          <div>
            <p className="eyebrow">Pharmacy Management System</p>
            <h1>Good day, {user.fullName.split(' ')[0]}</h1>
          </div>
          <span className="server-status">
            <i /> Online
          </span>
        </header>
        {view === 'overview' && (
          <>
            <section className="welcome-banner" id="overview">
              <div>
                <p className="eyebrow">Pharmacy workspace</p>
                <h2>Welcome to MediFlow</h2>
                <p>Choose a section from the menu to get started.</p>
              </div>
              <span className="role-chip">{user.role}</span>
            </section>
            {canViewCatalogue && <ExpiryNotifications onReview={() => setView('stock')} />}
          </>
        )}
        {view === 'catalogue' && canViewCatalogue && <Catalogue canManage={canManageCatalogue} />}
        {view === 'dispensing' && canPrepareSales && <Dispensing />}
        {view === 'credit' && canReceivePayments && <CreditAccounts />}
        {view === 'queue' && canReceivePayments && <CashierQueue />}
        {view === 'returns' && (canApproveReturns || canExecuteReturns) && (
          <Returns canApprove={canApproveReturns} canExecute={canExecuteReturns} />
        )}
        {view === 'reports' && canViewFinancialReports && <FinancialReports />}
        {view === 'audit' && canViewAudit && <AuditLog />}
        {view === 'backups' && canManageBackups && <BackupManagement />}
        {view === 'stock' && canViewCatalogue && <StockView canAdjust={canAdjustStock} />}
        {view === 'purchases' && canManagePurchases && <Purchasing />}
        {view === 'clinical' && canManageClinical && <ClinicalRecords />}
        {view === 'users' && canManageUsers && (
          <div id="users">
            <UserManagement />
          </div>
        )}
      </main>
    </div>
  )
}

export default App
