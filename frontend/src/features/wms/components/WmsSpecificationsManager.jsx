import { useCallback, useEffect, useMemo, useState } from 'react'
import WmsConfirmDialog from './WmsConfirmDialog'
import WmsDataTable from './WmsDataTable'
import WmsModal from './WmsModal'
import { listEquipmentModels } from '../services/equipmentModelService'

function toFormValue(field, value) {
  if (value === null || value === undefined) return ''
  if (field.type === 'boolean') return String(value)
  return String(value)
}

function toRequestValue(field, value) {
  if (value === '') return null
  if (field.type === 'number') return Number(value)
  if (field.type === 'boolean') return value === 'true'
  return value.trim()
}

function formatValue(field, value) {
  if (value === null || value === undefined || value === '') return '—'
  if (field.type === 'boolean') return value ? 'Yes' : 'No'
  return String(value)
}

export default function WmsSpecificationsManager({
  title,
  subtitle,
  categoryName,
  fields,
  listSpecifications,
  createSpecifications,
  updateSpecifications,
  deleteSpecifications,
  validate,
}) {
  const [specifications, setSpecifications] = useState([])
  const [models, setModels] = useState([])
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [deletingId, setDeletingId] = useState(null)
  const [errorMessage, setErrorMessage] = useState('')
  const [formError, setFormError] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [reloadKey, setReloadKey] = useState(0)
  const [isEditorOpen, setIsEditorOpen] = useState(false)
  const [editingSpecification, setEditingSpecification] = useState(null)
  const [selectedModelId, setSelectedModelId] = useState('')
  const [form, setForm] = useState({})
  const [deletingSpecification, setDeletingSpecification] = useState(null)

  useEffect(() => {
    let isCurrentRequest = true

    Promise.all([listSpecifications(), listEquipmentModels()])
      .then(([specificationData, modelData]) => {
        if (isCurrentRequest) {
          setSpecifications(specificationData)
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
  }, [listSpecifications, reloadKey])

  const reloadData = useCallback(() => {
    setIsLoading(true)
    setErrorMessage('')
    setReloadKey((key) => key + 1)
  }, [])

  const existingModelIds = useMemo(
    () => new Set(specifications.map((item) => Number(item.equipmentModelId))),
    [specifications],
  )

  const eligibleModels = useMemo(
    () =>
      models.filter(
        (model) =>
          model.isActive !== false &&
          model.categoryName?.toLowerCase() === categoryName.toLowerCase(),
      ),
    [categoryName, models],
  )

  const availableModels = useMemo(
    () => eligibleModels.filter((model) => !existingModelIds.has(Number(model.id))),
    [eligibleModels, existingModelIds],
  )

  const openCreate = () => {
    setEditingSpecification(null)
    setSelectedModelId('')
    setForm(Object.fromEntries(fields.map((field) => [field.key, ''])))
    setFormError('')
    setSuccessMessage('')
    setIsEditorOpen(true)
  }

  const openEdit = (specification) => {
    setEditingSpecification(specification)
    setSelectedModelId(String(specification.equipmentModelId))
    setForm(
      Object.fromEntries(
        fields.map((field) => [
          field.key,
          toFormValue(field, specification[field.key]),
        ]),
      ),
    )
    setFormError('')
    setSuccessMessage('')
    setIsEditorOpen(true)
  }

  const handleSave = async (event) => {
    event.preventDefault()

    const modelId = Number(selectedModelId)
    if (!Number.isInteger(modelId) || modelId < 1) {
      setFormError(`Select an active ${categoryName.toLowerCase()} equipment model.`)
      return
    }

    const request = Object.fromEntries(
      fields.map((field) => [field.key, toRequestValue(field, form[field.key] || '')]),
    )
    const validationMessage = validate ? validate(request) : ''
    if (validationMessage) {
      setFormError(validationMessage)
      return
    }

    setIsSaving(true)
    setFormError('')
    setErrorMessage('')

    try {
      if (editingSpecification) {
        await updateSpecifications(modelId, request)
        setSuccessMessage(`${title} updated.`)
      } else {
        await createSpecifications(modelId, request)
        setSuccessMessage(`${title} created.`)
      }
      setIsEditorOpen(false)
      reloadData()
    } catch (error) {
      setFormError(error.message)
    } finally {
      setIsSaving(false)
    }
  }

  const handleDelete = async () => {
    if (!deletingSpecification) return

    const modelId = deletingSpecification.equipmentModelId
    setDeletingId(modelId)
    setErrorMessage('')

    try {
      await deleteSpecifications(modelId)
      setDeletingSpecification(null)
      setSuccessMessage(`${title} deleted.`)
      reloadData()
    } catch (error) {
      setDeletingSpecification(null)
      setErrorMessage(error.message)
    } finally {
      setDeletingId(null)
    }
  }

  return (
    <>
      <section className="wms-page-heading">
        <div>
          <p className="wms-eyebrow">Equipment configuration</p>
          <h1>{title}</h1>
          <p className="wms-page-description">{subtitle}</p>
        </div>
        <button
          className="wms-button primary"
          onClick={openCreate}
          type="button"
        >
          <span aria-hidden="true">+</span>
          Add specifications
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
      {!isLoading && availableModels.length === 0 && (
        <div className="wms-data-note">
          {eligibleModels.length === 0
            ? `Add an active ${categoryName.toLowerCase()} model in Equipment Models before creating specifications.`
            : `Every active ${categoryName.toLowerCase()} model already has specifications.`}
        </div>
      )}

      <section className="wms-panel wms-category-panel">
        <div className="wms-panel-heading">
          <div>
            <h2>{title}</h2>
            <p>{specifications.length} specification records</p>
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

        {isLoading && specifications.length === 0 ? (
          <div className="wms-loading" role="status">
            <span className="wms-spinner" />
            Loading specifications…
          </div>
        ) : (
          <WmsDataTable
            columns={[
              { key: 'equipmentModelName', label: 'Equipment model' },
              ...fields.map((field) => ({
                key: field.key,
                label: field.label,
                render: (record) => formatValue(field, record[field.key]),
              })),
              {
                key: 'actions',
                label: 'Actions',
                render: (record) => (
                  <div className="wms-row-actions">
                    <button
                      className="wms-action-button"
                      onClick={() => openEdit(record)}
                      type="button"
                    >
                      Edit
                    </button>
                    <button
                      className="wms-action-button danger"
                      onClick={() => setDeletingSpecification(record)}
                      type="button"
                    >
                      Delete
                    </button>
                  </div>
                ),
              },
            ]}
            emptyMessage={`No ${title.toLowerCase()} have been added.`}
            getRowKey={(record) => record.equipmentModelId}
            rows={specifications}
          />
        )}
      </section>

      {isEditorOpen && (
        <WmsModal
          onClose={() => {
            if (!isSaving) setIsEditorOpen(false)
          }}
          title={editingSpecification ? `Edit ${title.toLowerCase()}` : `Add ${title.toLowerCase()}`}
        >
          <form className="wms-form" onSubmit={handleSave}>
            {formError && <p className="wms-form-error" role="alert">{formError}</p>}
            {!editingSpecification && availableModels.length === 0 && (
              <p className="wms-form-hint" role="status">
                {eligibleModels.length === 0
                  ? `There are no active ${categoryName.toLowerCase()} models. Create one in Equipment Models first.`
                  : `All active ${categoryName.toLowerCase()} models already have specifications.`}
              </p>
            )}
            <label>
              Equipment model
              <select
                disabled={Boolean(editingSpecification)}
                onChange={(event) => setSelectedModelId(event.target.value)}
                required
                value={selectedModelId}
              >
                <option value="">
                  {availableModels.length === 0 ? 'No eligible models' : 'Select model'}
                </option>
                {(editingSpecification ? eligibleModels : availableModels).map((model) => (
                  <option key={model.id} value={model.id}>
                    {model.brand} {model.name}
                  </option>
                ))}
                {editingSpecification &&
                  !eligibleModels.some(
                    (model) => Number(model.id) === Number(editingSpecification.equipmentModelId),
                  ) && (
                    <option value={editingSpecification.equipmentModelId}>
                      {editingSpecification.equipmentModelName}
                    </option>
                  )}
              </select>
            </label>
            {fields.map((field) => (
              <label key={field.key}>
                {field.label}
                {field.type === 'boolean' ? (
                  <select
                    onChange={(event) =>
                      setForm({ ...form, [field.key]: event.target.value })
                    }
                    value={form[field.key] ?? ''}
                  >
                    <option value="">Not specified</option>
                    <option value="true">Yes</option>
                    <option value="false">No</option>
                  </select>
                ) : (
                  <input
                    max={field.max}
                    maxLength={field.maxLength}
                    min={field.min}
                    onChange={(event) =>
                      setForm({ ...form, [field.key]: event.target.value })
                    }
                    step={field.step}
                    type={field.type || 'text'}
                    value={form[field.key] ?? ''}
                  />
                )}
              </label>
            ))}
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
                {isSaving ? 'Saving…' : editingSpecification ? 'Save changes' : 'Add specifications'}
              </button>
            </div>
          </form>
        </WmsModal>
      )}

      {deletingSpecification && (
        <WmsConfirmDialog
          confirmLabel="Delete specifications"
          isWorking={deletingId === deletingSpecification.equipmentModelId}
          message={`Delete ${title.toLowerCase()} for ${deletingSpecification.equipmentModelName}? This removes the specifications from the model.`}
          onCancel={() => setDeletingSpecification(null)}
          onConfirm={handleDelete}
          title={`Delete ${title.toLowerCase()}`}
        />
      )}
    </>
  )
}
