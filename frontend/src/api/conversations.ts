import type { Conversation, StreamChunk, TripPlan } from '../types'

const BASE = '/api/conversations'

export async function createConversation(): Promise<Conversation> {
  const res = await fetch(BASE, { method: 'POST' })
  if (!res.ok) throw new Error('Failed to create conversation')
  return res.json() as Promise<Conversation>
}

export async function getConversations(): Promise<Conversation[]> {
  const res = await fetch(BASE)
  if (!res.ok) throw new Error('Failed to fetch conversations')
  return res.json() as Promise<Conversation[]>
}

export interface ConversationDetail {
  id: string
  title: string
  createdAt: string
  updatedAt: string
  // contentJson is a raw JSON string: {"role":"user","text":"..."} or {"role":"assistant","text":"..."}
  messages: Array<{ id: string; role: string; contentJson: string; createdAt: string }>
}

export async function getConversationDetail(id: string): Promise<ConversationDetail | null> {
  const res = await fetch(`${BASE}/${id}`)
  if (res.status === 404) return null
  if (!res.ok) throw new Error('Failed to fetch conversation')
  return res.json() as Promise<ConversationDetail>
}

export async function deleteConversation(id: string): Promise<void> {
  const res = await fetch(`${BASE}/${id}`, { method: 'DELETE' })
  if (!res.ok && res.status !== 404) throw new Error('Failed to delete conversation')
}

export async function getTripPlan(conversationId: string): Promise<TripPlan | null> {
  const res = await fetch(`${BASE}/${conversationId}/trip-plan`)
  if (res.status === 404) return null
  if (!res.ok) throw new Error('Failed to fetch trip plan')
  return res.json() as Promise<TripPlan>
}

// Uses fetch + ReadableStream instead of EventSource because our SSE
// endpoint is a POST (EventSource only supports GET).
export async function streamMessage(
  conversationId: string,
  message: string,
  onChunk: (chunk: StreamChunk) => void,
  signal?: AbortSignal,
): Promise<void> {
  const res = await fetch(`${BASE}/${conversationId}/messages`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ message }),
    signal,
  })

  if (!res.ok) throw new Error(`Server error: ${res.status}`)
  if (!res.body) throw new Error('No response body')

  const reader = res.body.getReader()
  const decoder = new TextDecoder()
  let buffer = ''

  for (;;) {
    const { done, value } = await reader.read()
    if (done) break

    // Accumulate chunks; a single read() may contain partial SSE lines.
    buffer += decoder.decode(value, { stream: true })

    // Split on newlines and keep the last (potentially incomplete) piece.
    const lines = buffer.split('\n')
    buffer = lines.pop() ?? ''

    for (const line of lines) {
      if (!line.startsWith('data: ')) continue
      const json = line.slice(6).trim()
      if (!json) continue
      onChunk(JSON.parse(json) as StreamChunk)
    }
  }
}
