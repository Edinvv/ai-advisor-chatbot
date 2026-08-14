import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useState,
  type ReactNode,
} from 'react'
import {
  createConversation,
  deleteConversation,
  getConversations,
  getTripPlan,
} from '../api/conversations'
import type { Conversation, TripPlan } from '../types'

interface ConversationContextType {
  conversations: Conversation[]
  activeConversationId: string | null
  tripPlan: TripPlan | null
  selectConversation: (id: string) => void
  startNewConversation: () => Promise<void>
  removeConversation: (id: string) => Promise<void>
  refreshTripPlan: () => Promise<void>
  refreshConversations: () => Promise<void>
}

const ConversationContext = createContext<ConversationContextType | null>(null)

export function ConversationProvider({ children }: { children: ReactNode }) {
  const [conversations, setConversations] = useState<Conversation[]>([])
  const [activeConversationId, setActiveConversationId] = useState<string | null>(null)
  const [tripPlan, setTripPlan] = useState<TripPlan | null>(null)

  // Load all conversations once on mount
  useEffect(() => {
    getConversations()
      .then(setConversations)
      .catch(console.error)
  }, [])

  // Whenever the active conversation changes, fetch its trip plan
  useEffect(() => {
    if (!activeConversationId) {
      setTripPlan(null)
      return
    }
    getTripPlan(activeConversationId)
      .then(setTripPlan)
      .catch(console.error)
  }, [activeConversationId])

  const selectConversation = useCallback((id: string) => {
    setActiveConversationId(id)
  }, [])

  const startNewConversation = useCallback(async () => {
    const conversation = await createConversation()
    setConversations(prev => [conversation, ...prev])
    setActiveConversationId(conversation.id)
  }, [])

  // Called by ChatPage after each AI response so the panel stays up to date
  const refreshTripPlan = useCallback(async () => {
    if (!activeConversationId) return
    const plan = await getTripPlan(activeConversationId)
    setTripPlan(plan)
  }, [activeConversationId])

  const removeConversation = useCallback(async (id: string) => {
    await deleteConversation(id)
    setConversations(prev => prev.filter(c => c.id !== id))
    // If we deleted the active conversation, clear it so the chat resets
    setActiveConversationId(prev => (prev === id ? null : prev))
  }, [])

  // Called by ChatPage after the first message so the sidebar title updates
  const refreshConversations = useCallback(async () => {
    const list = await getConversations()
    setConversations(list)
  }, [])

  return (
    <ConversationContext.Provider
      value={{
        conversations,
        activeConversationId,
        tripPlan,
        selectConversation,
        startNewConversation,
        removeConversation,
        refreshTripPlan,
        refreshConversations,
      }}
    >
      {children}
    </ConversationContext.Provider>
  )
}

// Custom hook — throws if used outside the provider, which catches wiring mistakes early
export function useConversation(): ConversationContextType {
  const ctx = useContext(ConversationContext)
  if (!ctx) {
    throw new Error('useConversation must be used inside <ConversationProvider>')
  }
  return ctx
}
