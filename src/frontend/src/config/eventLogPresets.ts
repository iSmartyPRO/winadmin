export interface EventLogPreset {
  key: string
  logName: string
  eventIds?: number[]
}

export const EVENT_LOG_PRESETS: EventLogPreset[] = [
  {
    key: 'auth',
    logName: 'Security',
    eventIds: [4624, 4625, 4634, 4647, 4648, 4672, 4720, 4722, 4725, 4726, 4738, 4767, 4776],
  },
  { key: 'security', logName: 'Security' },
  { key: 'system', logName: 'System' },
  { key: 'application', logName: 'Application' },
  { key: 'powershell', logName: 'Microsoft-Windows-PowerShell/Operational' },
  { key: 'setup', logName: 'Setup' },
]

export const findPreset = (key?: string): EventLogPreset | undefined =>
  EVENT_LOG_PRESETS.find((p) => p.key === key)
