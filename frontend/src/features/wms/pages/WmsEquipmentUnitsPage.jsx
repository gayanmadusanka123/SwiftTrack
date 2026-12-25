import { useCallback, useEffect, useMemo, useState } from 'react'
import WmsConfirmDialog from '../components/WmsConfirmDialog'
import WmsDataTable from '../components/WmsDataTable'
import WmsModal from '../components/WmsModal'
import { listEquipmentModels } from '../services/equipmentModelService'
import {
  createEquipmentUnit,
  deactivateEquipmentUnit,
  getEquipmentUnit,
  listEquipmentUnits,
  updateEquipmentUnit,
} from '../services/equipmentUnitService'

const equipmentStatuses = [
  { value: 'Available', label: 'Available' },
  { value: 'Reserved', label: 'Reserved' },
  { value: 'Rented', label: 'Rented' },
  { value: 'UnderInspection', label: 'Under inspection' },
  { value: 'Maintenance', label: 'Maintenance' },
  { value: 'Retired', label: 'Retired' },
]

const emptyUnit = {
  assetTag: '',
  serialNumber: '',
  equipmentModelId: '',
  condition: '',
  notes: '',
}

function statusName(status) {
  if (typeof status === 'number') {
    return equipmentStatuses[status]?.value || 'Unknown'
  }

  return String(status || 'Unknown')
}

function statusLabel(status) {
  return equipmentStatuses.find((item) => item.value === status)?.label || status
}

function formatDate(value) {
  if (!value) return '—'
  const date = new Date(value)
  return Number.isNaN(date.getTime())
    ? '—'
    : new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(date)
}

function WmsEquipmentUnitsPage() {
  const [units, setUnits] = useState([])
  const [models, setModels] = useState([])
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [deactivatingId, setDeactivatingId] = useState(null)
  const [errorMessage, setErrorMessage] = useState('')
  const [formError, setFormError] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [showAvailable, setShowAvailable] = useState(false)
  const [statusFilter, setStatusFilter] = useState('')
  const [modelFilter, setModelFilter] = useState('')
  const [reloadKey, setReloadKey] = useState(0)
  const [isEditorOpen, setIsEditorOpen] = useState(false)
  const [editingUnit, setEditingUnit] = useState(null)
  const [form, setForm] = useState(emptyUnit)
  const [deactivatingUnit, setDeactivatingUnit] = useState(null)
  const [detailUnit, setDetailUnit] = useState(null)
  const [isDetailLoading, setIsDetailLoading] = useState(false)
  const [detailError, setDetailError] = useState('')

  useEffect(() => {
    let isCurrentRequest = true

    Promise.all([
      listEquipmentUnits({ availableOnly: showAvailable }),
      listEquipmentModels(),
    ])
      .then(([unitData, modelData]) => {
        if (isCurrentRequest) {
          setUnits(unitData)
          setModels(modelData)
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
  }, [reloadKey, showAvailable])

  const reloadData = useCallback(() => {
    setIsLoading(true)
    setErrorMessage('')
    setReloadKey((key) => key + 1)
  }, [])

  const filteredUnits = useMemo(
    () =>
      units.filter((unit) => {
        const unitStatus = statusName(unit.status)
        const matchesStatus = !statusFilter || unitStatus === statusFilter
        const matchesModel =
          !modelFilter || String(unit.equipmentModelId) === modelFilter
        return matchesStatus && matchesModel
      }),
    [modelFilter, statusFilter, units],
  )

  const openCreate = () => {
    setEditingUnit(null)
    setForm(emptyUnit)
    setFormError('')
    setSuccessMessage('')
    setIsEditorOpen(true)
  }

  const openEdit = (unit) => {
    setEditingUnit(unit)
    setForm({
      assetTag: unit.assetTag || '',
      serialNumber: unit.serialNumber || '',
      equipmentModelId: String(unit.equipmentModelId || ''),
      condition: unit.condition || '',
      notes: unit.notes || '',
    })
    setFormError('')
    setSuccessMessage('')
    setIsEditorOpen(true)
  }

  const openDetails = async (unit) => {
    setDetailUnit(null)
    setDetailError('')
    setIsDetailLoading(true)

    try {
      setDetailUnit(await getEquipmentUnit(unit.id))
    } catch (error) {
      setDetailError(error.message)
    } finally {
      setIsDetailLoading(false)
    }
  }

  const handleSave = async (event) => {
    event.preventDefault()

    const request = {
      assetTag: form.assetTag.trim(),
      serialNumber: form.serialNumber.trim() || null,
      equipmentModelId: Number(form.equipmentModelId),
      condition: form.condition.trim(),
      notes: form.notes.trim() || null,
    }

    if (!request.assetTag || request.assetTag.length > 50) {
      setFormError('Asset tag is required and must be 50 characters or fewer.')
      return
    }
    if (request.serialNumber && request.serialNumber.length > 100) {
      setFormError('Serial number must be 100 characters or fewer.')
      return
    }
    if (!Number.isInteger(request.equipmentModelId) || request.equipmentModelId < 1) {
      setFormError('Select an active equipment model.')
      return
    }
    if (!request.condition || request.condition.length > 50) {
      setFormError('Condition is required and must be 50 characters or fewer.')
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
      if (editingUnit) {
        await updateEquipmentUnit(editingUnit.id, request)
        setSuccessMessage('Equipment unit updated.')
      } else {
        await createEquipmentUnit(request)
        setSuccessMessage('Equipment unit created.')
      }
      setIsEditorOpen(false)
      reloadData()
    } catch (error) {
      setFormError(error.message)
    } finally {
      setIsSaving(false)
    }
  }

  const handleDeactivate = async () => {
    if (!deactivatingUnit) return

    setDeactivatingId(deactivatingUnit.id)
    setErrorMessage('')

    try {
      await deactivateEquipmentUnit(deactivatingUnit.id)
      setDeactivatingUnit(null)
      setSuccessMessage('Equipment unit deactivated.')
      reloadData()
    } catch (error) {
      setDeactivatingUnit(null)
      setErrorMessage(error.message)
    } finally {
      setDeactivatingId(null)
    }
  }

  const activeModels = models.filter((model) => model.isActive !== false)

  return (
    <>
      <section className="wms-page-heading">
        <div>
          <p className="wms-eyebrow">Inventory</p>
          <h1>Equipment units</h1>
          <p className="wms-page-description">
            Track individual assets, their condition, model, and availability.
          </p>
        </div>
        <button
          className="wms-button primary"
          disabled={activeModels.length === 0}
          onClick={openCreate}
          type="button"
        >
          <span aria-hidden="true">+</span>
          Add equipment unit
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
      {activeModels.length === 0 && !isLoading && !errorMessage && (
        <div className="wms-alert error" role="status">
          <span>Create an active equipment model before adding a unit.</span>
        </div>
      )}

      <section className="wms-panel wms-category-panel">
        <div className="wms-panel-heading wms-unit-heading">
          <div>
            <h2>{showAvailable ? 'Available equipment' : 'All equipment units'}</h2>
            <p>{filteredUnits.length} units</p>
          </div>
          <div className="wms-unit-toolbar">
            <label className="wms-filter-field">
              <span>Status</span>
              <select
                onChange={(event) => setStatusFilter(event.target.value)}
                value={statusFilter}
              >
                <option value="">All statuses</option>
                {equipmentStatuses.map((status) => (
                  <option key={status.value} value={status.value}>{status.label}</option>
                ))}
              </select>
            </label>
            <label className="wms-filter-field">
              <span>Model</span>
              <select
                onChange={(event) => setModelFilter(event.target.value)}
                value={modelFilter}
              >
                <option value="">All models</option>
                {activeModels.map((model) => (
                  <option key={model.id} value={model.id}>
                    {model.brand} {model.name}
                  </option>
                ))}
              </select>
            </label>
            <div className="wms-unit-view-toggle" aria-label="Equipment view">
              <button
                aria-pressed={!showAvailable}
                className={!showAvailable ? 'active' : ''}
                onClick={() => {
                  setIsLoading(true)
                  setShowAvailable(false)
                }}
                type="button"
              >
                All
              </button>
              <button
                aria-pressed={showAvailable}
                className={showAvailable ? 'active' : ''}
                onClick={() => {
                  setIsLoading(true)
                  setShowAvailable(true)
                }}
                type="button"
              >
                Available
              </button>
            </div>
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

        {isLoading && units.length === 0 ? (
          <div className="wms-loading" role="status">
            <span className="wms-spinner" />
            Loading equipment units…
          </div>
        ) : (
          <WmsDataTable
            columns={[
              { key: 'assetTag', label: 'Asset tag' },
              { key: 'serialNumber', label: 'Serial number' },
              { key: 'equipmentModelName', label: 'Model' },
              { key: 'condition', label: 'Condition' },
              {
                key: 'status',
                label: 'Status',
                render: (unit) => (
                  <span className={`wms-status-badge ${statusName(unit.status).replace(/([a-z])([A-Z])/g, '$1-$2').toLowerCase()}`}>
                    {statusLabel(statusName(unit.status))}
                  </span>
                ),
              },
              {
                key: 'actions',
                label: 'Actions',
                render: (unit) => (
                  <div className="wms-row-actions">
                    <button
                      className="wms-action-button"
                      onClick={() => openDetails(unit)}
                      type="button"
                    >
                      Details
                    </button>
                    <button
                      className="wms-action-button"
                      onClick={() => openEdit(unit)}
                      type="button"
                    >
                      Edit
                    </button>
                    <button
                      className="wms-action-button danger"
                      onClick={() => setDeactivatingUnit(unit)}
                      type="button"
                    >
                      Deactivate
                    </button>
                  </div>
                ),
              },
            ]}
            emptyMessage={
              showAvailable
                ? 'There are no available equipment units.'
                : 'No equipment units have been created.'
            }
            getRowKey={(unit) => unit.id}
            rows={filteredUnits}
          />
        )}
      </section>

      <p className="wms-data-note">
        Unit status is managed by the WMS API and cannot be changed through the current unit update request.
      </p>

      {isEditorOpen && (
        <WmsModal
          onClose={() => {
            if (!isSaving) setIsEditorOpen(false)
          }}
          title={editingUnit ? 'Edit equipment unit' : 'Create equipment unit'}
        >
          <form className="wms-form" onSubmit={handleSave}>
            {formError && <p className="wms-form-error" role="alert">{formError}</p>}
            <label>
              Asset tag
              <input
                autoFocus
                maxLength="50"
                onChange={(event) => setForm({ ...form, assetTag: event.target.value })}
                required
                value={form.assetTag}
              />
            </label>
            <label>
              Serial number
              <input
                maxLength="100"
                onChange={(event) => setForm({ ...form, serialNumber: event.target.value })}
                value={form.serialNumber}
              />
            </label>
            <label>
              Equipment model
              <select
                onChange={(event) => setForm({ ...form, equipmentModelId: event.target.value })}
                required
                value={form.equipmentModelId}
              >
                <option value="">Select model</option>
                {activeModels.map((model) => (
                  <option key={model.id} value={model.id}>
                    {model.brand} {model.name}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Condition
              <input
                maxLength="50"
                onChange={(event) => setForm({ ...form, condition: event.target.value })}
                required
                value={form.condition}
              />
            </label>
            <label>
              Notes
              <textarea
                maxLength="500"
                onChange={(event) => setForm({ ...form, notes: event.target.value })}
                rows="3"
                value={form.notes}
              />
            </label>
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
                {isSaving ? 'Saving…' : editingUnit ? 'Save changes' : 'Create unit'}
              </button>
            </div>
          </form>
        </WmsModal>
      )}

      {deactivatingUnit && (
        <WmsConfirmDialog
          confirmLabel="Deactivate unit"
          isWorking={deactivatingId === deactivatingUnit.id}
          message={`Deactivate equipment unit ${deactivatingUnit.assetTag}? It will no longer appear in active inventory.`}
          onCancel={() => setDeactivatingUnit(null)}
          onConfirm={handleDeactivate}
          title="Deactivate equipment unit"
        />
      )}

      {(detailUnit || isDetailLoading || detailError) && (
        <WmsModal
          onClose={() => {
            setDetailUnit(null)
            setDetailError('')
          }}
          title="Equipment unit details"
        >
          {isDetailLoading ? (
            <div className="wms-loading" role="status">
              <span className="wms-spinner" />
              Loading equipment details…
            </div>
          ) : detailError ? (
            <p className="wms-form-error" role="alert">{detailError}</p>
          ) : detailUnit ? (
            <dl className="wms-detail-list">
              <div><dt>Asset tag</dt><dd>{detailUnit.assetTag || '—'}</dd></div>
              <div><dt>Serial number</dt><dd>{detailUnit.serialNumber || '—'}</dd></div>
              <div><dt>Model</dt><dd>{detailUnit.equipmentModelName || '—'}</dd></div>
              <div><dt>Condition</dt><dd>{detailUnit.condition || '—'}</dd></div>
              <div>
                <dt>Status</dt>
                <dd>{statusLabel(statusName(detailUnit.status))}</dd>
              </div>
              <div><dt>Notes</dt><dd>{detailUnit.notes || '—'}</dd></div>
              <div><dt>Created</dt><dd>{formatDate(detailUnit.createdAt)}</dd></div>
            </dl>
          ) : null}
        </WmsModal>
      )}
    </>
  )
}

export default WmsEquipmentUnitsPage
