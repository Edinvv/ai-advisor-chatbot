export interface Conversation {
  id: string
  title: string
  createdAt: string
  updatedAt: string
}

export interface ChatMessage {
  id: string
  role: 'user' | 'assistant'
  text: string
  streaming: boolean
}

export interface StreamChunk {
  type: 'text' | 'tool_start' | 'tool_end' | 'done'
  content: string | null
}

export interface TripPlan {
  id: string
  conversationId: string
  destination: string | null
  startDate: string | null
  endDate: string | null
  budgetUsd: number | null
  interestsJson: string | null
  dayPlansJson: string | null
  notes: string | null
  updatedAt: string
}

export interface SystemPrompt {
  content: string
  updatedAt: string
}
