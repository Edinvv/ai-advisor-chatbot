export interface Conversation {
  id: string
  title: string
  createdAt: string
  updatedAt: string
}

export interface StreamChunk {
  type: 'text' | 'tool_start' | 'tool_end' | 'done'
  content: string | null
}

export interface ChatMessage {
  id: string
  role: 'user' | 'assistant'
  text: string
  streaming: boolean
}
