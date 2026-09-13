import { useState } from 'react'
import type { FormEvent } from 'react'
import { authApi, type AuthenticatedUser } from './api'

type LoginPageProps = {
  onAuthenticated: (user: AuthenticatedUser) => void
}

export function LoginPage({ onAuthenticated }: LoginPageProps) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setSubmitting(true)
    try {
      onAuthenticated(await authApi.login(username, password))
    } catch (caught) {
      setError(caught instanceof Error ? caught.message : 'Unable to sign in.')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <main className="login-layout">
      <section className="brand-panel">
        <p className="eyebrow">Pharmacy Management System</p>
        <h1>MediFlow Pharmacy</h1>
        <p>Dispensing, payments, inventory, and reporting on your private pharmacy network.</p>
        <div className="network-badge">
          <span /> Pharmacy Management System
        </div>
      </section>
      <section className="login-panel" aria-labelledby="sign-in-title">
        <form className="login-card" onSubmit={submit}>
          <p className="eyebrow">Authorized staff</p>
          <h2 id="sign-in-title">Sign in to continue</h2>
          <p className="muted">Use your individual employee account.</p>
          <label>
            Username
            <input
              autoComplete="username"
              value={username}
              onChange={(event) => setUsername(event.target.value)}
              required
            />
          </label>
          <label>
            Password
            <input
              autoComplete="current-password"
              type="password"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              required
            />
          </label>
          {error && (
            <p className="error" role="alert">
              {error}
            </p>
          )}
          <button className="primary-button" disabled={submitting} type="submit">
            {submitting ? 'Signing in…' : 'Sign in'}
          </button>
        </form>
      </section>
    </main>
  )
}
