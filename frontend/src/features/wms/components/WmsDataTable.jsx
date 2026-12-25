export default function WmsDataTable({
  columns,
  rows,
  getRowKey,
  emptyMessage,
}) {
  if (rows.length === 0) {
    return <p className="wms-table-empty">{emptyMessage}</p>
  }

  return (
    <div className="wms-table-scroll">
      <table className="wms-table">
        <thead>
          <tr>
            {columns.map((column) => (
              <th key={column.key} scope="col">{column.label}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={getRowKey(row)}>
              {columns.map((column) => (
                <td key={column.key}>
                  {column.render ? column.render(row) : row[column.key] || '—'}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
