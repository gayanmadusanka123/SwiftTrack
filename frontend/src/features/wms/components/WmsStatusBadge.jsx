function formatStatus(status) {
  return String(status || 'Unknown')
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/^./, (character) => character.toUpperCase())
}

export default function WmsStatusBadge({ status }) {
  const statusClass = String(status || 'unknown')
    .replace(/([a-z])([A-Z])/g, '$1-$2')
    .toLowerCase()

  return <span className={`wms-status-badge ${statusClass}`}>{formatStatus(status)}</span>
}
