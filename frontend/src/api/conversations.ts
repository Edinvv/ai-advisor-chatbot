import type { Conversation, StreamChunk } from '../types'

const BASE = '/api/conversations'

export async function createConversation(): Promise<Conversation> {
  const res = await fetch(BASE, { method: 'POST' })
  if (!res.ok) throw new Error('Failed to create conversation')
  return res.json() as Promise<Conversation>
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
