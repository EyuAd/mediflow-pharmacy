import { useEffect, useState } from 'react'
import './App.css'
import { authApi, type AuthenticatedUser } from './api'
import { LoginPage } from './LoginPage'
import { UserManagement } from './UserManagement'

function App() {
  const [user, setUser] = useState<AuthenticatedUser | null>(null)
  const [checkingSession, setCheckingSession] = useState(true)

  useEffect(() => {
    authApi.me().then(setUser).catch(() => setUser(null)).finally(() => setCheckingSession(false))
  }, [])

  if (checkingSession) return <main className="loading-screen">Opening MediFlow…</main>
  if (!user) return <LoginPage onAuthenticated={setUser} />

  async function logout() {
    await authApi.logout()
    setUser(null)
  }

  const canManageUsers = user.permissions.includes('users.manage')
  return (
    <div className="application-shell">
      <aside>
        <div className="wordmark"><span className="wordmark-icon">M</span><strong>MediFlow</strong></div>
        <nav aria-label="Main navigation">
          <a className="selected" href="#overview">Overview</a>
          {canManageUsers && <a href="#users">Users</a>}
        </nav>
        <div className="account-card">
          <strong>{user.fullName}</strong><span>{user.role}</span>
          <button className="text-button" onClick={() => void logout()} type="button">Sign out</button>
        </div>
      </aside>
      <main className="workspace">
        <header><div><p className="eyebrow">Local pharmacy server</p><h1>Good day, {user.fullName.split(' ')[0]}</h1></div><span className="server-status"><i /> Online</span></header>
        <section className="welcome-banner" id="overview">
          <div><p className="eyebrow">Foundation milestone</p><h2>Your secure workspace is ready</h2><p>Access is controlled by your individual account and assigned role.</p></div>
          <span className="role-chip">{user.role}</span>
        </section>
        {canManageUsers && <div id="users"><UserManagement /></div>}
      </main>
    </div>
  )
}

export default App

