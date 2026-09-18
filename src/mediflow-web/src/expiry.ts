export type ExpiryPriority = 'expired' | 'critical' | 'high' | 'watch' | 'normal'

export type ExpiryStatus = {
  priority: ExpiryPriority
  daysRemaining: number
  label: string
  detail: string
}

const millisecondsPerDay = 24 * 60 * 60 * 1000

function dateOnlyValue(value: string) {
  const [year, month, day] = value.split('-').map(Number)
  return Date.UTC(year, month - 1, day)
}

function localTodayValue(reference: Date) {
  return Date.UTC(reference.getFullYear(), reference.getMonth(), reference.getDate())
}

export function expiryStatus(expiryDate: string, reference = new Date()): ExpiryStatus {
  const daysRemaining = Math.round(
    (dateOnlyValue(expiryDate) - localTodayValue(reference)) / millisecondsPerDay,
  )

  if (daysRemaining < 0) {
    const daysAgo = Math.abs(daysRemaining)
    return {
      priority: 'expired',
      daysRemaining,
      label: 'Expired',
      detail: `Expired ${daysAgo} ${daysAgo === 1 ? 'day' : 'days'} ago`,
    }
  }
  if (daysRemaining <= 30) {
    return {
      priority: 'critical',
      daysRemaining,
      label: 'Critical',
      detail:
        daysRemaining === 0
          ? 'Expires today'
          : `${daysRemaining} ${daysRemaining === 1 ? 'day' : 'days'} left`,
    }
  }
  if (daysRemaining <= 60) {
    return {
      priority: 'high',
      daysRemaining,
      label: 'High',
      detail: `${daysRemaining} days left`,
    }
  }
  if (daysRemaining <= 90) {
    return {
      priority: 'watch',
      daysRemaining,
      label: 'Watch',
      detail: `${daysRemaining} days left`,
    }
  }
  return {
    priority: 'normal',
    daysRemaining,
    label: 'Normal',
    detail: `${daysRemaining} days left`,
  }
}

export const expiryPriorityOrder: Record<ExpiryPriority, number> = {
  expired: 0,
  critical: 1,
  high: 2,
  watch: 3,
  normal: 4,
}

export function expiryPillClass(priority: ExpiryPriority) {
  if (priority === 'expired' || priority === 'critical') return 'danger'
  if (priority === 'high') return 'high'
  if (priority === 'watch') return 'warning'
  return 'active'
}
