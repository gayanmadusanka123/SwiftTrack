import { NavLink } from 'react-router-dom'

const navigation = [
  { label: 'Dashboard', path: '/admin/dashboard', mark: 'DB' },
  { label: 'Categories', path: '/admin/dashboard/categories', mark: 'CA' },
  { label: 'Equipment Models', path: '/admin/dashboard/models', mark: 'MO' },
  { label: 'Equipment Units', path: '/admin/dashboard/units', mark: 'UN' },
  { label: 'Camera Specifications', path: '/admin/dashboard/cameras', mark: 'CM' },
  { label: 'Lens Specifications', path: '/admin/dashboard/lenses', mark: 'LE' },
  { label: 'Maintenance', path: '/admin/dashboard/maintenance', mark: 'MT' },
  { label: 'Inspections', path: '/admin/dashboard/inspections', mark: 'IN' },
  { label: 'Storage Locations', path: '/admin/dashboard/storage', mark: 'ST' },
  { label: 'Unit Location History', path: '/admin/dashboard/location-history', mark: 'LH' },
]

export default function WmsSidebar({ open = false, onNavigate }) {
  return (
    <>
      {open && (
        <button
          aria-label="Close navigation"
          className="wms-sidebar-backdrop"
          onClick={onNavigate}
        />
      )}
      <aside className={`wms-sidebar${open ? ' is-open' : ''}`}>
        <div className="wms-brand">
          <span className="wms-brand-mark" aria-hidden="true">S</span>
          <span>Swift<span>Track</span></span>
        </div>

        <div className="wms-workspace">
          <span className="wms-workspace-mark">W</span>
          <span>
            <strong>Warehouse</strong>
            <small>Management workspace</small>
          </span>
        </div>

        <p className="wms-nav-caption">Workspace</p>
        <nav className="wms-nav" aria-label="Warehouse management">
          {navigation.map((item) => (
            <NavLink
              key={item.path}
              to={item.path}
              end
              onClick={onNavigate}
              className={({ isActive }) =>
                `wms-nav-link${isActive ? ' active' : ''}`
              }
            >
              <span className="wms-nav-mark" aria-hidden="true">{item.mark}</span>
              <span>{item.label}</span>
            </NavLink>
          ))}
        </nav>

        <div className="wms-sidebar-footer">
          <span className="wms-footer-dot" />
          <span>Connected to SwiftTrack</span>
        </div>
      </aside>
    </>
  )
}
