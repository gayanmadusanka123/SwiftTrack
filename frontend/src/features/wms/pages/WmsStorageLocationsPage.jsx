import { useCallback, useEffect, useMemo, useState } from 'react'
import WmsConfirmDialog from '../components/WmsConfirmDialog'
import WmsDataTable from '../components/WmsDataTable'
import WmsModal from '../components/WmsModal'
import WmsStatusBadge from '../components/WmsStatusBadge'
import { listEquipmentUnits } from '../services/equipmentUnitService'
import {
  createStorageLocation,
  deactivateStorageLocation,
  listLocationEquipment,
  listStorageLocations,
  updateStorageLocation,
} from '../services/storageLocationService'
import {
  getEquipmentLocationHistory,
  moveEquipmentUnit,
} from '../services/unitLocationService'

const emptyLocation = { name: '', description: '' }

function statusName(status) {
  const values = [
    'Available',
    'Reserved',
    'Rented',
    'UnderInspection',
    'Maintenance',
    'Retired',
  ]
  return typeof status === 'number' ? values[status] || 'Unknown' : status || 'Unknown'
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

export default function WmsStorageLocationsPage() {
  const [locations, setLocations] = useState([])
  const [allUnits, setAllUnits] = useState([])
  const [locationUnits, setLocationUnits] = useState([])
  const [selectedLocationId, setSelectedLocationId] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [isMoving, setIsMoving] = useState(false)
  const [deactivatingId, setDeactivatingId] = useState(null)
  const [errorMessage, setErrorMessage] = useState('')
  const [formError, setFormError] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [reloadKey, setReloadKey] = useState(0)
  const [isLocationEditorOpen, setIsLocationEditorOpen] = useState(false)
  const [editingLocation, setEditingLocation] = useState(null)
  const [locationForm, setLocationForm] = useState(emptyLocation)
  const [deactivatingLocation, setDeactivatingLocation] = useState(null)
  const [movingUnit, setMovingUnit] = useState(null)
  const [movingUnitId, setMovingUnitId] = useState('')
  const [isMoveOpen, setIsMoveOpen] = useState(false)
  const [moveForm, setMoveForm] = useState({ destinationId: '', notes: '' })
  const [historyUnit, setHistoryUnit] = useState(null)
  const [locationHistory, setLocationHistory] = useState([])
  const [isHistoryLoading, setIsHistoryLoading] = useState(false)
  const [historyError, setHistoryError] = useState('')

  useEffect(() => {
    let isCurrentRequest = true
    const equipmentRequest = selectedLocationId
      ? listLocationEquipment(selectedLocationId)
      : Promise.resolve([])

    Promise.all([
      listStorageLocations(),
      listEquipmentUnits(),
      equipmentRequest,
    ])
      .then(([locationData, unitData, locationEquipment]) => {
        if (isCurrentRequest) {
          setLocations(locationData)
          setAllUnits(unitData)
          setLocationUnits(locationEquipment)
          setErrorMessage('')
        }
      })
      .catch((error) => {
        if (isCurrentRequest) {
          setErrorMessage(error.message)
          setLocationUnits([])
        }
      })
      .finally(() => {
        if (isCurrentRequest) setIsLoading(false)
      })

    return () => {
      isCurrentRequest = false
    }
  }, [reloadKey, selectedLocationId])

  const reloadData = useCallback(() => {
    setIsLoading(true)
    setErrorMessage('')
    setReloadKey((key) => key + 1)
  }, [])

  const activeLocations = useMemo(
    () => locations.filter((location) => location.isActive !== false),
    [locations],
  )
  const selectedLocation = activeLocations.find(
    (location) => String(location.id) === selectedLocationId,
  )

  const openCreateLocation = () => {
    setEditingLocation(null)
    setLocationForm(emptyLocation)
    setFormError('')
    setSuccessMessage('')
    setIsLocationEditorOpen(true)
  }

  const openEditLocation = (location) => {
    setEditingLocation(location)
    setLocationForm({
      name: location.name || '',
      description: location.description || '',
    })
    setFormError('')
    setSuccessMessage('')
    setIsLocationEditorOpen(true)
  }

  const handleSaveLocation = async (event) => {
    event.preventDefault()
    const request = {
      name: locationForm.name.trim(),
      description: locationForm.description.trim() || null,
    }

    if (!request.name || request.name.length > 100) {
      setFormError('Location name is required and must be 100 characters or fewer.')
      return
    }
    if (request.description && request.description.length > 250) {
      setFormError('Description must be 250 characters or fewer.')
      return
    }

    setIsSaving(true)
    setFormError('')
    setErrorMessage('')
    try {
      if (editingLocation) {
        await updateStorageLocation(editingLocation.id, request)
        setSuccessMessage('Storage location updated.')
      } else {
        await createStorageLocation(request)
        setSuccessMessage('Storage location created.')
      }
      setIsLocationEditorOpen(false)
      reloadData()
    } catch (error) {
      setFormError(error.message)
    } finally {
      setIsSaving(false)
    }
  }

  const handleDeactivateLocation = async () => {
    if (!deactivatingLocation) return

    setDeactivatingId(deactivatingLocation.id)
    setErrorMessage('')
    try {
      await deactivateStorageLocation(deactivatingLocation.id)
      if (selectedLocationId === String(deactivatingLocation.id)) {
        setSelectedLocationId('')
      }
      setDeactivatingLocation(null)
      setSuccessMessage('Storage location deactivated.')
      reloadData()
    } catch (error) {
      setDeactivatingLocation(null)
      setErrorMessage(error.message)
    } finally {
      setDeactivatingId(null)
    }
  }

  const openMove = (unit) => {
    setMovingUnit(unit)
    setMovingUnitId(String(unit.id))
    setMoveForm({ destinationId: '', notes: '' })
    setFormError('')
    setIsMoveOpen(true)
  }

  const openMoveAnyUnit = () => {
    setMovingUnit(null)
    setMovingUnitId('')
    setMoveForm({ destinationId: '', notes: '' })
    setFormError('')
    setIsMoveOpen(true)
  }

  const handleMove = async (event) => {
    event.preventDefault()
    const unit =
      movingUnit ||
      allUnits.find((item) => String(item.id) === movingUnitId)

    const destinationId =
      moveForm.destinationId === '__unassigned__'
        ? null
        : Number(moveForm.destinationId)

    if (!unit) {
      setFormError('Select an equipment unit to move.')
      return
    }
    if (destinationId !== null && (!Number.isInteger(destinationId) || destinationId < 1)) {
      setFormError('Select a destination location.')
      return
    }
    if (moveForm.notes.length > 500) {
      setFormError('Move notes must be 500 characters or fewer.')
      return
    }

    setIsMoving(true)
    setFormError('')
    setErrorMessage('')
    try {
      await moveEquipmentUnit(unit.id, {
        storageLocationId: destinationId,
        notes: moveForm.notes.trim() || null,
      })
      setMovingUnit(null)
      setMovingUnitId('')
      setIsMoveOpen(false)
      setSuccessMessage(
        destinationId === null
          ? `${unit.assetTag} moved to unassigned storage.`
          : `${unit.assetTag} moved successfully.`,
      )
      reloadData()
    } catch (error) {
      setFormError(error.message)
    } finally {
      setIsMoving(false)
    }
  }

  const openHistory = async (unit) => {
    setHistoryUnit(unit)
    setLocationHistory([])
    setHistoryError('')
    setIsHistoryLoading(true)
    try {
      setLocationHistory(await getEquipmentLocationHistory(unit.id))
    } catch (error) {
      setHistoryError(error.message)
    } finally {
      setIsHistoryLoading(false)
    }
  }

  const destinationLocations = activeLocations.filter(
    (location) =>
      !movingUnit || String(location.id) !== selectedLocationId,
  )
  const availableUnitsForMove = allUnits.filter((unit) => unit.isActive !== false)

  return (
    <>
      <section className="wms-page-heading">
        <div>
          <p className="wms-eyebrow">Warehouse organization</p>
          <h1>Storage locations</h1>
          <p className="wms-page-description">
            Manage warehouse locations, see stored equipment, and track unit movements.
          </p>
        </div>
        <button className="wms-button primary" onClick={openCreateLocation} type="button">
          <span aria-hidden="true">+</span>
          Add location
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
        <div className="wms-panel-heading">
          <div>
            <h2>Warehouse locations</h2>
            <p>{activeLocations.length} active locations</p>
          </div>
          <div className="wms-location-tools">
            <button
              className="wms-button secondary"
              disabled={isLoading}
              onClick={reloadData}
              type="button"
            >
              Refresh
            </button>
            <button
              className="wms-button secondary"
              onClick={openMoveAnyUnit}
              type="button"
            >
              Move equipment
            </button>
          </div>
        </div>
        {isLoading && locations.length === 0 ? (
          <div className="wms-loading" role="status">
            <span className="wms-spinner" />
            Loading storage locations…
          </div>
        ) : (
          <WmsDataTable
            columns={[
              { key: 'name', label: 'Location' },
              { key: 'description', label: 'Description' },
              {
                key: 'equipmentUnitCount',
                label: 'Equipment units',
                render: (location) => location.equipmentUnitCount ?? 0,
              },
              {
                key: 'isActive',
                label: 'Status',
                render: (location) => (
                  <span className={`wms-location-status ${location.isActive ? 'active' : 'inactive'}`}>
                    {location.isActive ? 'Active' : 'Inactive'}
                  </span>
                ),
              },
              {
                key: 'actions',
                label: 'Actions',
                render: (location) => (
                  <div className="wms-row-actions">
                    {location.isActive && (
                      <button
                        className="wms-action-button"
                        onClick={() => {
                          setIsLoading(true)
                          setSelectedLocationId(String(location.id))
                        }}
                        type="button"
                      >
                        View units
                      </button>
                    )}
                    <button
                      className="wms-action-button"
                      onClick={() => openEditLocation(location)}
                      type="button"
                    >
                      Edit
                    </button>
                    {location.isActive && (
                      <button
                        className="wms-action-button danger"
                        onClick={() => setDeactivatingLocation(location)}
                        type="button"
                      >
                        Deactivate
                      </button>
                    )}
                  </div>
                ),
              },
            ]}
            emptyMessage="No storage locations have been created."
            getRowKey={(location) => location.id}
            rows={locations}
          />
        )}
      </section>

      {selectedLocation && (
        <section className="wms-panel wms-category-panel wms-location-equipment">
          <div className="wms-panel-heading">
            <div>
              <p className="wms-eyebrow">Location inventory</p>
              <h2>{selectedLocation.name}</h2>
              <p>{locationUnits.length} equipment units stored here</p>
            </div>
            <button
              className="wms-button secondary"
              onClick={() => setSelectedLocationId('')}
              type="button"
            >
              Close
            </button>
          </div>
          {isLoading ? (
            <div className="wms-loading" role="status">
              <span className="wms-spinner" />
              Loading location equipment…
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
                  label: 'Unit status',
                  render: (unit) => <WmsStatusBadge status={statusName(unit.status)} />,
                },
                {
                  key: 'actions',
                  label: 'Actions',
                  render: (unit) => (
                    <div className="wms-row-actions">
                      <button
                        className="wms-action-button"
                        onClick={() => openHistory(unit)}
                        type="button"
                      >
                        Location history
                      </button>
                      <button
                        className="wms-action-button"
                        onClick={() => openMove(unit)}
                        type="button"
                      >
                        Move
                      </button>
                    </div>
                  ),
                },
              ]}
              emptyMessage="No active equipment units are stored at this location."
              getRowKey={(unit) => unit.id}
              rows={locationUnits}
            />
          )}
        </section>
      )}

      {!selectedLocation && availableUnitsForMove.length > 0 && (
        <p className="wms-data-note">
          Select View units on an active location to view equipment, move it, or inspect its location history.
        </p>
      )}

      {isLocationEditorOpen && (
        <WmsModal
          onClose={() => {
            if (!isSaving) setIsLocationEditorOpen(false)
          }}
          title={editingLocation ? 'Edit storage location' : 'Create storage location'}
        >
          <form className="wms-form" onSubmit={handleSaveLocation}>
            {formError && <p className="wms-form-error" role="alert">{formError}</p>}
            <label>
              Location name
              <input
                autoFocus
                maxLength="100"
                onChange={(event) => setLocationForm({ ...locationForm, name: event.target.value })}
                required
                value={locationForm.name}
              />
            </label>
            <label>
              Description
              <textarea
                maxLength="250"
                onChange={(event) =>
                  setLocationForm({ ...locationForm, description: event.target.value })
                }
                rows="3"
                value={locationForm.description}
              />
            </label>
            <div className="wms-modal-actions">
              <button
                className="wms-button secondary"
                disabled={isSaving}
                onClick={() => setIsLocationEditorOpen(false)}
                type="button"
              >
                Cancel
              </button>
              <button className="wms-button primary" disabled={isSaving} type="submit">
                {isSaving ? 'Saving…' : editingLocation ? 'Save changes' : 'Create location'}
              </button>
            </div>
          </form>
        </WmsModal>
      )}

      {deactivatingLocation && (
        <WmsConfirmDialog
          confirmLabel="Deactivate location"
          isWorking={deactivatingId === deactivatingLocation.id}
          message={`Deactivate ${deactivatingLocation.name}? Equipment assignments are not changed by this operation.`}
          onCancel={() => setDeactivatingLocation(null)}
          onConfirm={handleDeactivateLocation}
          title="Deactivate storage location"
        />
      )}

      {isMoveOpen && (
        <WmsModal
          onClose={() => {
            if (!isMoving) {
              setMovingUnit(null)
              setIsMoveOpen(false)
            }
          }}
          title={movingUnit ? `Move ${movingUnit.assetTag}` : 'Move equipment'}
        >
          <form className="wms-form" onSubmit={handleMove}>
            {formError && <p className="wms-form-error" role="alert">{formError}</p>}
            {!movingUnit && availableUnitsForMove.length === 0 && (
              <p className="wms-form-hint" role="status">
                No active equipment units are available to move.
              </p>
            )}
            {destinationLocations.length === 0 && (
              <p className="wms-form-hint" role="status">
                There are no other active storage locations. You can move the unit to Unassigned.
              </p>
            )}
            {movingUnit ? (
              <p className="wms-form-hint">
                Moving from <strong>{selectedLocation?.name || 'current location'}</strong>.
              </p>
            ) : (
              <p className="wms-form-hint">
                The current location is looked up by the WMS API and movement is recorded in unit history.
              </p>
            )}
            {!movingUnit && (
              <label>
                Equipment unit
                <select
                  onChange={(event) => setMovingUnitId(event.target.value)}
                  required
                  value={movingUnitId}
                >
                  <option value="">Select unit</option>
                  {availableUnitsForMove.map((unit) => (
                    <option key={unit.id} value={unit.id}>
                      {unit.assetTag} — {unit.equipmentModelName}
                    </option>
                  ))}
                </select>
              </label>
            )}
            <label>
              Destination
              <select
                onChange={(event) => setMoveForm({ ...moveForm, destinationId: event.target.value })}
                required
                value={moveForm.destinationId}
              >
                <option value="">Select destination</option>
                {destinationLocations.map((location) => (
                  <option key={location.id} value={location.id}>{location.name}</option>
                ))}
                <option value="__unassigned__">Unassigned</option>
              </select>
            </label>
            <label>
              Move notes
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
                disabled={isMoving}
                onClick={() => {
                  setMovingUnit(null)
                  setIsMoveOpen(false)
                }}
                type="button"
              >
                Cancel
              </button>
              <button className="wms-button primary" disabled={isMoving} type="submit">
                {isMoving ? 'Moving…' : 'Move equipment'}
              </button>
            </div>
          </form>
        </WmsModal>
      )}

      {historyUnit && (
        <WmsModal
          onClose={() => {
            setHistoryUnit(null)
            setHistoryError('')
          }}
          title={`Location history · ${historyUnit.assetTag}`}
        >
          {isHistoryLoading ? (
            <div className="wms-loading" role="status">
              <span className="wms-spinner" />
              Loading location history…
            </div>
          ) : historyError ? (
            <p className="wms-form-error" role="alert">{historyError}</p>
          ) : (
            <WmsDataTable
              columns={[
                {
                  key: 'fromLocationName',
                  label: 'From',
                  render: (item) => item.fromLocationName || 'Unassigned',
                },
                {
                  key: 'toLocationName',
                  label: 'To',
                  render: (item) => item.toLocationName || 'Unassigned',
                },
                {
                  key: 'changedAt',
                  label: 'Moved',
                  render: (item) => formatDate(item.changedAt),
                },
                { key: 'notes', label: 'Notes' },
              ]}
              emptyMessage="No location history is recorded for this unit."
              getRowKey={(item) => item.id}
              rows={locationHistory}
            />
          )}
        </WmsModal>
      )}
    </>
  )
}
