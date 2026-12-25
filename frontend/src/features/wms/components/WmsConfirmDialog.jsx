import WmsModal from './WmsModal'

export default function WmsConfirmDialog({
  title,
  message,
  confirmLabel = 'Confirm',
  isWorking = false,
  onCancel,
  onConfirm,
}) {
  return (
    <WmsModal onClose={onCancel} title={title}>
      <div className="wms-confirm-content">
        <p>{message}</p>
        <div className="wms-modal-actions">
          <button
            className="wms-button secondary"
            disabled={isWorking}
            onClick={onCancel}
            type="button"
          >
            Cancel
          </button>
          <button
            className="wms-button danger"
            disabled={isWorking}
            onClick={onConfirm}
            type="button"
          >
            {isWorking ? 'Please wait…' : confirmLabel}
          </button>
        </div>
      </div>
    </WmsModal>
  )
}
