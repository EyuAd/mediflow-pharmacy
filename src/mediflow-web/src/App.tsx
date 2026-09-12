import './App.css'

function App() {
  return (
    <main className="app-shell">
      <section className="welcome-card" aria-labelledby="product-title">
        <p className="eyebrow">Offline pharmacy operations</p>
        <h1 id="product-title">MediFlow Pharmacy</h1>
        <p className="summary">
          The local server is ready for the first implementation milestone.
        </p>
        <div className="status" role="status">
          <span className="status-dot" aria-hidden="true" />
          Foundation initialized
        </div>
        <dl className="scope-grid">
          <div>
            <dt>Deployment</dt>
            <dd>Local network</dd>
          </div>
          <div>
            <dt>Users</dt>
            <dd>Admin, pharmacist, cashier</dd>
          </div>
          <div>
            <dt>Connectivity</dt>
            <dd>Internet not required</dd>
          </div>
        </dl>
      </section>
    </main>
  )
}

export default App

