import { useCallback, useEffect, useState } from 'react'
import WmsDataTable from '../components/WmsDataTable'
import WmsModal from '../components/WmsModal'
import { createCategory, listCategories } from '../services/categoryService'

function formatDate(value) {
  if (!value) return '—'

  const date = new Date(value)
  return Number.isNaN(date.getTime())
    ? '—'
    : new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(date)
}

export default function WmsCategoriesPage() {
  const [categories, setCategories] = useState([])
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [errorMessage, setErrorMessage] = useState('')
  const [formErrorMessage, setFormErrorMessage] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [isCreateOpen, setIsCreateOpen] = useState(false)
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    let isCurrentRequest = true

    listCategories()
      .then((data) => {
        if (isCurrentRequest) {
          setCategories(data)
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
  }, [reloadKey])

  const reloadCategories = useCallback(() => {
    setIsLoading(true)
    setErrorMessage('')
    setReloadKey((key) => key + 1)
  }, [])

  const handleCreate = async (event) => {
    event.preventDefault()
    const formData = new FormData(event.currentTarget)
    const name = String(formData.get('name') || '').trim()
    const description = String(formData.get('description') || '').trim()

    if (!name) {
      setFormErrorMessage('Category name is required.')
      return
    }

    setIsSaving(true)
    setFormErrorMessage('')
    setSuccessMessage('')

    try {
      await createCategory({ name, description: description || null })
      setIsCreateOpen(false)
      setSuccessMessage('Category created successfully.')
      reloadCategories()
    } catch (error) {
      setFormErrorMessage(error.message)
    } finally {
      setIsSaving(false)
    }
  }

  return (
    <>
      <section className="wms-page-heading">
        <div>
          <p className="wms-eyebrow">Inventory setup</p>
          <h1>Equipment categories</h1>
          <p className="wms-page-description">
            Organize equipment models into warehouse categories.
          </p>
        </div>
        <button
          className="wms-button primary"
          onClick={() => {
            setSuccessMessage('')
            setErrorMessage('')
            setFormErrorMessage('')
            setIsCreateOpen(true)
          }}
          type="button"
        >
          <span aria-hidden="true">+</span>
          Add category
        </button>
      </section>

      {errorMessage && (
        <div className="wms-alert error" role="alert">
          <span>{errorMessage}</span>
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
            <h2>Categories</h2>
            <p>{categories.length} categories</p>
          </div>
          <button
            className="wms-button secondary"
            disabled={isLoading}
            onClick={reloadCategories}
            type="button"
          >
            Refresh
          </button>
        </div>

        {isLoading && categories.length === 0 ? (
          <div className="wms-loading" role="status">
            <span className="wms-spinner" />
            Loading categories…
          </div>
        ) : (
          <WmsDataTable
            columns={[
              { key: 'name', label: 'Category name' },
              { key: 'description', label: 'Description' },
              {
                key: 'isActive',
                label: 'Status',
                render: (category) => (
                  <span className={`wms-status-badge ${category.isActive ? 'available' : ''}`}>
                    {category.isActive ? 'Active' : 'Inactive'}
                  </span>
                ),
              },
              {
                key: 'createdAt',
                label: 'Created',
                render: (category) => formatDate(category.createdAt),
              },
            ]}
            emptyMessage="No equipment categories have been created."
            getRowKey={(category) => category.id}
            rows={categories}
          />
        )}
      </section>

      <p className="wms-data-note">
        The current WMS API supports viewing and creating categories. It does not expose update, delete, or activation endpoints.
      </p>

      {isCreateOpen && (
        <WmsModal onClose={() => setIsCreateOpen(false)} title="Create category">
          <form className="wms-form" onSubmit={handleCreate}>
            {formErrorMessage && (
              <p className="wms-form-error" role="alert">{formErrorMessage}</p>
            )}
            <label>
              Category name
              <input autoFocus maxLength="100" name="name" required />
            </label>
            <label>
              Description
              <textarea maxLength="500" name="description" rows="3" />
            </label>
            <div className="wms-modal-actions">
              <button
                className="wms-button secondary"
                onClick={() => setIsCreateOpen(false)}
                type="button"
              >
                Cancel
              </button>
              <button className="wms-button primary" disabled={isSaving} type="submit">
                {isSaving ? 'Creating…' : 'Create category'}
              </button>
            </div>
          </form>
        </WmsModal>
      )}
    </>
  )
}
