import { useEffect, useState } from 'react'

export function ServerStatus() {
  const [status, setStatus] = useState('Checking server…')
  useEffect(() => {
    let disposed = false
    let controller: AbortController | undefined
    async function check() {
      controller?.abort()
      controller = new AbortController()
      const timeout = window.setTimeout(() => controller?.abort(), 5000)
      try {
        const response = await fetch('/api/health', {
          cache: 'no-store',
          signal: controller.signal,
        })
        if (!disposed) setStatus(response.ok ? 'Server connected' : 'Server unavailable')
      } catch {
        if (!disposed) setStatus('Server unavailable')
      } finally {
        window.clearTimeout(timeout)
      }
    }
    void check()
    const timer = window.setInterval(() => void check(), 15000)
    return () => {
      disposed = true
      controller?.abort()
      window.clearInterval(timer)
    }
  }, [])
  return (
    <span
      className="server-status"
      data-state={
        status === 'Server connected'
          ? 'connected'
          : status === 'Server unavailable'
            ? 'unavailable'
            : 'checking'
      }
      role="status"
    >
      {status}
    </span>
  )
}
