import { useCallback, useEffect, useMemo, useState } from 'react'
import WmsDataTable from '../components/WmsDataTable'
import WmsModal from '../components/WmsModal'
import { listEquipmentUnits } from '../services/equipmentUnitService'
import { listStorageLocations } from '../services/storageLocationService'
import {
  getEquipmentLocationHistory,
  moveEquipmentUnit,
} from '../services/unitLocationService'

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

export default function WmsUnitLocationHistoryPage() {
  const [units, setUnits] = useState([])
  const [locations, setLocations] = useState([])
  const [selectedUnitId, setSelectedUnitId] = useState('')
  const [history, setHistory] = useState([])
  const [isLoadingOptions, setIsLoadingOptions] = useState(true)
  const [isLoadingHistory, setIsLoadingHistory] = useState(false)
  const [isMoveOpen, setIsMoveOpen] = useState(false)
  const [isSaving, setIsSaving] = useState(false)
  const [errorMessage, setErrorMessage] = useState('')
  const [formError, setFormError] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [reloadKey, setReloadKey] = useState(0)
  const [moveForm, setMoveForm] = useState({
    equipmentUnitId: '',
    destinationId: '',
    notes: '',
  })

  useEffect(() => {
    let isCurrentRequest = true

    Promise.all([listEquipmentUnits(), listStorageLocations()])
      .then(([unitData, locationData]) => {
        if (isCurrentRequest) {
          setUnits(unitData.filter((unit) => unit.isActive !== false))
          setLocations(
            locationData.filter((location) => location.isActive !== false),
          )
          setErrorMessage('')
        }
      })
      .catch((error) => {
        if (isCurrentRequest) setErrorMessage(error.message)
      })
      .finally(() => {
        if (isCurrentRequest) setIsLoadingOptions(false)
      })

    return () => {
      isCurrentRequest = false
    }
  }, [reloadKey])

  useEffect(() => {
    let isCurrentRequest = true

    if (!selectedUnitId) {
      return () => {
        isCurrentRequest = false
      }
    }

    getEquipmentLocationHistory(selectedUnitId)
      .then((records) => {
        if (isCurrentRequest) {
          setHistory(records)
          setErrorMessage('')
        }
      })
      .catch((error) => {
        if (isCurrentRequest) {
          setHistory([])
          setErrorMessage(error.message)
        }
      })
      .finally(() => {
        if (isCurrentRequest) setIsLoadingHistory(false)
      })

    return () => {
      isCurrentRequest = false
    }
  }, [reloadKey, selectedUnitId])

  const reloadData = useCallback(() => {
    setIsLoadingOptions(true)
    if (selectedUnitId) setIsLoadingHistory(true)
    setErrorMessage('')
    setReloadKey((key) => key + 1)
  }, [selectedUnitId])

  const selectedUnit = useMemo(
    () => units.find((unit) => String(unit.id) === selectedUnitId),
    [selectedUnitId, units],
  )

  const openMove = () => {
    setMoveForm({
      equipmentUnitId: selectedUnitId,
      destinationId: '',
      notes: '',
    })
    setFormError('')
    setSuccessMessage('')
    setIsMoveOpen(true)
  }

  const handleMove = async (event) => {
    event.preventDefault()

    const equipmentUnitId = Number(moveForm.equipmentUnitId)
    const storageLocationId =
      moveForm.destinationId === '__unassigned__'
        ? null
        : Number(moveForm.destinationId)

    if (!Number.isInteger(equipmentUnitId) || equipmentUnitId < 1) {
      setFormError('Select an equipment unit.')
      return
    }
    if (
      storageLocationId !== null &&
      (!Number.isInteger(storageLocationId) || storageLocationId < 1)
    ) {
      setFormError('Select a destination location or Unassigned.')
      return
    }
    if (moveForm.notes.length > 500) {
      setFormError('Movement notes must be 500 characters or fewer.')
      return
    }

    setIsSaving(true)
    setFormError('')
    setErrorMessage('')

    try {
      await moveEquipmentUnit(equipmentUnitId, {
        storageLocationId,
        notes: moveForm.notes.trim() || null,
      })
      setSelectedUnitId(String(equipmentUnitId))
      setIsMoveOpen(false)
      setSuccessMessage('Unit location updated and movement history refreshed.')
      setReloadKey((key) => key + 1)
    } catch (error) {
      setFormError(error.message)
    } finally {
      setIsSaving(false)
    }
  }

  const selectedMoveUnit = units.find(
    (unit) => String(unit.id) === moveForm.equipmentUnitId,
  )

  return (
    <>
      <section className="wms-page-heading">
        <div>
          <p className="wms-eyebrow">Warehouse organization</p>
          <h1>Unit location history</h1>
          <p className="wms-page-description">
            Review recorded movements and assign equipment to a storage location.
          </p>
        </div>
        <button
          className="wms-button primary"
          onClick={openMove}
          type="button"
        >
          <span aria-hidden="true">+</span>
          Record movement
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

      <section className="wms-panel wms-category-panel">
        <div className="wms-panel-heading wms-maintenance-heading">
          <div>
            <h2>{selectedUnit ? `Movement history · ${selectedUnit.assetTag}` : 'Movement history'}</h2>
            <p>
              {selectedUnit
                ? `${history.length} recorded movements`
                : 'Select a unit to view its location history.'}
            </p>
          </div>
          <div className="wms-maintenance-filters">
            <label className="wms-filter-field">
              <span>Equipment unit</span>
              <select
                disabled={isLoadingOptions}
                onChange={(event) => {
                  setHistory([])
                  setIsLoadingHistory(Boolean(event.target.value))
                  setSelectedUnitId(event.target.value)
                }}
                value={selectedUnitId}
              >
                <option value="">Select equipment unit</option>
                {units.map((unit) => (
                  <option key={unit.id} value={unit.id}>
                    {unit.assetTag} — {unit.equipmentModelName}
                  </option>
                ))}
              </select>
            </label>
            <button
              className="wms-button secondary"
              disabled={isLoadingOptions || isLoadingHistory}
              onClick={reloadData}
              type="button"
            >
              Refresh
            </button>
          </div>
        </div>

        {isLoadingOptions || isLoadingHistory ? (
          <div className="wms-loading" role="status">
            <span className="wms-spinner" />
            Loading unit location history…
          </div>
        ) : !selectedUnitId ? (
          <p className="wms-table-empty">Choose an equipment unit to view its movement history.</p>
        ) : (
          <WmsDataTable
            columns={[
              {
                key: 'fromLocationName',
                label: 'From location',
                render: (record) => record.fromLocationName || 'Unassigned',
              },
              {
                key: 'toLocationName',
                label: 'To location',
                render: (record) => record.toLocationName || 'Unassigned',
              },
              {
                key: 'changedAt',
                label: 'Movement date',
                render: (record) => formatDate(record.changedAt),
              },
              { key: 'notes', label: 'Notes' },
            ]}
            emptyMessage="No movement history is recorded for this unit."
            getRowKey={(record) => record.id}
            rows={history}
          />
        )}
      </section>

      <p className="wms-data-note">
        Movement history is read-only. The WMS API creates a history entry when a unit’s location changes; it does not provide endpoints to edit or delete existing history records.
      </p>

      {isMoveOpen && (
        <WmsModal
          onClose={() => {
            if (!isSaving) setIsMoveOpen(false)
          }}
          title="Record unit movement"
        >
          <form className="wms-form" onSubmit={handleMove}>
            {formError && <p className="wms-form-error" role="alert">{formError}</p>}
            {units.length === 0 && (
              <p className="wms-form-hint" role="status">
                No active equipment units are available to move.
              </p>
            )}
            <label>
              Equipment unit
              <select
                onChange={(event) =>
                  setMoveForm({ ...moveForm, equipmentUnitId: event.target.value })
                }
                required
                value={moveForm.equipmentUnitId}
              >
                <option value="">Select unit</option>
                {units.map((unit) => (
                  <option key={unit.id} value={unit.id}>
                    {unit.assetTag} — {unit.equipmentModelName}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Destination location
              <select
                onChange={(event) =>
                  setMoveForm({ ...moveForm, destinationId: event.target.value })
                }
                required
                value={moveForm.destinationId}
              >
                <option value="">Select destination</option>
                {locations.map((location) => (
                  <option key={location.id} value={location.id}>{location.name}</option>
                ))}
                <option value="__unassigned__">Unassigned</option>
              </select>
            </label>
            <p className="wms-form-hint">
              The current location is validated by the WMS API. The movement timestamp and from/to locations are recorded by the backend.
              {selectedMoveUnit ? ` Selected unit: ${selectedMoveUnit.assetTag}.` : ''}
            </p>
            <label>
              Movement notes
              <textarea
                maxLength="500"
                onChange={(event) => setMoveForm({ ...moveForm, notes: event.target.value })}
                rows="3"
                value={moveForm.notes}
              />
            </label>
            <div className="wms-modal-actions">
              <button
                className="wms-button secondary"
                disabled={isSaving}
                onClick={() => setIsMoveOpen(false)}
                type="button"
              >
                Cancel
              </button>
              <button className="wms-button primary" disabled={isSaving} type="submit">
                {isSaving ? 'Recording…' : 'Record movement'}
              </button>
            </div>
          </form>
        </WmsModal>
      )}
    </>
  )
}
