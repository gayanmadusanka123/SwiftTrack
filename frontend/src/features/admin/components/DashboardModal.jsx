import Icon from './Icon';

export default function DashboardModal({ modal, form, setForm, setModal, setEquipment, categoryForm, setCategoryForm, saveDriver, saveCategory, saveEquipment }) {
  return (
    <>
      {modal && (
        <div
          className="modal-backdrop"
          onMouseDown={(event) =>
            event.target === event.currentTarget && setModal(null)
          }
        >
          <div className="modal">
            <div className="modal-header">
              <div>
                <p className="eyebrow">
                  {modal === 'driver'
                    ? 'Driver management'
                    : modal === 'category'
                      ? 'Category management'
                    : form.id
                      ? 'Edit inventory'
                      : 'New inventory item'}
                </p>
                <h2>
                  {modal === 'driver'
                    ? 'Add a driver'
                    : modal === 'category'
                      ? 'Add an equipment category'
                    : form.id
                      ? 'Edit equipment'
                      : 'Add equipment'}
                </h2>
              </div>
              <button className="close-button" onClick={() => setModal(null)}>
                <Icon name="close" />
              </button>
            </div>
            {modal === 'driver' ? (
              <form onSubmit={saveDriver}>
                <label>
                  Driver name
                  <input
                    autoFocus
                    required
                    value={form.name || ''}
                    onChange={(event) =>
                      setForm({ ...form, name: event.target.value })
                    }
                    placeholder="e.g. Alex Morgan"
                  />
                </label>
                <div className="modal-actions">
                  <button
                    type="button"
                    className="outline-button"
                    onClick={() => setModal(null)}
                  >
                    Cancel
                  </button>
                  <button className="primary-button" type="submit">
                    Add driver
                  </button>
                </div>
              </form>
            ) : modal === 'category' ? (
              <form onSubmit={saveCategory}>
                <label>
                  Category Name
                  <input
                    required
                    value={categoryForm.name}
                    onChange={(event) =>
                      setCategoryForm({
                        ...categoryForm,
                        name: event.target.value,
                      })
                    }
                  />
                </label>
                <label>
                  Description
                  <textarea
                    value={categoryForm.description}
                    onChange={(event) =>
                      setCategoryForm({
                        ...categoryForm,
                        description: event.target.value,
                      })
                    }
                  />
                </label>

                <div className="modal-actions">
                  <button
                    type="button"
                    className="outline-button"
                    onClick={() => setModal(null)}
                  >
                    Cancel
                  </button>
                  <button className="primary-button" type="submit">
                    Save category
                  </button>
                </div>
              </form>
            ) : (
              <form onSubmit={saveEquipment}>
                <label>
                  Equipment name
                  <input
                    autoFocus
                    required
                    value={form.name || ''}
                    onChange={(event) =>
                      setForm({ ...form, name: event.target.value })
                    }
                    placeholder="e.g. Sony FX3 Cinema Camera"
                  />
                </label>
                <div className="form-two-col">
                  <label>
                    Category
                    <select
                      value={form.category}
                      onChange={(event) =>
                        setForm({ ...form, category: event.target.value })
                      }
                    >
                      <option>Camera</option>
                      <option>Lens</option>
                      <option>Lighting</option>
                      <option>Audio</option>
                      <option>Support</option>
                    </select>
                  </label>
                  <label>
                    SKU
                    <input
                      required
                      value={form.sku || ''}
                      onChange={(event) =>
                        setForm({ ...form, sku: event.target.value })
                      }
                      placeholder="CAM-0000"
                    />
                  </label>
                </div>
                <div className="form-two-col">
                  <label>
                    Location
                    <input
                      value={form.location || ''}
                      onChange={(event) =>
                        setForm({ ...form, location: event.target.value })
                      }
                      placeholder="A-01-01"
                    />
                  </label>
                  <label>
                    Quantity
                    <input
                      type="number"
                      min="0"
                      value={form.quantity || 0}
                      onChange={(event) =>
                        setForm({ ...form, quantity: event.target.value })
                      }
                    />
                  </label>
                </div>
                <div className="form-two-col">
                  <label>
                    Status
                    <select
                      value={form.status}
                      onChange={(event) =>
                        setForm({ ...form, status: event.target.value })
                      }
                    >
                      <option>Available</option>
                      <option>Rented</option>
                      <option>Maintenance</option>
                    </select>
                  </label>
                  <label>
                    Value
                    <input
                      value={form.value || ''}
                      onChange={(event) =>
                        setForm({ ...form, value: event.target.value })
                      }
                      placeholder="$0"
                    />
                  </label>
                </div>
                <div className="modal-actions">
                  {form.id && (
                    <button
                      type="button"
                      className="delete-button"
                      onClick={() => {
                        setEquipment((current) =>
                          current.filter((item) => item.id !== form.id),
                        );
                        setModal(null);
                      }}
                    >
                      Delete item
                    </button>
                  )}
                  <span />
                  <button
                    type="button"
                    className="outline-button"
                    onClick={() => setModal(null)}
                  >
                    Cancel
                  </button>
                  <button className="primary-button" type="submit">
                    Save item
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>
      )}
    </>
  );
}
