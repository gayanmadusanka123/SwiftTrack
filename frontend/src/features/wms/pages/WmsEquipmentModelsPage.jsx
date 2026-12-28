import { useCallback, useEffect, useState } from 'react'
import WmsConfirmDialog from '../components/WmsConfirmDialog'
import WmsDataTable from '../components/WmsDataTable'
import WmsModal from '../components/WmsModal'
import {
  createEquipmentModel,
  deactivateEquipmentModel,
  listEquipmentModels,
  updateEquipmentModel,
} from '../services/equipmentModelService'
import { listCategories } from '../services/categoryService'

const emptyModel = {
  name: '',
  brand: '',
  dailyRentalPrice: '',
  depositAmount: '0',
  equipmentCategoryId: '',
}

function formatPrice(value) {
  const price = Number(value)
  return Number.isFinite(price) ? price.toFixed(2) : '—'
}

export default function WmsEquipmentModelsPage() {
  const [models, setModels] = useState([])
  const [categories, setCategories] = useState([])
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [deletingId, setDeletingId] = useState(null)
  const [loadError, setLoadError] = useState('')
  const [formError, setFormError] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [isEditorOpen, setIsEditorOpen] = useState(false)
  const [editingModel, setEditingModel] = useState(null)
  const [deletingModel, setDeletingModel] = useState(null)
  const [form, setForm] = useState(emptyModel)
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    let isCurrentRequest = true

    Promise.all([listEquipmentModels(), listCategories()])
      .then(([modelData, categoryData]) => {
        if (isCurrentRequest) {
          setModels(modelData)
          setCategories(categoryData.filter((category) => category.isActive !== false))
          setLoadError('')
        }
      })
      .catch((error) => {
        if (isCurrentRequest) setLoadError(error.message)
      })
      .finally(() => {
        if (isCurrentRequest) setIsLoading(false)
      })

    return () => {
      isCurrentRequest = false
    }
  }, [reloadKey])

  const reloadData = useCallback(() => {
    setIsLoading(true)
    setLoadError('')
    setReloadKey((key) => key + 1)
  }, [])

  const openCreate = () => {
    setEditingModel(null)
    setForm(emptyModel)
    setFormError('')
    setSuccessMessage('')
    setIsEditorOpen(true)
  }

  const openEdit = (model) => {
    setEditingModel(model)
    setForm({
      name: model.name || '',
      brand: model.brand || '',
      dailyRentalPrice: String(model.dailyRentalPrice ?? ''),
      depositAmount: String(model.depositAmount ?? 0),
      equipmentCategoryId: String(model.equipmentCategoryId ?? ''),
    })
    setFormError('')
    setSuccessMessage('')
    setIsEditorOpen(true)
  }

  const handleSave = async (event) => {
    event.preventDefault()
    const request = {
      name: form.name.trim(),
      brand: form.brand.trim(),
      dailyRentalPrice: Number(form.dailyRentalPrice),
      depositAmount: Number(form.depositAmount),
      equipmentCategoryId: Number(form.equipmentCategoryId),
    }

    if (!request.name || !request.brand) {
      setFormError('Model name and brand are required.')
      return
    }
    if (
      !Number.isFinite(request.dailyRentalPrice) ||
      request.dailyRentalPrice < 0.01 ||
      request.dailyRentalPrice > 1000000
    ) {
      setFormError('Daily rental price must be between 0.01 and 1,000,000.')
      return
    }
    if (
      !Number.isFinite(request.depositAmount) ||
      request.depositAmount < 0 ||
      request.depositAmount > 1000000
    ) {
      setFormError('Deposit amount must be between 0 and 1,000,000.')
      return
    }
    if (!Number.isInteger(request.equipmentCategoryId) || request.equipmentCategoryId <= 0) {
      setFormError('Select an active equipment category.')
      return
    }

    setIsSaving(true)
    setFormError('')

    try {
      if (editingModel) {
        await updateEquipmentModel(editingModel.id, request)
        setSuccessMessage('Equipment model updated.')
      } else {
        await createEquipmentModel(request)
        setSuccessMessage('Equipment model created.')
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
    if (!deletingModel) return

    setDeletingId(deletingModel.id)
    setLoadError('')

    try {
      await deactivateEquipmentModel(deletingModel.id)
      setDeletingModel(null)
      setSuccessMessage('Equipment model deactivated.')
      reloadData()
    } catch (error) {
      setDeletingModel(null)
      setLoadError(error.message)
    } finally {
      setDeletingId(null)
    }
  }

  const activeCategories = categories.filter((category) => category.isActive !== false)

  return (
    <>
      <section className="wms-page-heading">
        <div>
          <p className="wms-eyebrow">Inventory setup</p>
          <h1>Equipment models</h1>
          <p className="wms-page-description">
            Manage model details, rental rates, and category associations.
          </p>
        </div>
        <button
          className="wms-button primary"
          disabled={activeCategories.length === 0}
          onClick={openCreate}
          type="button"
        >
          <span aria-hidden="true">+</span>
          Add model
        </button>
      </section>

      {loadError && (
        <div className="wms-alert error" role="alert">
          <span>{loadError}</span>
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
      {activeCategories.length === 0 && !isLoading && !loadError && (
        <div className="wms-alert error" role="status">
          <span>Create an active category before adding an equipment model.</span>
        </div>
      )}

      <section className="wms-panel wms-category-panel">
        <div className="wms-panel-heading">
          <div>
            <h2>Equipment models</h2>
            <p>{models.length} active models</p>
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

        {isLoading && models.length === 0 ? (
          <div className="wms-loading" role="status">
            <span className="wms-spinner" />
            Loading equipment models…
          </div>
        ) : (
          <WmsDataTable
            columns={[
              { key: 'name', label: 'Model' },
              { key: 'brand', label: 'Brand' },
              { key: 'categoryName', label: 'Category' },
              {
                key: 'dailyRentalPrice',
                label: 'Daily rental price',
                render: (model) => formatPrice(model.dailyRentalPrice),
              },
              {
                key: 'depositAmount',
                label: 'Refundable deposit',
                render: (model) => formatPrice(model.depositAmount),
              },
              {
                key: 'actions',
                label: 'Actions',
                render: (model) => (
                  <div className="wms-row-actions">
                    <button
                      className="wms-action-button"
                      onClick={() => openEdit(model)}
                      type="button"
                    >
                      Edit
                    </button>
                    <button
                      className="wms-action-button danger"
                      onClick={() => setDeletingModel(model)}
                      type="button"
                    >
                      Deactivate
                    </button>
                  </div>
                ),
              },
            ]}
            emptyMessage="No equipment models have been created."
            getRowKey={(model) => model.id}
            rows={models}
          />
        )}
      </section>

      {isEditorOpen && (
        <WmsModal
          onClose={() => {
            if (!isSaving) setIsEditorOpen(false)
          }}
          title={editingModel ? 'Edit equipment model' : 'Create equipment model'}
        >
          <form className="wms-form" onSubmit={handleSave}>
            {formError && <p className="wms-form-error" role="alert">{formError}</p>}
            <label>
              Model name
              <input
                autoFocus
                onChange={(event) => setForm({ ...form, name: event.target.value })}
                required
                value={form.name}
              />
            </label>
            <label>
              Brand
              <input
                onChange={(event) => setForm({ ...form, brand: event.target.value })}
                required
                value={form.brand}
              />
            </label>
            <label>
              Daily rental price
              <input
                min="0.01"
                max="1000000"
                onChange={(event) => setForm({ ...form, dailyRentalPrice: event.target.value })}
                required
                step="0.01"
                type="number"
                value={form.dailyRentalPrice}
              />
            </label>
            <label>
              Refundable deposit
              <input
                min="0"
                max="1000000"
                onChange={(event) => setForm({ ...form, depositAmount: event.target.value })}
                required
                step="0.01"
                type="number"
                value={form.depositAmount}
              />
            </label>
            <label>
              Equipment category
              <select
                onChange={(event) => setForm({ ...form, equipmentCategoryId: event.target.value })}
                required
                value={form.equipmentCategoryId}
              >
                <option value="">Select category</option>
                {activeCategories.map((category) => (
                  <option key={category.id} value={category.id}>{category.name}</option>
                ))}
              </select>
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
                {isSaving ? 'Saving…' : editingModel ? 'Save changes' : 'Create model'}
              </button>
            </div>
          </form>
        </WmsModal>
      )}

      {deletingModel && (
        <WmsConfirmDialog
          confirmLabel="Deactivate model"
          isWorking={deletingId === deletingModel.id}
          message={`Deactivate ${deletingModel.brand} ${deletingModel.name}? The WMS API will mark it inactive.`}
          onCancel={() => setDeletingModel(null)}
          onConfirm={handleDeactivate}
          title="Deactivate equipment model"
        />
      )}
    </>
  )
}
