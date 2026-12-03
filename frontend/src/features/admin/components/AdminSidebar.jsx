import { navItems } from '../data/adminDashboardData';
import Icon from './Icon';

export default function AdminSidebar({ activePage, onPageChange }) {
  return (
      <aside className="admin-sidebar">
        <div className="admin-brand">
          <span className="admin-brand-mark">S</span>
          <span>
            swift<span>track</span>
          </span>
        </div>
        <div className="workspace-switcher">
          <div className="workspace-icon">W</div>
          <div>
            <strong>Westside Warehouse</strong>
            <small>Admin workspace</small>
          </div>
          <span className="chevron">⌄</span>
        </div>
        <p className="nav-label">Workspace</p>
        <nav className="admin-nav-list">
          {navItems.map(([id, label, icon]) => (
            <button
              key={id}
              className={`admin-nav ${activePage === id ? 'active' : ''}`}
              onClick={() => onPageChange(id)}
            >
              <Icon name={icon} />
              <span>{label}</span>
              {id === 'orders' && <b className="nav-count">12</b>}
            </button>
          ))}
        </nav>
        <div className="sidebar-bottom">
          <button
            className={`admin-nav ${activePage === 'settings' ? 'active' : ''}`}
            onClick={() => onPageChange('settings')}
          >
            <Icon name="settings" />
            <span>Settings</span>
          </button>
          <div className="user-card">
            <div className="avatar avatar-green">JD</div>
            <div>
              <strong>James Davis</strong>
              <small>Administrator</small>
            </div>
            <Icon name="more" size={16} />
          </div>
        </div>
      </aside>
  );
}
