import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { usersApi, type UserSummary } from './api'

export function UserManagement() {
  const [users, setUsers] = useState<UserSummary[]>([])
  const [error, setError] = useState('')
  const [showForm, setShowForm] = useState(false)

  useEffect(() => {
    usersApi
      .list()
      .then(setUsers)
      .catch((caught) =>
        setError(caught instanceof Error ? caught.message : 'Unable to load users.'),
      )
  }, [])

  async function create(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setError('')
    try {
      const created = await usersApi.create({
        username: String(form.get('username')),
        fullName: String(form.get('fullName')),
        password: String(form.get('password')),
        role: String(form.get('role')),
      })
      setUsers((current) =>
        [...current, created].sort((a, b) => a.fullName.localeCompare(b.fullName)),
      )
      setShowForm(false)
    } catch (caught) {
      setError(caught instanceof Error ? caught.message : 'Unable to create user.')
    }
  }

  async function toggle(user: UserSummary) {
    setError('')
    try {
      await usersApi.setActive(user.id, !user.isActive)
      setUsers((current) =>
        current.map((item) => (item.id === user.id ? { ...item, isActive: !item.isActive } : item)),
      )
    } catch (caught) {
      setError(caught instanceof Error ? caught.message : 'Unable to update user.')
    }
  }

  return (
    <section aria-labelledby="users-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Administration</p>
          <h2 id="users-title">Users</h2>
        </div>
        <button
          className="primary-button compact"
          onClick={() => setShowForm((value) => !value)}
          type="button"
        >
          Add employee
        </button>
      </div>
      {showForm && (
        <form className="user-form" onSubmit={create}>
          <label>
            Full name
            <input name="fullName" required />
          </label>
          <label>
            Username
            <input name="username" minLength={3} required />
          </label>
          <label>
            Role
            <select name="role">
              <option>Pharmacist</option>
              <option>Cashier</option>
              <option>Admin</option>
            </select>
          </label>
          <label>
            Temporary password
            <input name="password" minLength={12} type="password" required />
          </label>
          <button className="primary-button compact" type="submit">
            Create user
          </button>
        </form>
      )}
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Employee</th>
              <th>Username</th>
              <th>Role</th>
              <th>Status</th>
              <th>
                <span className="sr-only">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {users.map((user) => (
              <tr key={user.id}>
                <td>{user.fullName}</td>
                <td>{user.username}</td>
                <td>{user.role}</td>
                <td>
                  <span className={`pill ${user.isActive ? 'active' : ''}`}>
                    {user.isActive ? 'Active' : 'Inactive'}
                  </span>
                </td>
                <td>
                  <button className="text-button" onClick={() => void toggle(user)} type="button">
                    {user.isActive ? 'Deactivate' : 'Activate'}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  )
}
