import { useState } from 'react'
import { Outlet } from 'react-router-dom'
import WmsSidebar from '../components/WmsSidebar'
import WmsTopbar from '../components/WmsTopbar'
import './wms.css'

export default function WmsLayout() {
  const [isNavigationOpen, setIsNavigationOpen] = useState(false)
  const closeNavigation = () => setIsNavigationOpen(false)

  return (
    <div className="wms-shell">
      <WmsSidebar open={isNavigationOpen} onNavigate={closeNavigation} />
      <div className="wms-main">
        <WmsTopbar onMenuClick={() => setIsNavigationOpen(true)} />
        <main className="wms-content">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
