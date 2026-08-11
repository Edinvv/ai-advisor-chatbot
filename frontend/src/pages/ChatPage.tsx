import { useState, useEffect, useRef } from 'react'
import { createConversation, streamMessage } from '../api/conversations'
import type { ChatMessage } from '../types'

export function ChatPage() {
  const [conversationId, setConversationId] = useState<string | null>(null)
  const [messages, setMessages] = useState<ChatMessage[]>([])
  const [input, setInput] = useState('')
  const [isStreaming, setIsStreaming] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const bottomRef = useRef<HTMLDivElement>(null)
  // Guard against StrictMode double-invoke in dev
  const initialized = useRef(false)

  useEffect(() => {
    if (initialized.current) return
    initialized.current = true

    createConversation()
      .then(c => setConversationId(c.id))
      .catch(() => setError('Could not start a conversation. Is the backend running?'))
  }, [])

  // Keep the latest message in view as it streams in
  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' })
  }, [messages])

  async function handleSend() {
    const text = input.trim()
    if (!text || !conversationId || isStreaming) return

    setInput('')
    setError(null)
    setIsStreaming(true)

    const userMsg: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      text,
      streaming: false,
    }
    const assistantMsg: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'assistant',
      text: '',
      streaming: true,
    }

    setMessages(prev => [...prev, userMsg, assistantMsg])

    try {
      await streamMessage(conversationId, text, chunk => {
        if (chunk.type === 'text' && chunk.content !== null) {
          const incoming = chunk.content
          setMessages(prev => {
            const msgs = [...prev]
            const last = msgs[msgs.length - 1]
            msgs[msgs.length - 1] = { ...last, text: last.text + incoming }
            return msgs
          })
        }

        if (chunk.type === 'done') {
          setMessages(prev => {
            const msgs = [...prev]
            msgs[msgs.length - 1] = { ...msgs[msgs.length - 1], streaming: false }
            return msgs
          })
          setIsStreaming(false)
        }
      })
    } catch {
      setError('Something went wrong. Please try again.')
      setIsStreaming(false)
      setMessages(prev => {
        const msgs = [...prev]
        msgs[msgs.length - 1] = { ...msgs[msgs.length - 1], streaming: false }
        return msgs
      })
    }
  }

  return (
    <div className="chat-layout">
      <header className="chat-header">
        <h1>✈️ AI Travel Advisor</h1>
      </header>

      <div className="messages">
        {messages.length === 0 && !error && (
          <p className="empty-state">
            {conversationId
              ? 'Ask me anything about your next trip!'
              : 'Starting conversation…'}
          </p>
        )}

        {messages.map(msg => (
          <div key={msg.id} className={`message ${msg.role}`}>
            <div className="bubble">
              {msg.text}
              {msg.streaming && <span className="cursor">▍</span>}
            </div>
          </div>
        ))}

        {error && <p className="error-banner">{error}</p>}

        {/* Anchor element — scrolled into view when messages update */}
        <div ref={bottomRef} />
      </div>

      <div className="input-row">
        <input
          type="text"
          value={input}
          onChange={e => setInput(e.target.value)}
          onKeyDown={e => {
            if (e.key === 'Enter' && !e.shiftKey) {
              e.preventDefault()
              void handleSend()
            }
          }}
          placeholder="Where would you like to go?"
          disabled={!conversationId || isStreaming}
          className="chat-input"
        />
        <button
          onClick={() => void handleSend()}
          disabled={!input.trim() || !conversationId || isStreaming}
          className="send-btn"
        >
          Send
        </button>
      </div>
    </div>
  )
}
