import { useState, useEffect, useRef } from 'react'
import { Link } from 'react-router-dom'
import { getConversationDetail, streamMessage } from '../api/conversations'
import { useConversation } from '../context/ConversationContext'
import { TripPlanPanel } from '../components/TripPlanPanel'
import type { ChatMessage } from '../types'

export function ChatPage() {
  const {
    conversations,
    activeConversationId,
    selectConversation,
    startNewConversation,
    removeConversation,
    refreshTripPlan,
    refreshConversations,
  } = useConversation()

  const [messages, setMessages] = useState<ChatMessage[]>([])
  const [input, setInput] = useState('')
  const [isStreaming, setIsStreaming] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const bottomRef = useRef<HTMLDivElement>(null)
  // Guard against StrictMode double-invoke in dev
  const initialized = useRef(false)

  // On first mount start a fresh conversation if none is active yet
  useEffect(() => {
    if (initialized.current) return
    initialized.current = true

    if (!activeConversationId) {
      startNewConversation().catch(() =>
        setError('Could not start a conversation. Is the backend running?'),
      )
    }
  }, [])

  // When the active conversation changes, load its history
  useEffect(() => {
    setMessages([])
    setError(null)

    if (!activeConversationId) return

    getConversationDetail(activeConversationId)
      .then(detail => {
        if (!detail) return
        const loaded: ChatMessage[] = detail.messages
          .filter(m => m.role === 'user' || m.role === 'assistant')
          .map(m => {
            // contentJson is {"role":"user","text":"..."} — parse to get the text
            const parsed = JSON.parse(m.contentJson) as { text: string }
            return {
              id: m.id,
              role: m.role as 'user' | 'assistant',
              text: parsed.text,
              streaming: false,
            }
          })
        setMessages(loaded)
      })
      .catch(() => setError('Could not load conversation history.'))
  }, [activeConversationId])

  // Keep the bottom of the message list in view while streaming
  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' })
  }, [messages])

  async function handleSend() {
    const text = input.trim()
    if (!text || !activeConversationId || isStreaming) return

    setInput('')
    setError(null)
    setIsStreaming(true)

    const isFirstMessage = messages.length === 0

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
      await streamMessage(activeConversationId, text, chunk => {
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
          refreshTripPlan().catch(console.error)
          if (isFirstMessage) refreshConversations().catch(console.error)
        }
      })
    } catch {
      setError('Something went wrong. Please try again.')
      setMessages(prev => {
        const msgs = [...prev]
        msgs[msgs.length - 1] = { ...msgs[msgs.length - 1], streaming: false }
        return msgs
      })
    } finally {
      setIsStreaming(false)
    }
  }

  return (
    <div className="app-layout">

      {/* ── Sidebar ──────────────────────────────────────────────────────── */}
      <aside className="sidebar">
        <div className="sidebar-header">
          <button
            className="new-chat-btn"
            onClick={() => void startNewConversation()}
          >
            + New chat
          </button>
        </div>

        <nav className="conversation-list">
          {conversations.map(c => (
            <div
              key={c.id}
              className={`conversation-item ${c.id === activeConversationId ? 'active' : ''}`}
            >
              <button
                className="conversation-title-btn"
                onClick={() => selectConversation(c.id)}
              >
                <span className="conversation-title">{c.title}</span>
              </button>
              <button
                className="delete-conv-btn"
                title="Delete conversation"
                onClick={e => {
                  e.stopPropagation()
                  void removeConversation(c.id)
                }}
              >
                ×
              </button>
            </div>
          ))}
        </nav>

        <div className="sidebar-footer">
          <Link to="/settings" className="settings-link">
            Settings
          </Link>
        </div>
      </aside>

      {/* ── Chat area ────────────────────────────────────────────────────── */}
      <div className="chat-layout">
        <header className="chat-header">
          <h1>AI Travel Advisor</h1>
        </header>

        <div className="messages">
          {messages.length === 0 && !error && (
            <p className="empty-state">
              {activeConversationId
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
            disabled={!activeConversationId || isStreaming}
            className="chat-input"
          />
          <button
            onClick={() => void handleSend()}
            disabled={!input.trim() || !activeConversationId || isStreaming}
            className="send-btn"
          >
            Send
          </button>
        </div>
      </div>

      {/* ── Trip plan panel ──────────────────────────────────────────────── */}
      <TripPlanPanel />

    </div>
  )
}
