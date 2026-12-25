export default function WmsModal({ title, onClose, children }) {
  return (
    <div
      className="wms-modal-backdrop"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) onClose()
      }}
    >
      <section
        aria-labelledby="wms-modal-title"
        aria-modal="true"
        className="wms-modal"
        role="dialog"
      >
        <header className="wms-modal-header">
          <h2 id="wms-modal-title">{title}</h2>
          <button
            aria-label="Close dialog"
            className="wms-modal-close"
            onClick={onClose}
            type="button"
          >
            ×
          </button>
        </header>
        {children}
      </section>
    </div>
  )
}
