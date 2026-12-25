import { useCallback, useEffect, useMemo, useState } from 'react'
import WmsConfirmDialog from '../components/WmsConfirmDialog'
import WmsDataTable from '../components/WmsDataTable'
import WmsModal from '../components/WmsModal'
import WmsStatusBadge from '../components/WmsStatusBadge'
import { listEquipmentUnits } from '../services/equipmentUnitService'
import {
  cancelMaintenanceRecord,
  createMaintenanceRecord,
  getMaintenanceHistory,
  listMaintenanceRecords,
  updateMaintenanceRecord,
} from '../services/maintenanceService'

const unitStatuses = {
  0: 'Available',
  1: 'Reserved',
  2: 'Rented',
  3: 'UnderInspection',
  4: 'Maintenance',
  5: 'Retired',
}

function getUnitStatus(status) {
  return typeof status === 'number' ? unitStatuses[status] : status
}

function toLocalDateInput(value) {
  const date = value ? new Date(value) : new Date()
  if (Number.isNaN(date.getTime())) return ''
  const localDate = new Date(date.getTime() - date.getTimezoneOffset() * 60000)
  return localDate.toISOString().slice(0, 10)
}

function toApiDate(value) {
  return new Date(`${value}T00:00:00`).toISOString()
}

function formatDate(value) {
  if (!value) return '—'
  const date = new Date(value)
  return Number.isNaN(date.getTime())
    ? '—'
    : new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(date)
}

function formatCost(value) {
  if (value === null || value === undefined || value === '') return '—'
  const cost = Number(value)
  return Number.isFinite(cost)
    ? new Intl.NumberFormat(undefined, {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      }).format(cost)
    : '—'
}

function recordToRequest(record, completionDate = record.completionDate) {
  return {
    equipmentUnitId: Number(record.equipmentUnitId),
    maintenanceType: record.maintenanceType,
    description: record.description,
    startDate: record.startDate,
    completionDate,
    cost: record.cost === null || record.cost === '' ? null : Number(record.cost),
    notes: record.notes || null,
  }
}

function WmsMaintenancePage() {
  const [records, setRecords] = useState([])
  const [units, setUnits] = useState([])
  const [selectedUnitId, setSelectedUnitId] = useState('')
  const [statusFilter, setStatusFilter] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [workingRecordId, setWorkingRecordId] = useState(null)
  const [errorMessage, setErrorMessage] = useState('')
  const [formError, setFormError] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [reloadKey, setReloadKey] = useState(0)
  const [isEditorOpen, setIsEditorOpen] = useState(false)
  const [editingRecord, setEditingRecord] = useState(null)
  const [cancelRecord, setCancelRecord] = useState(null)
  const [form, setForm] = useState({
    equipmentUnitId: '',
    maintenanceType: '',
    description: '',
    startDate: toLocalDateInput(),
    cost: '',
    notes: '',
  })

  useEffect(() => {
    let isCurrentRequest = true
    const recordsRequest = selectedUnitId
      ? getMaintenanceHistory(selectedUnitId)
      : listMaintenanceRecords()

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

  const filteredRecords = useMemo(
    () =>
      records.filter((record) => !statusFilter || record.status === statusFilter),
    [records, statusFilter],
  )

  const openCreate = () => {
    setEditingRecord(null)
    setForm({
      equipmentUnitId: selectedUnitId || '',
      maintenanceType: '',
      description: '',
      startDate: toLocalDateInput(),
      cost: '',
      notes: '',
    })
    setFormError('')
    setSuccessMessage('')
    setIsEditorOpen(true)
  }

  const openEdit = (record) => {
    setEditingRecord(record)
    setForm({
      equipmentUnitId: String(record.equipmentUnitId),
      maintenanceType: record.maintenanceType || '',
      description: record.description || '',
      startDate: toLocalDateInput(record.startDate),
      cost: record.cost === null || record.cost === undefined ? '' : String(record.cost),
      notes: record.notes || '',
    })
    setFormError('')
    setSuccessMessage('')
    setIsEditorOpen(true)
  }

  const handleSave = async (event) => {
    event.preventDefault()

    const unitId = Number(form.equipmentUnitId)
    const cost = form.cost === '' ? null : Number(form.cost)
    if (!Number.isInteger(unitId) || unitId < 1) {
      setFormError('Select an equipment unit.')
      return
    }
    if (!form.maintenanceType.trim() || form.maintenanceType.length > 100) {
      setFormError('Maintenance type is required and must be 100 characters or fewer.')
      return
    }
    if (!form.description.trim() || form.description.length > 500) {
      setFormError('Description is required and must be 500 characters or fewer.')
      return
    }
    if (!form.startDate) {
      setFormError('Start date is required.')
      return
    }
    if (new Date(`${form.startDate}T00:00:00`) > new Date()) {
      setFormError('Maintenance start date cannot be in the future.')
      return
    }
    if (cost !== null && (!Number.isFinite(cost) || cost < 0 || cost > 999999999)) {
      setFormError('Cost must be between 0 and 999,999,999.')
      return
    }
    if (form.notes.length > 500) {
      setFormError('Notes must be 500 characters or fewer.')
      return
    }

    const request = {
      equipmentUnitId: unitId,
      maintenanceType: form.maintenanceType.trim(),
      description: form.description.trim(),
      startDate: toApiDate(form.startDate),
      completionDate: editingRecord?.completionDate || null,
      cost,
      notes: form.notes.trim() || null,
    }

    setIsSaving(true)
    setFormError('')
    setErrorMessage('')

    try {
      if (editingRecord) {
        await updateMaintenanceRecord(editingRecord.id, request)
        setSuccessMessage('Maintenance record updated.')
      } else {
        await createMaintenanceRecord(request)
        setSuccessMessage('Maintenance record created.')
      }
      setIsEditorOpen(false)
      reloadData()
    } catch (error) {
      setFormError(error.message)
    } finally {
      setIsSaving(false)
    }
  }

  const handleComplete = async (record) => {
    setWorkingRecordId(record.id)
    setErrorMessage('')
    try {
      await updateMaintenanceRecord(
        record.id,
        recordToRequest(record, new Date().toISOString()),
      )
      setSuccessMessage(`Maintenance for ${record.assetTag} marked complete.`)
      reloadData()
    } catch (error) {
      setErrorMessage(error.message)
    } finally {
      setWorkingRecordId(null)
    }
  }

  const handleCancel = async () => {
    if (!cancelRecord) return
    setWorkingRecordId(cancelRecord.id)
    setErrorMessage('')
    try {
      await cancelMaintenanceRecord(cancelRecord.id)
      setCancelRecord(null)
      setSuccessMessage(`Maintenance for ${cancelRecord.assetTag} cancelled.`)
      reloadData()
    } catch (error) {
      setCancelRecord(null)
      setErrorMessage(error.message)
    } finally {
      setWorkingRecordId(null)
    }
  }

  const eligibleUnits = units.filter(
    (unit) => !['Reserved', 'Rented', 'Retired'].includes(getUnitStatus(unit.status)),
  )

  return (
    <>
      <section className="wms-page-heading">
        <div>
          <p className="wms-eyebrow">Equipment care</p>
          <h1>Maintenance</h1>
          <p className="wms-page-description">
            Track service work, completion, cancellation, and unit maintenance history.
          </p>
        </div>
        <button
          className="wms-button primary"
          onClick={openCreate}
          type="button"
        >
          <span aria-hidden="true">+</span>
          Add maintenance
        </button>
      </section>

      {errorMessage && (
        <div className="wms-alert error" role="alert">
          <span>{errorMessage}</span>
          <button onClick={reloadData} type="button">Retry</button>
        </div>
      )}
      {!isLoading && eligibleUnits.length === 0 && (
        <p className="wms-data-note">
          No eligible equipment units are currently available for a new maintenance record.
        </p>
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

      <section className="wms-panel wms-category-panel">
        <div className="wms-panel-heading wms-maintenance-heading">
          <div>
            <h2>{selectedUnitId ? 'Equipment maintenance history' : 'Maintenance records'}</h2>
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
              <span>Status</span>
              <select
                onChange={(event) => setStatusFilter(event.target.value)}
                value={statusFilter}
              >
                <option value="">All statuses</option>
                <option value="InProgress">In progress</option>
                <option value="Completed">Completed</option>
                <option value="Cancelled">Cancelled</option>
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
            Loading maintenance records…
          </div>
        ) : (
          <WmsDataTable
            columns={[
              { key: 'assetTag', label: 'Asset tag' },
              { key: 'maintenanceType', label: 'Type' },
              { key: 'description', label: 'Description' },
              {
                key: 'startDate',
                label: 'Started',
                render: (record) => formatDate(record.startDate),
              },
              {
                key: 'completionDate',
                label: 'Completed',
                render: (record) => formatDate(record.completionDate),
              },
              {
                key: 'cost',
                label: 'Cost',
                render: (record) => formatCost(record.cost),
              },
              {
                key: 'status',
                label: 'Status',
                render: (record) => <WmsStatusBadge status={record.status} />,
              },
              {
                key: 'actions',
                label: 'Actions',
                render: (record) => (
                  <div className="wms-row-actions">
                    {record.status !== 'Cancelled' && (
                      <>
                        <button
                          className="wms-action-button"
                          onClick={() => openEdit(record)}
                          type="button"
                        >
                          Edit
                        </button>
                        {record.status === 'InProgress' && (
                          <button
                            className="wms-action-button"
                            disabled={workingRecordId === record.id}
                            onClick={() => handleComplete(record)}
                            type="button"
                          >
                            Complete
                          </button>
                        )}
                        <button
                          className="wms-action-button danger"
                          disabled={workingRecordId === record.id}
                          onClick={() => setCancelRecord(record)}
                          type="button"
                        >
                          Cancel
                        </button>
                      </>
                    )}
                  </div>
                ),
              },
            ]}
            emptyMessage={
              selectedUnitId
                ? 'No maintenance history is recorded for this unit.'
                : 'No maintenance records are available.'
            }
            getRowKey={(record) => record.id}
            rows={filteredRecords}
          />
        )}
      </section>

      {isEditorOpen && (
        <WmsModal
          onClose={() => {
            if (!isSaving) setIsEditorOpen(false)
          }}
          title={editingRecord ? 'Edit maintenance record' : 'Create maintenance record'}
        >
          <form className="wms-form" onSubmit={handleSave}>
            {formError && <p className="wms-form-error" role="alert">{formError}</p>}
            {!editingRecord && eligibleUnits.length === 0 && (
              <p className="wms-form-hint" role="status">
                No eligible units are currently available. Units in Reserved, Rented, or Retired status cannot enter maintenance.
              </p>
            )}
            <label>
              Equipment unit
              <select
                disabled={Boolean(editingRecord)}
                onChange={(event) => setForm({ ...form, equipmentUnitId: event.target.value })}
                required
                value={form.equipmentUnitId}
              >
                <option value="">
                  {eligibleUnits.length === 0 && !editingRecord
                    ? 'No eligible units'
                    : 'Select unit'}
                </option>
                {(editingRecord ? units : eligibleUnits).map((unit) => (
                  <option key={unit.id} value={unit.id}>
                    {unit.assetTag} — {unit.equipmentModelName}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Maintenance type
              <input
                autoFocus
                maxLength="100"
                onChange={(event) => setForm({ ...form, maintenanceType: event.target.value })}
                required
                value={form.maintenanceType}
              />
            </label>
            <label>
              Description
              <textarea
                maxLength="500"
                onChange={(event) => setForm({ ...form, description: event.target.value })}
                required
                rows="3"
                value={form.description}
              />
            </label>
            <div className="wms-form-row">
              <label>
                Start date
                <input
                  max={toLocalDateInput()}
                  onChange={(event) => setForm({ ...form, startDate: event.target.value })}
                  required
                  type="date"
                  value={form.startDate}
                />
              </label>
              <label>
                Cost
                <input
                  max="999999999"
                  min="0"
                  onChange={(event) => setForm({ ...form, cost: event.target.value })}
                  step="0.01"
                  type="number"
                  value={form.cost}
                />
              </label>
            </div>
            <label>
              Notes
              <textarea
                maxLength="500"
                onChange={(event) => setForm({ ...form, notes: event.target.value })}
                rows="2"
                value={form.notes}
              />
            </label>
            {editingRecord && (
              <p className="wms-form-hint">
                Status: {editingRecord.status}. To complete an in-progress record, use Complete in the records list.
              </p>
            )}
            <div className="wms-modal-actions">
              <button
                className="wms-button secondary"
                disabled={isSaving}
                onClick={() => setIsEditorOpen(false)}
                type="button"
              >
                Cancel
              </button>
              <button className="wms-button primary" disabled={isSaving} type="submit">
                {isSaving ? 'Saving…' : editingRecord ? 'Save changes' : 'Create record'}
              </button>
            </div>
          </form>
        </WmsModal>
      )}

      {cancelRecord && (
        <WmsConfirmDialog
          confirmLabel="Cancel maintenance"
          isWorking={workingRecordId === cancelRecord.id}
          message={`Cancel maintenance for ${cancelRecord.assetTag}? The record will remain in history with Cancelled status.`}
          onCancel={() => setCancelRecord(null)}
          onConfirm={handleCancel}
          title="Cancel maintenance record"
        />
      )}
    </>
  )
}

export default WmsMaintenancePage
