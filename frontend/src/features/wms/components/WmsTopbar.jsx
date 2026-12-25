export default function WmsTopbar({ onMenuClick }) {
  return (
    <header className="wms-topbar">
      <button
        className="wms-menu-button"
        type="button"
        aria-label="Open navigation"
        onClick={onMenuClick}
      >
        <span />
        <span />
        <span />
      </button>
      <div className="wms-topbar-title">
        <span className="wms-topbar-eyebrow">SwiftTrack / Warehouse</span>
        <strong>Warehouse Management</strong>
      </div>
      <div className="wms-user-mark" aria-label="Administrator">AD</div>
    </header>
  )
}
