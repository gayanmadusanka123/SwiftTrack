import Icon from './Icon';

export default function OverviewDashboard({ activePage, drivers, filteredEquipment, onPageChange, onEditEquipment, onAddDriver }) {
  return (
    <>
          {activePage === 'overview' && (
            <>
              <section className="stats-grid">
                <article className="stat-card">
                  <div className="stat-icon mint">
                    <Icon name="box" />
                  </div>
                  <div>
                    <p>Total equipment</p>
                    <strong>248</strong>
                    <span className="trend up">↗ 12.5%</span>
                    <small>vs. last month</small>
                  </div>
                  <div className="sparkline green">
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                  </div>
                </article>
                <article className="stat-card">
                  <div className="stat-icon peach">
                    <Icon name="clipboard" />
                  </div>
                  <div>
                    <p>Active rentals</p>
                    <strong>86</strong>
                    <span className="trend up">↗ 8.2%</span>
                    <small>vs. last month</small>
                  </div>
                  <div className="sparkline orange">
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                  </div>
                </article>
                <article className="stat-card">
                  <div className="stat-icon lavender">
                    <Icon name="truck" />
                  </div>
                  <div>
                    <p>Out for delivery</p>
                    <strong>18</strong>
                    <span className="trend down">↘ 3.1%</span>
                    <small>vs. last week</small>
                  </div>
                  <div className="sparkline purple">
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                  </div>
                </article>
                <article className="stat-card">
                  <div className="stat-icon yellow">
                    <Icon name="users" />
                  </div>
                  <div>
                    <p>Available drivers</p>
                    <strong>
                      {drivers.filter((driver) => driver.status === 'Available')
                        .length + 5}
                    </strong>
                    <span className="trend neutral">● On schedule</span>
                    <small>of 12 drivers</small>
                  </div>
                  <div className="sparkline blue">
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                    <i />
                  </div>
                </article>
              </section>

              <section className="dashboard-grid">
                <article className="panel utilization-panel">
                  <div className="panel-heading">
                    <div>
                      <h2>Warehouse utilization</h2>
                      <p>Equipment occupancy across all zones</p>
                    </div>
                    <button className="select-button">
                      Last 7 days <span>⌄</span>
                    </button>
                  </div>
                  <div className="chart-area">
                    <div className="y-axis">
                      <span>100%</span>
                      <span>75%</span>
                      <span>50%</span>
                      <span>25%</span>
                      <span>0%</span>
                    </div>
                    <div className="chart">
                      <div className="grid-lines">
                        <i />
                        <i />
                        <i />
                        <i />
                        <i />
                      </div>
                      <svg viewBox="0 0 600 170" preserveAspectRatio="none">
                        <defs>
                          <linearGradient
                            id="chartFill"
                            x1="0"
                            x2="0"
                            y1="0"
                            y2="1"
                          >
                            <stop
                              offset="0"
                              stopColor="#31b97b"
                              stopOpacity=".25"
                            />
                            <stop
                              offset="1"
                              stopColor="#31b97b"
                              stopOpacity="0"
                            />
                          </linearGradient>
                        </defs>
                        <path
                          d="M0 130 C35 128 43 112 78 115 S126 102 160 110 S205 78 240 88 S283 95 315 70 S358 83 390 67 S430 47 460 60 S495 40 530 46 S570 24 600 30 V170 H0Z"
                          fill="url(#chartFill)"
                        />
                        <path
                          d="M0 130 C35 128 43 112 78 115 S126 102 160 110 S205 78 240 88 S283 95 315 70 S358 83 390 67 S430 47 460 60 S495 40 530 46 S570 24 600 30"
                          fill="none"
                          stroke="#1b9b66"
                          strokeWidth="3"
                        />
                      </svg>
                      <div className="x-axis">
                        <span>Oct 08</span>
                        <span>Oct 09</span>
                        <span>Oct 10</span>
                        <span>Oct 11</span>
                        <span>Oct 12</span>
                        <span>Oct 13</span>
                        <span>Oct 14</span>
                      </div>
                    </div>
                  </div>
                  <div className="chart-legend">
                    <span>
                      <i className="legend-dot green-dot" /> Utilization
                    </span>
                    <strong>
                      78.4% <em>↗ 4.8%</em>
                    </strong>
                  </div>
                </article>
                <article className="panel status-panel">
                  <div className="panel-heading">
                    <div>
                      <h2>Inventory status</h2>
                      <p>Current equipment breakdown</p>
                    </div>
                    <button className="more-button">
                      <Icon name="more" />
                    </button>
                  </div>
                  <div className="donut-wrap">
                    <div className="donut">
                      <div>
                        <strong>248</strong>
                        <span>Total items</span>
                      </div>
                    </div>
                    <div className="status-list">
                      <div>
                        <i className="dot available" />
                        <span>Available</span>
                        <strong>
                          142 <small>57.3%</small>
                        </strong>
                      </div>
                      <div>
                        <i className="dot rented" />
                        <span>Rented out</span>
                        <strong>
                          86 <small>34.7%</small>
                        </strong>
                      </div>
                      <div>
                        <i className="dot maintenance" />
                        <span>Maintenance</span>
                        <strong>
                          20 <small>8.0%</small>
                        </strong>
                      </div>
                    </div>
                  </div>
                  <button
                    className="text-button"
                    onClick={() => onPageChange('inventory')}
                  >
                    View all inventory <Icon name="arrow" size={15} />
                  </button>
                </article>
              </section>

              <section className="panel inventory-panel">
                <div className="panel-heading">
                  <div>
                    <h2>Recent inventory</h2>
                    <p>Manage your warehouse equipment and stock levels</p>
                  </div>
                  <div className="heading-actions">
                    <button
                      className="outline-button"
                      onClick={() => onPageChange('inventory')}
                    >
                      View all
                    </button>
                    <button
                      className="primary-button small"
                      onClick={() => onEditEquipment()}
                    >
                      <Icon name="plus" size={15} /> Add item
                    </button>
                  </div>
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
                      {filteredEquipment.slice(0, 5).map((item) => (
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
              </section>

              <section className="panel drivers-panel">
                <div className="panel-heading">
                  <div>
                    <h2>Driver overview</h2>
                    <p>Real-time status of your delivery team</p>
                  </div>
                  <div className="heading-actions">
                    <button
                      className="outline-button"
                      onClick={() => onPageChange('drivers')}
                    >
                      Manage drivers
                    </button>
                    <button
                      className="primary-button small"
                      onClick={() => {
                        onAddDriver();
                      }}
                    >
                      <Icon name="plus" size={15} /> Add driver
                    </button>
                  </div>
                </div>
                <div className="drivers-list">
                  {drivers.slice(0, 3).map((driver) => (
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
                      <button className="row-menu">
                        <Icon name="more" size={17} />
                      </button>
                    </div>
                  ))}
                </div>
              </section>
            </>
          )}
    </>
  );
}
