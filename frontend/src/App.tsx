import { BrowserRouter, Routes, Route } from 'react-router-dom'
import { ChatPage } from './pages/ChatPage'
import { SettingsPage } from './pages/SettingsPage'

function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/settings" element={<SettingsPage />} />
        <Route path="*" element={<ChatPage />} />
      </Routes>
    </BrowserRouter>
  )
}

export default App
