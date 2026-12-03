import Icon from './Icon';

export default function AdminPageContent({ activePage, equipment, drivers, filteredEquipment, onEditEquipment, onPageChange }) {
  return (
    <>
          {activePage !== 'overview' && (
            <section className="panel page-view-panel">
              {activePage === 'inventory' && (
                <>
                  <div className="panel-heading">
                    <div>
                      <h2>All inventory</h2>
                      <p>
                        Search, update, and manage every rental item in the
                        warehouse.
                      </p>
                    </div>
                    <span className="inventory-total">
                      {equipment.length} items
                    </span>
                  </div>
                  <div className="table-wrap">
                    <table>
                      <thead>
                        <tr>
                          <th>Equipment</th>
                          <th>SKU</th>
                          <th>Location</th>
                          <th>Status</th>
                          <th>Qty.</th>
                          <th>Value</th>
                          <th />
                        </tr>
                      </thead>
                      <tbody>
                        {filteredEquipment.map((item) => (
                          <tr key={item.id}>
                            <td>
                              <div className="equipment-name">
                                <span
                                  className={`equipment-icon ${item.category.toLowerCase()}`}
                                >
                                  {item.category === 'Camera'
                                    ? '◉'
                                    : item.category === 'Lens'
                                      ? '◌'
                                      : item.category === 'Lighting'
                                        ? '✦'
                                        : item.category === 'Audio'
                                          ? '◖'
                                          : '＋'}
                                </span>
                                <div>
                                  <strong>{item.name}</strong>
                                  <small>{item.category}</small>
                                </div>
                              </div>
                            </td>
                            <td className="muted">{item.sku}</td>
                            <td className="muted">{item.location}</td>
                            <td>
                              <span
                                className={`status-pill ${item.status.toLowerCase()}`}
                              >
                                {item.status}
                              </span>
                            </td>
                            <td>{item.quantity}</td>
                            <td>
                              <strong>{item.value}</strong>
                            </td>
                            <td>
                              <button
                                className="row-menu"
                                onClick={() => onEditEquipment(item)}
                              >
                                <Icon name="more" size={17} />
                              </button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </>
              )}
              {activePage === 'drivers' && (
                <>
                  <div className="panel-heading">
                    <div>
                      <h2>Delivery team</h2>
                      <p>Monitor driver availability and active routes.</p>
                    </div>
                    <span className="inventory-total">
                      {drivers.length} active records
                    </span>
                  </div>
                  <div className="drivers-list">
                    {drivers.map((driver) => (
                      <div className="driver-row" key={driver.id}>
                        <div className={`avatar avatar-${driver.color}`}>
                          {driver.initials}
                        </div>
                        <div className="driver-info">
                          <strong>{driver.name}</strong>
                          <span>{driver.route}</span>
                        </div>
                        <span
                          className={`driver-status ${driver.status.toLowerCase().replace(' ', '-')}`}
                        >
                          <i />
                          {driver.status}
                        </span>
                        <span className="driver-time">{driver.time}</span>
                      </div>
                    ))}
                  </div>
                </>
              )}
              {(activePage === 'orders' ||
                activePage === 'customers' ||
                activePage === 'settings') && (
                <div className="empty-page">
                  <div className="empty-icon">
                    <Icon
                      name={
                        activePage === 'orders'
                          ? 'clipboard'
                          : activePage === 'customers'
                            ? 'users'
                            : 'settings'
                      }
                      size={25}
                    />
                  </div>
                  <h2>
                    {activePage === 'orders'
                      ? 'Orders are ready to manage'
                      : activePage === 'customers'
                        ? 'Customer management'
                        : 'Workspace settings'}
                  </h2>
                  <p>
                    This section is connected to the sidebar and ready for your
                    warehouse workflow.
                  </p>
                  <button
                    className="primary-button"
                    onClick={() => onPageChange('overview')}
                  >
                    Back to overview
                  </button>
                </div>
              )}
            </section>
          )}
    </>
  );
}
