import wmsApi from './wmsApi'

const equipmentStatuses = {
  0: 'Available',
  1: 'Reserved',
  2: 'Rented',
  3: 'UnderInspection',
  4: 'Maintenance',
  5: 'Retired',
}

function getCollection(data, resourceName) {
  if (!Array.isArray(data)) {
    throw new Error(`The WMS ${resourceName} endpoint returned an unexpected response.`)
  }

  return data
}

function getStatusName(status) {
  return typeof status === 'number' ? equipmentStatuses[status] : status
}

function sortNewest(records, dateKey) {
  return [...records].sort(
    (first, second) =>
      new Date(second[dateKey] || 0).getTime() -
      new Date(first[dateKey] || 0).getTime(),
  )
}

export async function getDashboardData() {
  const [equipmentResponse, maintenanceResponse, inspectionResponse] =
    await Promise.all([
      wmsApi.get('/equipment-units'),
      wmsApi.get('/maintenance-records'),
      wmsApi.get('/inspection-records'),
    ])

  const equipment = getCollection(equipmentResponse.data, 'equipment')
  const maintenanceRecords = getCollection(
    maintenanceResponse.data,
    'maintenance records',
  )
  const inspectionRecords = getCollection(
    inspectionResponse.data,
    'inspection records',
  )

  const countEquipment = (status) =>
    equipment.filter((unit) => getStatusName(unit.status) === status).length

  return {
    stats: [
      { label: 'Total equipment units', value: equipment.length },
      { label: 'Available equipment', value: countEquipment('Available') },
      { label: 'Reserved equipment', value: countEquipment('Reserved') },
      { label: 'Rented equipment', value: countEquipment('Rented') },
      { label: 'Under maintenance', value: countEquipment('Maintenance') },
      {
        label: 'Under inspection',
        value: countEquipment('UnderInspection'),
      },
    ],
    recentMaintenance: sortNewest(maintenanceRecords, 'createdAt').slice(0, 5),
    recentInspections: sortNewest(inspectionRecords, 'inspectionDate').slice(0, 5),
  }
}
