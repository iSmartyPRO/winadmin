// src/frontend/src/utils/authEventGrouping.ts
import type { EventLogEntryDto } from '../api/types'

const GROUP_WINDOW_MS = 2000

export interface AuthEventGroupSummary {
  key: 'failedLogin' | 'adminLogin' | 'login' | 'logout' | 'events'
  count: number
  color: string
}

export interface AuthEventGroup {
  isGroup: true
  key: string
  entries: EventLogEntryDto[]
  timeCreated: string
  user?: string
  ipAddress?: string
  summary: AuthEventGroupSummary
}

export type AuthEventRow = EventLogEntryDto | AuthEventGroup

export function isAuthEventGroup(row: AuthEventRow): row is AuthEventGroup {
  return (row as AuthEventGroup).isGroup === true
}

function summarize(entries: EventLogEntryDto[]): AuthEventGroupSummary {
  const ids = new Set(entries.map((e) => e.eventId))
  if (ids.has(4625)) return { key: 'failedLogin', count: entries.length, color: 'red' }
  if (ids.has(4624) && ids.has(4672)) return { key: 'adminLogin', count: entries.length, color: 'green' }
  if (ids.has(4624)) return { key: 'login', count: entries.length, color: 'green' }
  if ((ids.has(4634) || ids.has(4647)) && !ids.has(4624)) return { key: 'logout', count: entries.length, color: 'blue' }
  return { key: 'events', count: entries.length, color: 'default' }
}

function toRow(run: EventLogEntryDto[]): AuthEventRow {
  if (run.length === 1) return run[0]
  return {
    isGroup: true,
    key: `group-${run[0].id}`,
    entries: run,
    timeCreated: run[0].timeCreated,
    user: run[0].user,
    // Grouped events may not all include IPs (for example, networkless 4672), so use the first available one.
    ipAddress: run.find((e) => e.ipAddress)?.ipAddress,
    summary: summarize(run),
  }
}

/**
 * Groups consecutive entries for the same user when neighboring timestamps are
 * within GROUP_WINDOW_MS. Entry order is preserved and expected to already match
 * the desired display order.
 */
export function groupAuthEvents(entries: EventLogEntryDto[]): AuthEventRow[] {
  const rows: AuthEventRow[] = []
  let run: EventLogEntryDto[] = []

  for (const entry of entries) {
    const prev = run[run.length - 1]
    const sameRun = prev !== undefined
      && entry.user === prev.user
      && Math.abs(new Date(entry.timeCreated).getTime() - new Date(prev.timeCreated).getTime()) <= GROUP_WINDOW_MS

    if (sameRun) {
      run.push(entry)
    } else {
      if (run.length > 0) rows.push(toRow(run))
      run = [entry]
    }
  }
  if (run.length > 0) rows.push(toRow(run))

  return rows
}
