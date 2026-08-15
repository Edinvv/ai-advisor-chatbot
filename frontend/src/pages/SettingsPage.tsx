import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { getSystemPrompt, updateSystemPrompt } from '../api/systemPrompt'

type SaveState = 'idle' | 'saving' | 'saved' | 'error'

export function SettingsPage() {
  const [content, setContent] = useState('')
  const [saveState, setSaveState] = useState<SaveState>('idle')
  const [loadError, setLoadError] = useState(false)

  useEffect(() => {
    getSystemPrompt()
      .then(prompt => setContent(prompt.content))
      .catch(() => setLoadError(true))
  }, [])

  const saveTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null)

  async function handleSave() {
    if (saveTimerRef.current) clearTimeout(saveTimerRef.current)
    setSaveState('saving')
    try {
      const updated = await updateSystemPrompt(content)
      setContent(updated.content)
      setSaveState('saved')
      saveTimerRef.current = setTimeout(() => setSaveState('idle'), 2000)
    } catch {
      setSaveState('error')
    }
  }

  return (
    <div className="settings-page">
      <header className="settings-header">
        <Link to="/" className="back-link">← Back to chat</Link>
        <h1>Advisor system prompt</h1>
      </header>

      <main className="settings-main">
        {loadError ? (
          <p className="settings-error">Failed to load system prompt.</p>
        ) : (
          <>
            <p className="settings-hint">
              This is the instruction set given to the AI before every conversation.
              Changes take effect immediately on the next message sent.
            </p>
            <textarea
              className="settings-textarea"
              value={content}
              onChange={e => setContent(e.target.value)}
              spellCheck={false}
            />
            <div className="settings-actions">
              <button
                className="btn-save"
                onClick={handleSave}
                disabled={saveState === 'saving'}
              >
                {saveState === 'saving' ? 'Saving…' : 'Save'}
              </button>
              {saveState === 'saved' && (
                <span className="save-confirmation">Saved</span>
              )}
              {saveState === 'error' && (
                <span className="save-error">Save failed — try again</span>
              )}
            </div>
          </>
        )}
      </main>
    </div>
  )
}
