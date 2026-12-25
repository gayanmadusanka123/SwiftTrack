import { useCallback, useEffect, useMemo, useState } from 'react'
import WmsDataTable from '../components/WmsDataTable'
import WmsModal from '../components/WmsModal'
import WmsStatusBadge from '../components/WmsStatusBadge'
import { listEquipmentUnits } from '../services/equipmentUnitService'
import {
  createInspectionRecord,
  getInspectionHistory,
  listInspectionRecords,
} from '../services/inspectionService'

const equipmentStatuses = {
  0: 'Available',
  1: 'Reserved',
  2: 'Rented',
  3: 'UnderInspection',
  4: 'Maintenance',
  5: 'Retired',
}

function getStatusName(status) {
  return typeof status === 'number' ? equipmentStatuses[status] : status
}

function formatDate(value) {
  if (!value) return '—'
  const date = new Date(value)
  return Number.isNaN(date.getTime())
    ? '—'
    : new Intl.DateTimeFormat(undefined, {
        dateStyle: 'medium',
        timeStyle: 'short',
      }).format(date)
}

export default function WmsInspectionsPage() {
  const [records, setRecords] = useState([])
  const [units, setUnits] = useState([])
  const [selectedUnitId, setSelectedUnitId] = useState('')
  const [resultFilter, setResultFilter] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [errorMessage, setErrorMessage] = useState('')
  const [formError, setFormError] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [reloadKey, setReloadKey] = useState(0)
  const [isCreateOpen, setIsCreateOpen] = useState(false)
  const [form, setForm] = useState({
    equipmentUnitId: '',
    inspectionType: '',
    result: 'Passed',
    description: '',
    notes: '',
  })

  useEffect(() => {
    let isCurrentRequest = true
    const recordsRequest = selectedUnitId
      ? getInspectionHistory(selectedUnitId)
      : listInspectionRecords()

    Promise.all([recordsRequest, listEquipmentUnits()])
      .then(([recordData, unitData]) => {
        if (isCurrentRequest) {
          setRecords(recordData)
          setUnits(unitData)
          setErrorMessage('')
        }
      })
      .catch((error) => {
        if (isCurrentRequest) setErrorMessage(error.message)
      })
      .finally(() => {
        if (isCurrentRequest) setIsLoading(false)
      })

    return () => {
      isCurrentRequest = false
    }
  }, [reloadKey, selectedUnitId])

  const reloadData = useCallback(() => {
    setIsLoading(true)
    setErrorMessage('')
    setReloadKey((key) => key + 1)
  }, [])

  const eligibleUnits = useMemo(
    () =>
      units.filter((unit) =>
        ['UnderInspection', 'Maintenance'].includes(getStatusName(unit.status)),
      ),
    [units],
  )

  const filteredRecords = useMemo(
    () => records.filter((record) => !resultFilter || record.result === resultFilter),
    [records, resultFilter],
  )

  const openCreate = () => {
    setForm({
      equipmentUnitId: eligibleUnits.some(
        (unit) => String(unit.id) === selectedUnitId,
      )
        ? selectedUnitId
        : '',
      inspectionType: '',
      result: 'Passed',
      description: '',
      notes: '',
    })
    setFormError('')
    setSuccessMessage('')
    setIsCreateOpen(true)
  }

  const handleCreate = async (event) => {
    event.preventDefault()

    const request = {
      equipmentUnitId: Number(form.equipmentUnitId),
      inspectionType: form.inspectionType.trim(),
      result: form.result,
      description: form.description.trim() || null,
      notes: form.notes.trim() || null,
    }

    if (!Number.isInteger(request.equipmentUnitId) || request.equipmentUnitId < 1) {
      setFormError('Select an eligible equipment unit.')
      return
    }
    if (!request.inspectionType || request.inspectionType.length > 100) {
      setFormError('Inspection type is required and must be 100 characters or fewer.')
      return
    }
    if (!['Passed', 'Failed'].includes(request.result)) {
      setFormError('Inspection result must be Passed or Failed.')
      return
    }
    if (request.description && request.description.length > 500) {
      setFormError('Description must be 500 characters or fewer.')
      return
    }
    if (request.notes && request.notes.length > 500) {
      setFormError('Notes must be 500 characters or fewer.')
      return
    }

    setIsSaving(true)
    setFormError('')
    setErrorMessage('')

    try {
      await createInspectionRecord(request)
      setIsCreateOpen(false)
      setSuccessMessage('Inspection record created.')
      reloadData()
    } catch (error) {
      setFormError(error.message)
    } finally {
      setIsSaving(false)
    }
  }

  return (
    <>
      <section className="wms-page-heading">
        <div>
          <p className="wms-eyebrow">Equipment care</p>
          <h1>Inspections</h1>
          <p className="wms-page-description">
            Record inspection results and review inspection history by unit.
          </p>
        </div>
        <button className="wms-button primary" onClick={openCreate} type="button">
          <span aria-hidden="true">+</span>
          Record inspection
        </button>
      </section>

      {errorMessage && (
        <div className="wms-alert error" role="alert">
          <span>{errorMessage}</span>
          <button onClick={reloadData} type="button">Retry</button>
        </div>
      )}
      {successMessage && (
        <div className="wms-alert success" role="status">
          <span>{successMessage}</span>
          <button
            aria-label="Dismiss success message"
            onClick={() => setSuccessMessage('')}
            type="button"
          >
            ×
          </button>
        </div>
      )}
      {!isLoading && eligibleUnits.length === 0 && (
        <p className="wms-data-note">
          Inspections can be recorded only for units currently under inspection or maintenance.
        </p>
      )}

      <section className="wms-panel wms-category-panel">
        <div className="wms-panel-heading wms-maintenance-heading">
          <div>
            <h2>{selectedUnitId ? 'Equipment inspection history' : 'Inspection records'}</h2>
            <p>{filteredRecords.length} records</p>
          </div>
          <div className="wms-maintenance-filters">
            <label className="wms-filter-field">
              <span>Equipment history</span>
              <select
                onChange={(event) => {
                  setIsLoading(true)
                  setSelectedUnitId(event.target.value)
                }}
                value={selectedUnitId}
              >
                <option value="">All equipment units</option>
                {units.map((unit) => (
                  <option key={unit.id} value={unit.id}>
                    {unit.assetTag} — {unit.equipmentModelName}
                  </option>
                ))}
              </select>
            </label>
            <label className="wms-filter-field">
              <span>Result</span>
              <select
                onChange={(event) => setResultFilter(event.target.value)}
                value={resultFilter}
              >
                <option value="">All results</option>
                <option value="Passed">Passed</option>
                <option value="Failed">Failed</option>
              </select>
            </label>
            <button
              className="wms-button secondary"
              disabled={isLoading}
              onClick={reloadData}
              type="button"
            >
              Refresh
            </button>
          </div>
        </div>

        {isLoading && records.length === 0 ? (
          <div className="wms-loading" role="status">
            <span className="wms-spinner" />
            Loading inspection records…
          </div>
        ) : (
          <WmsDataTable
            columns={[
              { key: 'assetTag', label: 'Asset tag' },
              { key: 'inspectionType', label: 'Inspection type' },
              {
                key: 'inspectionDate',
                label: 'Inspection date',
                render: (record) => formatDate(record.inspectionDate),
              },
              {
                key: 'result',
                label: 'Result',
                render: (record) => <WmsStatusBadge status={record.result} />,
              },
              { key: 'description', label: 'Description' },
              { key: 'notes', label: 'Notes' },
            ]}
            emptyMessage={
              selectedUnitId
                ? 'No inspection history is recorded for this unit.'
                : 'No inspection records are available.'
            }
            getRowKey={(record) => record.id}
            rows={filteredRecords}
          />
        )}
      </section>

      {isCreateOpen && (
        <WmsModal
          onClose={() => {
            if (!isSaving) setIsCreateOpen(false)
          }}
          title="Record inspection"
        >
          <form className="wms-form" onSubmit={handleCreate}>
            {formError && <p className="wms-form-error" role="alert">{formError}</p>}
            {eligibleUnits.length === 0 && (
              <p className="wms-form-hint" role="status">
                No eligible units are currently available. A unit must be UnderInspection or Maintenance before an inspection can be recorded.
              </p>
            )}
            <label>
              Equipment unit
              <select
                onChange={(event) => setForm({ ...form, equipmentUnitId: event.target.value })}
                required
                value={form.equipmentUnitId}
              >
                <option value="">
                  {eligibleUnits.length === 0 ? 'No eligible units' : 'Select unit'}
                </option>
                {eligibleUnits.map((unit) => (
                  <option key={unit.id} value={unit.id}>
                    {unit.assetTag} — {unit.equipmentModelName} ({getStatusName(unit.status)})
                  </option>
                ))}
              </select>
            </label>
            <label>
              Inspection type
              <input
                autoFocus
                maxLength="100"
                onChange={(event) => setForm({ ...form, inspectionType: event.target.value })}
                required
                value={form.inspectionType}
              />
            </label>
            <label>
              Result
              <select
                onChange={(event) => setForm({ ...form, result: event.target.value })}
                required
                value={form.result}
              >
                <option value="Passed">Passed</option>
                <option value="Failed">Failed</option>
              </select>
            </label>
            <label>
              Description
              <textarea
                maxLength="500"
                onChange={(event) => setForm({ ...form, description: event.target.value })}
                rows="3"
                value={form.description}
              />
            </label>
            <label>
              Notes
              <textarea
                maxLength="500"
                onChange={(event) => setForm({ ...form, notes: event.target.value })}
                rows="2"
                value={form.notes}
              />
            </label>
            <div className="wms-modal-actions">
              <button
                className="wms-button secondary"
                disabled={isSaving}
                onClick={() => setIsCreateOpen(false)}
                type="button"
              >
                Cancel
              </button>
              <button className="wms-button primary" disabled={isSaving} type="submit">
                {isSaving ? 'Saving…' : 'Save inspection'}
              </button>
            </div>
          </form>
        </WmsModal>
      )}
    </>
  )
}
