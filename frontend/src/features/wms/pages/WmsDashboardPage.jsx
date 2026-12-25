import { useCallback, useEffect, useState } from 'react'
import WmsDataTable from '../components/WmsDataTable'
import WmsStatusBadge from '../components/WmsStatusBadge'
import { getDashboardData } from '../services/dashboardService'

function formatDate(value) {
  if (!value) return '—'

  const date = new Date(value)
  return Number.isNaN(date.getTime())
    ? '—'
    : new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(date)
}

function WmsDashboardPage() {
  const [dashboard, setDashboard] = useState(null)
  const [isLoading, setIsLoading] = useState(true)
  const [errorMessage, setErrorMessage] = useState('')
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    let isCurrentRequest = true

    getDashboardData()
      .then((data) => {
        if (isCurrentRequest) {
          setDashboard(data)
          setErrorMessage('')
        }
      })
      .catch((error) => {
        if (isCurrentRequest) {
          setErrorMessage(error.message)
        }
      })
      .finally(() => {
        if (isCurrentRequest) {
          setIsLoading(false)
        }
      })

    return () => {
      isCurrentRequest = false
    }
  }, [reloadKey])

  const loadDashboard = useCallback(() => {
    setIsLoading(true)
    setErrorMessage('')
    setReloadKey((currentKey) => currentKey + 1)
  }, [])

  return (
    <>
      <section className="wms-page-heading">
        <div>
          <p className="wms-eyebrow">Operations overview</p>
          <h1>Warehouse dashboard</h1>
          <p className="wms-page-description">
            A live overview of equipment inventory and recent service activity.
          </p>
        </div>
        <button
          className="wms-button secondary"
          type="button"
          onClick={loadDashboard}
          disabled={isLoading}
        >
          <span aria-hidden="true">↻</span>
          Refresh
        </button>
      </section>

      {errorMessage && (
        <div className="wms-alert error" role="alert">
          <span>{errorMessage}</span>
          <button type="button" onClick={loadDashboard}>Try again</button>
        </div>
      )}

      {isLoading && !dashboard ? (
        <div className="wms-loading" role="status">
          <span className="wms-spinner" />
          Loading warehouse data…
        </div>
      ) : dashboard ? (
        <>
          <section className="wms-stats-grid" aria-label="Equipment statistics">
            {dashboard.stats.map((stat, index) => (
              <article className="wms-stat-card" key={stat.label}>
                <span className={`wms-stat-icon icon-${index}`} aria-hidden="true">
                  {['EQ', 'AV', 'RS', 'RT', 'MT', 'IN'][index]}
                </span>
                <div>
                  <p>{stat.label}</p>
                  <strong>{stat.value.toLocaleString()}</strong>
                </div>
              </article>
            ))}
          </section>

          <div className="wms-records-grid">
            <section className="wms-panel">
              <div className="wms-panel-heading">
                <div>
                  <h2>Recent maintenance</h2>
                  <p>Latest maintenance activity across equipment units</p>
                </div>
                <span className="wms-panel-count">{dashboard.recentMaintenance.length}</span>
              </div>
              <WmsDataTable
                columns={[
                  { key: 'assetTag', label: 'Asset tag' },
                  { key: 'maintenanceType', label: 'Type' },
                  { key: 'startDate', label: 'Started', render: (record) => formatDate(record.startDate) },
                  {
                    key: 'status',
                    label: 'Status',
                    render: (record) => <WmsStatusBadge status={record.status} />,
                  },
                ]}
                rows={dashboard.recentMaintenance}
                getRowKey={(record) => record.id}
                emptyMessage="No maintenance records are available."
              />
            </section>

            <section className="wms-panel">
              <div className="wms-panel-heading">
                <div>
                  <h2>Recent inspections</h2>
                  <p>Latest inspection results</p>
                </div>
                <span className="wms-panel-count">{dashboard.recentInspections.length}</span>
              </div>
              <WmsDataTable
                columns={[
                  { key: 'assetTag', label: 'Asset tag' },
                  { key: 'inspectionType', label: 'Type' },
                  {
                    key: 'inspectionDate',
                    label: 'Date',
                    render: (record) => formatDate(record.inspectionDate),
                  },
                  {
                    key: 'result',
                    label: 'Result',
                    render: (record) => <WmsStatusBadge status={record.result} />,
                  },
                ]}
                rows={dashboard.recentInspections}
                getRowKey={(record) => record.id}
                emptyMessage="No inspection records are available."
              />
            </section>
          </div>
          <p className="wms-data-note">
            Statistics are calculated from the equipment unit list provided by the WMS API.
          </p>
        </>
      ) : !errorMessage ? (
        <div className="wms-empty-state">No warehouse data is available.</div>
      ) : null}
    </>
  )
}

export default WmsDashboardPage
