import type { SystemPrompt } from '../types'

const BASE = '/api/system-prompt'

export async function getSystemPrompt(): Promise<SystemPrompt> {
  const res = await fetch(BASE)
  if (!res.ok) throw new Error('Failed to fetch system prompt')
  return res.json() as Promise<SystemPrompt>
}

export async function updateSystemPrompt(content: string): Promise<SystemPrompt> {
  const res = await fetch(BASE, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ content }),
  })
  if (!res.ok) throw new Error('Failed to update system prompt')
  return res.json() as Promise<SystemPrompt>
}
